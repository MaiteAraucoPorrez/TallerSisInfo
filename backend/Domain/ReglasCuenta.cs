using System.Text;

namespace Breaku.Domain.Rules;

public static class ReglasCuenta
{
    public const string DominioInstitucional = "ucb.edu.bo";

    public const string PoliticaLogin = "login";
    public const string PoliticaContrasena = "contrasena";
    public const int IntentosLoginPorMinuto = 30;
    public const int IntentosContrasenaPorMinuto = 5;
    public const string MensajeDemasiadosIntentos = "Hiciste muchos intentos seguidos. Espera un minuto y vuelve a intentarlo.";

    public const string MensajeCamposLogin = "Por favor, complete todos los campos";

    public static string? ValidarLogin(string? email, string? password)
        => string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) ? MensajeCamposLogin : null;

    public const string MensajeEstudianteSoloGoogle =
        "Tu cuenta entra con Google institucional: no usa contraseña de BREAKU.";

    public static bool ContrasenaEnPerfil(string rol, bool tieneContrasena) => rol == "ADMIN" || tieneContrasena;

    public const int LargoMinimo = 8;
    public const int BytesMaximos = 72;

    public const string MensajeNoCoinciden = "Las contraseñas no coinciden.";
    public const string MensajeIgualALaActual = "La nueva contraseña tiene que ser distinta de la actual.";
    public const string MensajeActualIncorrecta = "La contraseña actual no es correcta.";
    public const string MensajeFaltaActual = "Escribe tu contraseña actual.";

    public static string? ValidarNueva(string? nueva, string? confirmacion)
    {
        if (string.IsNullOrEmpty(nueva)) return "Escribe la nueva contraseña.";
        if (nueva.Length < LargoMinimo) return $"La contraseña tiene que tener al menos {LargoMinimo} caracteres.";
        if (Encoding.UTF8.GetByteCount(nueva) > BytesMaximos) return "La contraseña es demasiado larga (máximo 72 caracteres sin tildes).";
        if (nueva.Trim() != nueva) return "La contraseña no puede empezar ni terminar con espacios.";
        if (!nueva.Any(char.IsLetter) || !nueva.Any(char.IsDigit)) return "La contraseña tiene que tener al menos una letra y un número.";
        if (nueva != confirmacion) return MensajeNoCoinciden;
        return null;
    }

    public sealed record IdentidadGoogle(string Sub, string Correo, bool CorreoVerificado, string? Nombre);

    public sealed record CuentaExistente(int Id, string Rol, bool Activa, string? GoogleSub,
        ReglasSancion.BloqueoCuenta? Bloqueo = null, bool CorreoVerificado = true);

    public enum Accion { Entrar, Enlazar, Crear, Rechazar }

    public sealed record Decision(Accion Accion, int? UsuarioId = null, string? Mensaje = null,
        ReglasSancion.BloqueoCuenta? Bloqueo = null, bool DescartarContrasena = false)
    {
        public static Decision No(string mensaje) => new(Accion.Rechazar, Mensaje: mensaje);

        public static Decision Bloqueada(ReglasSancion.BloqueoCuenta bloqueo)
            => new(Accion.Rechazar, Mensaje: ReglasSancion.MensajeBloqueo(bloqueo), Bloqueo: bloqueo);
    }

    public const string MensajeSoloInstitucional = "Entra con tu cuenta de Google institucional (@ucb.edu.bo).";
    public const string MensajeCorreoSinVerificar = "Tu cuenta de Google no tiene el correo verificado.";
    public const string MensajeAdmin = "El administrador entra con su correo y contraseña.";
    public const string MensajeInactiva = "Tu cuenta está desactivada.";
    public const string MensajeOtraCuentaGoogle = "Tu cuenta ya está enlazada con otra cuenta de Google.";

    public const string MensajeContrasenaDescartada =
        "Por seguridad, borramos la contraseña con la que se registró esta cuenta: nadie había comprobado que el correo fuera tuyo. " +
        "Desde ahora entras solo con Google.";

    public const string ClaimCorreoSinVerificar = "correo_sin_verificar";

    public static bool SesionVigente(bool tokenSinVerificar, bool correoVerificadoAhora)
        => !(tokenSinVerificar && correoVerificadoAhora);

    public static Decision DecidirGoogle(IdentidadGoogle identidad, CuentaExistente? porSub, CuentaExistente? porCorreo)
    {
        if (!identidad.CorreoVerificado) return Decision.No(MensajeCorreoSinVerificar);
        if (!EsInstitucional(identidad.Correo)) return Decision.No(MensajeSoloInstitucional);

        var cuenta = porSub ?? porCorreo;
        if (cuenta is null) return new Decision(Accion.Crear);
        if (cuenta.Rol == "ADMIN") return Decision.No(MensajeAdmin);
        if (cuenta.Bloqueo is not null) return Decision.Bloqueada(cuenta.Bloqueo);
        if (!cuenta.Activa) return Decision.No(MensajeInactiva);
        if (porSub is not null) return new Decision(Accion.Entrar, porSub.Id);
        if (cuenta.GoogleSub is not null && cuenta.GoogleSub != identidad.Sub) return Decision.No(MensajeOtraCuentaGoogle);
        return new Decision(Accion.Enlazar, cuenta.Id, DescartarContrasena: !cuenta.CorreoVerificado);
    }

    public static bool EsInstitucional(string? correo)
    {
        var valor = correo?.Trim() ?? "";
        var arroba = valor.LastIndexOf('@');
        return arroba > 0 && valor.IndexOf('@') == arroba
               && string.Equals(valor[(arroba + 1)..], DominioInstitucional, StringComparison.OrdinalIgnoreCase);
    }

    public static string NombreParaCuentaNueva(IdentidadGoogle identidad)
    {
        var nombre = string.IsNullOrWhiteSpace(identidad.Nombre) ? identidad.Correo.Split('@')[0] : identidad.Nombre.Trim();
        return nombre.Length > 100 ? nombre[..100] : nombre;
    }
}
