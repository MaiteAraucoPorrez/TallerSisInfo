using Breaku.Application.Admin;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Application.Sanciones;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Tests;

/// <summary>Una cuenta de administración por persona: alta, desactivar, contraseña temporal y «quién hizo qué».</summary>
public sealed class AdministradoresTests
{
    private const int Maite = 1, Ana = 2;

    // ---------- Reglas ----------

    [Theory]
    [InlineData("Ana Quiroga", "ana.quiroga@ucb.edu.bo", null)]
    [InlineData("An", "ana.quiroga@ucb.edu.bo", "Escribe el nombre completo (al menos 3 caracteres).")]
    [InlineData("Ana Quiroga", "ana@gmail.com", "Usa un correo institucional @ucb.edu.bo.")]
    [InlineData("Ana Quiroga", "", "Usa un correo institucional @ucb.edu.bo.")]
    public void Valida_el_alta(string nombre, string correo, string? error)
        => Assert.Equal(error, ReglasAdministradores.ValidarAlta(nombre, correo));

    [Fact]
    public void La_contrasena_temporal_cumple_las_reglas_de_contrasena_y_no_tiene_caracteres_confusos()
    {
        var azar = new Random(7);
        for (var i = 0; i < 200; i++)
        {
            var temporal = ReglasAdministradores.GenerarContrasenaTemporal(azar.Next);
            Assert.Equal(ReglasAdministradores.LargoContrasenaTemporal, temporal.Length);
            Assert.Null(ReglasCuenta.ValidarNueva(temporal, temporal));
            Assert.DoesNotContain(temporal, c => "0O1lI".Contains(c));
        }
    }

    [Fact]
    public void Nadie_se_desactiva_a_si_mismo_ni_deja_el_sistema_sin_admins()
    {
        Assert.Equal(ReglasAdministradores.ErrorATiMismo, ReglasAdministradores.ValidarCambioDeEstado(Maite, Maite, true, false, 3)?.Codigo);
        Assert.Equal(ReglasAdministradores.ErrorUltimoAdmin, ReglasAdministradores.ValidarCambioDeEstado(Maite, Ana, true, false, 1)?.Codigo);
        Assert.Null(ReglasAdministradores.ValidarCambioDeEstado(Maite, Ana, true, false, 2));
        Assert.Null(ReglasAdministradores.ValidarCambioDeEstado(Maite, Ana, false, true, 1)); // reactivar siempre se puede
        Assert.Null(ReglasAdministradores.ValidarCambioDeEstado(Maite, Maite, true, true, 1)); // sin cambio
    }

    [Theory]
    [InlineData("temporal", true)]
    [InlineData("cambiada", false)]
    [InlineData("creada", false)]
    [InlineData(null, false)]
    public void La_contrasena_es_temporal_hasta_que_la_persona_la_cambia(string? marca, bool temporal)
        => Assert.Equal(temporal, ReglasAdministradores.EsTemporal(marca));

    // ---------- Actividad ----------

