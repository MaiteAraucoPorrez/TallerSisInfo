using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Eventos;

public interface IEventoRepository
{
    Task<List<Lugar>> ListarLugaresDisponiblesAsync(CancellationToken ct = default);
    Task<Lugar?> ObtenerLugarAsync(int lugarId, CancellationToken ct = default);
    Task<List<EventoParaPuente>> ListarPublicadosHoyAsync(
        DateTime desdeUtc,
        DateTime hastaUtc,
        DateTime ahoraUtc,
        CancellationToken ct = default);
    Task<bool> CrearAsync(
        Evento evento,
        byte[]? imagen,
        string? tipoMime,
        bool aplicarLimiteDiario,
        DateTime desdeUtc,
        DateTime hastaUtc,
        CancellationToken ct = default);
    Task<List<ReglasEvento.CandidatoDuplicado>> BuscarCandidatosDuplicadoAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);
    Task<List<EventoListado>> ListarMiosAsync(int usuarioId, CancellationToken ct = default);
    Task<Evento?> ObtenerMioAsync(int eventoId, int usuarioId, CancellationToken ct = default);
    Task GuardarCambiosAsync(Evento evento, byte[]? imagen, string? tipoMime, bool quitarImagen = false, CancellationToken ct = default);
    Task<FotoEvento?> ObtenerImagenAsync(int eventoId, CancellationToken ct = default);
    Task<List<EventoListado>> ListarPublicadosAsync(DateTime ahoraUtc, DateTime hastaUtc, CancellationToken ct = default);
    Task<EventoListado?> ObtenerPublicadoAsync(int eventoId, DateTime ahoraUtc, CancellationToken ct = default);

    Task<List<ReglasSesionesEvento.Candidato>> ListarCandidatosSesionAsync(
        IReadOnlyCollection<int> creadorIds, bool soloPublicados, CancellationToken ct = default)
        => Task.FromResult(new List<ReglasSesionesEvento.Candidato>());

    Task<List<EventoListado>> ListarPendientesAsync(DateTime ahoraUtc, CancellationToken ct = default);
    Task<List<EventoRechazado>> ListarRechazadosAsync(int maximo, CancellationToken ct = default);
    Task<ResultadoModeracionEvento> ModerarAsync(ModeracionEvento moderacion, CancellationToken ct = default);
}
