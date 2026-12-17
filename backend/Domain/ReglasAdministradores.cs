using Breaku.Domain.Rules;

namespace Breaku.Domain;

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

    public const string MarcaTemporal = "temporal";

    public const int LargoContrasenaTemporal = 14;
    public const int MaximoNombre = 100;
    public const int MaximoCorreo = 120;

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

    public static string GenerarContrasenaTemporal(Func<int, int> azar)
    {
        var todos = Letras + Digitos;
        var caracteres = new char[LargoContrasenaTemporal];
        for (var i = 0; i < caracteres.Length; i++) caracteres[i] = todos[azar(todos.Length)];
        var posLetra = azar(caracteres.Length);
        var posDigito = (posLetra + 1 + azar(caracteres.Length - 1)) % caracteres.Length;
        caracteres[posLetra] = Letras[azar(Letras.Length)];
        caracteres[posDigito] = Digitos[azar(Digitos.Length)];
        return new string(caracteres);
    }

    public static (string Codigo, string Mensaje)? ValidarCambioDeEstado(int actorId, int objetivoId, bool activoAhora, bool nuevoActivo,
        int adminsActivos)
    {
        if (activoAhora == nuevoActivo) return null;
        if (!nuevoActivo && actorId == objetivoId) return (ErrorATiMismo, MensajeDesactivarte);
        if (!nuevoActivo && adminsActivos <= 1) return (ErrorUltimoAdmin, MensajeUltimoAdmin);
        return null;
    }

    public static (string Codigo, string Mensaje)? ValidarContrasenaTemporalPara(int actorId, int objetivoId)
        => actorId == objetivoId ? (ErrorATiMismo, MensajeTuContrasena) : null;

    public static bool EsTemporal(string? ultimaMarcaDeContrasena) => ultimaMarcaDeContrasena == MarcaTemporal;
}
