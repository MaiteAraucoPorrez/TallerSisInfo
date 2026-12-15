namespace Breaku.Domain;

/// <summary>HU31: un enlace de verificación del correo. Solo se guarda el hash SHA-256 del token, nunca el token.</summary>
public class VerificacionCorreo
{
    public long Id { get; set; }
    public int UsuarioId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiraEn { get; set; }
    public DateTime? UsadoEn { get; set; }
    public DateTime CreatedAt { get; set; }
}
