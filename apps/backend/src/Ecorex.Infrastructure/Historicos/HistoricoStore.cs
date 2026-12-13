using System.Data;
using System.Data.Common;
using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;

namespace Ecorex.Infrastructure.Historicos;

/// <summary>
/// Escritura en bloque del Historico (ADR-0232). Patron comun a los dos motores: la parte se copia a una tabla temporal
/// y desde ahi se fusiona con la definitiva en una sola transaccion. Es el repositorio por proveedor que pide la regla 2
/// de CLAUDE.md: el SQL crudo vive solo aqui y siempre con parametros.
/// </summary>
public abstract class HistoricoStore(EcorexDbContext db, ITenantContext tenant) : IHistoricoStore
{
    /// <summary>Segundos que se espera a una orden: con millones de filas, contar o borrar tarda.</summary>
    protected const int Espera = 600;

    public async Task<HistoricoParteResultado> GuardarAsync(Guid containerId, Guid cargaId, IReadOnlyList<HistoricoFila> filas, bool marcarTodas, CancellationToken ct = default)
    {
        var tenantId = await ExigirAsync(containerId, ct);
        if (filas.Count == 0) { return new(0, 0, 0, 0); }

        // Dos veces el mismo identificador en la misma parte: queda la ultima. Si traia otros datos es un choque.
        var unicas = new Dictionary<Guid, HistoricoFila>(filas.Count);
        int iguales = 0, choques = 0;
        foreach (var f in filas)
        {
            var k = new Guid(f.Clave);
            if (unicas.TryGetValue(k, out var antes)) { if ((antes with { Clave = f.Clave }) == f) { iguales++; } else { choques++; } }
            unicas[k] = f;
        }

        return await EnTransaccionAsync(async (con, tx) =>
        {
            await CopiarAsync(con, tx, unicas.Values, ct);
            var (nuevos, corregidos, chocan) = await FusionarAsync(con, tx, tenantId, containerId, cargaId, marcarTodas, ct);
            return new HistoricoParteResultado(nuevos, corregidos + choques, unicas.Count - nuevos - corregidos + iguales, chocan + choques);
        }, ct);
    }

    public async Task<int> ContarExistentesAsync(Guid containerId, IReadOnlyList<HistoricoFila> filas, CancellationToken ct = default)
    {
        await ExigirAsync(containerId, ct);
        if (filas.Count == 0) { return 0; }
        return await EnTransaccionAsync(async (con, tx) =>
        {
            await CopiarAsync(con, tx, filas.DistinctBy(f => new Guid(f.Clave)), ct);
            return await ContarTemporalAsync(con, tx, containerId, ct);
        }, ct);
    }

    public Task<int> BorrarFaltantesAsync(Guid containerId, Guid cargaId, DateOnly desde, DateOnly hasta, CancellationToken ct = default)
        => ConEsperaAsync(() => db.HistoricoRegistros
            .Where(r => r.ContainerId == containerId && r.Fecha >= desde && r.Fecha <= hasta && r.CargaId != cargaId)
            .ExecuteDeleteAsync(ct));

    public Task<HistoricoTotales> TotalesAsync(Guid containerId, CancellationToken ct = default)
        => ConEsperaAsync(async () => await db.HistoricoRegistros.Where(r => r.ContainerId == containerId)
            .GroupBy(_ => 1)
            .Select(g => new HistoricoTotales(g.LongCount(), g.Min(r => r.Fecha), g.Max(r => r.Fecha)))
            .FirstOrDefaultAsync(ct) ?? new HistoricoTotales(0, null, null));

    public async Task ResumirAsync(Guid containerId, CancellationToken ct = default)
    {
        var tenantId = await ExigirAsync(containerId, ct);
        await EnTransaccionAsync(async (con, tx) =>
        {
            const string Sumas = "COUNT(*), SUM(cantidad), SUM(cantidad * COALESCE(precio, 0)) FROM historico_registros WHERE container_id = @c GROUP BY";
            string[] pasos =
            [
                "DELETE FROM historico_dias WHERE container_id = @c",
                "DELETE FROM historico_meses WHERE container_id = @c",
                "DELETE FROM historico_articulos WHERE container_id = @c",
                $"INSERT INTO historico_dias (tenant_id, container_id, fecha, registros, cantidad, valor) SELECT @t, @c, fecha, {Sumas} fecha",
                $"INSERT INTO historico_meses (tenant_id, container_id, articulo, bodega, mes, registros, cantidad, valor) SELECT @t, @c, articulo, COALESCE(bodega, ''), {Mes}, {Sumas} articulo, COALESCE(bodega, ''), {Mes}",
                "INSERT INTO historico_articulos (tenant_id, container_id, articulo, registros, cantidad, valor, desde, hasta) SELECT @t, @c, articulo, SUM(registros), SUM(cantidad), SUM(valor), MIN(mes), MAX(mes) FROM historico_meses WHERE container_id = @c GROUP BY articulo"
            ];
            foreach (var sql in pasos)
            {
                await using var cmd = Orden(con, tx, sql, ("@t", tenantId), ("@c", containerId));
                await cmd.ExecuteNonQueryAsync(ct);
            }
            return 0;
        }, ct);
    }

