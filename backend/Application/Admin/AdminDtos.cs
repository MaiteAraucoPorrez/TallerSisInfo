namespace Breaku.Application.Admin;

public record ResumenAdminDto(
    int LugaresActivos,
    int LugaresEnRevision,
    int Estudiantes,
    int ComunidadesHoy,
    int ConsultasRagSemana,
    int ReportesPendientes
);

public record LugarAdminDto(
    int Id,
    string Nombre,
    string Categoria,
    string Estado,
    int DuracionEstimadaMin,
    string? HoraApertura,
    string? HoraCierre,
    int VecesRecomendado,
    bool Validado = true,
    bool Recomendable = true,
    string? TipoLugar = null,
    /// <summary>De 1 a 5, a partir de los votos de los estudiantes; null si nadie votó.</summary>
    decimal? Puntuacion = null,
    int Votos = 0,
    /// <summary>HU30: los nombres de sus etiquetas de tipo de actividad (vacío si no tiene).</summary>
    List<string>? Etiquetas = null
);

public record CambioEstadoLugarDto(string Estado);

/// <summary>HU30: una etiqueta del catálogo de tipos de actividad.</summary>
/// <param name="Id" example="3">Identificador.</param>
/// <param name="Nombre" example="Deportes">Nombre único.</param>
public record EtiquetaDto(int Id, string Nombre);

/// <summary>HU30: etiqueta nueva para el catálogo.</summary>
/// <param name="Nombre" example="Voluntariado">De 1 a 50 caracteres; única (sin distinguir mayúsculas ni tildes).</param>
public record NuevaEtiquetaDto(string? Nombre);

/// <summary>Datos de un lugar para crearlo o editarlo. Las horas en <c>HH:mm</c>; apertura y cierre van juntas o ninguna.</summary>
/// <param name="Nombre" example="Biblioteca Central">De 3 a 100 caracteres; único en el catálogo.</param>
/// <param name="Descripcion" example="Sala de lectura silenciosa con enchufes.">Opcional, hasta 500 caracteres.</param>
/// <param name="CategoriaId" example="2">De <c>GET /api/admin/categorias</c>.</param>
/// <param name="Latitud" example="-17.3716">Tiene que quedar dentro del radio de un campus activo.</param>
/// <param name="Longitud" example="-66.1439">Ídem.</param>
/// <param name="DuracionEstimadaMin" example="30">De 1 a 240 minutos.</param>
/// <param name="HoraApertura" example="07:30">Opcional (<c>HH:mm</c>).</param>
/// <param name="HoraCierre" example="20:00">Opcional; después de la apertura.</param>
/// <param name="MinAPieDesdeBloqueA" example="4">Opcional, de 0 a 60.</param>
public record GuardarLugarDto(
    string? Nombre,
    string? Descripcion,
    int? CategoriaId,
    decimal? Latitud,
    decimal? Longitud,
    int? DuracionEstimadaMin,
    string? HoraApertura,
    string? HoraCierre,
    int? MinAPieDesdeBloqueA,
    List<int>? EtiquetaIds = null);

/// <summary>Un lugar con todos sus datos editables (para el formulario de edición).</summary>
public record LugarDetalleAdminDto(
    int Id,
    string Nombre,
    string? Descripcion,
    int CategoriaId,
    decimal Latitud,
    decimal Longitud,
    int DuracionEstimadaMin,
    string? HoraApertura,
    string? HoraCierre,
    int? MinAPieDesdeBloqueA,
    string Estado,
    bool Validado,
    string? FotoUrl = null,
    /// <summary>HU30: sus etiquetas del catálogo.</summary>
    List<EtiquetaDto>? Etiquetas = null,
    bool Recomendable = true,
    /// <summary>HU39: nombre de su categoría, aunque esté desactivada (para el formulario de edición).</summary>
    string? CategoriaNombre = null);

/// <summary>Lugar recién creado.</summary>
public record LugarCreadoDto(int Id);

/// <summary>Categoría del catálogo.</summary>
public record CategoriaAdminDto(int Id, string Nombre);

/// <summary>Campus activo: el centro sirve de punto de partida al ubicar un lugar nuevo y el radio, de límite.</summary>
public record CampusAdminDto(int Id, string Nombre, decimal Latitud, decimal Longitud, int RadioMaxM);

public record CambioValidacionLugarDto(bool? Validado);

public record ReporteAdminDto(
    int Id,
    string Motivo,
    string? Descripcion,
    string Estado,
    string Objeto,
    string Autor,
    DateTime CreadoEn,
    // HU28: a quién se puede sancionar desde el reporte: el creador de la comunidad o del evento reportado (estudiante).
    // Null si el reporte no es de una comunidad o un evento, si el objeto ya no existe o si lo creó un administrador.
    int? UsuarioReportadoId = null,
    string? UsuarioReportadoNombre = null,
    // HU27: a qué apunta el reporte (LUGAR, COMUNIDAD o EVENTO; null en los generales), su id, y la revisión del admin.
    string? ObjetoTipo = null,
    int? ObjetoId = null,
    string? Respuesta = null,
    DateTime? RevisadoEn = null,
    // HU38: estado del evento o de la comunidad reportada (PUBLICADO, RECHAZADO, ACTIVA, BAJADA…), para ofrecer «Bajar evento».
    string? ObjetoEstado = null
);

/// <summary>Decisión del admin sobre un reporte.</summary>
/// <param name="Estado" example="RESUELTO"><c>RESUELTO</c> o <c>DESCARTADO</c>.</param>
/// <param name="Respuesta" example="Gracias, ya corregimos el horario.">Opcional, hasta 500 caracteres: el estudiante la ve en «Mis reportes» y, recortada, en el aviso.</param>
public record ResolverReporteDto(string? Estado, string? Respuesta = null);

/// <summary>Lo que había antes de revisar un reporte: su estado y quién lo envió (para avisarle en vivo).</summary>
public record RevisionReporte(string EstadoAnterior, int UsuarioId);

public record ConsultaRagAdminDto(
    long Id,
    DateTime Fecha,
    string Usuario,
    string Tipo,
    string? Entrada,
    string Estado,
    string? Modelo,
    int? LatenciaMs,
    int LugaresRecuperados,
    int Recomendados,
    string? MotivoRechazo = null,
    List<string>? Respuestas = null,
    int Turnos = 1
);

public record MetricasAdminDto(
    int ConsultasTotales,
    int Ok,
    int SinResultados,
    int Rechazadas,
    int Errores,
    int? LatenciaPromedioMs,
    List<LugarTopDto> MasRecomendados,
    int MeGusta,
    int NoMeSirve,
    List<RechazoPorMotivoDto>? RechazosPorMotivo = null,
    RendimientoRecomendacionDto? Rendimiento = null
);

/// <summary>HU19: cuánto esperan las recomendaciones de los últimos 7 días frente al objetivo de 3,5 s.</summary>
public record RendimientoRecomendacionDto(
    int Consultas,
    int ObjetivoMs,
    int? P50Ms,
    int? P95Ms,
    int? DentroDelObjetivoPct,
    int Respaldos
);

public record RechazoPorMotivoDto(string Motivo, int Cantidad);

public record LugarTopDto(string Nombre, string Categoria, int Veces, int MeGusta, int NoMeSirve);
