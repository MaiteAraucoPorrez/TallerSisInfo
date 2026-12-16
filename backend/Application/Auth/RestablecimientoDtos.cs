namespace Breaku.Application.Auth;

public sealed record OlvideContrasenaRequest(string? Correo);

public sealed record RestablecerContrasenaRequest(string? Token, string? Nueva);
