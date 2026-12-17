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
    decimal? Puntuacion = null,
    int Votos = 0,
    List<string>? Etiquetas = null
);

public record CambioEstadoLugarDto(string Estado);

public record EtiquetaDto(int Id, string Nombre);

public record NuevaEtiquetaDto(string? Nombre);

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
    List<int>? EtiquetaIds = null,
    string? HoraApertura2 = null,
    string? HoraCierre2 = null);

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
    List<EtiquetaDto>? Etiquetas = null,
    bool Recomendable = true,
    string? CategoriaNombre = null,
    string? HoraApertura2 = null,
    string? HoraCierre2 = null);

public record LugarCreadoDto(int Id);

public record CategoriaAdminDto(int Id, string Nombre);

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
    int? UsuarioReportadoId = null,
    string? UsuarioReportadoNombre = null,
    string? ObjetoTipo = null,
    int? ObjetoId = null,
    string? Respuesta = null,
    DateTime? RevisadoEn = null,
    string? ObjetoEstado = null
);

public record ResolverReporteDto(string? Estado, string? Respuesta = null);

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
