namespace Breaku.Application.Auth;

public sealed record MensajeCorreo(string DestinoCorreo, string DestinoNombre, string Asunto, string Html, string Texto);

public interface IEmailSender
{
    Task EnviarAsync(MensajeCorreo mensaje, CancellationToken ct = default);
}

public sealed class CorreoNoEnviadoException : Exception
{
    public CorreoNoEnviadoException(string mensaje, Exception? inner = null) : base(mensaje, inner) { }
}
