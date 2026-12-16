using Breaku.Application.Admin;
using Breaku.Domain;
using Microsoft.EntityFrameworkCore;

namespace Breaku.Infrastructure.Persistence;

/// <summary>Cuentas de administración y su actividad. Sin migraciones: <c>usuario</c> + <c>historial_cambio</c> + reportes y sanciones.</summary>
public sealed class AdministradoresRepository : IAdministradoresRepository
{
    private readonly AppDbContext _db;
    public AdministradoresRepository(AppDbContext db) => _db = db;

    public async Task<List<CuentaAdministrador>> ListarAsync(CancellationToken ct = default)
        => (await _db.Database.SqlQuery<FilaAdmin>($"""
                SELECT u.id AS Id, u.nombre AS Nombre, u.correo AS Correo, u.activo AS Activo, u.created_at AS CreadoEn,
                       (SELECT a.nombre FROM historial_cambio h JOIN usuario a ON a.id = h.usuario_id
                         WHERE h.entidad = 'USUARIO' AND h.entidad_id = u.id AND h.accion = 'CREATE'
                         ORDER BY h.id LIMIT 1) AS AgregadoPor
                FROM usuario u
                WHERE u.rol = 'ADMIN'
                """).ToListAsync(ct)).Select(f => f.ACuenta()).ToList();

