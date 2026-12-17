namespace Breaku.Application.Matching;

public record OpcionTestDto(string Id, string Texto);

public record PreguntaTestDto(string Id, string Bloque, string Texto, string Tipo, int Maximo, bool Opcional, List<OpcionTestDto> Opciones);

public record TestAfinidadDto(
    int Version,
    int MinutosEstimados,
    List<PreguntaTestDto> Preguntas,
    bool Completado,
    Dictionary<string, List<string>>? Respuestas,
    DateTime? ActualizadoEn
);

public record GuardarTestRequest(Dictionary<string, List<string>?>? Respuestas);

public record ConexionResumenDto(int Id, string Estado, bool EnviadaPorMi);

public record ConexionDto(
    int Id,
    string Estado,
    bool EnviadaPorMi,
    string Nombre,
    string? Carrera,
    int? Semestre,
    int Afinidad,
    List<string> EnComun,
    int DiaSemana,
    string HoraInicio,
    string HoraFin,
    string? Correo,
    DateTime CreadaEn
);

public record ConexionesDto(List<ConexionDto> Recibidas, List<ConexionDto> Enviadas, List<ConexionDto> Aceptadas);

public record SaludarRequest(int? UsuarioId, int? PuenteId);

public record ResponderConexionRequest(bool? Aceptar);
