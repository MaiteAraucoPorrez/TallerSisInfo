using Breaku.Domain.Rules;

namespace Breaku.Domain;

/// <summary>
/// Una cuenta de administración por persona (nunca compartida), para que cada aprobación, rechazo o sanción quede a nombre
/// de quien la hizo. Un admin da de alta a otro; nadie se vuelve admin solo (ni con Google). Las cuentas se desactivan,
/// no se borran, para que su historial siga ahí.
/// </summary>
public static class ReglasAdministradores
{
    public const string ErrorNoEncontrado = "NO_ENCONTRADO";
    public const string ErrorYaExiste = "YA_EXISTE";
    public const string ErrorATiMismo = "A_TI_MISMO";
    public const string ErrorUltimoAdmin = "ULTIMO_ADMIN";

    public const string MensajeNoEncontrado = "No encontramos esa cuenta de administración.";
    public const string MensajeYaExiste =
        "Ese correo ya tiene una cuenta en BREAKU. La cuenta de administración usa otro correo institucional.";
    public const string MensajeDesactivarte = "No puedes desactivar tu propia cuenta. Pídeselo a otro administrador.";
    public const string MensajeUltimoAdmin = "Tiene que quedar al menos un administrador activo.";
    public const string MensajeTuContrasena = "Para cambiar tu propia contraseña, usa «Mi cuenta».";

    /// <summary>Valor de <c>contrasena</c> en el historial cuando la puso otro admin: hay que cambiarla al entrar.</summary>
    public const string MarcaTemporal = "temporal";

    public const int LargoContrasenaTemporal = 14;
    public const int MaximoNombre = 100;
    public const int MaximoCorreo = 120;

    /// <summary>Sin caracteres que se confunden al dictarla o copiarla a mano (0/O, 1/l/I).</summary>
    private const string Letras = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz";
    private const string Digitos = "23456789";

    public static string? ValidarAlta(string? nombre, string? correo)
    {
        var limpio = nombre?.Trim() ?? "";
        if (limpio.Length < 3) return "Escribe el nombre completo (al menos 3 caracteres).";
        if (limpio.Length > MaximoNombre) return $"El nombre no puede superar {MaximoNombre} caracteres.";
        if (!ReglasCuenta.EsInstitucional(correo)) return "Usa un correo institucional @ucb.edu.bo.";
        if (correo!.Trim().Length > MaximoCorreo) return $"El correo no puede superar {MaximoCorreo} caracteres.";
        return null;
    }

    public static string NormalizarCorreo(string correo) => correo.Trim().ToLowerInvariant();

    /// <summary>
    /// Contraseña temporal de 14 caracteres con letras y números (cumple <see cref="ReglasCuenta.ValidarNueva"/>).
    /// <paramref name="azar"/> devuelve un entero en [0, n): en producción, <c>RandomNumberGenerator.GetInt32</c>.
    /// </summary>
    public static string GenerarContrasenaTemporal(Func<int, int> azar)
    {
        var todos = Letras + Digitos;
        var caracteres = new char[LargoContrasenaTemporal];
        for (var i = 0; i < caracteres.Length; i++) caracteres[i] = todos[azar(todos.Length)];
        // Siempre al menos una letra y un número, en posiciones al azar distintas.
        var posLetra = azar(caracteres.Length);
        var posDigito = (posLetra + 1 + azar(caracteres.Length - 1)) % caracteres.Length;
        caracteres[posLetra] = Letras[azar(Letras.Length)];
        caracteres[posDigito] = Digitos[azar(Digitos.Length)];
        return new string(caracteres);
    }

    /// <summary>Desactivar o reactivar: nunca a uno mismo, y nunca dejar el sistema sin administradores activos.</summary>
    public static (string Codigo, string Mensaje)? ValidarCambioDeEstado(int actorId, int objetivoId, bool activoAhora, bool nuevoActivo,
        int adminsActivos)
    {
        if (activoAhora == nuevoActivo) return null;
        if (!nuevoActivo && actorId == objetivoId) return (ErrorATiMismo, MensajeDesactivarte);
        if (!nuevoActivo && adminsActivos <= 1) return (ErrorUltimoAdmin, MensajeUltimoAdmin);
        return null;
    }

    /// <summary>La contraseña temporal es para un colega que la olvidó; la propia se cambia en «Mi cuenta».</summary>
    public static (string Codigo, string Mensaje)? ValidarContrasenaTemporalPara(int actorId, int objetivoId)
        => actorId == objetivoId ? (ErrorATiMismo, MensajeTuContrasena) : null;

    /// <summary>Si el último cambio de contraseña lo hizo otro admin, la contraseña es temporal y hay que cambiarla.</summary>
    public static bool EsTemporal(string? ultimaMarcaDeContrasena) => ultimaMarcaDeContrasena == MarcaTemporal;
}
