using Breaku.Application.Admin;
using Breaku.Application.Horarios;
using Breaku.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Breaku.Infrastructure.Persistence;

/// <summary>HU39: zonas y categorías del catálogo (sus tablas están mapeadas en EF, pero se consultan con SQL).</summary>
public class AdminCatalogoRepository : IAdminCatalogoRepository
{
    private readonly AppDbContext _db;

    public AdminCatalogoRepository(AppDbContext db) => _db = db;

    public async Task<CatalogoAdminDto> ListarAsync(CancellationToken ct = default)
    {
        var zonas = (await _db.Database.SqlQuery<FilaZona>($"""
                SELECT z.id AS Id, z.nombre AS Nombre, z.latitud AS Latitud, z.longitud AS Longitud,
                       z.radio_max_m AS RadioMaxM, z.activa AS Activa,
                       (SELECT COUNT(*) FROM lugar l
                         WHERE ST_Distance_Sphere(POINT(z.longitud, z.latitud), POINT(l.longitud, l.latitud)) <= z.radio_max_m) AS Lugares
                FROM zona z ORDER BY z.activa DESC, z.nombre
                """).ToListAsync(ct))
            .Select(f => new ZonaAdminDto(f.Id, f.Nombre, f.Latitud, f.Longitud, f.RadioMaxM, f.Activa, (int)f.Lugares))
            .ToList();
        var categorias = (await _db.Database.SqlQuery<FilaCategoria>($"""
                SELECT c.id AS Id, c.nombre AS Nombre, c.activa AS Activa,
                       (SELECT COUNT(*) FROM lugar l WHERE l.categoria_id = c.id) AS Lugares
                FROM categoria c ORDER BY c.activa DESC, c.nombre
                """).ToListAsync(ct))
            .Select(f => new CategoriaGestionDto(f.Id, f.Nombre, f.Activa, (int)f.Lugares))
            .ToList();
        return new CatalogoAdminDto(zonas, categorias);
    }

