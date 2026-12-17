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
    /// <summary>HU33: candidatos PUBLICADOS o PENDIENTES con fechas que pueden cruzarse con la que se está creando.</summary>
    Task<List<ReglasEvento.CandidatoDuplicado>> BuscarCandidatosDuplicadoAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);
    Task<List<EventoListado>> ListarMiosAsync(int usuarioId, CancellationToken ct = default);
    Task<Evento?> ObtenerMioAsync(int eventoId, int usuarioId, CancellationToken ct = default);
    /// <summary>Guarda los cambios del evento. Una imagen nueva reemplaza la anterior; `quitarImagen` la borra (si no hay, no hace nada).</summary>
    Task GuardarCambiosAsync(Evento evento, byte[]? imagen, string? tipoMime, bool quitarImagen = false, CancellationToken ct = default);
    Task<FotoEvento?> ObtenerImagenAsync(int eventoId, CancellationToken ct = default);
    /// <summary>Eventos PUBLICADOS que no terminaron y empiezan antes de hastaUtc, sin los de creadores suspendidos.</summary>
    Task<List<EventoListado>> ListarPublicadosAsync(DateTime ahoraUtc, DateTime hastaUtc, CancellationToken ct = default);
    Task<EventoListado?> ObtenerPublicadoAsync(int eventoId, DateTime ahoraUtc, CancellationToken ct = default);

    /// <summary>
    /// HU34: los eventos en pie (PENDIENTES o PUBLICADOS) de esos creadores que no son del formulario, también los que ya
    /// terminaron, para saber qué número de sesión es cada uno.
    /// </summary>
    Task<List<ReglasSesionesEvento.Candidato>> ListarCandidatosSesionAsync(
        IReadOnlyCollection<int> creadorIds, bool soloPublicados, CancellationToken ct = default)
        => Task.FromResult(new List<ReglasSesionesEvento.Candidato>());

    Task<List<EventoListado>> ListarPendientesAsync(DateTime ahoraUtc, CancellationToken ct = default);
    /// <summary>HU26: los RECHAZADOS (rechazados en revisión o bajados), del más reciente al más antiguo, hasta <paramref name="maximo"/>.</summary>
    Task<List<EventoRechazado>> ListarRechazadosAsync(int maximo, CancellationToken ct = default);
    /// <summary>
    /// Aplica la moderación si el evento sigue en el estado esperado y no terminó: cambia estado, motivo y (si hay) los datos
    /// editados, deja el cambio en historial_cambio con el admin y crea o reactiva el aviso del autor. Todo en una transacción.
    /// </summary>
    Task<ResultadoModeracionEvento> ModerarAsync(ModeracionEvento moderacion, CancellationToken ct = default);
}
