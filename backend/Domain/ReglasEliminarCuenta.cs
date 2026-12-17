namespace Breaku.Domain.Rules;

public static class ReglasEliminarCuenta
{
    public const string TextoConfirmacion = "ELIMINAR";

    public const string ErrorNoEliminable = "NO_ELIMINABLE";
    public const string ErrorSancionActiva = "SANCION_ACTIVA";
    public const string ErrorConfirmacion = "VALIDACION";
    public const string ErrorContrasenaIncorrecta = "CONTRASENA_INCORRECTA";
    public const string ErrorGoogleIncorrecto = "GOOGLE_INCORRECTO";

    public const string MensajeAdmin = "El administrador no puede eliminar su cuenta por esta vía.";
    public const string MensajeSancionActiva = "Tienes una sanción activa; contacta al administrador";
    public const string MensajeFaltaConfirmacion = "Escribe ELIMINAR para confirmar.";
    public const string MensajeFaltaReautenticacion = "Escribe tu contraseña o vuelve a entrar con Google para confirmar que eres tú.";
    public const string MensajeContrasenaIncorrecta = "La contraseña no es correcta.";
    public const string MensajeGoogleIncorrecto = "No pudimos confirmar tu cuenta de Google. Entra con la cuenta que tienes enlazada.";
    public const string MensajeGoogleNoDisponible = "El inicio de sesión con Google no está configurado.";

    public static string? ValidarConfirmacion(string? confirmacion)
        => string.Equals(confirmacion?.Trim(), TextoConfirmacion, StringComparison.Ordinal) ? null : MensajeFaltaConfirmacion;

    public static string? ValidarRol(string rol) => rol == "ADMIN" ? MensajeAdmin : null;

    public static bool TieneSancionActiva(IEnumerable<ReglasSancion.Registro> sanciones, DateTime ahoraUtc)
        => sanciones.Any(s => s.Tipo == Sancion.TipoSuspension && ReglasSancion.EstaVigente(s, ahoraUtc));

    public static bool HayCredencial(string? contrasena, string? credencialGoogle)
        => !string.IsNullOrEmpty(contrasena) || !string.IsNullOrWhiteSpace(credencialGoogle);
}
