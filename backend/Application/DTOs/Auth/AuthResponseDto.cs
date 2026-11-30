namespace Breaku.Application.DTOs.Auth;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;

    public int UserId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Rol { get; set; } = string.Empty;

    /// <summary>Algo que el estudiante tiene que saber al entrar (por ejemplo, que se descartó la contraseña no verificada); null si nada.</summary>
    public string? Aviso { get; set; }
}
