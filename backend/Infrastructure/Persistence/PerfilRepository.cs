using Breaku.Application.Perfil;
using Breaku.Domain;
using Microsoft.EntityFrameworkCore;

namespace Breaku.Infrastructure.Persistence;

public sealed class PerfilRepository : IPerfilRepository
{
    private readonly AppDbContext _db;
    public PerfilRepository(AppDbContext db) => _db = db;

    public Task<Usuario?> ObtenerUsuarioAsync(int usuarioId, CancellationToken ct = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId && u.Activo, ct);

    public async Task<string?> UltimaMarcaDeContrasenaAsync(int usuarioId, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<string>($"""
                SELECT JSON_UNQUOTE(JSON_EXTRACT(valores_nuevos, '$.contrasena')) AS Value
                FROM historial_cambio
                WHERE entidad = 'USUARIO' AND entidad_id = {usuarioId}
                  AND JSON_EXTRACT(valores_nuevos, '$.contrasena') IS NOT NULL
                ORDER BY id DESC
                LIMIT 1
                """).ToListAsync(ct)).FirstOrDefault();

    public async Task GuardarConHistorialAsync(int usuarioId, string valoresAnteriores, string valoresNuevos, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('USUARIO', {usuarioId}, 'UPDATE', CAST({valoresAnteriores} AS JSON), CAST({valoresNuevos} AS JSON), {usuarioId})
                """, ct);
        await tx.CommitAsync(ct);
    }
}