    public async Task<CuentaAdministrador?> ObtenerAsync(int id, CancellationToken ct = default)
        => (await ListarAsync(ct)).FirstOrDefault(a => a.Id == id);

    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken ct = default)
        => _db.Usuarios.AnyAsync(u => u.Email == correo, ct);

    public Task<int> ContarActivosAsync(CancellationToken ct = default)
        => _db.Usuarios.CountAsync(u => u.Rol == "ADMIN" && u.Activo, ct);

    public async Task<int> CrearAsync(string nombre, string correo, string hashContrasena, int actorId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO usuario (correo, password_hash, nombre, rol, correo_verificado, activo, updated_by)
                VALUES ({correo}, {hashContrasena}, {nombre}, 'ADMIN', TRUE, TRUE, {actorId})
                """, ct);
        var id = (int)(await _db.Database.SqlQuery<ulong>($"SELECT LAST_INSERT_ID() AS Value").ToListAsync(ct)).Single();
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('USUARIO', {id}, 'CREATE', NULL,
                        JSON_OBJECT('rol', 'ADMIN', 'nombre', {nombre}, 'correo', {correo}, 'contrasena', {ReglasAdministradores.MarcaTemporal}),
                        {actorId})
                """, ct);
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task CambiarEstadoAsync(int id, bool activo, int actorId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.Database.ExecuteSqlAsync(
            $"UPDATE usuario SET activo = {activo}, updated_at = UTC_TIMESTAMP(6), updated_by = {actorId} WHERE id = {id} AND rol = 'ADMIN'", ct);
        var antes = activo ? "false" : "true";
        var despues = activo ? "true" : "false";
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('USUARIO', {id}, 'UPDATE', JSON_OBJECT('activo', CAST({antes} AS JSON)), JSON_OBJECT('activo', CAST({despues} AS JSON)), {actorId})
                """, ct);
        await tx.CommitAsync(ct);
    }

    public async Task PonerContrasenaTemporalAsync(int id, string hashContrasena, int actorId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        await _db.Database.ExecuteSqlAsync(
            $"UPDATE usuario SET password_hash = {hashContrasena}, updated_at = UTC_TIMESTAMP(6), updated_by = {actorId} WHERE id = {id} AND rol = 'ADMIN'", ct);
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('USUARIO', {id}, 'UPDATE', JSON_OBJECT('contrasena', '(oculta)'),
                        JSON_OBJECT('contrasena', {ReglasAdministradores.MarcaTemporal}), {actorId})
                """, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<List<ReglasActividadAdmin.CambioRegistrado>> ListarCambiosAsync(int? adminId, int limite, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<FilaCambio>($"""
                SELECT h.created_at AS Fecha, h.usuario_id AS AdminId, a.nombre AS AdminNombre, h.entidad AS Entidad,
                       h.entidad_id AS EntidadId, h.accion AS Accion,
                       CAST(h.valores_anteriores AS CHAR) AS Antes, CAST(h.valores_nuevos AS CHAR) AS Despues,
                       CASE h.entidad
                         WHEN 'LUGAR'   THEN (SELECT l.nombre FROM lugar l WHERE l.id = h.entidad_id)
                         WHEN 'EVENTO'  THEN (SELECT e.titulo FROM evento e WHERE e.id = h.entidad_id)
                         WHEN 'USUARIO' THEN (SELECT x.nombre FROM usuario x WHERE x.id = h.entidad_id)
                         WHEN 'ZONA'    THEN (SELECT z.nombre FROM zona z WHERE z.id = h.entidad_id)
                         WHEN 'CATEGORIA' THEN (SELECT k.nombre FROM categoria k WHERE k.id = h.entidad_id)
                       END AS NombreActual
                FROM historial_cambio h
                JOIN usuario a ON a.id = h.usuario_id
                WHERE a.rol = 'ADMIN' AND ({adminId} IS NULL OR h.usuario_id = {adminId})
                ORDER BY h.created_at DESC, h.id DESC
                LIMIT {limite}
                """).ToListAsync(ct))
            .Select(f => new ReglasActividadAdmin.CambioRegistrado(Utc(f.Fecha), f.AdminId, f.AdminNombre, f.Entidad, f.EntidadId,
                f.Accion, f.Antes, f.Despues, f.NombreActual))
            .ToList();

    public async Task<List<ReglasActividadAdmin.Movimiento>> ListarReportesResueltosAsync(int? adminId, int limite, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<FilaReporte>($"""
                SELECT r.revisado_en AS Fecha, r.revisor_id AS AdminId, a.nombre AS AdminNombre, r.id AS ReporteId, r.estado AS Estado
                FROM reporte r
                JOIN usuario a ON a.id = r.revisor_id
                WHERE r.revisado_en IS NOT NULL AND ({adminId} IS NULL OR r.revisor_id = {adminId})
                ORDER BY r.revisado_en DESC
                LIMIT {limite}
                """).ToListAsync(ct))
            .Select(f => ReglasActividadAdmin.DesdeReporte(Utc(f.Fecha), f.AdminId, f.AdminNombre, f.ReporteId, f.Estado))
            .ToList();

    public async Task<List<ReglasActividadAdmin.Movimiento>> ListarSancionesAsync(int? adminId, int limite, CancellationToken ct = default)
    {
        var aplicadas = await _db.Database.SqlQuery<FilaSancion>($"""
                SELECT s.creado_en AS Fecha, s.creado_por AS AdminId, a.nombre AS AdminNombre, s.usuario_id AS UsuarioId,
                       u.nombre AS UsuarioNombre, s.tipo AS Tipo
                FROM sancion s
                JOIN usuario a ON a.id = s.creado_por
                JOIN usuario u ON u.id = s.usuario_id
                WHERE ({adminId} IS NULL OR s.creado_por = {adminId})
                ORDER BY s.creado_en DESC
                LIMIT {limite}
                """).ToListAsync(ct);
        var levantadas = await _db.Database.SqlQuery<FilaSancion>($"""
                SELECT s.levantada_en AS Fecha, s.levantada_por AS AdminId, a.nombre AS AdminNombre, s.usuario_id AS UsuarioId,
                       u.nombre AS UsuarioNombre, s.tipo AS Tipo
                FROM sancion s
                JOIN usuario a ON a.id = s.levantada_por
                JOIN usuario u ON u.id = s.usuario_id
                WHERE s.levantada_en IS NOT NULL AND ({adminId} IS NULL OR s.levantada_por = {adminId})
                ORDER BY s.levantada_en DESC
                LIMIT {limite}
                """).ToListAsync(ct);
        return aplicadas.Select(f => ReglasActividadAdmin.DesdeSancion(Utc(f.Fecha), f.AdminId, f.AdminNombre, f.UsuarioId, f.UsuarioNombre, f.Tipo, false))
            .Concat(levantadas.Select(f => ReglasActividadAdmin.DesdeSancion(Utc(f.Fecha), f.AdminId, f.AdminNombre, f.UsuarioId, f.UsuarioNombre, f.Tipo, true)))
            .ToList();
    }

    private static DateTime Utc(DateTime fecha) => DateTime.SpecifyKind(fecha, DateTimeKind.Utc);

    private sealed class FilaAdmin
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Correo { get; set; } = "";
        public bool Activo { get; set; }
        public DateTime CreadoEn { get; set; }
        public string? AgregadoPor { get; set; }

        public CuentaAdministrador ACuenta() => new(Id, Nombre, Correo, Activo, Utc(CreadoEn), AgregadoPor);
    }

    private sealed class FilaCambio
    {
        public DateTime Fecha { get; set; }
        public int AdminId { get; set; }
        public string AdminNombre { get; set; } = "";
        public string Entidad { get; set; } = "";
        public int EntidadId { get; set; }
        public string Accion { get; set; } = "";
        public string? Antes { get; set; }
        public string? Despues { get; set; }
        public string? NombreActual { get; set; }
    }

    private sealed class FilaReporte
    {
        public DateTime Fecha { get; set; }
        public int AdminId { get; set; }
        public string AdminNombre { get; set; } = "";
        public int ReporteId { get; set; }
        public string Estado { get; set; } = "";
    }

    private sealed class FilaSancion
    {
        public DateTime Fecha { get; set; }
        public int AdminId { get; set; }
        public string AdminNombre { get; set; } = "";
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; } = "";
        public string Tipo { get; set; } = "";
    }
}
