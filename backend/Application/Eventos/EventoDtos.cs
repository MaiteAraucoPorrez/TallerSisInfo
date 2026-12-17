using Breaku.Domain;

namespace Breaku.Application.Eventos;

public sealed record EventoFormularioRequest(
    string? Titulo,
    string? Descripcion,
    DateTimeOffset? Inicio,
    DateTimeOffset? Fin,
    int? LugarId,
    string? LugarTexto,
    string? Asistencia,
    int? VisitaMin,
    int? VisitaMax,
    string? Origen = null,
    bool QuitarFoto = false,
    List<string>? Animos = null);

public sealed record EventoDto(
    int Id,
    string Titulo,
    string? Descripcion,
    DateTimeOffset Inicio,
    DateTimeOffset Fin,
    int? LugarId,
    string Lugar,
    string Estado,
    string Origen,
    string Asistencia,
    short? VisitaMin,
    short? VisitaMax,
    string? Motivo,
    string? FotoUrl,
    DateTimeOffset CreatedAt,
    string? Aviso = null,
    SesionEventoDeAficheDto? Sesion = null,
    List<string>? Animos = null);

public sealed record SesionEventoDeAficheDto(int Numero, int Total, int Grupo);

public sealed record EventoLugarDto(int Id, string Nombre);

public sealed record EventoListado(Evento Evento, string NombreLugar, DateTime? FotoActualizadaEn);

public sealed record EventoParaPuente(Evento Evento, Lugar Lugar);

public sealed record EventoEnPuenteDto(
    int Id,
    string Titulo,
    string Inicio,
    string Fin,
    string Lugar,
    string Asistencia,
    int? MinutosPuedeQuedarse,
    string Explicacion,
    List<string>? Animos = null);

public sealed record FotoEvento(
    byte[] Contenido,
    string TipoMime,
    DateTime ActualizadaEn,
    int CreadorId,
    string Estado,
    bool CreadorSuspendido);

public sealed record ResolverEventoRequest(string? Estado, string? Motivo, EventoFormularioRequest? Cambios = null);

public sealed record EventoRechazado(EventoListado Listado, bool FueBajado, string? Admin, DateTime? RechazadoEnUtc);

public sealed record EventoRechazadoDto(EventoDto Evento, bool FueBajado, string? Admin, DateTimeOffset RechazadoEn);

public sealed record BajarEventoRequest(string? Motivo, int? ReporteId = null);

public sealed record CambiosEvento(
    string Titulo,
    string? Descripcion,
    int? LugarId,
    string? LugarTexto,
    DateTime InicioUtc,
    DateTime FinUtc,
    string Asistencia,
    short? VisitaMin,
    short? VisitaMax);

public sealed record ModeracionEvento(
    int EventoId,
    int AdminId,
    string EstadoEsperado,
    string EstadoNuevo,
    string? Motivo,
    string TipoAviso,
    CambiosEvento? Cambios,
    DateTime AhoraUtc,
    int? ReporteId = null,
    string? RespuestaReporte = null,
    string? FechaEnAviso = null);

public sealed record ResolverSesionesRequest(List<int>? EventoIds, string? Estado, string? Motivo);

public sealed record SesionesRevisadasDto(List<int> Revisados, List<SesionOmitidaDto> Omitidos);

public sealed record SesionOmitidaDto(int EventoId, string Codigo, string Mensaje);

public enum ResultadoModeracionEvento
{
    Actualizado,
    NoEncontrado,
    YaRevisado,
    Finalizado,
    ReporteNoCorresponde,
    ReporteYaRevisado
}

public sealed record EventoPublicoDto(
    int Id,
    string Titulo,
    string? Descripcion,
    DateTimeOffset Inicio,
    DateTimeOffset Fin,
    int? LugarId,
    string Lugar,
    bool FueraDelCampus,
    string Asistencia,
    short? VisitaMin,
    short? VisitaMax,
    string? FotoUrl,
    SesionEventoDeAficheDto? Sesion = null,
    List<string>? Animos = null);
