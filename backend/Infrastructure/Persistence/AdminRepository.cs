using System.Text.Json;
using Breaku.Application.Horarios;
using Breaku.Domain.Rules;
using MySqlConnector;
using Breaku.Application.Admin;
using Microsoft.EntityFrameworkCore;

namespace Breaku.Infrastructure.Persistence;

public class AdminRepository : IAdminRepository
{
    private readonly AppDbContext _db;
    public AdminRepository(AppDbContext db) => _db = db;

    public async Task<ResumenAdminDto> ResumenAsync(CancellationToken ct = default)
    {
        var desdeSemana = DateTime.UtcNow.AddDays(-7);
        var hoy = DateTime.UtcNow.Date;
        var fila = (await _db.Database.SqlQuery<FilaResumen>($"""
                SELECT
                  (SELECT COUNT(*) FROM lugar WHERE estado = 'ACTIVO')                         AS LugaresActivos,
                  (SELECT COUNT(*) FROM lugar WHERE estado = 'EN_REVISION')                    AS LugaresEnRevision,
                  (SELECT COUNT(*) FROM usuario WHERE rol = 'ESTUDIANTE' AND activo = 1)       AS Estudiantes,
                  (SELECT COUNT(*) FROM comunidad_efimera WHERE inicio >= {hoy})               AS ComunidadesHoy,
                  (SELECT COUNT(DISTINCT COALESCE(consulta_origen_id, id)) FROM log_auditoria_rag
                    WHERE created_at >= {desdeSemana})                                          AS ConsultasRagSemana,
                  (SELECT COUNT(*) FROM reporte WHERE estado = 'PENDIENTE')                    AS ReportesPendientes
                """).ToListAsync(ct)).Single();
        return new ResumenAdminDto((int)fila.LugaresActivos, (int)fila.LugaresEnRevision, (int)fila.Estudiantes,
            (int)fila.ComunidadesHoy, (int)fila.ConsultasRagSemana, (int)fila.ReportesPendientes);
    }

    public async Task<List<LugarAdminDto>> ListarLugaresAsync(CancellationToken ct = default)
    {
        var filas = await _db.Database.SqlQuery<FilaLugarAdmin>($"""
                SELECT l.id AS Id, l.nombre AS Nombre, c.nombre AS Categoria, l.estado AS Estado,
                       l.duracion_estimada_min AS DuracionEstimadaMin, l.hora_apertura AS HoraApertura,
                       l.hora_cierre AS HoraCierre, l.validado AS Validado, l.recomendable AS Recomendable,
                       l.tipo_lugar AS TipoLugar,
                       (SELECT COUNT(*) FROM recomendacion r WHERE r.lugar_id = l.id) AS VecesRecomendado,
                       (SELECT COUNT(*) FROM recomendacion r WHERE r.lugar_id = l.id AND r.feedback = 'LIKE') AS MeGusta,
                       (SELECT COUNT(*) FROM recomendacion r WHERE r.lugar_id = l.id AND r.feedback = 'DISLIKE') AS NoMeSirve
                FROM lugar l JOIN categoria c ON c.id = l.categoria_id
                ORDER BY FIELD(l.estado, 'EN_REVISION', 'ACTIVO', 'INACTIVO'), l.nombre
                """).ToListAsync(ct);
        var etiquetas = (await _db.Database.SqlQuery<FilaEtiquetaLugar>($"""
                SELECT le.lugar_id AS LugarId, e.id AS Id, e.nombre AS Nombre
                FROM lugar_etiqueta le JOIN etiqueta_actividad e ON e.id = le.etiqueta_id
                ORDER BY e.nombre
                """).ToListAsync(ct))
            .GroupBy(e => e.LugarId).ToDictionary(g => g.Key, g => g.Select(e => e.Nombre).ToList());
        return filas.Select(f => new LugarAdminDto(f.Id, f.Nombre, f.Categoria, f.Estado, f.DuracionEstimadaMin,
            Hora(f.HoraApertura), Hora(f.HoraCierre), (int)f.VecesRecomendado, f.Validado, f.Recomendable, f.TipoLugar,
            ReglasFeedback.Puntuacion((int)f.MeGusta, (int)f.NoMeSirve), (int)(f.MeGusta + f.NoMeSirve),
            etiquetas.GetValueOrDefault(f.Id) ?? [])).ToList();
    }

