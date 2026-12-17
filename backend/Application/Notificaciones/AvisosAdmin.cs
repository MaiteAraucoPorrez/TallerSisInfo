using Breaku.Application.TiempoReal;
using Breaku.Domain;
using Microsoft.Extensions.Logging;

namespace Breaku.Application.Notificaciones;

public enum ObjetoAvisoAdmin { Reporte, Evento }

public interface IAvisosAdminRepository
{
    Task<IReadOnlyList<int>> AvisarAsync(string tipo, ObjetoAvisoAdmin objeto, int objetoId, string mensaje, CancellationToken ct = default);

    Task<IReadOnlyList<int>> CerrarAsync(string tipo, ObjetoAvisoAdmin objeto, int objetoId, CancellationToken ct = default);

    Task<CandidatoAlerta?> IntentosBloqueadosAsync(int usuarioId, DateTime desdeUtc, CancellationToken ct = default);

    Task<CandidatoAlerta?> CreadorReportadoAsync(int reporteId, CancellationToken ct = default);

    Task<IReadOnlyList<int>> AlertarAsync(string tipo, int usuarioObjetivoId, string mensaje, CancellationToken ct = default);

    Task<List<FilaAlerta>> ListarAlertasActivasAsync(CancellationToken ct = default);

    Task<IReadOnlyList<int>> ResolverAlertasAsync(int usuarioObjetivoId, CancellationToken ct = default);
}

public sealed record FilaAlerta(int UsuarioId, string Nombre, string Correo, bool Activo, string Tipo, string Mensaje, DateTime FechaUtc);

public sealed record AlertaDto(string Tipo, string Mensaje, DateTime Fecha);

public sealed record AlertaEstudianteDto(int UsuarioId, string Nombre, string Correo, bool Activo, DateTime Ultima, List<AlertaDto> Alertas);

public sealed record CandidatoAlerta(int UsuarioId, string Nombre, bool EsAdmin, int Cantidad, int? DesdeUltimaAdvertencia = null);

public interface IAvisosAdmin
{
    Task ReporteNuevoAsync(int reporteId, string motivo, string? descripcion, CancellationToken ct = default);
    Task ReporteRevisadoAsync(int reporteId, CancellationToken ct = default);
    Task EventoPorRevisarAsync(int eventoId, string titulo, string? motivo, CancellationToken ct = default);
    Task EventoRevisadoAsync(int eventoId, CancellationToken ct = default);

    Task IntentoBloqueadoAsync(int usuarioId, CancellationToken ct = default);

    Task ReportesAcumuladosAsync(int reporteId, CancellationToken ct = default);

    Task AlertasResueltasAsync(int usuarioId, CancellationToken ct = default);
}

public sealed class AvisosAdminService : IAvisosAdmin
{
    private readonly IAvisosAdminRepository _repo;
    private readonly ITiempoReal _tiempoReal;
    private readonly TimeProvider _reloj;
    private readonly ILogger<AvisosAdminService>? _logger;

    public AvisosAdminService(IAvisosAdminRepository repo, ITiempoReal tiempoReal) : this(repo, tiempoReal, TimeProvider.System) { }

    public AvisosAdminService(IAvisosAdminRepository repo, ITiempoReal tiempoReal, ILogger<AvisosAdminService> logger)
        : this(repo, tiempoReal, TimeProvider.System, logger) { }

    public AvisosAdminService(IAvisosAdminRepository repo, ITiempoReal tiempoReal, TimeProvider reloj,
        ILogger<AvisosAdminService>? logger = null)
    {
        _repo = repo;
        _tiempoReal = tiempoReal;
        _reloj = reloj;
        _logger = logger;
    }

    public Task IntentoBloqueadoAsync(int usuarioId, CancellationToken ct = default)
        => Seguro(async () =>
        {
            var desde = ReglasAlertasAdmin.InicioVentana(_reloj.GetUtcNow().UtcDateTime);
            var c = await _repo.IntentosBloqueadosAsync(usuarioId, desde, ct);
            if (c is null || !ReglasAlertasAdmin.AlertarPorIntentos(c.Cantidad, c.EsAdmin)) return [];
            return await _repo.AlertarAsync(Notificacion.TipoAlertaUsuarioSospechoso, c.UsuarioId,
                ReglasAlertasAdmin.MensajeSospechoso(c.Nombre, c.Cantidad, c.DesdeUltimaAdvertencia), ct);
        }, ct);