    /// <summary>El primer dia del mes de la venta, en el SQL de cada motor.</summary>
    protected abstract string Mes { get; }

    /// <summary>Deja las filas en la tabla temporal, vacia de lo anterior.</summary>
    protected abstract Task CopiarAsync(DbConnection con, DbTransaction tx, IEnumerable<HistoricoFila> filas, CancellationToken ct);
    protected abstract Task<(int Nuevos, int Corregidos, int Choques)> FusionarAsync(DbConnection con, DbTransaction tx, Guid tenantId, Guid containerId, Guid cargaId, bool marcarTodas, CancellationToken ct);
    protected abstract Task<int> ContarTemporalAsync(DbConnection con, DbTransaction tx, Guid containerId, CancellationToken ct);

    protected static DbCommand Orden(DbConnection con, DbTransaction tx, string sql, params (string Nombre, object Valor)[] datos)
    {
        var cmd = con.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.CommandTimeout = Espera;
        foreach (var (n, v) in datos)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = n;
            p.Value = v;
            cmd.Parameters.Add(p);
        }
        return cmd;
    }

    // El filtro global del tenant decide: si el contenedor es de otra empresa, aqui no existe.
    private async Task<Guid> ExigirAsync(Guid containerId, CancellationToken ct)
    {
        var tenantId = tenant.TenantId ?? throw new InvalidOperationException("Sin tenant en contexto.");
        if (!await db.DataContainers.AnyAsync(c => c.Id == containerId && c.Tipo == DataContainerTipo.Historico, ct))
        {
            throw new InvalidOperationException("El Historico no existe.");
        }
        return tenantId;
    }

    private async Task<T> EnTransaccionAsync<T>(Func<DbConnection, DbTransaction, Task<T>> trabajo, CancellationToken ct)
    {
        await using var propia = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var r = await trabajo(db.Database.GetDbConnection(), db.Database.CurrentTransaction!.GetDbTransaction());
        if (propia is not null) { await propia.CommitAsync(ct); }
        return r;
    }

    private async Task<T> ConEsperaAsync<T>(Func<Task<T>> trabajo)
    {
        var antes = db.Database.GetCommandTimeout();
        db.Database.SetCommandTimeout(Espera);
        try { return await trabajo(); }
        finally { db.Database.SetCommandTimeout(antes); }
    }
}

public sealed class PostgresHistoricoStore(EcorexDbContext db, ITenantContext tenant) : HistoricoStore(db, tenant)
{
    protected override string Mes => "date_trunc('month', fecha)::date";

    private const string Campos = "clave, documento, fecha, articulo, cantidad, bodega, precio, costo, cliente, proveedor, dias_entrega, extras_json";
    private static readonly string[] Comparables = Campos.Split(", ")[1..];

    private static string Distinto(string a, string b)
        => $"({string.Join(", ", Comparables.Select(c => $"{a}.{c}"))}) IS DISTINCT FROM ({string.Join(", ", Comparables.Select(c => $"{b}.{c}"))})";

    protected override async Task CopiarAsync(DbConnection con, DbTransaction tx, IEnumerable<HistoricoFila> filas, CancellationToken ct)
    {
        await using (var cmd = Orden(con, tx, """
            CREATE TEMP TABLE IF NOT EXISTS historico_parte (
                clave bytea NOT NULL, documento text NOT NULL, fecha date NOT NULL, articulo text NOT NULL, cantidad numeric(18,4) NOT NULL,
                bodega text, precio numeric(18,4), costo numeric(18,4), cliente text, proveedor text, dias_entrega integer, extras_json text) ON COMMIT DROP;
            TRUNCATE historico_parte;
            """)) { await cmd.ExecuteNonQueryAsync(ct); }

        await using (var w = await ((NpgsqlConnection)con).BeginBinaryImportAsync($"COPY historico_parte ({Campos}) FROM STDIN (FORMAT BINARY)", ct))
        {
            w.Timeout = TimeSpan.FromSeconds(Espera);
            foreach (var f in filas)
            {
                await w.StartRowAsync(ct);
                await w.WriteAsync(f.Clave, NpgsqlDbType.Bytea, ct);
                await w.WriteAsync(f.Documento, NpgsqlDbType.Text, ct);
                await w.WriteAsync(f.Fecha, NpgsqlDbType.Date, ct);
                await w.WriteAsync(f.Articulo, NpgsqlDbType.Text, ct);
                await w.WriteAsync(f.Cantidad, NpgsqlDbType.Numeric, ct);
                await Texto(w, f.Bodega, ct);
                await Numero(w, f.Precio, ct);
                await Numero(w, f.Costo, ct);
                await Texto(w, f.Cliente, ct);
                await Texto(w, f.Proveedor, ct);
                if (f.DiasEntrega is { } d) { await w.WriteAsync(d, NpgsqlDbType.Integer, ct); } else { await w.WriteNullAsync(ct); }
                await Texto(w, f.ExtrasJson, ct);
            }
            await w.CompleteAsync(ct);
        }
        await using var an = Orden(con, tx, "ANALYZE historico_parte");
        await an.ExecuteNonQueryAsync(ct);
    }

