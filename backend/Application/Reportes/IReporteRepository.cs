namespace Breaku.Application.Reportes;

public interface IReporteRepository
{
    Task<List<LugarReportableDto>> ListarLugaresAsync(CancellationToken ct = default);

    Task<bool> ObjetoExisteAsync(string objeto, int id, CancellationToken ct = default);

    Task<int> ContarPendientesAsync(int usuarioId, CancellationToken ct = default);

    Task<bool> TienePendienteSobreAsync(int usuarioId, string objeto, int id, CancellationToken ct = default);

    Task<int> CrearAsync(int usuarioId, string motivo, int? lugarId, int? comunidadId, int? eventoId, string descripcion,
        CancellationToken ct = default);

    Task<List<MiReporteDto>> ListarMiosAsync(int usuarioId, CancellationToken ct = default);
}
