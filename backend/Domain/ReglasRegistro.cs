using System.Security.Cryptography;
using System.Text;

namespace Breaku.Domain.Rules;

/// <summary>HU31: registro con correo @ucb.edu.bo y verificación por correo. Reglas puras, sin base de datos ni HTTP.</summary>
public static class ReglasRegistro
{
    // ---------- datos del registro

    public const string MensajeCorreoNoInstitucional = "Usa tu correo institucional @ucb.edu.bo";
    public const string MensajeFaltaNombre = "Escribe tu nombre.";
    public const string MensajeNombreLargo = "El nombre no puede tener más de 100 caracteres.";
    public const string MensajeCuentaExistente = "Ya existe una cuenta con este correo. Inicia sesión";
    /// <summary>Cuenta con baja, suspensión o desactivada: no se dice el motivo.</summary>
    public const string MensajeNoDisponible = "No pudimos crear la cuenta con este correo.";

    /// <summary>Null si los datos sirven; si no, el mensaje para el estudiante.</summary>
    public static string? ValidarRegistro(string? nombre, string? correo, string? contrasena, string? confirmacion)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return MensajeFaltaNombre;
        if (nombre.Trim().Length > 100) return MensajeNombreLargo;
        if (!ReglasCuenta.EsInstitucional(correo?.Trim()) || correo!.Trim().Length > 120) return MensajeCorreoNoInstitucional;
        return ReglasCuenta.ValidarNueva(contrasena, confirmacion);
    }

    // ---------- token

    public const int HorasDeVigencia = 24;
    public const string MensajeEnlaceInvalido = "Enlace inválido o vencido";

    /// <summary>32 bytes aleatorios criptográficos, en base64url (sin relleno): va tal cual en el enlace.</summary>
    public static string GenerarToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>SHA-256 del token en hexadecimal minúsculas (64 caracteres): es lo único que se guarda.</summary>
    public static string HashDelToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static DateTime Vencimiento(DateTime ahoraUtc) => ahoraUtc.AddHours(HorasDeVigencia);

    public enum EstadoToken { Valido, Vencido, Usado }

    /// <summary>Un enlace sirve una sola vez y solo hasta <paramref name="expiraEn"/> (UTC).</summary>
    public static EstadoToken Estado(DateTime expiraEn, DateTime? usadoEn, DateTime ahoraUtc)
    {
        if (usadoEn is not null) return EstadoToken.Usado;
        return expiraEn <= ahoraUtc ? EstadoToken.Vencido : EstadoToken.Valido;
    }

    // ---------- límite de reenvíos (por cuenta)

    public const int MinutosEntreEnvios = 1;
    public const int EnviosPorHora = 5;

    /// <summary>
    /// Cuánto falta para poder enviar otro correo, o null si ya se puede. <paramref name="enviosUtc"/> son las fechas en que
    /// se creó cada enlace de la cuenta (el registro cuenta como el primer envío). Máximo 1 por minuto y 5 por hora.
    /// </summary>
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

    // ---------- mensajes

    public const string MensajeRevisaTuCorreo = "Revisa tu correo (y la carpeta de spam)";
    public const string MensajeCuentaVerificada = "Cuenta verificada, ya puedes iniciar sesión";
    public const string MensajeVerificaParaEntrar = "Verifica tu correo para entrar";
    public const string MensajeCorreoNoEnviado = "No pudimos enviar el correo. Inténtalo de nuevo en unos minutos.";
    public const string MensajeReenvio = "Si hay una cuenta pendiente de verificar con ese correo, te enviamos un enlace nuevo.";
}
