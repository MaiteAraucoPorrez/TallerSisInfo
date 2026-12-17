namespace Breaku.Application.Matching;

public record TestGuardado(int Version, Dictionary<string, List<string>> Respuestas, DateTime ActualizadoEn);

public interface IAfinidadRepository
{
    Task<TestGuardado?> ObtenerTestAsync(int usuarioId, CancellationToken ct = default);

    Task GuardarTestAsync(int usuarioId, int version, Dictionary<string, List<string>> respuestas, DateTime ahoraUtc, CancellationToken ct = default);

    Task<Dictionary<int, Dictionary<string, List<string>>>> ObtenerTestsAsync(IReadOnlyCollection<int> usuarioIds, int version, CancellationToken ct = default);
}

public record ConexionGuardada(
    int Id, int SolicitanteId, int DestinatarioId, int DiaSemana, TimeOnly HoraInicio, TimeOnly HoraFin,
    int Afinidad, List<string> EnComun, string Estado, DateTime CreadaEn, DateTime? RespondidaEn);

public record PersonaConexion(int Id, string Nombre, string? Carrera, int? Semestre, string Correo);

public record ConexionNueva(
    int SolicitanteId, int DestinatarioId, int DiaSemana, TimeOnly HoraInicio, TimeOnly HoraFin,
    int Afinidad, List<string> EnComun);

public interface IConexionRepository
{
    Task<List<ConexionGuardada>> ListarDeUsuarioAsync(int usuarioId, CancellationToken ct = default);

    Task<ConexionGuardada?> ObtenerAsync(int id, CancellationToken ct = default);

    Task<ConexionGuardada?> EntreAsync(int usuarioA, int usuarioB, CancellationToken ct = default);

    Task<int> ContarPendientesEnviadasAsync(int usuarioId, CancellationToken ct = default);

    Task<Dictionary<int, PersonaConexion>> ObtenerPersonasAsync(IReadOnlyCollection<int> usuarioIds, CancellationToken ct = default);

    Task<int> CrearAsync(ConexionNueva conexion, string mensajeAviso, DateTime ahoraUtc, CancellationToken ct = default);

    Task ResponderAsync(int conexionId, bool aceptar, string? mensajeAvisoAceptada, DateTime ahoraUtc, CancellationToken ct = default);
}
