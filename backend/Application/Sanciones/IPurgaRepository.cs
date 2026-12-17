using Breaku.Domain.Rules;

namespace Breaku.Application.Sanciones;

public interface IPurgaRepository
{
    Task<List<ReglasPurga.ComunidadCreada>> ListarComunidadesCreadasAsync(int usuarioId, CancellationToken ct = default);

    Task CambiarCreadorAsync(int comunidadId, int nuevoCreadorId, DateTime ahoraUtc, CancellationToken ct = default);

    Task EliminarComunidadAsync(int comunidadId, CancellationToken ct = default);

    Task<List<(int ComunidadId, int Confirmados)>> EliminarParticipacionesAsync(int usuarioId, CancellationToken ct = default);

    Task EliminarNotificacionesAsync(int usuarioId, CancellationToken ct = default);

    Task EliminarConexionesAsync(int usuarioId, CancellationToken ct = default);

    Task EliminarEventosAsync(int usuarioId, CancellationToken ct = default);

    Task EliminarReportesAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarRecomendacionesAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarLugaresRecuperadosAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarLogsAuditoriaAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarPuentesAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarHorariosAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarHistorialAsync(int usuarioId, CancellationToken ct = default);
    Task EliminarSancionesAsync(int usuarioId, CancellationToken ct = default);

    Task EliminarVerificacionesCorreoAsync(int usuarioId, CancellationToken ct = default);

    Task EliminarRestablecimientosContrasenaAsync(int usuarioId, CancellationToken ct = default);

    Task SoltarReferenciasDeAutoriaAsync(int usuarioId, CancellationToken ct = default);

    Task AnonimizarUsuarioAsync(int usuarioId, string hashInutilizable, DateTime ahoraUtc, CancellationToken ct = default);

    Task EliminarUsuarioAsync(int usuarioId, CancellationToken ct = default);
}
