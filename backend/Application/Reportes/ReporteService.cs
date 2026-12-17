using Breaku.Application.Horarios;
using Breaku.Application.Notificaciones;
using Breaku.Domain.Rules;

namespace Breaku.Application.Reportes;

public class ReporteService
{
    private readonly IReporteRepository _repo;
    private readonly IAvisosAdmin? _avisos;

    public ReporteService(IReporteRepository repo, IAvisosAdmin? avisos = null)
    {
        _repo = repo;
        _avisos = avisos;
    }

    public Task<List<LugarReportableDto>> ListarLugaresAsync(CancellationToken ct = default) => _repo.ListarLugaresAsync(ct);

    public Task<List<MiReporteDto>> ListarMiosAsync(int usuarioId, CancellationToken ct = default) => _repo.ListarMiosAsync(usuarioId, ct);

    public async Task<ReporteCreadoDto> CrearAsync(int usuarioId, NuevoReporteDto req, CancellationToken ct = default)
    {
        var error = ReglasReporte.ValidarNuevo(req.Motivo, req.LugarId, req.ComunidadId, req.EventoId, req.Descripcion);
        if (error is not null) throw new ReglaNegocioException("VALIDACION", error);

        var motivo = ReglasReporte.LeerMotivo(req.Motivo)!;
        var descripcion = ReglasSeguridadIa.Sanear(req.Descripcion!);

        if (ReglasReporte.ObjetoDelMotivo(motivo) is { } objeto)
        {
            var id = (objeto switch
            {
                ReglasReporte.ObjetoLugar => req.LugarId,
                ReglasReporte.ObjetoComunidad => req.ComunidadId,
                _ => req.EventoId
            })!.Value;

            if (!await _repo.ObjetoExisteAsync(objeto, id, ct))
                throw new ReglaNegocioException("NO_ENCONTRADO", objeto switch
                {
                    ReglasReporte.ObjetoLugar => ReglasReporte.MensajeLugarNoExiste,
                    ReglasReporte.ObjetoComunidad => ReglasReporte.MensajeComunidadNoExiste,
                    _ => ReglasReporte.MensajeEventoNoExiste
                });
            if (await _repo.TienePendienteSobreAsync(usuarioId, objeto, id, ct))
                throw new ReglaNegocioException("YA_REPORTADO", ReglasReporte.MensajeYaReportadoDe(objeto));
        }

        if (await _repo.ContarPendientesAsync(usuarioId, ct) >= ReglasReporte.MaximoPendientesPorEstudiante)
            throw new ReglaNegocioException("DEMASIADOS_PENDIENTES", ReglasReporte.MensajeDemasiados);

        var nuevo = await _repo.CrearAsync(usuarioId, motivo, req.LugarId, req.ComunidadId, req.EventoId, descripcion, ct);

        if (_avisos is not null)
        {
            await _avisos.ReporteNuevoAsync(nuevo, motivo, descripcion, ct);
            await _avisos.ReportesAcumuladosAsync(nuevo, ct);
        }
        return new ReporteCreadoDto(nuevo, ReglasReporte.Pendiente);
    }
}