    public async Task<string?> CambiarEstadoLugarAsync(int lugarId, string estado, int adminId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var anterior = (await _db.Database.SqlQuery<string>(
                $"SELECT estado AS Value FROM lugar WHERE id = {lugarId} FOR UPDATE").ToListAsync(ct)).FirstOrDefault();
        if (anterior is null) return null;
        if (anterior == estado)
        {
            await tx.CommitAsync(ct);
            return anterior;
        }

        await _db.Database.ExecuteSqlAsync(
            $"UPDATE lugar SET estado = {estado}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId} WHERE id = {lugarId}", ct);
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('LUGAR', {lugarId}, 'UPDATE', JSON_OBJECT('estado', {anterior}), JSON_OBJECT('estado', {estado}), {adminId})
                """, ct);
        await tx.CommitAsync(ct);
        return anterior;
    }

    public async Task<bool?> CambiarValidacionLugarAsync(int lugarId, bool validado, int adminId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var filas = await _db.Database.SqlQuery<long>(
            $"SELECT CAST(validado AS SIGNED) AS Value FROM lugar WHERE id = {lugarId} FOR UPDATE").ToListAsync(ct);
        if (filas.Count == 0) return null;
        var anterior = filas[0] != 0;
        if (anterior == validado)
        {
            await tx.CommitAsync(ct);
            return anterior;
        }

        await _db.Database.ExecuteSqlAsync(
            $"UPDATE lugar SET validado = {validado}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId} WHERE id = {lugarId}", ct);
        var textoAnterior = anterior ? "true" : "false";
        var textoNuevo = validado ? "true" : "false";
        await _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('LUGAR', {lugarId}, 'UPDATE', JSON_OBJECT('validado', CAST({textoAnterior} AS JSON)), JSON_OBJECT('validado', CAST({textoNuevo} AS JSON)), {adminId})
                """, ct);
        await tx.CommitAsync(ct);
        return anterior;
    }

    public async Task<List<CategoriaAdminDto>> ListarCategoriasAsync(CancellationToken ct = default)
    {
        var filas = await _db.Database.SqlQuery<FilaCategoria>($"SELECT id AS Id, nombre AS Nombre FROM categoria WHERE activa = TRUE ORDER BY nombre")
            .ToListAsync(ct);
        return filas.Select(f => new CategoriaAdminDto(f.Id, f.Nombre)).ToList();
    }

    public async Task<List<CampusAdminDto>> ListarCampusActivosAsync(CancellationToken ct = default)
    {
        var filas = await _db.Database.SqlQuery<FilaCampus>($"""
                SELECT id AS Id, nombre AS Nombre, latitud AS Latitud, longitud AS Longitud, radio_max_m AS RadioMaxM
                FROM zona WHERE activa = TRUE ORDER BY nombre
                """).ToListAsync(ct);
        return filas.Select(f => new CampusAdminDto(f.Id, f.Nombre, f.Latitud, f.Longitud, f.RadioMaxM)).ToList();
    }

    public async Task<LugarDetalleAdminDto?> ObtenerLugarAsync(int lugarId, CancellationToken ct = default)
    {
        var f = await LeerLugarAsync(lugarId, bloquear: false, ct);
        if (f is null) return null;
        var etiquetas = await _db.Database.SqlQuery<FilaEtiquetaLugar>($"""
                SELECT le.lugar_id AS LugarId, e.id AS Id, e.nombre AS Nombre
                FROM lugar_etiqueta le JOIN etiqueta_actividad e ON e.id = le.etiqueta_id
                WHERE le.lugar_id = {lugarId} ORDER BY e.nombre
                """).ToListAsync(ct);
        var recomendable = (await _db.Database.SqlQuery<bool>($"SELECT recomendable AS Value FROM lugar WHERE id = {lugarId}")
            .ToListAsync(ct)).FirstOrDefault(true);
        return new LugarDetalleAdminDto(f.Id, f.Nombre, f.Descripcion, f.CategoriaId, f.Latitud, f.Longitud,
            f.DuracionEstimadaMin, Hora(f.HoraApertura), Hora(f.HoraCierre), f.MinAPieDesdeBloqueA, f.Estado, f.Validado,
            ReglasFotoLugar.Url(f.Id, f.FotoActualizadaEn is { } v ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : null),
            etiquetas.Select(e => new EtiquetaDto(e.Id, e.Nombre)).ToList(), recomendable, f.CategoriaNombre,
            Hora(f.HoraApertura2), Hora(f.HoraCierre2));
    }

    public async Task<bool> NombreEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<long>($"""
                SELECT COUNT(*) AS Value FROM lugar WHERE nombre = {nombre} AND ({excluirId} IS NULL OR id <> {excluirId})
                """).ToListAsync(ct)).Single() > 0;

    public async Task<int> CrearLugarAsync(DatosLugar d, int adminId, CancellationToken ct = default)
    {
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            await _db.Database.ExecuteSqlAsync($"""
                    INSERT INTO lugar (nombre, descripcion, categoria_id, latitud, longitud, duracion_estimada_min, hora_apertura,
                                       hora_cierre, hora_apertura_2, hora_cierre_2, min_a_pie_desde_bloque_a, estado, recomendable, validado, created_by, updated_by)
                    VALUES ({d.Nombre}, {d.Descripcion}, {d.CategoriaId}, {d.Latitud}, {d.Longitud}, {d.DuracionEstimadaMin},
                            {d.HoraApertura?.ToTimeSpan()}, {d.HoraCierre?.ToTimeSpan()}, {d.HoraApertura2?.ToTimeSpan()},
                            {d.HoraCierre2?.ToTimeSpan()}, {d.MinAPieDesdeBloqueA},
                            'ACTIVO', TRUE, TRUE, {adminId}, {adminId})
                    """, ct);
            var id = (int)(await _db.Database.SqlQuery<ulong>($"SELECT LAST_INSERT_ID() AS Value").ToListAsync(ct)).Single();
            await GuardarEtiquetasAsync(id, d.EtiquetaIds, ct);
            await HistorialLugarAsync(id, "CREATE", null, JsonLugar(d), adminId, ct);
            await tx.CommitAsync(ct);
            return id;
        }
        catch (Exception ex) when (EsNombreRepetido(ex))
        {
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasLugar.MensajeNombreRepetido);
        }
    }

    public async Task<bool> EditarLugarAsync(int lugarId, DatosLugar d, int adminId, CancellationToken ct = default)
    {
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var antes = await LeerLugarAsync(lugarId, bloquear: true, ct);
            if (antes is null) return false;

            await _db.Database.ExecuteSqlAsync($"""
                    UPDATE lugar SET nombre = {d.Nombre}, descripcion = {d.Descripcion}, categoria_id = {d.CategoriaId},
                           latitud = {d.Latitud}, longitud = {d.Longitud}, duracion_estimada_min = {d.DuracionEstimadaMin},
                           hora_apertura = {d.HoraApertura?.ToTimeSpan()}, hora_cierre = {d.HoraCierre?.ToTimeSpan()},
                           hora_apertura_2 = {d.HoraApertura2?.ToTimeSpan()}, hora_cierre_2 = {d.HoraCierre2?.ToTimeSpan()},
                           min_a_pie_desde_bloque_a = {d.MinAPieDesdeBloqueA}, updated_at = UTC_TIMESTAMP(6), updated_by = {adminId}
                    WHERE id = {lugarId}
                    """, ct);
            await GuardarEtiquetasAsync(lugarId, d.EtiquetaIds, ct);
            await HistorialLugarAsync(lugarId, "UPDATE", JsonLugar(antes.ADatos()), JsonLugar(d), adminId, ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch (Exception ex) when (EsNombreRepetido(ex))
        {
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasLugar.MensajeNombreRepetido);
        }
    }

    public async Task<bool> LugarEnUsoAsync(int lugarId, CancellationToken ct = default)
        => (await _db.Database.SqlQuery<long>($"""
                SELECT (SELECT COUNT(*) FROM lugar_recuperado WHERE lugar_id = {lugarId})
                     + (SELECT COUNT(*) FROM recomendacion     WHERE lugar_id = {lugarId})
                     + (SELECT COUNT(*) FROM reporte           WHERE lugar_id = {lugarId})
                     + (SELECT COUNT(*) FROM comunidad_efimera WHERE lugar_id = {lugarId})
                     + (SELECT COUNT(*) FROM evento            WHERE lugar_id = {lugarId}) AS Value
                """).ToListAsync(ct)).Single() > 0;

    public async Task<bool> EliminarLugarAsync(int lugarId, int adminId, CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var antes = await LeerLugarAsync(lugarId, bloquear: true, ct);
        if (antes is null) return false;

        await _db.Database.ExecuteSqlAsync($"DELETE FROM lugar WHERE id = {lugarId}", ct);
        await HistorialLugarAsync(lugarId, "DELETE", JsonLugar(antes.ADatos()), null, adminId, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private async Task<FilaLugarDetalle?> LeerLugarAsync(int lugarId, bool bloquear, CancellationToken ct)
    {
        var consulta = bloquear
            ? _db.Database.SqlQuery<FilaLugarDetalle>($"""
                SELECT l.id AS Id, l.nombre AS Nombre, l.descripcion AS Descripcion, l.categoria_id AS CategoriaId, l.latitud AS Latitud,
                       l.longitud AS Longitud, l.duracion_estimada_min AS DuracionEstimadaMin, l.hora_apertura AS HoraApertura,
                       l.hora_cierre AS HoraCierre, l.hora_apertura_2 AS HoraApertura2, l.hora_cierre_2 AS HoraCierre2,
                       l.min_a_pie_desde_bloque_a AS MinAPieDesdeBloqueA, l.estado AS Estado, l.validado AS Validado,
                       l.foto_actualizada_en AS FotoActualizadaEn, c.nombre AS CategoriaNombre
                FROM lugar l JOIN categoria c ON c.id = l.categoria_id WHERE l.id = {lugarId} FOR UPDATE
                """)
            : _db.Database.SqlQuery<FilaLugarDetalle>($"""
                SELECT l.id AS Id, l.nombre AS Nombre, l.descripcion AS Descripcion, l.categoria_id AS CategoriaId, l.latitud AS Latitud,
                       l.longitud AS Longitud, l.duracion_estimada_min AS DuracionEstimadaMin, l.hora_apertura AS HoraApertura,
                       l.hora_cierre AS HoraCierre, l.hora_apertura_2 AS HoraApertura2, l.hora_cierre_2 AS HoraCierre2,
                       l.min_a_pie_desde_bloque_a AS MinAPieDesdeBloqueA, l.estado AS Estado, l.validado AS Validado,
                       l.foto_actualizada_en AS FotoActualizadaEn, c.nombre AS CategoriaNombre
                FROM lugar l JOIN categoria c ON c.id = l.categoria_id WHERE l.id = {lugarId}
                """);
        return (await consulta.ToListAsync(ct)).FirstOrDefault();
    }

    private Task<int> HistorialLugarAsync(int lugarId, string accion, string? antes, string? despues, int adminId, CancellationToken ct)
        => _db.Database.ExecuteSqlAsync($"""
                INSERT INTO historial_cambio (entidad, entidad_id, accion, valores_anteriores, valores_nuevos, usuario_id)
                VALUES ('LUGAR', {lugarId}, {accion}, CAST({antes} AS JSON), CAST({despues} AS JSON), {adminId})
                """, ct);

    private async Task GuardarEtiquetasAsync(int lugarId, IReadOnlyList<int>? etiquetaIds, CancellationToken ct)
    {
        if (etiquetaIds is null) return;
        await _db.Database.ExecuteSqlAsync($"DELETE FROM lugar_etiqueta WHERE lugar_id = {lugarId}", ct);
        foreach (var etiquetaId in etiquetaIds)
            await _db.Database.ExecuteSqlAsync(
                $"INSERT INTO lugar_etiqueta (lugar_id, etiqueta_id) VALUES ({lugarId}, {etiquetaId})", ct);
    }

    private static string JsonLugar(DatosLugar d) => JsonSerializer.Serialize(new
    {
        nombre = d.Nombre,
        descripcion = d.Descripcion,
        categoria_id = d.CategoriaId,
        latitud = d.Latitud,
        longitud = d.Longitud,
        duracion_estimada_min = d.DuracionEstimadaMin,
        hora_apertura = d.HoraApertura?.ToString("HH:mm"),
        hora_cierre = d.HoraCierre?.ToString("HH:mm"),
        hora_apertura_2 = d.HoraApertura2?.ToString("HH:mm"),
        hora_cierre_2 = d.HoraCierre2?.ToString("HH:mm"),
        min_a_pie_desde_bloque_a = d.MinAPieDesdeBloqueA,
        etiquetas = d.EtiquetaIds
    });

    private static bool EsNombreRepetido(Exception ex)
        => (ex as MySqlException ?? ex.InnerException as MySqlException) is { ErrorCode: MySqlErrorCode.DuplicateKeyEntry } m
           && m.Message.Contains("uq_lugar_nombre");

    public async Task<List<ReporteAdminDto>> ListarReportesAsync(CancellationToken ct = default)
    {
        var filas = await _db.Database.SqlQuery<FilaReporte>($"""
                SELECT r.id AS Id, r.motivo AS Motivo, r.descripcion AS Descripcion, r.estado AS Estado,
                       COALESCE(l.nombre, c.actividad, e.titulo, 'General') AS Objeto, u.nombre AS Autor, r.created_at AS CreadoEn,
                       rep.id AS UsuarioReportadoId, rep.nombre AS UsuarioReportadoNombre,
                       CASE WHEN r.lugar_id IS NOT NULL THEN 'LUGAR'
                            WHEN r.comunidad_id IS NOT NULL THEN 'COMUNIDAD'
                            WHEN r.evento_id IS NOT NULL THEN 'EVENTO' END AS ObjetoTipo,
                       COALESCE(r.lugar_id, r.comunidad_id, r.evento_id) AS ObjetoId,
                       r.respuesta AS Respuesta, r.revisado_en AS RevisadoEn,
                       COALESCE(c.estado, e.estado) AS ObjetoEstado
                FROM reporte r
                JOIN usuario u ON u.id = r.usuario_id
                LEFT JOIN lugar l ON l.id = r.lugar_id
                LEFT JOIN comunidad_efimera c ON c.id = r.comunidad_id
                LEFT JOIN evento e ON e.id = r.evento_id
                LEFT JOIN usuario rep ON rep.id = COALESCE(c.creador_id, e.creador_id) AND rep.rol = 'ESTUDIANTE'
                ORDER BY FIELD(r.estado, 'PENDIENTE', 'RESUELTO', 'DESCARTADO'), r.created_at DESC
                LIMIT 100
                """).ToListAsync(ct);
        return filas.Select(f => new ReporteAdminDto(f.Id, f.Motivo, f.Descripcion, f.Estado, f.Objeto, f.Autor, f.CreadoEn,
            f.UsuarioReportadoId, f.UsuarioReportadoNombre, f.ObjetoTipo, f.ObjetoId, f.Respuesta, f.RevisadoEn, f.ObjetoEstado)).ToList();
    }

    public async Task<RevisionReporte?> ResolverReporteAsync(int reporteId, string estado, string? respuesta, int adminId,
        CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var fila = (await _db.Database.SqlQuery<FilaRevision>($"""
            SELECT estado AS Estado, usuario_id AS UsuarioId, motivo AS Motivo FROM reporte WHERE id = {reporteId} FOR UPDATE
            """).ToListAsync(ct)).FirstOrDefault();
        if (fila is null) return null;
        if (fila.Estado != ReglasReporte.Pendiente) return new RevisionReporte(fila.Estado, fila.UsuarioId);

        await _db.Database.ExecuteSqlAsync($"""
            UPDATE reporte
            SET estado = {estado}, revisor_id = {adminId}, revisado_en = UTC_TIMESTAMP(6), respuesta = {respuesta}
            WHERE id = {reporteId} AND estado = 'PENDIENTE'
            """, ct);

        var mensaje = ReglasReporte.MensajeAviso(fila.Motivo, estado, respuesta);
        await _db.Database.ExecuteSqlAsync($"""
            INSERT INTO notificacion (usuario_id, tipo, reporte_id, mensaje)
            VALUES ({fila.UsuarioId}, 'REPORTE_RESUELTO', {reporteId}, {mensaje})
            """, ct);

        await tx.CommitAsync(ct);
        return new RevisionReporte(fila.Estado, fila.UsuarioId);
    }

    public async Task<List<TurnoConsultaRag>> ListarConsultasRagAsync(int limite, CancellationToken ct = default)
    {
        var filas = await _db.Database.SqlQuery<FilaConsultaRag>($"""
                SELECT g.id AS Id, COALESCE(g.consulta_origen_id, g.id) AS Conversacion, g.created_at AS Fecha,
                       u.nombre AS Usuario, g.tipo AS Tipo, g.entrada_usuario AS Entrada,
                       g.estado AS Estado, g.motivo_rechazo AS MotivoRechazo, g.modelo AS Modelo, g.latencia_ms AS LatenciaMs,
                       (SELECT COUNT(*) FROM lugar_recuperado lr WHERE lr.log_id = g.id) AS LugaresRecuperados,
                       (SELECT COUNT(*) FROM recomendacion r WHERE r.log_id = g.id)      AS Recomendados
                FROM log_auditoria_rag g
                JOIN usuario u ON u.id = g.usuario_id
                JOIN (SELECT COALESCE(consulta_origen_id, id) AS conversacion, MAX(created_at) AS ultima
                      FROM log_auditoria_rag
                      GROUP BY COALESCE(consulta_origen_id, id)
                      ORDER BY ultima DESC
                      LIMIT {limite}) ultimas ON ultimas.conversacion = COALESCE(g.consulta_origen_id, g.id)
                ORDER BY g.created_at, g.id
                """).ToListAsync(ct);
        return filas.Select(f => new TurnoConsultaRag(f.Id, f.Conversacion, f.Fecha, f.Usuario, f.Tipo, f.Entrada, f.Estado,
            f.MotivoRechazo, f.Modelo, f.LatenciaMs, (int)f.LugaresRecuperados, (int)f.Recomendados)).ToList();
    }

    public async Task<MetricasAdminDto> MetricasAsync(CancellationToken ct = default)
    {
        var desde = DateTime.UtcNow.AddDays(-7);
        var f = (await _db.Database.SqlQuery<FilaMetricas>($"""
                SELECT COUNT(*) AS Total,
                       COALESCE(SUM(estado = 'OK'), 0)                  AS Ok,
                       COALESCE(SUM(estado = 'SIN_RESULTADOS'), 0)      AS SinResultados,
                       COALESCE(SUM(estado = 'RECHAZADO_SEGURIDAD'), 0) AS Rechazadas,
                       COALESCE(SUM(estado = 'ERROR'), 0)               AS Errores,
                       CAST(AVG(latencia_ms) AS SIGNED)                 AS LatenciaPromedio
                FROM log_auditoria_rag WHERE created_at >= {desde}
                """).ToListAsync(ct)).Single();
        var top = await _db.Database.SqlQuery<FilaTop>($"""
                SELECT l.nombre AS Nombre, c.nombre AS Categoria, COUNT(*) AS Veces,
                       COALESCE(SUM(r.feedback = 'LIKE'), 0)    AS MeGusta,
                       COALESCE(SUM(r.feedback = 'DISLIKE'), 0) AS NoMeSirve
                FROM recomendacion r
                JOIN log_auditoria_rag g ON g.id = r.log_id
                JOIN lugar l ON l.id = r.lugar_id
                JOIN categoria c ON c.id = l.categoria_id
                WHERE g.created_at >= {desde}
                GROUP BY l.id, l.nombre, c.nombre
                ORDER BY Veces DESC
                LIMIT 5
                """).ToListAsync(ct);
        var votos = (await _db.Database.SqlQuery<FilaVotos>($"""
                SELECT COALESCE(SUM(feedback = 'LIKE'), 0)    AS MeGusta,
                       COALESCE(SUM(feedback = 'DISLIKE'), 0) AS NoMeSirve
                FROM recomendacion WHERE feedback IS NOT NULL AND fecha_feedback >= {desde}
                """).ToListAsync(ct)).Single();
        var rechazos = await _db.Database.SqlQuery<FilaRechazo>($"""
                SELECT COALESCE(motivo_rechazo, 'SIN_MOTIVO') AS Motivo, COUNT(*) AS Cantidad
                FROM log_auditoria_rag
                WHERE estado = 'RECHAZADO_SEGURIDAD' AND created_at >= {desde}
                GROUP BY COALESCE(motivo_rechazo, 'SIN_MOTIVO')
                ORDER BY Cantidad DESC
                """).ToListAsync(ct);
        var tiempos = await _db.Database.SqlQuery<FilaTiempo>($"""
                SELECT latencia_ms AS LatenciaMs, modelo = {ReglasRendimiento.ModeloRespaldo} AS Respaldo
                FROM log_auditoria_rag
                WHERE tipo = 'RECOMENDACION' AND latencia_ms IS NOT NULL AND created_at >= {desde}
                """).ToListAsync(ct);
        var rendimiento = RendimientoRecomendacion.Calcular(tiempos.Select(t => (t.LatenciaMs, t.Respaldo == true)).ToList());
        return new MetricasAdminDto((int)f.Total, (int)f.Ok, (int)f.SinResultados, (int)f.Rechazadas, (int)f.Errores,
            f.LatenciaPromedio is null ? null : (int)f.LatenciaPromedio,
            top.Select(t => new LugarTopDto(t.Nombre, t.Categoria, (int)t.Veces, (int)t.MeGusta, (int)t.NoMeSirve)).ToList(),
            (int)votos.MeGusta, (int)votos.NoMeSirve,
            rechazos.Select(r => new RechazoPorMotivoDto(r.Motivo, (int)r.Cantidad)).ToList(), rendimiento);
    }

    private sealed class FilaTiempo
    {
        public int LatenciaMs { get; set; }
        public bool? Respaldo { get; set; }
    }

    private static string? Hora(TimeSpan? t) => t is null ? null : $"{t.Value.Hours:00}:{t.Value.Minutes:00}";

    private sealed class FilaResumen
    {
        public long LugaresActivos { get; set; }
        public long LugaresEnRevision { get; set; }
        public long Estudiantes { get; set; }
        public long ComunidadesHoy { get; set; }
        public long ConsultasRagSemana { get; set; }
        public long ReportesPendientes { get; set; }
    }

    private sealed class FilaLugarAdmin
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string Categoria { get; set; } = "";
        public string Estado { get; set; } = "";
        public int DuracionEstimadaMin { get; set; }
        public TimeSpan? HoraApertura { get; set; }
        public TimeSpan? HoraCierre { get; set; }
        public bool Validado { get; set; }
        public bool Recomendable { get; set; }
        public string? TipoLugar { get; set; }
        public long VecesRecomendado { get; set; }
        public long MeGusta { get; set; }
        public long NoMeSirve { get; set; }
    }

    private sealed class FilaCategoria
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
    }

    private sealed class FilaCampus
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public int RadioMaxM { get; set; }
    }

    private sealed class FilaLugarDetalle
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
        public string? Descripcion { get; set; }
        public int CategoriaId { get; set; }
        public string CategoriaNombre { get; set; } = "";
        public decimal Latitud { get; set; }
        public decimal Longitud { get; set; }
        public short DuracionEstimadaMin { get; set; }
        public TimeSpan? HoraApertura { get; set; }
        public TimeSpan? HoraCierre { get; set; }
        public TimeSpan? HoraApertura2 { get; set; }
        public TimeSpan? HoraCierre2 { get; set; }
        public short? MinAPieDesdeBloqueA { get; set; }
        public string Estado { get; set; } = "";
        public bool Validado { get; set; }
        public DateTime? FotoActualizadaEn { get; set; }

        public DatosLugar ADatos() => new(Nombre, Descripcion, CategoriaId, Latitud, Longitud, DuracionEstimadaMin,
            ALaHora(HoraApertura), ALaHora(HoraCierre), MinAPieDesdeBloqueA,
            HoraApertura2: ALaHora(HoraApertura2), HoraCierre2: ALaHora(HoraCierre2));

        private static TimeOnly? ALaHora(TimeSpan? hora) => hora is { } h ? TimeOnly.FromTimeSpan(h) : null;
    }

    private sealed class FilaReporte
    {
        public int Id { get; set; }
        public string Motivo { get; set; } = "";
        public string? Descripcion { get; set; }
        public string Estado { get; set; } = "";
        public string Objeto { get; set; } = "";
        public string Autor { get; set; } = "";
        public DateTime CreadoEn { get; set; }
        public int? UsuarioReportadoId { get; set; }
        public string? UsuarioReportadoNombre { get; set; }
        public string? ObjetoTipo { get; set; }
        public int? ObjetoId { get; set; }
        public string? Respuesta { get; set; }
        public DateTime? RevisadoEn { get; set; }
        public string? ObjetoEstado { get; set; }
    }

    private sealed class FilaEtiquetaLugar
    {
        public int LugarId { get; set; }
        public int Id { get; set; }
        public string Nombre { get; set; } = "";
    }

    private sealed class FilaRevision
    {
        public string Estado { get; set; } = "";
        public int UsuarioId { get; set; }
        public string Motivo { get; set; } = "";
    }

    private sealed class FilaConsultaRag
    {
        public long Id { get; set; }
        public long Conversacion { get; set; }
        public DateTime Fecha { get; set; }
        public string Usuario { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string? Entrada { get; set; }
        public string Estado { get; set; } = "";
        public string? MotivoRechazo { get; set; }
        public string? Modelo { get; set; }
        public int? LatenciaMs { get; set; }
        public long LugaresRecuperados { get; set; }
        public long Recomendados { get; set; }
    }

    private sealed class FilaMetricas
    {
        public long Total { get; set; }
        public decimal Ok { get; set; }
        public decimal SinResultados { get; set; }
        public decimal Rechazadas { get; set; }
        public decimal Errores { get; set; }
        public long? LatenciaPromedio { get; set; }
    }

    private sealed class FilaTop
    {
        public string Nombre { get; set; } = "";
        public string Categoria { get; set; } = "";
        public long Veces { get; set; }
        public decimal MeGusta { get; set; }
        public decimal NoMeSirve { get; set; }
    }

    private sealed class FilaRechazo
    {
        public string Motivo { get; set; } = "";
        public long Cantidad { get; set; }
    }

    private sealed class FilaVotos
    {
        public decimal MeGusta { get; set; }
        public decimal NoMeSirve { get; set; }
    }
}
