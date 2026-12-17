namespace Breaku.Application.Auth;

public sealed record RegistroRequest(string? Nombre, string? Correo, string? Contrasena, string? Confirmacion);

public sealed record RegistroResponse(string Correo, string Mensaje);

public sealed record VerificarCorreoRequest(string? Token);

public sealed record ReenviarVerificacionRequest(string? Correo);

public sealed record MensajeResponse(string Mensaje);

public sealed record OpcionesVerificacion(string UrlFrontend);

public sealed class DemasiadosEnviosException : Exception
{
    public TimeSpan Espera { get; }
    public DemasiadosEnviosException(TimeSpan espera, string mensaje) : base(mensaje) => Espera = espera;
}
