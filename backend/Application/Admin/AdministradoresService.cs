using System.Security.Cryptography;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Application.Sanciones;
using Breaku.Domain;

namespace Breaku.Application.Admin;

public sealed record AdministradorDto(int Id, string Nombre, string Correo, bool Activo, bool EsTu, DateTime CreadoEn, string? AgregadoPor);

/// <param name="ContrasenaTemporal">Se muestra una sola vez: no se guarda en claro en ningún lado.</param>
public sealed record AltaAdministradorDto(AdministradorDto Administrador, string ContrasenaTemporal);

public sealed record ContrasenaTemporalDto(string ContrasenaTemporal);

public sealed record AgregarAdministradorRequest(string? Nombre, string? Correo);

public sealed record CambiarEstadoAdministradorRequest(bool Activo);

public sealed record MovimientoAdminDto(DateTime Fecha, int AdminId, string AdminNombre, string Tipo, int? ObjetoId, string Descripcion);

/// <summary>Una cuenta ADMIN tal como la lee el repositorio (<c>AgregadoPor</c> sale del historial de su alta).</summary>
public sealed record CuentaAdministrador(int Id, string Nombre, string Correo, bool Activo, DateTime CreadoEn, string? AgregadoPor);

public interface IAdministradoresRepository
{
    Task<List<CuentaAdministrador>> ListarAsync(CancellationToken ct = default);
    Task<CuentaAdministrador?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<bool> ExisteCorreoAsync(string correo, CancellationToken ct = default);
    Task<int> ContarActivosAsync(CancellationToken ct = default);

    /// <summary>Crea la cuenta ADMIN y deja su alta en el historial (con la marca de contraseña temporal), en una transacción.</summary>
    Task<int> CrearAsync(string nombre, string correo, string hashContrasena, int actorId, CancellationToken ct = default);

    Task CambiarEstadoAsync(int id, bool activo, int actorId, CancellationToken ct = default);
    Task PonerContrasenaTemporalAsync(int id, string hashContrasena, int actorId, CancellationToken ct = default);

    Task<List<ReglasActividadAdmin.CambioRegistrado>> ListarCambiosAsync(int? adminId, int limite, CancellationToken ct = default);
    Task<List<ReglasActividadAdmin.Movimiento>> ListarReportesResueltosAsync(int? adminId, int limite, CancellationToken ct = default);
    Task<List<ReglasActividadAdmin.Movimiento>> ListarSancionesAsync(int? adminId, int limite, CancellationToken ct = default);
}

/// <summary>
/// Cuentas de administración: cada persona con la suya, para saber quién aprobó, rechazó o sancionó qué. Un admin da de
/// alta a otro con una contraseña temporal (se cambia al entrar); las cuentas se desactivan, no se borran. Sin migraciones:
/// usa <c>usuario</c> y <c>historial_cambio</c>.
/// </summary>
public sealed class AdministradoresService
{
    private readonly IAdministradoresRepository _repo;
    private readonly IHasherContrasenas _hasher;
    private readonly IValidadorSesion? _sesiones;
    private readonly Func<int, int> _azar;

    public AdministradoresService(IAdministradoresRepository repo, IHasherContrasenas hasher, IValidadorSesion? sesiones = null)
        : this(repo, hasher, sesiones, RandomNumberGenerator.GetInt32) { }

    public AdministradoresService(IAdministradoresRepository repo, IHasherContrasenas hasher, IValidadorSesion? sesiones,
        Func<int, int> azar)
    {
        _repo = repo;
        _hasher = hasher;
        _sesiones = sesiones;
        _azar = azar;
    }

    public async Task<List<AdministradorDto>> ListarAsync(int actorId, CancellationToken ct = default)
        => (await _repo.ListarAsync(ct))
            .OrderByDescending(a => a.Activo).ThenBy(a => a.Nombre, StringComparer.CurrentCulture)
            .Select(a => ADto(a, actorId)).ToList();

