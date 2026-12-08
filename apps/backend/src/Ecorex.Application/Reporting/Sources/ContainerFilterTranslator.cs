using System.Linq.Expressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Reporting.Sources;

/// <summary>
/// Traduce un <see cref="ReportFilter"/> sobre una columna de contenedor a un predicado EF que corre EN LA BD
/// (adenda ADR-0194, v0.16.451): EXISTS sobre la celda (fila, columna). Los valores van como parametros (nunca
/// concatenados). Por tipo:
/// - Texto: sin distinguir mayusculas; =, distinto, contiene, en, &gt;/&lt; (orden de texto), entre.
/// - Numero/decimal: <see cref="ContainerValueFunctions.Number"/> (texto mal formado = fuera del filtro).
/// - Fecha: <see cref="ContainerValueFunctions.DateKey"/> comparado como texto yyyy-MM-dd (comparacion por DIA).
/// - Booleano: true/1/si/yes y false/0/no.
/// "Distinto" es la negacion de "igual": incluye las filas sin valor. "Vacio" = sin celda o con texto en blanco.
/// Un valor de filtro que no se puede leer (fecha o numero invalido) deja la consulta VACIA, no la ignora.
/// </summary>
public static class ContainerFilterTranslator
{
    private static readonly string[] TrueWords = { "true", "1", "si", "yes" };
    private static readonly string[] FalseWords = { "false", "0", "no" };

    public static IQueryable<DataContainerRow> Apply(IQueryable<DataContainerRow> q, Guid colId, ReportFieldType type, ReportFilter f)
    {
        // Vacio / no vacio: igual para todo tipo.
        if (f.Operator == ReportFilterOperator.IsNull)
        {
            return q.Where(r => !r.Cells.Any(c => c.ColumnId == colId && c.Value != null && c.Value.Trim() != string.Empty));
        }

        if (f.Operator == ReportFilterOperator.IsNotNull)
        {
            return q.Where(r => r.Cells.Any(c => c.ColumnId == colId && c.Value != null && c.Value.Trim() != string.Empty));
        }

        // "Contiene" es busqueda de texto sobre el valor guardado, sea cual sea el tipo de la columna.
        if (f.Operator == ReportFilterOperator.Contains)
        {
            var needle = (First(f) ?? string.Empty).ToLowerInvariant();
            return q.Where(r => r.Cells.Any(c => c.ColumnId == colId && c.Value != null && c.Value.ToLower().Contains(needle)));
        }

        return type switch
        {
            ReportFieldType.Number or ReportFieldType.Decimal => Numeric(q, colId, f),
            ReportFieldType.Date => Date(q, colId, f),
            ReportFieldType.Boolean => Boolean(q, colId, f),
            _ => Text(q, colId, f)
        };
    }

    private static string? First(ReportFilter f) => f.Values.Count > 0 ? f.Values[0] : null;

    private static string? Second(ReportFilter f) => f.Values.Count > 1 ? f.Values[1] : null;

    private static IQueryable<DataContainerRow> None(IQueryable<DataContainerRow> q) => q.Where(r => false);

    private static IQueryable<DataContainerRow> Has(IQueryable<DataContainerRow> q, Expression<Func<DataContainerCell, bool>> cell) =>
        q.Where(r => r.Cells.AsQueryable().Any(cell));

    private static IQueryable<DataContainerRow> HasNot(IQueryable<DataContainerRow> q, Expression<Func<DataContainerCell, bool>> cell) =>
        q.Where(r => !r.Cells.AsQueryable().Any(cell));

    // ---- Texto ----

    private static IQueryable<DataContainerRow> Text(IQueryable<DataContainerRow> q, Guid colId, ReportFilter f)
    {
        var a = (First(f) ?? string.Empty).ToLowerInvariant();
        var b = (Second(f) ?? string.Empty).ToLowerInvariant();
        switch (f.Operator)
        {
            case ReportFilterOperator.Equals:
                return Has(q, c => c.ColumnId == colId && c.Value != null && c.Value.ToLower() == a);
            case ReportFilterOperator.NotEquals:
                return HasNot(q, c => c.ColumnId == colId && c.Value != null && c.Value.ToLower() == a);
            case ReportFilterOperator.In:
                {
                    var list = f.Values.Where(v => v is not null).Select(v => v!.ToLowerInvariant()).Distinct().ToList();
                    return list.Count == 0 ? None(q) : Has(q, c => c.ColumnId == colId && c.Value != null && list.Contains(c.Value.ToLower()));
                }
            case ReportFilterOperator.GreaterThan:
                return Has(q, c => c.ColumnId == colId && c.Value != null && string.Compare(c.Value.ToLower(), a) > 0);
            case ReportFilterOperator.GreaterThanOrEqual:
                return Has(q, c => c.ColumnId == colId && c.Value != null && string.Compare(c.Value.ToLower(), a) >= 0);
            case ReportFilterOperator.LessThan:
                return Has(q, c => c.ColumnId == colId && c.Value != null && string.Compare(c.Value.ToLower(), a) < 0);
            case ReportFilterOperator.LessThanOrEqual:
                return Has(q, c => c.ColumnId == colId && c.Value != null && string.Compare(c.Value.ToLower(), a) <= 0);
            case ReportFilterOperator.Between:
                return f.Values.Count < 2 ? None(q)
                    : Has(q, c => c.ColumnId == colId && c.Value != null
                        && string.Compare(c.Value.ToLower(), a) >= 0 && string.Compare(c.Value.ToLower(), b) <= 0);
            default:
                return q;
        }
    }

