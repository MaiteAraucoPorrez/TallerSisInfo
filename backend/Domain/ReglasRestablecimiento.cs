namespace Breaku.Domain.Rules;

public static class ReglasRestablecimiento
{
    public const int HorasDeVigencia = 1;

    public static DateTime Vencimiento(DateTime ahoraUtc) => ahoraUtc.AddHours(HorasDeVigencia);

    public const string MensajePedido = "Si el correo está registrado, te enviamos un enlace (revisa también el spam).";
    public const string MensajeTokenInvalido = "El enlace no es válido o ya venció. Pide uno nuevo.";
    public const string MensajeActualizada = "Contraseña actualizada, inicia sesión";
}
