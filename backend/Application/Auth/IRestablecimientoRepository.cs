namespace Breaku.Application.Auth;

/// <summary>
/// Enlaces para restablecer la contraseña (HU40). Todas las fechas son UTC. La cuenta y su bloqueo se leen con
/// <see cref="IVerificacionCorreoRepository"/>.
/// </summary>
public interface IRestablecimientoRepository
{
    /// <summary>Cuándo se creó cada enlace de la cuenta desde <paramref name="desdeUtc"/>.</summary>
    Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default);

    /// <summary>Deja vencidos los enlaces pendientes de la cuenta y guarda el nuevo (solo su hash), en una transacción.</summary>
    Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default);

    Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>
    /// En una transacción: marca el enlace como usado, guarda la contraseña, deja el correo verificado y anota el cambio en
    /// el historial. False si otro lo usó antes (dos pestañas a la vez) o si venció justo ahora.
    /// </summary>
    Task<bool> RestablecerAsync(long tokenId, int usuarioId, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default);
}
