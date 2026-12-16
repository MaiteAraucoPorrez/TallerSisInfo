using Breaku.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Breaku.Infrastructure.Persistence;

public class RestablecimientoConfiguration : IEntityTypeConfiguration<RestablecimientoContrasena>
{
    public void Configure(EntityTypeBuilder<RestablecimientoContrasena> builder)
    {
        builder.ToTable("restablecimiento_contrasena");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.UsuarioId).HasColumnName("usuario_id");
        builder.Property(r => r.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(r => r.ExpiraEn).HasColumnName("expira_en").HasColumnType("datetime(6)");
        builder.Property(r => r.UsadoEn).HasColumnName("usado_en").HasColumnType("datetime(6)");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(6)");
        builder.HasIndex(r => r.TokenHash).IsUnique();
    }
}
