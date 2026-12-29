using Ecorex.Application.Auth;
using Ecorex.Application.Common;
using Ecorex.Application.Mcp;
using Ecorex.Application.MenuConfig;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Auth;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Tests de integracion del modulo Administracion de usuarios del tenant (000073, ADR-0031) en
/// matriz dual PostgreSQL / SQL Server (Testcontainers). Cubre invitar (con y sin clave), cambiar
/// rol, cambiar estado, resetear clave (Invited -> Active y hash verificable), asignar vista de
/// menu (via IMenuConfigService) con relectura persistida, y AISLAMIENTO cross-tenant (el tenant B
/// no ve ni afecta a los usuarios del tenant A). Reusa las fixtures de aislamiento dual.
/// </summary>
public abstract class TenantUserAdminTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;
    private static readonly Pbkdf2PasswordHasher Hasher = new();
    private static readonly ExternalPortalRegistry Portales = new([new ExternalPortal("prueba", "/prueba-portal", "Mi portal")]);

    protected TenantUserAdminTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Invite_WithPassword_CreatesActiveUser_AndRelists()
    {
        var tenantId = await NewTenantAsync("Invite Con Clave");
        var email = $"asesor-{Guid.NewGuid():N}@empresa.local";

        var created = await RunAsync(tenantId, s =>
            s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor, "Clave123", "Ana Perez"), Guid.CreateVersion7()));

        Assert.NotNull(created);
        Assert.Equal(email, created!.Email);
        Assert.Equal(TenantRole.Advisor, created.TenantRole);

        var list = await RunAsync(tenantId, s => s.ListAsync());
        var row = Assert.Single(list, u => u.Email == email);
        Assert.Equal("Ana Perez", row.DisplayName);

        // La cuenta de plataforma quedo activa (tiene clave) y el hash verifica.
        await using var ctx = _fixture.CreateContext(tenantId);
        var pu = await ctx.PlatformUsers.IgnoreQueryFilters().FirstAsync(p => p.Email == email);
        Assert.Equal(PlatformUserStatus.Active, pu.Status);
        Assert.NotNull(pu.PasswordHash);
        Assert.True(Hasher.Verify(pu.PasswordHash!, "Clave123"));
    }

    [Fact]
    public async Task Invite_WithoutPassword_LeavesPlatformUserInvited()
    {
        var tenantId = await NewTenantAsync("Invite Sin Clave");
        var email = $"invitado-{Guid.NewGuid():N}@empresa.local";

        var created = await RunAsync(tenantId, s =>
            s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor), Guid.CreateVersion7()));
        Assert.NotNull(created);

        await using var ctx = _fixture.CreateContext(tenantId);
        var pu = await ctx.PlatformUsers.IgnoreQueryFilters().FirstAsync(p => p.Email == email);
        Assert.Equal(PlatformUserStatus.Invited, pu.Status);
        Assert.Null(pu.PasswordHash);
    }

    [Fact]
    public async Task ChangeRole_And_SetStatus_Persist()
    {
        var tenantId = await NewTenantAsync("Rol Y Estado");
        var email = $"usr-{Guid.NewGuid():N}@empresa.local";
        var created = await RunAsync(tenantId, s =>
            s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor, "Clave123"), Guid.CreateVersion7()));

        await RunAsync(tenantId, s => s.ChangeRoleAsync(created!.Id, TenantRole.Supervisor, Guid.CreateVersion7()));
        await RunAsync(tenantId, s => s.SetStatusAsync(created!.Id, PlatformUserStatus.Suspended, Guid.CreateVersion7()));

        var row = Assert.Single(await RunAsync(tenantId, s => s.ListAsync()), u => u.Id == created!.Id);
        Assert.Equal(TenantRole.Supervisor, row.TenantRole);
        Assert.Equal(PlatformUserStatus.Suspended, row.Status);
    }

    [Fact]
    public async Task ResetPassword_HashesAndActivatesInvited()
    {
        var tenantId = await NewTenantAsync("Reset Clave");
        var email = $"inv-{Guid.NewGuid():N}@empresa.local";
        // Sin clave -> Invited.
        var created = await RunAsync(tenantId, s =>
            s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor), Guid.CreateVersion7()));

        var updated = await RunAsync(tenantId, s => s.ResetPasswordAsync(created!.Id, "NuevaClave1", Guid.CreateVersion7()));
        Assert.NotNull(updated);
        Assert.Equal(PlatformUserStatus.Active, updated!.Status);

        await using var ctx = _fixture.CreateContext(tenantId);
        var pu = await ctx.PlatformUsers.IgnoreQueryFilters().FirstAsync(p => p.Email == email);
        Assert.Equal(PlatformUserStatus.Active, pu.Status);
        Assert.True(Hasher.Verify(pu.PasswordHash!, "NuevaClave1"));
    }

    [Fact]
    public async Task AssignMenuView_PersistsOnTenantUser()
    {
        var tenantId = await NewTenantAsync("Asignar Vista");
        var email = $"vis-{Guid.NewGuid():N}@empresa.local";
        var created = await RunAsync(tenantId, s =>
            s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor, "Clave123"), Guid.CreateVersion7()));

        // Vista de menu del tenant.
        Guid viewId;
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var view = new MenuView { TenantId = tenantId, Name = "Completo", IsDefault = true, SortOrder = 0 };
            ctx.MenuViews.Add(view);
            ctx.MenuNodes.Add(new MenuNode
            {
                TenantId = tenantId,
                MenuViewId = view.Id,
                Kind = MenuNodeKind.QuickLink,
                Name = "Inicio",
                Route = "inicio",
                SortOrder = 0
            });
            await ctx.SaveChangesAsync();
            viewId = view.Id;
        }

        var res = await RunMenuAsync(tenantId, s => s.AssignUserToViewAsync(created!.Id, viewId));
        Assert.True(res.IsOk, res.Error);

        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var tu = await ctx.TenantUsers.FirstAsync(u => u.Id == created!.Id);
            Assert.Equal(viewId, tu.MenuViewId);
        }
    }

    [Fact]
    public async Task CrossTenant_Isolation_BCannotSeeOrAffectAUsers()
    {
        var a = await NewTenantAsync("Tenant A");
        var b = await NewTenantAsync("Tenant B");

        var emailA = $"a-{Guid.NewGuid():N}@empresa.local";
        var userA = await RunAsync(a, async s =>
            await s.InviteAsync(new InviteTenantUserRequest(emailA, TenantRole.Admin, "Clave123"), await NewMemberAsync(a, TenantRole.Owner)));

        // B no ve al usuario de A.
        var bList = await RunAsync(b, s => s.ListAsync());
        Assert.DoesNotContain(bList, u => u.Id == userA!.Id);

        // B no puede cambiar rol/estado/clave de un usuario de A (filtro global -> null).
        Assert.Null(await RunAsync(b, s => s.ChangeRoleAsync(userA!.Id, TenantRole.Owner, Guid.CreateVersion7())));
        Assert.Null(await RunAsync(b, s => s.SetStatusAsync(userA!.Id, PlatformUserStatus.Blocked, Guid.CreateVersion7())));
        Assert.Null(await RunAsync(b, s => s.ResetPasswordAsync(userA!.Id, "Hackeada1", Guid.CreateVersion7())));

        // El usuario de A quedo intacto.
        var row = Assert.Single(await RunAsync(a, s => s.ListAsync()), u => u.Id == userA!.Id);
        Assert.Equal(TenantRole.Admin, row.TenantRole);
        Assert.Equal(PlatformUserStatus.Active, row.Status);
    }

    [Fact]
    public async Task ResetPassword_CuentaDeOtraEmpresaODePlataforma_SeNiega()
    {
        var a = await NewTenantAsync("Duena de la cuenta");
        var b = await NewTenantAsync("Otra empresa");
        var adminB = await NewMemberAsync(b, TenantRole.Owner);

        // Persona que ya es de la empresa A y la empresa B la agrega por su correo.
        var emailA = $"persona-{Guid.NewGuid():N}@empresa.local";
        Assert.NotNull(await RunAsync(a, s =>
            s.InviteAsync(new InviteTenantUserRequest(emailA, TenantRole.Advisor, "Original1"), Guid.CreateVersion7())));
        var enB = await RunAsync(b, s => s.InviteAsync(new InviteTenantUserRequest(emailA, TenantRole.Advisor, "Otra12345"), adminB));
        Assert.NotNull(enB);
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(b, s => s.ResetPasswordAsync(enB!.Id, "Cambiada1", adminB)));
        await AssertPasswordAsync(emailA, "Original1");

        // Operador de plataforma sin empresa.
        var emailOp = $"operador-{Guid.NewGuid():N}@empresa.local";
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.PlatformUsers.Add(new PlatformUser
            {
                Email = emailOp,
                Status = PlatformUserStatus.Active,
                PlatformRole = PlatformRole.SuperAdmin,
                PasswordHash = Hasher.Hash("Original1")
            });
            await ctx.SaveChangesAsync();
        }
        var opEnB = await RunAsync(b, s => s.InviteAsync(new InviteTenantUserRequest(emailOp, TenantRole.Advisor), adminB));
        Assert.NotNull(opEnB);
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(b, s => s.ResetPasswordAsync(opEnB!.Id, "Cambiada1", adminB)));
        await AssertPasswordAsync(emailOp, "Original1");
    }

    /// <summary>Una sesion ya iniciada sigue valiendo solo mientras la cuenta y su vinculo con la empresa esten activos.</summary>
    [Fact]
    public async Task SesionIniciada_ValeSoloMientrasElUsuarioSigaActivo()
    {
        var a = await NewTenantAsync("Sesion vigente");
        var b = await NewTenantAsync("Sesion en otra empresa");
        var admin = await NewMemberAsync(a, TenantRole.Owner);
        var persona = await NewMemberAsync(a, TenantRole.Advisor);
        await using (var ctx = _fixture.CreateContext(b))
        {
            ctx.TenantUsers.Add(new TenantUser { TenantId = b, PlatformUserId = persona, Email = "x@empresa.local", TenantRole = TenantRole.Supervisor, Status = PlatformUserStatus.Active });
            await ctx.SaveChangesAsync();
        }
        async Task<SessionAccess?> Acceso(Guid? tenantId)
        {
            await using var ctx = _fixture.CreateContext(tenantId: null); // como en la cookie: aun no hay usuario en el contexto
            return await new SessionAccessService(ctx, Portales).GetAsync(persona, tenantId);
        }

        Assert.Equal(new SessionAccess(null, TenantRole.Advisor), await Acceso(a));
        Assert.Null(await Acceso(null)); // sin empresa solo entra un operador de plataforma
        Assert.Null(await Acceso(Guid.CreateVersion7()));

        var enA = (await RunAsync(a, s => s.ListAsync())).Single(u => u.PlatformUserId == persona).Id;
        await RunAsync(a, s => s.SetStatusAsync(enA, PlatformUserStatus.Suspended, admin));
        Assert.Null(await Acceso(a));
        Assert.Equal(new SessionAccess(null, TenantRole.Supervisor), await Acceso(b)); // la otra empresa no se afecta

        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            (await ctx.PlatformUsers.SingleAsync(p => p.Id == persona)).Status = PlatformUserStatus.Blocked;
            await ctx.SaveChangesAsync();
        }
        Assert.Null(await Acceso(b));
    }

    /// <summary>ADR-0270: externo en una empresa e interno en otra, con el mismo correo.</summary>
    [Fact]
    public async Task UsuarioExterno_SoloSuPortal_YSeCortaAlVencerOSiElPortalNoExiste()
    {
        var firma = await NewTenantAsync("Firma con portal");
        var propia = await NewTenantAsync("Empresa propia");
        var admin = await NewMemberAsync(firma, TenantRole.Owner);
        var persona = await NewMemberAsync(propia, TenantRole.Supervisor);
        string correo;
        await using (var ctx = _fixture.CreateContext(propia)) { correo = (await ctx.PlatformUsers.SingleAsync(p => p.Id == persona)).Email; }
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);

        // Nace externo; solo un administrador lo puede crear asi, y solo con un portal que exista.
        var pedido = new InviteTenantUserRequest(correo, TenantRole.Advisor, ExternalPortal: "prueba", AccessLastDay: hoy.AddDays(30));
        var asesor = await NewMemberAsync(firma, TenantRole.Advisor);
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(firma, s => s.InviteAsync(pedido, asesor)));
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(firma, s => s.InviteAsync(pedido with { ExternalPortal = "otro" }, admin)));
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(firma, s => s.InviteAsync(pedido with { Role = TenantRole.Admin }, admin)));
        var externo = (await RunAsync(firma, s => s.InviteAsync(pedido, admin)))!;
        Assert.Equal(("prueba", hoy.AddDays(30)), (externo.ExternalPortal, externo.AccessLastDay!.Value));

        async Task<SessionAccess?> Acceso(Guid tenantId, ExternalPortalRegistry? portales = null)
        {
            await using var ctx = _fixture.CreateContext(tenantId: null);
            return await new SessionAccessService(ctx, portales ?? Portales).GetAsync(persona, tenantId);
        }
        async Task<IReadOnlyList<SignInMembership>> Empresas()
        {
            await using var ctx = _fixture.CreateContext(tenantId: null);
            return await new SignInMembershipService(ctx, Portales).ListAsync(persona);
        }

        Assert.Equal(new SessionAccess(null, null, "prueba"), await Acceso(firma));
        Assert.Equal(new SessionAccess(null, TenantRole.Supervisor), await Acceso(propia));
        Assert.Null(await Acceso(firma, ExternalPortalRegistry.Empty)); // el modulo dejo de registrar el portal
        Assert.Equal([propia, firma], (await Empresas()).Select(e => e.TenantId));
        Assert.Equal("/prueba-portal", (await Empresas())[1].Portal?.RoutePrefix);

        // Sin modulos, sin conector de IA y fuera de los selectores de responsable.
        await using (var ctx = _fixture.CreateContext(firma))
        {
            Assert.False((await new RolService(ctx, new TestTenantContext(firma), new AuditWriter(ctx)).ResolveEffectivePermissionsAsync(persona)).Can("actividades", PermissionAction.View));
            await Assert.ThrowsAsync<InvalidOperationException>(() => new PersonalAccessTokenService(ctx, new AuditWriter(ctx)).IssueAsync(externo.Id, persona, "x"));
        }
        Assert.DoesNotContain(await RunAsync(firma, s => s.ListAsync()), u => u.Id == externo.Id);
        Assert.Contains(await RunAsync(firma, s => s.ListAsync(includeRemoved: false)), u => u.Id == externo.Id);
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(firma, s => s.ChangeRoleAsync(externo.Id, TenantRole.Admin, admin)));

        // Vencido: no entra a la firma y conserva su empresa.
        await RunAsync(firma, s => s.SetExternalAccessAsync(externo.Id, "prueba", hoy.AddDays(-2), admin));
        Assert.Null(await Acceso(firma));
        Assert.Equal([propia], (await Empresas()).Select(e => e.TenantId));

        // De vuelta a interno, solo por un administrador; se borra el vencimiento.
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(firma, s => s.SetExternalAccessAsync(externo.Id, null, null, asesor)));
        var interno = (await RunAsync(firma, s => s.SetExternalAccessAsync(externo.Id, null, null, admin)))!;
        Assert.Null(interno.ExternalPortal);
        Assert.Null(interno.AccessLastDay);
        Assert.Equal(new SessionAccess(null, TenantRole.Advisor), await Acceso(firma));

        // Un administrador no puede quedar como externo.
        var adminId = (await RunAsync(firma, s => s.ListAsync())).Single(u => u.PlatformUserId == admin).Id;
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(firma, s => s.SetExternalAccessAsync(adminId, "prueba", null, admin)));
    }

    [Fact]
    public async Task SoloUnAdministrador_NombraOTocaAdministradores()
    {
        var t = await NewTenantAsync("Candado admin");
        var admin = await NewMemberAsync(t, TenantRole.Owner);
        var asesor = await NewMemberAsync(t, TenantRole.Advisor);
        Guid IdDe(IReadOnlyList<TenantUserDto> l, Guid pu) => l.Single(u => u.PlatformUserId == pu).Id;
        var lista = await RunAsync(t, s => s.ListAsync());
        var adminId = IdDe(lista, admin);
        var asesorId = IdDe(lista, asesor);

        var nuevoAdmin = new InviteTenantUserRequest($"n-{Guid.NewGuid():N}@empresa.local", TenantRole.Admin, "Clave123");
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(t, s => s.InviteAsync(nuevoAdmin, asesor)));
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(t, s => s.ChangeRoleAsync(asesorId, TenantRole.Admin, asesor)));
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(t, s => s.ResetPasswordAsync(adminId, "Cambiada1", asesor)));
        await Assert.ThrowsAsync<TenantUserDeniedException>(() => RunAsync(t, s => s.SetStatusAsync(adminId, PlatformUserStatus.Suspended, asesor)));

        // El administrador si puede.
        Assert.NotNull(await RunAsync(t, s => s.ResetPasswordAsync(asesorId, "Cambiada1", admin)));
        Assert.Equal(TenantRole.Admin, (await RunAsync(t, s => s.ChangeRoleAsync(asesorId, TenantRole.Admin, admin)))!.TenantRole);
    }

    [Fact]
    public async Task AceptarInvitacion_NoCambiaLaClaveDeUnaCuentaQueYaExisteFuera()
    {
        var a = await NewTenantAsync("Cuenta existente");
        var b = await NewTenantAsync("Invita");
        var email = $"doble-{Guid.NewGuid():N}@empresa.local";
        await RunAsync(a, s => s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor, "Original1"), Guid.CreateVersion7()));
        var enB = await RunAsync(b, s => s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor), Guid.CreateVersion7()));

        await using (var ctx = _fixture.CreateContext(b))
        {
            var advisors = new AdvisorService(ctx, new TestTenantContext(b), Hasher, TimeProvider.System, new AuditWriter(ctx));
            var invitacion = await advisors.ResendInviteAsync(enB!.Id, Guid.CreateVersion7());
            Assert.Equal(email, await advisors.AcceptInvitationAsync(new AcceptInvitationRequest(invitacion!.InvitationToken!, "Cambiada1", "Otro nombre", null)));
        }
        await AssertPasswordAsync(email, "Original1");
    }

    // ---- Helpers ----

    /// <summary>Crea un miembro activo y devuelve su PlatformUserId (el que se pasa como actor).</summary>
    private async Task<Guid> NewMemberAsync(Guid tenantId, TenantRole role)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var pu = new PlatformUser { Email = $"m-{Guid.NewGuid():N}@empresa.local", Status = PlatformUserStatus.Active, PasswordHash = Hasher.Hash("Clave123") };
        ctx.PlatformUsers.Add(pu);
        ctx.TenantUsers.Add(new TenantUser { TenantId = tenantId, PlatformUserId = pu.Id, Email = pu.Email, TenantRole = role, Status = PlatformUserStatus.Active });
        await ctx.SaveChangesAsync();
        return pu.Id;
    }

    private async Task AssertPasswordAsync(string email, string password)
    {
        await using var ctx = _fixture.CreateContext(tenantId: null);
        var pu = await ctx.PlatformUsers.IgnoreQueryFilters().AsNoTracking().FirstAsync(p => p.Email == email);
        Assert.True(Hasher.Verify(pu.PasswordHash!, password));
    }

    /// <summary>Activar solo sirve para una cuenta pendiente y con su codigo vigente; nunca da paso a una cuenta activa.</summary>
    [Fact]
    public async Task ActivarCuenta_ExigeCuentaPendienteYCodigoVigente()
    {
        var tenantId = await NewTenantAsync("Activacion");
        var email = $"activa-{Guid.NewGuid():N}@empresa.local";
        await RunAsync(tenantId, s =>
            s.InviteAsync(new InviteTenantUserRequest(email, TenantRole.Advisor, "Clave123"), Guid.CreateVersion7()));

        await using var ctx = _fixture.CreateContext(tenantId: null);
        var activation = new AccountActivationService(ctx, TimeProvider.System);

        var conCuentaActiva = await activation.ActivateAsync(email, "000000");
        Assert.False(conCuentaActiva.Ok);
        Assert.Null(conCuentaActiva.PlatformUserId);
        // Misma respuesta que un correo desconocido: no revela que la cuenta existe.
        Assert.Equal((await activation.ActivateAsync($"nadie-{Guid.NewGuid():N}@empresa.local", "000000")).Error, conCuentaActiva.Error);

        var user = await ctx.PlatformUsers.FirstAsync(u => u.Email == email);
        user.Status = PlatformUserStatus.PendingActivation;
        await ctx.SaveChangesAsync();
        var code = (await activation.IssueCodeAsync(user.Id)).Code!;
        var otro = code == "123456" ? "654321" : "123456";
        Assert.False((await activation.ActivateAsync(email, otro)).Ok);

        var ok = await activation.ActivateAsync(email, code);
        Assert.True(ok.Ok);
        Assert.Equal(user.Id, ok.PlatformUserId);
        // Un solo uso: repetir el mismo codigo ya no da paso.
        Assert.False((await activation.ActivateAsync(email, code)).Ok);
    }

    private async Task<Guid> NewTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<T> RunAsync<T>(Guid tenantId, Func<ITenantUserService, Task<T>> action)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var tenantCtx = new TestTenantContext(tenantId);
        var service = new TenantUserService(ctx, tenantCtx, Hasher, new AuditWriter(ctx), Portales);
        return await action(service);
    }

    private async Task<T> RunMenuAsync<T>(Guid tenantId, Func<IMenuConfigService, Task<T>> action)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var service = new MenuConfigService(ctx, new TestTenantContext(tenantId));
        return await action(service);
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL (contenedor efimero postgres:16-alpine).</summary>
public sealed class TenantUserAdminTests_Postgres
    : TenantUserAdminTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public TenantUserAdminTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server (contenedor efimero mssql/server:2022-latest).</summary>
public sealed class TenantUserAdminTests_SqlServer
    : TenantUserAdminTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public TenantUserAdminTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
