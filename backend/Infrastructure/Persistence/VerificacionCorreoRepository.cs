using Breaku.Application.Auth;
using Breaku.Domain;
using Breaku.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace Breaku.Infrastructure.Persistence;

/// <summary>HU31: cuentas sin verificar y enlaces de verificación. Las reglas viven en <see cref="ReglasRegistro"/>.</summary>
public sealed class VerificacionCorreoRepository : IVerificacionCorreoRepository
{
    private readonly AppDbContext _db;
    public VerificacionCorreoRepository(AppDbContext db) => _db = db;

    public Task<Usuario?> BuscarUsuarioPorCorreoAsync(string correo, CancellationToken ct = default)
        => _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == correo, ct);

    public Task<Usuario?> BuscarUsuarioPorIdAsync(int usuarioId, CancellationToken ct = default)
        => _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId, ct);

    public async Task<ReglasSancion.BloqueoCuenta?> BloqueoAsync(Usuario usuario, DateTime ahoraUtc, CancellationToken ct = default)
    {
        var vigentes = await _db.Sanciones.AsNoTracking()
            .Where(s => s.UsuarioId == usuario.Id && s.LevantadaEn == null
                        && (s.Tipo == Sancion.TipoBaja || (s.Tipo == Sancion.TipoSuspension && s.Hasta > ahoraUtc)))
            .ToListAsync(ct);
        return ReglasSancion.BloqueoVigente(usuario.Activo, vigentes.Select(SancionRepository.ARegistro), ahoraUtc);
    }

    public async Task<Usuario?> CrearUsuarioAsync(Usuario usuario, CancellationToken ct = default)
    {
        _db.Usuarios.Add(usuario);
        try
        {
            await _db.SaveChangesAsync(ct);
            return usuario;
        }
        catch (DbUpdateException)
        {
            // uq_usuario_correo: otro registro con el mismo correo se guardó primero.
            _db.ChangeTracker.Clear();
            return null;
        }
    }

    public Task ActualizarPendienteAsync(int usuarioId, string nombre, string hashContrasena, DateTime ahoraUtc, CancellationToken ct = default)
        => _db.Usuarios.Where(u => u.Id == usuarioId && !u.CorreoVerificado).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.Nombre, nombre)
            .SetProperty(u => u.PasswordHash, hashContrasena)
            .SetProperty(u => u.UpdatedAt, ahoraUtc), ct);

    public async Task<IReadOnlyList<DateTime>> EnviosDesdeAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default)
        => await _db.VerificacionesCorreo.AsNoTracking()
            .Where(v => v.UsuarioId == usuarioId && v.CreatedAt > desdeUtc)
            .Select(v => v.CreatedAt).ToListAsync(ct);

    public async Task GuardarTokenAsync(int usuarioId, string tokenHash, DateTime expiraEn, DateTime ahoraUtc, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // Reenviar invalida los anteriores: quedan vencidos desde ya (usado_en solo marca los que se abrieron).
        await _db.VerificacionesCorreo
            .Where(v => v.UsuarioId == usuarioId && v.UsadoEn == null && v.ExpiraEn > ahoraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.ExpiraEn, ahoraUtc), ct);
        _db.VerificacionesCorreo.Add(new VerificacionCorreo
        {
            UsuarioId = usuarioId, TokenHash = tokenHash, ExpiraEn = expiraEn, CreatedAt = ahoraUtc
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<TokenVerificacion?> BuscarTokenAsync(string tokenHash, CancellationToken ct = default)
        => await _db.VerificacionesCorreo.AsNoTracking().Where(v => v.TokenHash == tokenHash)
            .Select(v => new TokenVerificacion(v.Id, v.UsuarioId, v.ExpiraEn, v.UsadoEn))
            .FirstOrDefaultAsync(ct);

    public async Task<bool> VerificarAsync(long tokenId, int usuarioId, DateTime ahoraUtc, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // El UPDATE condicional es lo que garantiza el uso único aunque lleguen dos pedidos a la vez.
        var usados = await _db.VerificacionesCorreo
            .Where(v => v.Id == tokenId && v.UsuarioId == usuarioId && v.UsadoEn == null && v.ExpiraEn > ahoraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsadoEn, ahoraUtc), ct);
        if (usados == 0) return false;

        await _db.Usuarios.Where(u => u.Id == usuarioId).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.CorreoVerificado, true)
            .SetProperty(u => u.UpdatedAt, ahoraUtc), ct);
        // Los demás enlaces pendientes de la cuenta ya no hacen falta.
        await _db.VerificacionesCorreo
            .Where(v => v.UsuarioId == usuarioId && v.UsadoEn == null && v.ExpiraEn > ahoraUtc)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.ExpiraEn, ahoraUtc), ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
