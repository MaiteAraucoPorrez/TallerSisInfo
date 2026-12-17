using Breaku.Application.Sanciones;
using Microsoft.EntityFrameworkCore;

namespace Breaku.Infrastructure.Persistence;

public sealed class TransaccionEf : ITransaccion
{
    private readonly AppDbContext _db;
    public TransaccionEf(AppDbContext db) => _db = db;

    public async Task<T> EjecutarAsync<T>(Func<Task<T>> trabajo, CancellationToken ct = default)
    {
        if (_db.Database.CurrentTransaction is not null) return await trabajo();

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var resultado = await trabajo();
        await tx.CommitAsync(ct);
        return resultado;
    }
}

internal static class FiltrosSancion
{
    public static IQueryable<int> IdsSuspendidos(AppDbContext db, DateTime ahoraUtc)
        => db.Sanciones
            .Where(s => s.Tipo == Breaku.Domain.Sancion.TipoSuspension && s.LevantadaEn == null && s.Hasta > ahoraUtc)
            .Select(s => s.UsuarioId);
}
