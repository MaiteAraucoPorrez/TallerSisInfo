namespace Breaku.Domain.Rules;

/// <summary>
/// HU40: «Olvidé mi contraseña». El token, su hash, su estado y el límite de envíos son los de <see cref="ReglasRegistro"/>;
/// la regla de la contraseña es <see cref="ReglasCuenta.ValidarNueva"/>. Acá solo lo propio del restablecimiento.
/// </summary>
public static class ReglasRestablecimiento
{
    public const int HorasDeVigencia = 1;

    public static DateTime Vencimiento(DateTime ahoraUtc) => ahoraUtc.AddHours(HorasDeVigencia);

    /// <summary>La misma respuesta exista o no la cuenta, para no revelar qué correos están registrados.</summary>
    public const string MensajePedido = "Si el correo está registrado, te enviamos un enlace (revisa también el spam).";
    public const string MensajeTokenInvalido = "El enlace no es válido o ya venció. Pide uno nuevo.";
    public const string MensajeActualizada = "Contraseña actualizada, inicia sesión";
}
