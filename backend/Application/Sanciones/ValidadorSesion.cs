using System.Collections.Concurrent;
using Breaku.Domain.Rules;

namespace Breaku.Application.Sanciones;

public interface IValidadorSesion
{
    Task<ResultadoSesion> ValidarAsync(int usuarioId, CancellationToken ct = default);

    async Task<bool> PuedeUsarApiAsync(int usuarioId, CancellationToken ct = default) => (await ValidarAsync(usuarioId, ct)).Permitido;

    void Invalidar(int usuarioId);
}

public sealed record ResultadoSesion(bool Permitido, ReglasSancion.BloqueoCuenta? Bloqueo = null, bool CorreoVerificado = true)
{
    public string? Mensaje => Bloqueo is null ? null : ReglasSancion.MensajeBloqueo(Bloqueo);
}

public sealed class ValidadorSesion : IValidadorSesion
{
    public static readonly TimeSpan Vigencia = TimeSpan.FromSeconds(60);
    private const int MaximoEntradas = 10_000;

    private readonly Func<int, DateTime, CancellationToken, Task<EstadoSesion?>> _lector;
    private readonly TimeProvider _reloj;
    private readonly ConcurrentDictionary<int, (ResultadoSesion Resultado, DateTime Vence)> _cache = new();

    public ValidadorSesion(Func<int, DateTime, CancellationToken, Task<EstadoSesion?>> lector, TimeProvider reloj)
    {
        _lector = lector;
        _reloj = reloj;
    }

    public async Task<ResultadoSesion> ValidarAsync(int usuarioId, CancellationToken ct = default)
    {
        var ahora = _reloj.GetUtcNow().UtcDateTime;
        if (_cache.TryGetValue(usuarioId, out var guardado) && guardado.Vence > ahora)
            return guardado.Resultado;

        var estado = await _lector(usuarioId, ahora, ct);
        var resultado = estado is { Existe: true, Bloqueo: null }
            ? new ResultadoSesion(true, CorreoVerificado: estado.CorreoVerificado)
            : new ResultadoSesion(false, estado?.Bloqueo);

        if (_cache.Count >= MaximoEntradas)
            foreach (var vencida in _cache.Where(e => e.Value.Vence <= ahora).Select(e => e.Key).ToList())
                _cache.TryRemove(vencida, out _);
        _cache[usuarioId] = (resultado, ahora + Vigencia);
        return resultado;
    }

    public async Task<bool> PuedeUsarApiAsync(int usuarioId, CancellationToken ct = default) => (await ValidarAsync(usuarioId, ct)).Permitido;

    public void Invalidar(int usuarioId) => _cache.TryRemove(usuarioId, out _);
}
