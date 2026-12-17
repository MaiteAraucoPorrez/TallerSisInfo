namespace Breaku.Application.Admin;

public interface IEtiquetaRepository
{
    Task<List<EtiquetaDto>> ListarAsync(CancellationToken ct = default);

    Task<bool> NombreEnUsoAsync(string nombre, CancellationToken ct = default);

    Task<int> CrearAsync(string nombre, CancellationToken ct = default);

    Task<EstadoEtiquetasLugar?> EstadoDelLugarAsync(int lugarId, CancellationToken ct = default);
}

public record EstadoEtiquetasLugar(string Estado, bool Recomendable, int Etiquetas);
