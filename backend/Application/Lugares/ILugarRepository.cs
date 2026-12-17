using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Lugares;

public interface ILugarRepository
{
    Task<Zona?> ObtenerZonaDelUsuarioAsync(int usuarioId, CancellationToken ct = default);

    Task<List<Lugar>> ListarActivosAsync(CancellationToken ct = default);

    Task<Dictionary<int, (int MeGusta, int NoMeSirve)>> ContarVotosAsync(IReadOnlyCollection<int> lugarIds, CancellationToken ct = default);

    Task<Dictionary<int, List<int>>> ListarEtiquetasDeLugaresAsync(IReadOnlyCollection<int> lugarIds, CancellationToken ct = default);

    Task<List<ReglasAfinidad.VotoLugar>> ListarVotosDelUsuarioAsync(int usuarioId, CancellationToken ct = default);

    Task<Dictionary<int, string>> ListarNombresEtiquetasAsync(CancellationToken ct = default);
}
