using Breaku.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Breaku.Infrastructure.Persistence;

public sealed class EventoAnimoConfiguration : IEntityTypeConfiguration<EventoAnimo>
{
    public void Configure(EntityTypeBuilder<EventoAnimo> builder)
    {
        builder.ToTable("evento_animo");
        builder.HasKey(a => new { a.EventoId, a.Animo });

        builder.Property(a => a.EventoId).HasColumnName("evento_id");
        builder.Property(a => a.Animo).HasColumnName("animo").HasMaxLength(10).IsRequired();

        builder.HasOne<Evento>().WithMany().HasForeignKey(a => a.EventoId).OnDelete(DeleteBehavior.Cascade);
    }
}
