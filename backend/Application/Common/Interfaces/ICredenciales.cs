using Breaku.Domain.Rules;

namespace Breaku.Application.Common.Interfaces;

public interface IHasherContrasenas
{
    string Cifrar(string contrasena);

    bool Verificar(string contrasena, string? hash);
}

public interface IVerificadorGoogle
{
    bool Configurado { get; }

    Task<ReglasCuenta.IdentidadGoogle?> VerificarAsync(string credencial, CancellationToken ct = default);
}