    public async Task<AltaAdministradorDto> AgregarAsync(int actorId, AgregarAdministradorRequest req, CancellationToken ct = default)
    {
        var error = ReglasAdministradores.ValidarAlta(req.Nombre, req.Correo);
        if (error is not null) throw new ReglaNegocioException("VALIDACION", error);

        var correo = ReglasAdministradores.NormalizarCorreo(req.Correo!);
        if (await _repo.ExisteCorreoAsync(correo, ct))
            throw new ReglaNegocioException(ReglasAdministradores.ErrorYaExiste, ReglasAdministradores.MensajeYaExiste);

        var temporal = ReglasAdministradores.GenerarContrasenaTemporal(_azar);
        var id = await _repo.CrearAsync(req.Nombre!.Trim(), correo, _hasher.Cifrar(temporal), actorId, ct);
        var cuenta = await _repo.ObtenerAsync(id, ct)
                     ?? throw new ReglaNegocioException(ReglasAdministradores.ErrorNoEncontrado, ReglasAdministradores.MensajeNoEncontrado);
        return new AltaAdministradorDto(ADto(cuenta, actorId), temporal);
    }

    public async Task<AdministradorDto> CambiarEstadoAsync(int actorId, int id, bool activo, CancellationToken ct = default)
    {
        var cuenta = await ObtenerAsync(id, ct);
        var problema = ReglasAdministradores.ValidarCambioDeEstado(actorId, id, cuenta.Activo, activo, await _repo.ContarActivosAsync(ct));
        if (problema is { } p) throw new ReglaNegocioException(p.Codigo, p.Mensaje);
        if (cuenta.Activo == activo) return ADto(cuenta, actorId);

        await _repo.CambiarEstadoAsync(id, activo, actorId, ct);
        // Una cuenta desactivada deja de poder usar la API ya, sin esperar al caché de sesiones.
        _sesiones?.Invalidar(id);
        return ADto(cuenta with { Activo = activo }, actorId);
    }

    public async Task<ContrasenaTemporalDto> NuevaContrasenaTemporalAsync(int actorId, int id, CancellationToken ct = default)
    {
        var problema = ReglasAdministradores.ValidarContrasenaTemporalPara(actorId, id);
        if (problema is { } p) throw new ReglaNegocioException(p.Codigo, p.Mensaje);
        await ObtenerAsync(id, ct);

        var temporal = ReglasAdministradores.GenerarContrasenaTemporal(_azar);
        await _repo.PonerContrasenaTemporalAsync(id, _hasher.Cifrar(temporal), actorId, ct);
        return new ContrasenaTemporalDto(temporal);
    }

    /// <summary>Quién hizo qué: cambios del historial, reportes resueltos y sanciones, lo más reciente primero.</summary>
    public async Task<List<MovimientoAdminDto>> ActividadAsync(int? adminId, int? limite, CancellationToken ct = default)
    {
        var tope = ReglasActividadAdmin.Limite(limite);
        var cambios = (await _repo.ListarCambiosAsync(adminId, tope, ct)).Select(ReglasActividadAdmin.DesdeHistorial);
        var reportes = await _repo.ListarReportesResueltosAsync(adminId, tope, ct);
        var sanciones = await _repo.ListarSancionesAsync(adminId, tope, ct);
        return ReglasActividadAdmin.Ordenar(cambios.Concat(reportes).Concat(sanciones), tope)
            .Select(m => new MovimientoAdminDto(m.Fecha, m.AdminId, m.AdminNombre, m.Tipo, m.ObjetoId, m.Descripcion))
            .ToList();
    }

    private async Task<CuentaAdministrador> ObtenerAsync(int id, CancellationToken ct)
        => await _repo.ObtenerAsync(id, ct)
           ?? throw new ReglaNegocioException(ReglasAdministradores.ErrorNoEncontrado, ReglasAdministradores.MensajeNoEncontrado);

    private static AdministradorDto ADto(CuentaAdministrador a, int actorId)
        => new(a.Id, a.Nombre, a.Correo, a.Activo, a.Id == actorId, a.CreadoEn, a.AgregadoPor);
}