    private static Task Texto(NpgsqlBinaryImporter w, string? s, CancellationToken ct) => s is null ? w.WriteNullAsync(ct) : w.WriteAsync(s, NpgsqlDbType.Text, ct);
    private static Task Numero(NpgsqlBinaryImporter w, decimal? n, CancellationToken ct) => n is { } v ? w.WriteAsync(v, NpgsqlDbType.Numeric, ct) : w.WriteNullAsync(ct);

    protected override async Task<(int Nuevos, int Corregidos, int Choques)> FusionarAsync(DbConnection con, DbTransaction tx, Guid tenantId, Guid containerId, Guid cargaId, bool marcarTodas, CancellationToken ct)
    {
        // Una sola orden: ON CONFLICT va siempre por el indice unico. Una busqueda aparte por container_id + clave puede caer
        // en otro indice cuando la tabla es nueva y aun no tiene estadisticas, y leer la tabla entera por cada fila.
        // La consulta del RETURNING ve la fila COMO ESTABA antes de esta orden: nulo = no existia.
        await using var cmd = Orden(con, tx, $"""
            WITH f AS (
                INSERT INTO historico_registros AS r (tenant_id, container_id, carga_id, {Campos})
                SELECT @t, @c, @g, {Campos} FROM historico_parte
                ON CONFLICT (clave, container_id) DO UPDATE SET
                    carga_id = excluded.carga_id, {string.Join(", ", Comparables.Select(c => $"{c} = excluded.{c}"))}
                {(marcarTodas ? "" : "WHERE " + Distinto("r", "excluded"))}
                RETURNING (SELECT CASE WHEN NOT ({Distinto("x", "r")}) THEN 'igual' WHEN x.carga_id = @g THEN 'choque' ELSE 'corregido' END
                           FROM historico_registros x WHERE x.id = r.id) AS antes)
            SELECT (count(*) FILTER (WHERE antes IS NULL))::int, (count(*) FILTER (WHERE antes IN ('choque', 'corregido')))::int,
                   (count(*) FILTER (WHERE antes = 'choque'))::int FROM f
            """, ("t", tenantId), ("c", containerId), ("g", cargaId));
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2));
    }

    protected override async Task<int> ContarTemporalAsync(DbConnection con, DbTransaction tx, Guid containerId, CancellationToken ct)
    {
        // IS NOT DISTINCT FROM no puede usar indice: asi solo queda el que empieza por clave (ver FusionarAsync).
        await using var cmd = Orden(con, tx, "SELECT count(*)::int FROM historico_parte n JOIN historico_registros x ON x.clave = n.clave AND x.container_id IS NOT DISTINCT FROM @c", ("c", containerId));
        return (int)(await cmd.ExecuteScalarAsync(ct))!;
    }
}

public sealed class SqlServerHistoricoStore(EcorexDbContext db, ITenantContext tenant) : HistoricoStore(db, tenant)
{
    protected override string Mes => "DATEFROMPARTS(YEAR(fecha), MONTH(fecha), 1)";

    private static readonly string[] Columnas = ["clave", "documento", "fecha", "articulo", "cantidad", "bodega", "precio", "costo", "cliente", "proveedor", "dias_entrega", "extras_json"];
    private static readonly string Campos = string.Join(", ", Columnas);
    private static readonly string Distinto = $"EXISTS (SELECT {De("r")} EXCEPT SELECT {De("n")})";

    private static string De(string alias) => string.Join(", ", Columnas.Skip(1).Select(c => $"{alias}.{c}"));

