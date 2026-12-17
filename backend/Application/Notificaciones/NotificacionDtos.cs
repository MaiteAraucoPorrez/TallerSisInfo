namespace Breaku.Application.Notificaciones;

public record NotificacionDto(
    long Id,
    string Tipo,
    string Mensaje,
    string? Fecha,
    string? HoraInicio,
    string? HoraFin,
    int? DuracionMinutos,
    bool Leida,
    DateTime CreadaEn,
    int? ComunidadId = null,
    int? ReporteId = null,
    int? EventoId = null,
    int? UsuarioObjetivoId = null
);

public record ConfiguracionNotificacionesDto(bool NotificacionesActivas);