    private static ReglasActividadAdmin.CambioRegistrado Cambio(string entidad, int entidadId, string accion, string? antes, string? despues,
        string? nombreActual = null, int adminId = Maite)
        => new(new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc), adminId, "Maite Arauco", entidad, entidadId, accion, antes, despues, nombreActual);

    [Theory]
    [InlineData("""{"estado":"PENDIENTE","titulo":"Feria","inicio":"a","fin":"b"}""", """{"estado":"PUBLICADO","titulo":"Feria","inicio":"a","fin":"b"}""", "Aprobó el evento «Feria»")]
    [InlineData("""{"estado":"PENDIENTE","titulo":"Feria","inicio":"a","fin":"b"}""", """{"estado":"PUBLICADO","titulo":"Feria de salud","inicio":"a","fin":"b"}""", "Corrigió y aprobó el evento «Feria»")]
    [InlineData("""{"estado":"PENDIENTE","titulo":"Feria"}""", """{"estado":"RECHAZADO","titulo":"Feria"}""", "Rechazó el evento «Feria»")]
    [InlineData("""{"estado":"PUBLICADO","titulo":"Feria"}""", """{"estado":"RECHAZADO","titulo":"Feria"}""", "Bajó el evento «Feria»")]
    public void Describe_la_moderacion_de_eventos(string antes, string despues, string esperado)
        => Assert.Equal(esperado, ReglasActividadAdmin.DesdeHistorial(Cambio("EVENTO", 4, "UPDATE", antes, despues, "Feria")).Descripcion);

    [Theory]
    [InlineData("CREATE", null, """{"nombre":"Cafetería"}""", "Creó el lugar «Cafetería»")]
    [InlineData("DELETE", """{"nombre":"Cafetería"}""", null, "Eliminó el lugar «Cafetería»")]
    [InlineData("UPDATE", """{"estado":"ACTIVO"}""", """{"estado":"INACTIVO"}""", "Desactivó el lugar «Cafetería»")]
    [InlineData("UPDATE", """{"validado":false}""", """{"validado":true}""", "Validó el lugar «Cafetería»")]
    [InlineData("UPDATE", """{"nombre":"Cafe"}""", """{"nombre":"Cafetería"}""", "Editó el lugar «Cafetería»")]
    public void Describe_los_cambios_de_lugares(string accion, string? antes, string? despues, string esperado)
        => Assert.Equal(esperado, ReglasActividadAdmin.DesdeHistorial(Cambio("LUGAR", 9, accion, antes, despues, accion == "DELETE" ? null : "Cafetería")).Descripcion);

    [Theory]
    [InlineData("ZONA", "CREATE", null, """{"nombre":"Tupuraya","activa":true}""", "Creó el campus «Tupuraya»")]
    [InlineData("ZONA", "UPDATE", """{"nombre":"T","activa":1}""", """{"nombre":"Tupuraya","activa":1}""", "Editó el campus «Tupuraya»")]
    [InlineData("ZONA", "UPDATE", """{"activa":1}""", """{"activa":0}""", "Desactivó el campus «Tupuraya»")]
    [InlineData("CATEGORIA", "CREATE", null, """{"nombre":"Arte","activa":true}""", "Creó la categoría «Tupuraya»")]
    [InlineData("CATEGORIA", "UPDATE", """{"nombre":"Arte"}""", """{"nombre":"Artes"}""", "Editó la categoría «Tupuraya»")]
    [InlineData("CATEGORIA", "UPDATE", """{"activa":false}""", """{"activa":true}""", "Reactivó la categoría «Tupuraya»")]
    public void Los_campus_y_las_categorias_se_describen_segun_lo_que_paso(string entidad, string accion, string? antes, string despues, string esperado)
        => Assert.Equal(esperado, ReglasActividadAdmin.DesdeHistorial(Cambio(entidad, 3, accion, antes, despues, "Tupuraya")).Descripcion);

    [Fact]
    public void Describe_las_cuentas_de_administracion()
    {
        Assert.Equal("Agregó al administrador «Ana Quiroga»", ReglasActividadAdmin.DesdeHistorial(
            Cambio("USUARIO", Ana, "CREATE", null, """{"rol":"ADMIN","nombre":"Ana Quiroga","contrasena":"temporal"}""", "Ana Quiroga")).Descripcion);
        Assert.Equal("Desactivó la cuenta de administración de «Ana Quiroga»", ReglasActividadAdmin.DesdeHistorial(
            Cambio("USUARIO", Ana, "UPDATE", """{"activo":true}""", """{"activo":false}""", "Ana Quiroga")).Descripcion);
        Assert.Equal("Generó una contraseña temporal para «Ana Quiroga»", ReglasActividadAdmin.DesdeHistorial(
            Cambio("USUARIO", Ana, "UPDATE", """{"contrasena":"(oculta)"}""", """{"contrasena":"temporal"}""", "Ana Quiroga")).Descripcion);
        var propia = ReglasActividadAdmin.DesdeHistorial(
            Cambio("USUARIO", Maite, "UPDATE", """{"contrasena":"(oculta)"}""", """{"contrasena":"cambiada"}""", "Maite Arauco"));
        Assert.Equal("Cambió su contraseña", propia.Descripcion);
        Assert.Equal(ReglasActividadAdmin.TipoCuenta, propia.Tipo);
    }

    [Fact]
    public void Describe_reportes_y_sanciones()
    {
        var fecha = new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc);
        Assert.Equal("Descartó el reporte #12", ReglasActividadAdmin.DesdeReporte(fecha, Maite, "Maite", 12, "DESCARTADO").Descripcion);
        Assert.Equal("Resolvió el reporte #13", ReglasActividadAdmin.DesdeReporte(fecha, Maite, "Maite", 13, "RESUELTO").Descripcion);
        Assert.Equal("Aplicó una suspensión a «Diego M.»", ReglasActividadAdmin.DesdeSancion(fecha, Maite, "Maite", 5, "Diego M.", "SUSPENSION", false).Descripcion);
        Assert.Equal("Levantó una advertencia de «Diego M.»", ReglasActividadAdmin.DesdeSancion(fecha, Maite, "Maite", 5, "Diego M.", "ADVERTENCIA", true).Descripcion);
    }

    [Fact]
    public void Un_json_roto_no_rompe_la_actividad()
        => Assert.Equal("Editó el lugar «#9»", ReglasActividadAdmin.DesdeHistorial(Cambio("LUGAR", 9, "UPDATE", "{roto", "nada")).Descripcion);

    [Theory]
    [InlineData(null, 60)]
    [InlineData(0, 60)]
    [InlineData(10, 10)]
    [InlineData(999, 200)]
    public void El_limite_de_actividad_tiene_tope(int? pedido, int esperado)
        => Assert.Equal(esperado, ReglasActividadAdmin.Limite(pedido));

    // ---------- Servicio ----------

    [Fact]
    public async Task Agregar_crea_la_cuenta_con_contrasena_temporal_y_la_devuelve_una_sola_vez()
    {
        var (servicio, repo) = Servicio();

        var alta = await servicio.AgregarAsync(Maite, new AgregarAdministradorRequest("  Ana Quiroga ", " Ana.Quiroga@UCB.edu.bo "));

        Assert.Equal("Ana Quiroga", alta.Administrador.Nombre);
        Assert.Equal("ana.quiroga@ucb.edu.bo", alta.Administrador.Correo);
        Assert.Equal("Maite Arauco", alta.Administrador.AgregadoPor);
        Assert.Equal(ReglasAdministradores.LargoContrasenaTemporal, alta.ContrasenaTemporal.Length);
        Assert.Equal("hash:" + alta.ContrasenaTemporal, repo.Hashes[alta.Administrador.Id]);
    }

    [Fact]
    public async Task Un_correo_que_ya_tiene_cuenta_no_se_vuelve_admin()
    {
        var (servicio, repo) = Servicio();
        repo.CorreosOcupados.Add("dev.estudiante@ucb.edu.bo");

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            servicio.AgregarAsync(Maite, new AgregarAdministradorRequest("Estudiante", "dev.estudiante@ucb.edu.bo")));

        Assert.Equal(ReglasAdministradores.ErrorYaExiste, ex.Codigo);
    }

    [Fact]
    public async Task Desactivar_a_un_colega_cierra_su_sesion_y_queda_en_la_actividad()
    {
        var (servicio, repo) = Servicio();
        repo.Cuentas.Add(new CuentaAdministrador(Ana, "Ana Quiroga", "ana@ucb.edu.bo", true, DateTime.UtcNow, "Maite Arauco"));
        var sesiones = (SesionesFalsas)repo.Sesiones;

        var r = await servicio.CambiarEstadoAsync(Maite, Ana, false);

        Assert.False(r.Activo);
        Assert.Contains(Ana, sesiones.Invalidadas);
        Assert.Equal((Ana, false, Maite), Assert.Single(repo.CambiosDeEstado));
    }

    [Fact]
    public async Task No_puedes_desactivarte_ni_dejar_el_sistema_sin_admins()
    {
        var (servicio, repo) = Servicio();

        var propia = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.CambiarEstadoAsync(Maite, Maite, false));
        Assert.Equal(ReglasAdministradores.ErrorATiMismo, propia.Codigo);

        // Ana está desactivada: Maite es la única activa y nadie puede dejar el sistema sin administradores.
        repo.Cuentas.Add(new CuentaAdministrador(Ana, "Ana Quiroga", "ana@ucb.edu.bo", false, DateTime.UtcNow, null));
        var ultima = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.CambiarEstadoAsync(Ana, Maite, false));
        Assert.Equal(ReglasAdministradores.ErrorUltimoAdmin, ultima.Codigo);
        Assert.Empty(repo.CambiosDeEstado);
    }

    [Fact]
    public async Task La_contrasena_temporal_es_para_un_colega_no_para_uno_mismo()
    {
        var (servicio, repo) = Servicio();
        repo.Cuentas.Add(new CuentaAdministrador(Ana, "Ana Quiroga", "ana@ucb.edu.bo", true, DateTime.UtcNow, null));

        var nueva = await servicio.NuevaContrasenaTemporalAsync(Maite, Ana);
        Assert.Equal("hash:" + nueva.ContrasenaTemporal, repo.Hashes[Ana]);

        var propia = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.NuevaContrasenaTemporalAsync(Maite, Maite));
        Assert.Equal(ReglasAdministradores.ErrorATiMismo, propia.Codigo);
        var inexistente = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.NuevaContrasenaTemporalAsync(Maite, 99));
        Assert.Equal(ReglasAdministradores.ErrorNoEncontrado, inexistente.Codigo);
    }

    [Fact]
    public async Task La_actividad_junta_todo_y_va_de_lo_mas_reciente_a_lo_mas_viejo()
    {
        var (servicio, repo) = Servicio();
        var t = new DateTime(2026, 12, 3, 20, 0, 0, DateTimeKind.Utc);
        repo.Cambios.Add(new ReglasActividadAdmin.CambioRegistrado(t, Maite, "Maite Arauco", "EVENTO", 4, "UPDATE",
            """{"estado":"PENDIENTE","titulo":"Feria"}""", """{"estado":"PUBLICADO","titulo":"Feria"}""", "Feria"));
        repo.Reportes.Add(ReglasActividadAdmin.DesdeReporte(t.AddMinutes(5), Ana, "Ana Quiroga", 12, "RESUELTO"));
        repo.Sanciones.Add(ReglasActividadAdmin.DesdeSancion(t.AddMinutes(-5), Ana, "Ana Quiroga", 7, "Diego", "ADVERTENCIA", false));

        var actividad = await servicio.ActividadAsync(null, null);

        Assert.Equal(["Resolvió el reporte #12", "Aprobó el evento «Feria»", "Aplicó una advertencia a «Diego»"],
            actividad.Select(m => m.Descripcion));
        Assert.Equal("Ana Quiroga", actividad[0].AdminNombre);
    }

    // ---------- Armado ----------

    private static (AdministradoresService Servicio, RepoFalso Repo) Servicio()
    {
        var repo = new RepoFalso();
        repo.Cuentas.Add(new CuentaAdministrador(Maite, "Maite Arauco", "maite@ucb.edu.bo", true, DateTime.UtcNow, null));
        var azar = new Random(3);
        return (new AdministradoresService(repo, new HasherFalso(), repo.Sesiones, azar.Next), repo);
    }

    private sealed class HasherFalso : IHasherContrasenas
    {
        public string Cifrar(string contrasena) => "hash:" + contrasena;
        public bool Verificar(string contrasena, string? hash) => hash == "hash:" + contrasena;
    }

    private sealed class SesionesFalsas : IValidadorSesion
    {
        public List<int> Invalidadas { get; } = [];
        public Task<ResultadoSesion> ValidarAsync(int usuarioId, CancellationToken ct = default) => Task.FromResult(new ResultadoSesion(true));
        public void Invalidar(int usuarioId) => Invalidadas.Add(usuarioId);
    }

    private sealed class RepoFalso : IAdministradoresRepository
    {
        public List<CuentaAdministrador> Cuentas { get; } = [];
        public HashSet<string> CorreosOcupados { get; } = [];
        public Dictionary<int, string> Hashes { get; } = [];
        public List<(int Id, bool Activo, int Actor)> CambiosDeEstado { get; } = [];
        public List<ReglasActividadAdmin.CambioRegistrado> Cambios { get; } = [];
        public List<ReglasActividadAdmin.Movimiento> Reportes { get; } = [];
        public List<ReglasActividadAdmin.Movimiento> Sanciones { get; } = [];
        public IValidadorSesion Sesiones { get; } = new SesionesFalsas();

        public Task<List<CuentaAdministrador>> ListarAsync(CancellationToken ct = default) => Task.FromResult(Cuentas.ToList());
        public Task<CuentaAdministrador?> ObtenerAsync(int id, CancellationToken ct = default) => Task.FromResult(Cuentas.FirstOrDefault(c => c.Id == id));
        public Task<bool> ExisteCorreoAsync(string correo, CancellationToken ct = default)
            => Task.FromResult(CorreosOcupados.Contains(correo) || Cuentas.Any(c => c.Correo == correo));
        public Task<int> ContarActivosAsync(CancellationToken ct = default) => Task.FromResult(Cuentas.Count(c => c.Activo));

        public Task<int> CrearAsync(string nombre, string correo, string hashContrasena, int actorId, CancellationToken ct = default)
        {
            var id = Cuentas.Max(c => c.Id) + 10;
            var agregadoPor = Cuentas.First(c => c.Id == actorId).Nombre;
            Cuentas.Add(new CuentaAdministrador(id, nombre, correo, true, DateTime.UtcNow, agregadoPor));
            Hashes[id] = hashContrasena;
            return Task.FromResult(id);
        }

        public Task CambiarEstadoAsync(int id, bool activo, int actorId, CancellationToken ct = default)
        {
            CambiosDeEstado.Add((id, activo, actorId));
            return Task.CompletedTask;
        }

        public Task PonerContrasenaTemporalAsync(int id, string hashContrasena, int actorId, CancellationToken ct = default)
        {
            Hashes[id] = hashContrasena;
            return Task.CompletedTask;
        }

        public Task<List<ReglasActividadAdmin.CambioRegistrado>> ListarCambiosAsync(int? adminId, int limite, CancellationToken ct = default)
            => Task.FromResult(Cambios.ToList());
        public Task<List<ReglasActividadAdmin.Movimiento>> ListarReportesResueltosAsync(int? adminId, int limite, CancellationToken ct = default)
            => Task.FromResult(Reportes.ToList());
        public Task<List<ReglasActividadAdmin.Movimiento>> ListarSancionesAsync(int? adminId, int limite, CancellationToken ct = default)
            => Task.FromResult(Sanciones.ToList());
    }
}
