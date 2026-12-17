namespace Breaku.Application.Eventos;

public record BorradorEventoDto(
    string? Titulo,
    string? Descripcion,
    string? Inicio,
    string? Fin,
    string? LugarTexto,
    string? Asistencia,
    int? VisitaMin,
    int? VisitaMax);

public record ImagenEventoDto(string TipoMime, string ContenidoBase64, int Bytes);

public record SesionEventoDto(string Inicio, string? Fin);

public record RespuestaExtraccionEventoDto(
    long ConsultaId,
    string Estado,
    string? Mensaje,
    BorradorEventoDto Evento,
    List<string> Faltantes,
    List<string> Advertencias,
    List<SesionEventoDto> Sesiones,
    ImagenEventoDto? Imagen);
