namespace Breaku.Domain;

public class Notificacion
{
    public const string TipoPuenteDisponible = "PUENTE_DISPONIBLE";
    public const string TipoDespuesDeClases = "DESPUES_DE_CLASES";
    public const string TipoInvitacionComunidad = "INVITACION_COMUNIDAD";
    public const string TipoComunidadCerrada = "COMUNIDAD_CERRADA";
    public const string TipoEventoAprobado = "EVENTO_APROBADO";
    public const string TipoEventoRechazado = "EVENTO_RECHAZADO";
    public const string TipoEventoBajado = "EVENTO_BAJADO";
    public const string TipoSancionAdvertencia = "SANCION_ADVERTENCIA";
    public const string TipoReporteResuelto = "REPORTE_RESUELTO";
    public const string TipoConexionSolicitada = "CONEXION_SOLICITADA";
    public const string TipoConexionAceptada = "CONEXION_ACEPTADA";
    public const string TipoReporteNuevo = "REPORTE_NUEVO";
    public const string TipoEventoPorRevisar = "EVENTO_POR_REVISAR";
    public const string TipoAsistenciaComunidad = "ASISTENCIA_COMUNIDAD";
    public const string TipoInvitacionEvento = "INVITACION_EVENTO";
    public const string TipoAlertaUsuarioSospechoso = "ALERTA_USUARIO_SOSPECHOSO";
    public const string TipoAlertaReportesAcumulados = "ALERTA_REPORTES_ACUMULADOS";
    public const string TipoComunidadBajada = "COMUNIDAD_BAJADA";
    public const string TipoComunidadRestaurada = "COMUNIDAD_RESTAURADA";

    public long Id { get; set; }
    public int UsuarioId { get; set; }
    public string Tipo { get; set; } = "";
    public int? ComunidadId { get; set; }
    public int? EventoId { get; set; }
    public int? ReporteId { get; set; }
    public int? SancionId { get; set; }
    public int? ConexionId { get; set; }
    public int? UsuarioObjetivoId { get; set; }

    public DateOnly? PuenteFecha { get; set; }
    public TimeOnly? PuenteHoraInicio { get; set; }
    public TimeOnly? PuenteHoraFin { get; set; }

    public string Mensaje { get; set; } = "";
    public bool Leida { get; set; }
    public bool Activa { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
