namespace Breaku.Application.Comunidades;

public interface ICierreComunidadesService
{
    Task<IReadOnlyList<int>> ArchivarVencidasAsync(DateTime ahoraUtc, CancellationToken ct = default);

    Task<int> LimpiarAvisosDeArchivadasAsync(CancellationToken ct = default);
}

public sealed class CierreComunidadesService : ICierreComunidadesService
{
    private readonly IComunidadRepository _repo;

    public CierreComunidadesService(IComunidadRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<int>> ArchivarVencidasAsync(DateTime ahoraUtc, CancellationToken ct = default)
    {
        var archivadas = await _repo.ArchivarVencidasAsync(ahoraUtc, ct);
        if (archivadas.Count > 0)
            await _repo.DesactivarAvisosDeArchivadasAsync(archivadas, ct);
        return archivadas;
    }

    public Task<int> LimpiarAvisosDeArchivadasAsync(CancellationToken ct = default)
        => _repo.DesactivarAvisosDeArchivadasAsync(null, ct);
}
