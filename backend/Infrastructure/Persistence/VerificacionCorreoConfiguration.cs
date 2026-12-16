using Breaku.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Breaku.Infrastructure.Persistence;

public class VerificacionCorreoConfiguration : IEntityTypeConfiguration<VerificacionCorreo>
{
    public void Configure(EntityTypeBuilder<VerificacionCorreo> builder)
    {
        builder.ToTable("verificacion_correo");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("id");
        builder.Property(v => v.UsuarioId).HasColumnName("usuario_id");
        builder.Property(v => v.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(v => v.ExpiraEn).HasColumnName("expira_en").HasColumnType("datetime(6)");
        builder.Property(v => v.UsadoEn).HasColumnName("usado_en").HasColumnType("datetime(6)");
        builder.Property(v => v.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        builder.HasIndex(v => v.TokenHash).IsUnique();
    }
}
