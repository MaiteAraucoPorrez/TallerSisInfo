using Breaku.Domain.Rules;

namespace Breaku.Application.Sanciones;

public sealed record DatosUsuario(int Id, string Nombre, string Correo, string? Carrera, byte? Semestre, string Rol, bool Activo, DateTime CreadoEn);

public sealed record RegistroDeUsuario(int UsuarioId, ReglasSancion.Registro Registro);

public sealed record SancionDetalle(ReglasSancion.Registro Registro, int? ReporteId, string CreadoPor, string? LevantadaPor);

public sealed record EstadoSesion(bool Existe, ReglasSancion.BloqueoCuenta? Bloqueo, bool CorreoVerificado = true);

public interface ISancionRepository
{
    Task<List<DatosUsuario>> ListarEstudiantesAsync(string? buscar, int limite, CancellationToken ct = default);

    Task<List<RegistroDeUsuario>> ListarRegistrosAsync(IReadOnlyCollection<int> usuarioIds, CancellationToken ct = default);

    Task<DatosUsuario?> ObtenerUsuarioAsync(int usuarioId, CancellationToken ct = default);

    Task<List<SancionDetalle>> ListarSancionesAsync(int usuarioId, CancellationToken ct = default);

    Task<SancionDetalle?> ObtenerSancionAsync(int usuarioId, int sancionId, CancellationToken ct = default);

    Task<bool> ReporteExisteAsync(int reporteId, CancellationToken ct = default);

    Task BloquearUsuarioAsync(int usuarioId, CancellationToken ct = default);

    Task<int> AgregarAsync(int usuarioId, ReglasSancion.SancionValida sancion, int? reporteId, int adminId, DateTime ahoraUtc,
        CancellationToken ct = default);

    Task<bool> LevantarAsync(int sancionId, int adminId, DateTime ahoraUtc, CancellationToken ct = default);

    Task AgregarAvisoAdvertenciaAsync(int usuarioId, int sancionId, string mensaje, DateTime ahoraUtc, CancellationToken ct = default);

    Task<EstadoSesion?> ObtenerEstadoSesionAsync(int usuarioId, DateTime ahoraUtc, CancellationToken ct = default);
}

public interface ITransaccion
{
    Task<T> EjecutarAsync<T>(Func<Task<T>> trabajo, CancellationToken ct = default);
}
