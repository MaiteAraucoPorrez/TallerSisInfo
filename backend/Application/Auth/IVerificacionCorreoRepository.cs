using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Auth;

public sealed record TokenVerificacion(long Id, int UsuarioId, DateTime ExpiraEn, DateTime? UsadoEn);

public interface IVerificacionCorreoRepository
{
    Task<Usuario?> BuscarUsuarioPorCorreoAsync(string correo, CancellationToken ct = default);
    Task<Usuario?> BuscarUsuarioPorIdAsync(int usuarioId, CancellationToken ct = default);

    Task<ReglasSancion.BloqueoCuenta?> BloqueoAsync(Usuario usuario, DateTime ahoraUtc, CancellationToken ct = default);

    Task<Usuario?> CrearUsuarioAsync(Usuario usuario, CancellationToken ct = default);

    Task ActualizarPendienteAsync(int usuarioId, string nombre, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default);

    Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default);

    Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default);

    Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default);

    Task<bool> VerificarAsync(long tokenId, int usuarioId, DateTime ahoraUtc, CancellationToken ct = default);
}
