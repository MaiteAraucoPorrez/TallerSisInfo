using System.Net.Http.Json;
using Breaku.Application.Auth;
using Microsoft.Extensions.Logging;

namespace Breaku.Infrastructure.Services;

/// <summary>De dónde salen los correos (BREVO_API_KEY, EMAIL_FROM y EMAIL_FROM_NAME).</summary>
public sealed record OpcionesBrevo(string ApiKey, string From, string FromName);

/// <summary>
/// Envía por la API HTTP de Brevo (POST /v3/smtp/email), no por SMTP: Render gratis bloquea los puertos SMTP.
/// Nunca registra la clave ni el contenido del correo (lleva el enlace de verificación).
/// </summary>
public sealed class BrevoEmailSender : IEmailSender
{
    public const string NombreCliente = "brevo";
    public static readonly Uri UrlBase = new("https://api.brevo.com/v3/");

    private readonly HttpClient _http;
    private readonly OpcionesBrevo _opciones;
    private readonly ILogger<BrevoEmailSender> _log;

    public BrevoEmailSender(HttpClient http, OpcionesBrevo opciones, ILogger<BrevoEmailSender> log)
    {
        _http = http;
        _opciones = opciones;
        _log = log;
    }

    public async Task EnviarAsync(MensajeCorreo mensaje, CancellationToken ct = default)
    {
        var cuerpo = new
        {
            sender = new { name = _opciones.FromName, email = _opciones.From },
            to = new[] { new { email = mensaje.DestinoCorreo, name = mensaje.DestinoNombre } },
            subject = mensaje.Asunto,
            htmlContent = mensaje.Html,
            textContent = mensaje.Texto
        };

        try
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Post, "smtp/email") { Content = JsonContent.Create(cuerpo) };
            pedido.Headers.Add("api-key", _opciones.ApiKey);
            using var respuesta = await _http.SendAsync(pedido, ct);
            if (respuesta.IsSuccessStatusCode) return;

            _log.LogError("Brevo rechazó el correo de verificación: HTTP {Estado}.", (int)respuesta.StatusCode);
            throw new CorreoNoEnviadoException($"Brevo respondió {(int)respuesta.StatusCode}.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            _log.LogError(ex, "No se pudo llamar a Brevo.");
            throw new CorreoNoEnviadoException("No se pudo llamar a Brevo.", ex);
        }
    }
}
