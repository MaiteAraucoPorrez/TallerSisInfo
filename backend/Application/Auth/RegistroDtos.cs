namespace Breaku.Application.Auth;

public sealed record RegistroRequest(string? Nombre, string? Correo, string? Contrasena, string? Confirmacion);

public sealed record RegistroResponse(string Correo, string Mensaje);

public sealed record VerificarCorreoRequest(string? Token);

public sealed record ReenviarVerificacionRequest(string? Correo);

public sealed record MensajeResponse(string Mensaje);

/// <summary>Dónde abre el estudiante el enlace del correo: el primer origen de FRONTEND_ORIGIN, sin barra final.</summary>
public sealed record OpcionesVerificacion(string UrlFrontend);

/// <summary>Pidió demasiados correos: <see cref="Espera"/> es lo que falta para el próximo.</summary>
public sealed class DemasiadosEnviosException : Exception
{
    public TimeSpan Espera { get; }
    public DemasiadosEnviosException(TimeSpan espera, string mensaje) : base(mensaje) => Espera = espera;
}
