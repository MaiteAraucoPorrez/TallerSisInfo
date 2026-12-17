using Breaku.Application.Puentes;

namespace Breaku.Application.Matching;

public record ConfiguracionMatchingDto(bool Visible, DateTime? Desde);

public record ActualizarConfiguracionMatchingRequest(bool? Visible);

public record CompaneroCompatibleDto(
    int UsuarioId,
    string Nombre,
    string? Carrera,
    int? Semestre,
    string HoraInicio,
    string HoraFin,
    int MinutosEnComun,
    int Porcentaje,
    int FranjasCompartidas,
    int Afinidad,
    int Compatibilidad,
    List<string> EnComun,
    ConexionResumenDto? Conexion
);

public record ResultadoMatchingDto(
    string Estado,
    string? Mensaje,
    PuenteDto Puente,
    int MinutosPuente,
    List<CompaneroCompatibleDto> Companeros
);
