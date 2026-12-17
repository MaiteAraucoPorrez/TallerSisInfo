using Breaku.Application.Recomendaciones;
using Breaku.Domain;

namespace Breaku.Infrastructure.Services;

public sealed class EmparejadorTitulosSimulado : IEmparejadorTitulos
{
    public Task<IReadOnlyList<string>> ElegirParecidosAsync(string entrada, IReadOnlyList<CandidatoTitulo> candidatos, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<string>>(candidatos
            .Where(c => ReglasEnTuPuente.TituloParecido(entrada, c.Titulo))
            .Select(c => c.Id)
            .ToList());
}