    // ---- Numero ----

    private static IQueryable<DataContainerRow> Numeric(IQueryable<DataContainerRow> q, Guid colId, ReportFilter f)
    {
        if (f.Operator == ReportFilterOperator.In)
        {
            var list = f.Values.Select(ReportValueConverter.AsDecimal).Where(v => v.HasValue).Distinct().ToList();
            return list.Count == 0 ? None(q) : Has(q, c => c.ColumnId == colId && list.Contains(ContainerValueFunctions.Number(c.Value)));
        }

        if (ReportValueConverter.AsDecimal(First(f)) is not decimal a)
        {
            return None(q);
        }

        switch (f.Operator)
        {
            case ReportFilterOperator.Equals:
                return Has(q, c => c.ColumnId == colId && ContainerValueFunctions.Number(c.Value) == a);
            case ReportFilterOperator.NotEquals:
                return HasNot(q, c => c.ColumnId == colId && ContainerValueFunctions.Number(c.Value) == a);
            case ReportFilterOperator.GreaterThan:
                return Has(q, c => c.ColumnId == colId && ContainerValueFunctions.Number(c.Value) > a);
            case ReportFilterOperator.GreaterThanOrEqual:
                return Has(q, c => c.ColumnId == colId && ContainerValueFunctions.Number(c.Value) >= a);
            case ReportFilterOperator.LessThan:
                return Has(q, c => c.ColumnId == colId && ContainerValueFunctions.Number(c.Value) < a);
            case ReportFilterOperator.LessThanOrEqual:
                return Has(q, c => c.ColumnId == colId && ContainerValueFunctions.Number(c.Value) <= a);
            case ReportFilterOperator.Between:
                {
                    if (ReportValueConverter.AsDecimal(Second(f)) is not decimal b)
                    {
                        return None(q);
                    }

                    return Has(q, c => c.ColumnId == colId
                        && ContainerValueFunctions.Number(c.Value) >= a && ContainerValueFunctions.Number(c.Value) <= b);
                }
            default:
                return q;
        }
    }

    // ---- Fecha (por dia, texto yyyy-MM-dd) ----

    private static IQueryable<DataContainerRow> Date(IQueryable<DataContainerRow> q, Guid colId, ReportFilter f)
    {
        if (f.Operator == ReportFilterOperator.In)
        {
            var list = f.Values.Select(ContainerValueFunctions.FilterDateKey).Where(v => v is not null).Distinct().ToList();
            return list.Count == 0 ? None(q) : Has(q, c => c.ColumnId == colId && list.Contains(ContainerValueFunctions.DateKey(c.Value)));
        }

        if (ContainerValueFunctions.FilterDateKey(First(f)) is not string a)
        {
            return None(q);
        }

        switch (f.Operator)
        {
            case ReportFilterOperator.Equals:
                return Has(q, c => c.ColumnId == colId && ContainerValueFunctions.DateKey(c.Value) == a);
            case ReportFilterOperator.NotEquals:
                return HasNot(q, c => c.ColumnId == colId && ContainerValueFunctions.DateKey(c.Value) == a);
            case ReportFilterOperator.GreaterThan:
                return Has(q, c => c.ColumnId == colId && string.Compare(ContainerValueFunctions.DateKey(c.Value), a) > 0);
            case ReportFilterOperator.GreaterThanOrEqual:
                return Has(q, c => c.ColumnId == colId && string.Compare(ContainerValueFunctions.DateKey(c.Value), a) >= 0);
            case ReportFilterOperator.LessThan:
                return Has(q, c => c.ColumnId == colId && string.Compare(ContainerValueFunctions.DateKey(c.Value), a) < 0);
            case ReportFilterOperator.LessThanOrEqual:
                return Has(q, c => c.ColumnId == colId && string.Compare(ContainerValueFunctions.DateKey(c.Value), a) <= 0);
            case ReportFilterOperator.Between:
                {
                    if (ContainerValueFunctions.FilterDateKey(Second(f)) is not string b)
                    {
                        return None(q);
                    }

                    return Has(q, c => c.ColumnId == colId
                        && string.Compare(ContainerValueFunctions.DateKey(c.Value), a) >= 0
                        && string.Compare(ContainerValueFunctions.DateKey(c.Value), b) <= 0);
                }
            default:
                return q;
        }
    }

    // ---- Booleano ----

    private static IQueryable<DataContainerRow> Boolean(IQueryable<DataContainerRow> q, Guid colId, ReportFilter f)
    {
        var words = f.Values.SelectMany(WordsFor).Distinct().ToList();
        if (words.Count == 0)
        {
            return f.Operator == ReportFilterOperator.NotEquals ? q : None(q);
        }

        return f.Operator == ReportFilterOperator.NotEquals
            ? HasNot(q, c => c.ColumnId == colId && c.Value != null && words.Contains(c.Value.Trim().ToLower()))
            : Has(q, c => c.ColumnId == colId && c.Value != null && words.Contains(c.Value.Trim().ToLower()));
    }

    private static IEnumerable<string> WordsFor(string? value)
    {
        var v = (value ?? string.Empty).Trim().ToLowerInvariant();
        if (TrueWords.Contains(v)) { return TrueWords; }
        if (FalseWords.Contains(v)) { return FalseWords; }
        return v.Length == 0 ? Array.Empty<string>() : new[] { v };
    }
}
