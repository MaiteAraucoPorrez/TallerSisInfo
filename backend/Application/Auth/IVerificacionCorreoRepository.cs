using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Auth;

public sealed record TokenVerificacion(long Id, int UsuarioId, DateTime ExpiraEn, DateTime? UsadoEn);

/// <summary>Cuentas y enlaces de verificación (HU31). Todas las fechas son UTC.</summary>
public interface IVerificacionCorreoRepository
{
    Task<Usuario?> BuscarUsuarioPorCorreoAsync(string correo, CancellationToken ct = default);
    Task<Usuario?> BuscarUsuarioPorIdAsync(int usuarioId, CancellationToken ct = default);

    /// <summary>HU28: por qué la cuenta no puede entrar (baja, suspensión o desactivada), o null si puede.</summary>
    Task<ReglasSancion.BloqueoCuenta?> BloqueoAsync(Usuario usuario, DateTime ahoraUtc, CancellationToken ct = default);

    /// <summary>Crea la cuenta. Null si otro registro ganó la carrera con el mismo correo.</summary>
    Task<Usuario?> CrearUsuarioAsync(Usuario usuario, CancellationToken ct = default);

    /// <summary>Quien vuelve a registrarse con un correo sin verificar reemplaza el nombre y la contraseña.</summary>
    Task ActualizarPendienteAsync(int usuarioId, string nombre, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default);

    /// <summary>Cuándo se creó cada enlace de la cuenta desde <paramref name="desdeUtc"/>.</summary>
    Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default);

    /// <summary>Deja vencidos los enlaces pendientes de la cuenta y guarda el nuevo (solo su hash), en una transacción.</summary>
    Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default);

    Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>
    /// Marca el enlace como usado y el correo como verificado, de forma atómica. False si otro lo usó antes
    /// (dos pestañas a la vez) o si venció justo ahora.
    /// </summary>
    Task<bool> VerificarAsync(long tokenId, int usuarioId, DateTime ahoraUtc, CancellationToken ct = default);
}