    protected override async Task CopiarAsync(DbConnection con, DbTransaction tx, IEnumerable<HistoricoFila> filas, CancellationToken ct)
    {
        // Sin parametros a proposito: dentro de sp_executesql la tabla temporal moriria al terminar la orden.
        await using (var cmd = Orden(con, tx, """
            IF OBJECT_ID('tempdb..#historico_parte') IS NULL
                CREATE TABLE #historico_parte (
                    clave varbinary(16) NOT NULL PRIMARY KEY, documento nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL, fecha date NOT NULL,
                    articulo nvarchar(120) COLLATE DATABASE_DEFAULT NOT NULL, cantidad decimal(18,4) NOT NULL, bodega nvarchar(80) COLLATE DATABASE_DEFAULT NULL,
                    precio decimal(18,4) NULL, costo decimal(18,4) NULL, cliente nvarchar(160) COLLATE DATABASE_DEFAULT NULL,
                    proveedor nvarchar(160) COLLATE DATABASE_DEFAULT NULL, dias_entrega int NULL, extras_json nvarchar(max) COLLATE DATABASE_DEFAULT NULL);
            ELSE TRUNCATE TABLE #historico_parte;
            """)) { await cmd.ExecuteNonQueryAsync(ct); }

        var t = new DataTable();
        Type[] tipos = [typeof(byte[]), typeof(string), typeof(DateTime), typeof(string), typeof(decimal), typeof(string), typeof(decimal), typeof(decimal), typeof(string), typeof(string), typeof(int), typeof(string)];
        for (var i = 0; i < Columnas.Length; i++) { t.Columns.Add(Columnas[i], tipos[i]); }
        foreach (var f in filas)
        {
            t.Rows.Add(f.Clave, f.Documento, f.Fecha.ToDateTime(TimeOnly.MinValue), f.Articulo, f.Cantidad, f.Bodega, f.Precio, f.Costo, f.Cliente, f.Proveedor, f.DiasEntrega, f.ExtrasJson);
        }
        using var copia = new SqlBulkCopy((SqlConnection)con, SqlBulkCopyOptions.TableLock, (SqlTransaction)tx) { DestinationTableName = "#historico_parte", BulkCopyTimeout = Espera };
        foreach (var c in Columnas) { copia.ColumnMappings.Add(c, c); }
        await copia.WriteToServerAsync(t, ct);
    }

    protected override async Task<(int Nuevos, int Corregidos, int Choques)> FusionarAsync(DbConnection con, DbTransaction tx, Guid tenantId, Guid containerId, Guid cargaId, bool marcarTodas, CancellationToken ct)
    {
        int choques, corregidos, nuevos;
        await using (var cmd = Orden(con, tx, $"SELECT COUNT(*) FROM #historico_parte n JOIN historico_registros r ON r.container_id = @c AND r.clave = n.clave WHERE r.carga_id = @g AND {Distinto}",
            ("@c", containerId), ("@g", cargaId))) { choques = (int)(await cmd.ExecuteScalarAsync(ct))!; }
        await using (var cmd = Orden(con, tx, $"UPDATE r SET r.carga_id = @g, {string.Join(", ", Columnas.Skip(1).Select(c => $"r.{c} = n.{c}"))} FROM historico_registros r JOIN #historico_parte n ON r.clave = n.clave WHERE r.container_id = @c AND {Distinto}",
            ("@c", containerId), ("@g", cargaId))) { corregidos = await cmd.ExecuteNonQueryAsync(ct); }
        await using (var cmd = Orden(con, tx, $"INSERT INTO historico_registros (tenant_id, container_id, carga_id, {Campos}) SELECT @t, @c, @g, {Campos} FROM #historico_parte n WHERE NOT EXISTS (SELECT 1 FROM historico_registros r WITH (UPDLOCK, HOLDLOCK) WHERE r.container_id = @c AND r.clave = n.clave)",
            ("@t", tenantId), ("@c", containerId), ("@g", cargaId))) { nuevos = await cmd.ExecuteNonQueryAsync(ct); }
        if (marcarTodas)
        {
            await using var cmd = Orden(con, tx, "UPDATE r SET r.carga_id = @g FROM historico_registros r JOIN #historico_parte n ON r.clave = n.clave WHERE r.container_id = @c AND r.carga_id <> @g", ("@c", containerId), ("@g", cargaId));
            await cmd.ExecuteNonQueryAsync(ct);
        }
        return (nuevos, corregidos, choques);
    }

    protected override async Task<int> ContarTemporalAsync(DbConnection con, DbTransaction tx, Guid containerId, CancellationToken ct)
    {
        await using var cmd = Orden(con, tx, "SELECT COUNT(*) FROM #historico_parte n WHERE EXISTS (SELECT 1 FROM historico_registros r WHERE r.container_id = @c AND r.clave = n.clave)", ("@c", containerId));
        return (int)(await cmd.ExecuteScalarAsync(ct))!;
    }
}