namespace Breaku.Application.Perfil;

public record PerfilDto(string Nombre, string Correo, string Rol, string? Carrera, int? Semestre, bool TieneContrasena = true,
    bool ConGoogle = false, bool UsaContrasena = true, bool ContrasenaTemporal = false);

public record CambiarContrasenaRequest(string? Actual, string? Nueva, string? Confirmacion);

public record EliminarCuentaRequest(string? Confirmacion, string? Contrasena, string? CredencialGoogle);

public record ActualizarPerfilRequest(string? Nombre, string? Carrera, int? Semestre, string? Correo = null, string? Rol = null);
