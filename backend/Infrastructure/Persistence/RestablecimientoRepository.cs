using System.Text.Json;
using Breaku.Application.Auth;
using Breaku.Domain;
using Microsoft.EntityFrameworkCore;

namespace Breaku.Infrastructure.Persistence;

/// <summary>HU40: enlaces para restablecer la contraseña. Las reglas viven en Domain.</summary>
public sealed class RestablecimientoRepository : IRestablecimientoRepository
{
    private readonly AppDbContext _db;
    public RestablecimientoRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default)
        => await _db.RestablecimientosContrasena.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.CreatedAt > desdeUtc)
            .Select(r => r.CreatedAt).ToListAsync(ct);

    public async Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await VencerPendientesAsync(usuarioId, ahoraUtc, ct);
        _db.RestablecimientosContrasena.Add(new RestablecimientoContrasena
        {
            UsuarioId = usuarioId, TokenHash = tokenHash, ExpiraEn = expiraEn, CreatedAt = ahoraUtc
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default)
        => await _db.RestablecimientosContrasena.AsNoTracking().Where(r => r.TokenHash == tokenHash)
            .Select(r => new TokenVerificacion(r.Id, r.UsuarioId, r.ExpiraEn, r.UsadoEn))
            .FirstOrDefaultAsync(ct);

    public async Task<bool> RestablecerAsync(long tokenId, int usuarioId, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // El UPDATE condicional es lo que garantiza el uso único aunque lleguen dos pedidos a la vez.
        var usados = await _db.RestablecimientosContrasena
            .Where(r => r.Id == tokenId && r.UsuarioId == usuarioId && r.UsadoEn == null && r.ExpiraEn > ahoraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.UsadoEn, ahoraUtc), ct);
        if (usados == 0) return false;

        var tenia = await _db.Usuarios.AnyAsync(u => u.Id == usuarioId && u.PasswordHash != null, ct);
        await _db.Usuarios.Where(u => u.Id == usuarioId).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.PasswordHash, hashContrasena)
            .SetProperty(u => u.CorreoVerificado, true)
            .SetProperty(u => u.UpdatedAt, ahoraUtc)
            .SetProperty(u => u.UpdatedBy, usuarioId), ct);
        await VencerPendientesAsync(usuarioId, ahoraUtc, ct);

        // Igual que el cambio desde Perfil: sin la contraseña. Además quita la marca de «temporal» de un admin.
        var antes = JsonSerializer.Serialize(new { contrasena = tenia ? "(oculta)" : null });
        var despues = JsonSerializer.Serialize(new { contrasena = tenia ? "cambiada" : "creada" });
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('USUARIO', {usuarioId}, 'UPDATE', CAST({antes} AS JSON), CAST({despues} AS JSON), {usuarioId})
                """, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private Task<int> VencerPendientesAsync(int usuarioId, DateTime ahoraUtc, CancellationToken ct)
        => _db.RestablecimientosContrasena
            .Where(r => r.UsuarioId == usuarioId && r.UsadoEn == null && r.ExpiraEn > ahoraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiraEn, ahoraUtc), ct);
}
