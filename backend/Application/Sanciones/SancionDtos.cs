namespace Breaku.Application.Sanciones;

public record UsuarioListaDto(int Id, string Nombre, string Correo, string? Carrera, string Estado, int Sanciones, int Advertencias);

public record SancionDto(
    int Id,
    string Tipo,
    string Motivo,
    int? ReporteId,
    string CreadoPor,
    DateTime CreadoEn,
    DateTime? Hasta,
    DateTime? LevantadaEn,
    string? LevantadaPor,
    bool Vigente);

public record BloqueoDto(string Tipo, string Motivo, DateTime? Hasta);

public record UsuarioDetalleDto(
    int Id,
    string Nombre,
    string Correo,
    string? Carrera,
    byte? Semestre,
    string Estado,
    DateTime RegistradoEn,
    int Advertencias,
    string SiguienteSancionSugerida,
    int AdvertenciasParaSuspension,
    int DiasSuspensionPorDefecto,
    BloqueoDto? Bloqueo,
    List<SancionDto> Sanciones);

public record SancionarUsuarioDto(string? Tipo, string? Motivo, DateTime? Hasta, int? ReporteId);

public record SancionAplicadaDto(SancionDto Sancion, string EstadoUsuario, int Advertencias, string SiguienteSancionSugerida);