    public Task AlertasResueltasAsync(int usuarioId, CancellationToken ct = default)
        => Seguro(() => _repo.ResolverAlertasAsync(usuarioId, ct), ct);

    public Task ReportesAcumuladosAsync(int reporteId, CancellationToken ct = default)
        => Seguro(async () =>
        {
            var c = await _repo.CreadorReportadoAsync(reporteId, ct);
            if (c is null || !ReglasAlertasAdmin.AlertarPorReportes(c.Cantidad, c.EsAdmin)) return [];
            return await _repo.AlertarAsync(Notificacion.TipoAlertaReportesAcumulados, c.UsuarioId,
                ReglasAlertasAdmin.MensajeReportes(c.Nombre, c.Cantidad), ct);
        }, ct);

    public Task ReporteNuevoAsync(int reporteId, string motivo, string? descripcion, CancellationToken ct = default)
        => Seguro(() => _repo.AvisarAsync(Notificacion.TipoReporteNuevo, ObjetoAvisoAdmin.Reporte, reporteId,
            ReglasAvisosAdmin.MensajeReporteNuevo(motivo, descripcion), ct), ct);

    public Task ReporteRevisadoAsync(int reporteId, CancellationToken ct = default)
        => Seguro(() => _repo.CerrarAsync(Notificacion.TipoReporteNuevo, ObjetoAvisoAdmin.Reporte, reporteId, ct), ct);

    public Task EventoPorRevisarAsync(int eventoId, string titulo, string? motivo, CancellationToken ct = default)
        => Seguro(() => _repo.AvisarAsync(Notificacion.TipoEventoPorRevisar, ObjetoAvisoAdmin.Evento, eventoId,
            ReglasAvisosAdmin.MensajeEventoPorRevisar(titulo, motivo), ct), ct);

    public Task EventoRevisadoAsync(int eventoId, CancellationToken ct = default)
        => Seguro(() => _repo.CerrarAsync(Notificacion.TipoEventoPorRevisar, ObjetoAvisoAdmin.Evento, eventoId, ct), ct);

    private async Task Seguro(Func<Task<IReadOnlyList<int>>> accion, CancellationToken ct)
    {
        try
        {
            var admins = await accion();
            if (admins.Count > 0) await _tiempoReal.AvisosCambiaronAsync(admins, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "No se pudo guardar un aviso para los administradores.");
        }
    }
}

public sealed class AlertasAdminService
{
    private readonly IAvisosAdminRepository _repo;
    private readonly ITiempoReal _tiempoReal;

    public AlertasAdminService(IAvisosAdminRepository repo, ITiempoReal tiempoReal)
    {
        _repo = repo;
        _tiempoReal = tiempoReal;
    }

    public async Task<List<AlertaEstudianteDto>> ListarAsync(CancellationToken ct = default)
        => (await _repo.ListarAlertasActivasAsync(ct))
            .GroupBy(f => f.UsuarioId)
            .Select(g =>
            {
                var alertas = g.OrderByDescending(f => f.FechaUtc)
                    .Select(f => new AlertaDto(f.Tipo, f.Mensaje, DateTime.SpecifyKind(f.FechaUtc, DateTimeKind.Utc)))
                    .ToList();
                var p = g.First();
                return new AlertaEstudianteDto(p.UsuarioId, p.Nombre, p.Correo, p.Activo, alertas[0].Fecha, alertas);
            })
            .OrderByDescending(a => a.Ultima)
            .ToList();

    public async Task DescartarAsync(int usuarioId, CancellationToken ct = default)
    {
        var admins = await _repo.ResolverAlertasAsync(usuarioId, ct);
        if (admins.Count > 0) await _tiempoReal.AvisosCambiaronAsync(admins, ct);
    }
}

