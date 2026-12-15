namespace Breaku.Application.Auth;

/// <summary>Un correo ya armado. <paramref name="Texto"/> es la versión sin formato, para quien no ve HTML.</summary>
public sealed record MensajeCorreo(string DestinoCorreo, string DestinoNombre, string Asunto, string Html, string Texto);

/// <summary>Envía correos. Lo implementa Infrastructure con la API HTTP de Brevo (Render gratis bloquea SMTP).</summary>
public interface IEmailSender
{
    /// <exception cref="CorreoNoEnviadoException">El proveedor no aceptó el correo o no respondió.</exception>
    Task EnviarAsync(MensajeCorreo mensaje, CancellationToken ct = default);
}

public sealed class CorreoNoEnviadoException : Exception
{
    public CorreoNoEnviadoException(string mensaje, Exception? inner = null) : base(mensaje, inner) { }
}
