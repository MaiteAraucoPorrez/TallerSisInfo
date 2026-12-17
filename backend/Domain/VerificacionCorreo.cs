namespace Breaku.Domain;

public class VerificacionCorreo
{
    public long Id { get; set; }
    public int UsuarioId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiraEn { get; set; }
    public DateTime? UsadoEn { get; set; }
    public DateTime CreatedAt { get; set; }
}
