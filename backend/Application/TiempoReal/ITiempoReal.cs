namespace Breaku.Application.TiempoReal;

public interface ITiempoReal
{
    Task AvisosCambiaronAsync(IReadOnlyCollection<int> usuarioIds, CancellationToken ct = default);

    Task ComunidadCreadaAsync(int comunidadId, CancellationToken ct = default);

    Task AvisosDeComunidadAsync(int comunidadId, CancellationToken ct = default);

    Task ComunidadActualizadaAsync(int comunidadId, string estado, int confirmados, CancellationToken ct = default);
}

public interface ICanalEnVivo
{
    Task AvisosCambiaronAsync(IReadOnlyCollection<int> usuarioIds, CancellationToken ct = default);

    Task ComunidadesCambiaronAsync(int zonaId, CancellationToken ct = default);

    Task ComunidadActualizadaAsync(int comunidadId, string estado, int confirmados, CancellationToken ct = default);
}

public sealed class SinTiempoReal : ITiempoReal
{
    public static readonly SinTiempoReal Instancia = new();

    public Task AvisosCambiaronAsync(IReadOnlyCollection<int> usuarioIds, CancellationToken ct = default) => Task.CompletedTask;
    public Task ComunidadCreadaAsync(int comunidadId, CancellationToken ct = default) => Task.CompletedTask;
    public Task AvisosDeComunidadAsync(int comunidadId, CancellationToken ct = default) => Task.CompletedTask;
    public Task ComunidadActualizadaAsync(int comunidadId, string estado, int confirmados, CancellationToken ct = default) => Task.CompletedTask;
}
