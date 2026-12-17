namespace Breaku.Application.Reportes;

public record NuevoReporteDto(string? Motivo, int? LugarId, string? Descripcion, int? ComunidadId = null, int? EventoId = null);

public record ReporteCreadoDto(int Id, string Estado);

public record LugarReportableDto(int Id, string Nombre);

public record MiReporteDto(
    int Id,
    string Motivo,
    string? ObjetoTipo,
    int? ObjetoId,
    string? Objeto,
    string? Descripcion,
    string Estado,
    DateTime CreadoEn,
    DateTime? RevisadoEn,
    string? Respuesta);
