namespace Breaku.Application.Recomendaciones;

public interface IEmparejadorTitulos
{
    Task<IReadOnlyList<string>> ElegirParecidosAsync(string entrada, IReadOnlyList<CandidatoTitulo> candidatos, CancellationToken ct = default);
}

public sealed record CandidatoTitulo(string Id, string Tipo, string Titulo);
