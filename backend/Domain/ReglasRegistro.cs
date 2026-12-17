using System.Security.Cryptography;
using System.Text;

namespace Breaku.Domain.Rules;

public static class ReglasRegistro
{

    public const string MensajeCorreoNoInstitucional = "Usa tu correo institucional @ucb.edu.bo";
    public const string MensajeFaltaNombre = "Escribe tu nombre.";
    public const string MensajeNombreLargo = "El nombre no puede tener más de 100 caracteres.";
    public const string MensajeCuentaExistente = "Ya existe una cuenta con este correo. Inicia sesión";
    public const string MensajeNoDisponible = "No pudimos crear la cuenta con este correo.";

    public static string? ValidarRegistro(string? nombre, string? correo, string? contrasena, string? confirmacion)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return MensajeFaltaNombre;
        if (nombre.Trim().Length > 100) return MensajeNombreLargo;
        if (!ReglasCuenta.EsInstitucional(correo?.Trim()) || correo!.Trim().Length > 120) return MensajeCorreoNoInstitucional;
        return ReglasCuenta.ValidarNueva(contrasena, confirmacion);
    }

    public const int HorasDeVigencia = 24;
    public const string MensajeEnlaceInvalido = "Enlace inválido o vencido";

    public static string GenerarToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string HashDelToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static DateTime Vencimiento(DateTime ahoraUtc) => ahoraUtc.AddHours(HorasDeVigencia);

    public enum EstadoToken { Valido, Vencido, Usado }

    public static EstadoToken Estado(DateTime expiraEn, DateTime? usadoEn, DateTime ahoraUtc)
    {
        if (usadoEn is not null) return EstadoToken.Usado;
        return expiraEn <= ahoraUtc ? EstadoToken.Vencido : EstadoToken.Valido;
    }

    public const int MinutosEntreEnvios = 1;
    public const int EnviosPorHora = 5;

    public static TimeSpan? EsperaParaEnviar(IEnumerable<DateTime> enviosUtc, DateTime ahoraUtc)
    {
        var ultimaHora = enviosUtc.Where(f => f > ahoraUtc.AddHours(-1)).OrderBy(f => f).ToList();
        if (ultimaHora.Count == 0) return null;

        var esperas = new List<TimeSpan>();
        var ultimo = ultimaHora[^1];
        if (ultimo > ahoraUtc.AddMinutes(-MinutosEntreEnvios))
            esperas.Add(ultimo.AddMinutes(MinutosEntreEnvios) - ahoraUtc);
        if (ultimaHora.Count >= EnviosPorHora)
            esperas.Add(ultimaHora[ultimaHora.Count - EnviosPorHora].AddHours(1) - ahoraUtc);

        return esperas.Count == 0 ? null : esperas.Max();
    }

    public static string MensajeEspera(TimeSpan espera)
    {
        var segundos = (int)Math.Ceiling(espera.TotalSeconds);
        return segundos <= 60
            ? $"Pediste el correo hace muy poco. Espera {segundos} segundos para pedir otro."
            : $"Pediste demasiados correos. Espera {(int)Math.Ceiling(segundos / 60.0)} minutos para pedir otro.";
    }

    public const string MensajeRevisaTuCorreo = "Revisa tu correo (y la carpeta de spam)";
    public const string MensajeCuentaVerificada = "Cuenta verificada, ya puedes iniciar sesión";
    public const string MensajeVerificaParaEntrar = "Verifica tu correo para entrar";
    public const string MensajeCorreoNoEnviado = "No pudimos enviar el correo. Inténtalo de nuevo en unos minutos.";
    public const string MensajeReenvio = "Si hay una cuenta pendiente de verificar con ese correo, te enviamos un enlace nuevo.";
}
