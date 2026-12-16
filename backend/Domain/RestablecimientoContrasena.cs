namespace Breaku.Domain;

/// <summary>HU40: un enlace para restablecer la contraseña. Solo se guarda el hash SHA-256 del token, nunca el token.</summary>
public class RestablecimientoContrasena
{
    public long Id { get; set; }
    public int UsuarioId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiraEn { get; set; }
    public DateTime? UsadoEn { get; set; }
    public DateTime CreatedAt { get; set; }
}
