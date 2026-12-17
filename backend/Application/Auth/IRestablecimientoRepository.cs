namespace Breaku.Application.Auth;

public interface IRestablecimientoRepository
{
    Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default);

    Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default);

    Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default);

    Task<bool> RestablecerAsync(long tokenId, int usuarioId, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default);
}