    public async Task<bool> NombreZonaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<long>($"""
                SELECT COUNT(*) AS Value FROM zona WHERE nombre = {nombre} AND ({excluirId} IS NULL OR id <> {excluirId})
                """).ToListAsync(ct)).Single() > 0;

    public async Task<bool> NombreCategoriaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<long>($"""
                SELECT COUNT(*) AS Value FROM categoria WHERE nombre = {nombre} AND ({excluirId} IS NULL OR id <> {excluirId})
                """).ToListAsync(ct)).Single() > 0;

    public async Task<int> CrearZonaAsync(DatosZona datos, int adminId, CancellationToken ct = default)
    {
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            await _db.Database.ExecuteSqlAsync($"""
                    INSERT INTO zona (nombre, latitud, longitud, radio_max_m, created_by, updated_by)
                    VALUES ({datos.Nombre}, {datos.Latitud!.Value}, {datos.Longitud!.Value}, {datos.RadioMaxM!.Value}, {adminId}, {adminId})
                    """, ct);
            var id = (int)(await _db.Database.SqlQuery<ulong>($"SELECT LAST_INSERT_ID() AS Value").ToListAsync(ct)).Single();
            await _db.Database.ExecuteSqlAsync($"""
                    INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                    VALUES ('ZONA', {id}, 'CREATE', NULL,
                            JSON_OBJECT('nombre', {datos.Nombre}, 'latitud', {datos.Latitud!.Value},
                                        'longitud', {datos.Longitud!.Value}, 'radioMaxM', {datos.RadioMaxM!.Value}, 'activa', TRUE),
                            {adminId})
                    """, ct);
            await tx.CommitAsync(ct);
            return id;
        }
        catch (Exception ex) when (EsNombreRepetido(ex, "uq_zona_nombre"))
        {
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeZonaRepetida);
        }
    }

    public async Task<bool> EditarZonaAsync(int zonaId, DatosZona datos, int adminId, CancellationToken ct = default)
    {
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var antes = (await _db.Database.SqlQuery<FilaZona>($"""
                    SELECT id AS Id, nombre AS Nombre, latitud AS Latitud, longitud AS Longitud,
                           radio_max_m AS RadioMaxM, activa AS Activa, 0 AS Lugares
                    FROM zona WHERE id = {zonaId} FOR UPDATE
                    """).ToListAsync(ct)).FirstOrDefault();
            if (antes is null) return false;

            await _db.Database.ExecuteSqlAsync($"""
                    UPDATE zona SET nombre = {datos.Nombre}, latitud = {datos.Latitud!.Value}, longitud = {datos.Longitud!.Value},
                           radio_max_m = {datos.RadioMaxM!.Value}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId}
                    WHERE id = {zonaId}
                    """, ct);
            await _db.Database.ExecuteSqlAsync($"""
                    INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                    VALUES ('ZONA', {zonaId}, 'UPDATE',
                            JSON_OBJECT('nombre', {antes.Nombre}, 'latitud', {antes.Latitud}, 'longitud', {antes.Longitud},
                                        'radioMaxM', {antes.RadioMaxM}, 'activa', {antes.Activa}),
                            JSON_OBJECT('nombre', {datos.Nombre}, 'latitud', {datos.Latitud!.Value},
                                        'longitud', {datos.Longitud!.Value}, 'radioMaxM', {datos.RadioMaxM!.Value}, 'activa', {antes.Activa}),
                            {adminId})
                    """, ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch (Exception ex) when (EsNombreRepetido(ex, "uq_zona_nombre"))
        {
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeZonaRepetida);
        }
    }

    public async Task<bool?> CambiarActivaZonaAsync(int zonaId, bool activa, int adminId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        // Primero se bloquean todas las activas, siempre en el mismo orden: si dos admins desactivan zonas distintas a la vez,
        // el segundo espera y ve lo que hizo el primero, sin quedarse ninguna activa ni bloquearse entre ellos.
        var activas = await _db.Database.SqlQueryRaw<int>("SELECT id AS Value FROM zona WHERE activa = TRUE ORDER BY id FOR UPDATE").ToListAsync(ct);
        var filas = await _db.Database.SqlQuery<long>(
            $"SELECT CAST(activa AS SIGNED) AS Value FROM zona WHERE id = {zonaId} FOR UPDATE").ToListAsync(ct);
        if (filas.Count == 0) return null;
        var anterior = filas[0] != 0;
        if (anterior == activa)
        {
            await tx.CommitAsync(ct);
            return anterior;
        }

        if (!activa && ReglasZonaCategoria.EsUltimaActiva(zonaId, activas))
            throw new ReglaNegocioException(ReglasZonaCategoria.ErrorUltimaZona, ReglasZonaCategoria.MensajeUltimaZona);

        await _db.Database.ExecuteSqlAsync(
            $"UPDATE zona SET activa = {activa}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId} WHERE id = {zonaId}", ct);
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('ZONA', {zonaId}, 'UPDATE', JSON_OBJECT('activa', {anterior}), JSON_OBJECT('activa', {activa}), {adminId})
                """, ct);
        await tx.CommitAsync(ct);
        return anterior;
    }

    public async Task<int> CrearCategoriaAsync(string nombre, int adminId, CancellationToken ct = default)
    {
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            await _db.Database.ExecuteSqlAsync(
                $"INSERT INTO categoria (nombre, created_by, updated_by) VALUES ({nombre}, {adminId}, {adminId})", ct);
            var id = (int)(await _db.Database.SqlQuery<ulong>($"SELECT LAST_INSERT_ID() AS Value").ToListAsync(ct)).Single();
            await _db.Database.ExecuteSqlAsync($"""
                    INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                    VALUES ('CATEGORIA', {id}, 'CREATE', NULL, JSON_OBJECT('nombre', {nombre}, 'activa', TRUE), {adminId})
                    """, ct);
            await tx.CommitAsync(ct);
            return id;
        }
        catch (Exception ex) when (EsNombreRepetido(ex, "uq_categoria_nombre"))
        {
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeCategoriaRepetida);
        }
    }

    public async Task<bool> EditarCategoriaAsync(int categoriaId, string nombre, int adminId, CancellationToken ct = default)
    {
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var anterior = (await _db.Database.SqlQuery<string>(
                $"SELECT nombre AS Value FROM categoria WHERE id = {categoriaId} FOR UPDATE").ToListAsync(ct)).FirstOrDefault();
            if (anterior is null) return false;

            await _db.Database.ExecuteSqlAsync(
                $"UPDATE categoria SET nombre = {nombre}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId} WHERE id = {categoriaId}", ct);
            await _db.Database.ExecuteSqlAsync($"""
                    INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                    VALUES ('CATEGORIA', {categoriaId}, 'UPDATE',
                            JSON_OBJECT('nombre', {anterior}), JSON_OBJECT('nombre', {nombre}), {adminId})
                    """, ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch (Exception ex) when (EsNombreRepetido(ex, "uq_categoria_nombre"))
        {
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeCategoriaRepetida);
        }
    }

    public async Task<bool?> CambiarActivaCategoriaAsync(int categoriaId, bool activa, int adminId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var filas = await _db.Database.SqlQuery<long>(
            $"SELECT CAST(activa AS SIGNED) AS Value FROM categoria WHERE id = {categoriaId} FOR UPDATE").ToListAsync(ct);
        if (filas.Count == 0) return null;
        var anterior = filas[0] != 0;
        if (anterior == activa)
        {
            await tx.CommitAsync(ct);
            return anterior;
        }

        await _db.Database.ExecuteSqlAsync(
            $"UPDATE categoria SET activa = {activa}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId} WHERE id = {categoriaId}", ct);
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('CATEGORIA', {categoriaId}, 'UPDATE', JSON_OBJECT('activa', {anterior}), JSON_OBJECT('activa', {activa}), {adminId})
                """, ct);
        await tx.CommitAsync(ct);
        return anterior;
    }

    private static bool EsNombreRepetido(Exception ex, string restriccion)
        => (ex as MySqlException ?? ex.InnerException as MySqlException) is { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } m
           && m.Message.Contains(restriccion);

    private sealed class FilaZona
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public int RadioMaxM { get; set; }
        public bool Activa { get; set; }
        public long Lugares { get; set; }
    }

    private sealed class FilaCategoria
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public bool Activa { get; set; }
        public long Lugares { get; set; }
    }
}
