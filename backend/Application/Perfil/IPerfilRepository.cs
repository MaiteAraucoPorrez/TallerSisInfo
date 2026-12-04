using Breaku.Domain;

namespace Breaku.Application.Perfil;

public interface IPerfilRepository
{
    Task<Usuario?> ObtenerUsuarioAsync(int usuarioId, CancellationToken ct = default);

    Task GuardarConHistorialAsync(int usuarioId, string valoresAnteriores, string valoresNuevos, CancellationToken ct = default);

    /// <summary>
    /// El último valor de <c>contrasena</c> en el historial de la cuenta («temporal» si la puso otro admin, «cambiada» o
    /// «creada» si la puso la persona). null si nunca cambió.
    /// </summary>
    Task<string?> UltimaMarcaDeContrasenaAsync(int usuarioId, CancellationToken ct = default) => Task.FromResult<string?>(null);
}
