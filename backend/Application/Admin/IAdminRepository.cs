using Breaku.Domain.Rules;

namespace Breaku.Application.Admin;

public interface IAdminRepository
{
    Task<ResumenAdminDto> ResumenAsync(CancellationToken ct = default);
    Task<List<LugarAdminDto>> ListarLugaresAsync(CancellationToken ct = default);

    Task<string?> CambiarEstadoLugarAsync(int lugarId, string estado, int adminId, CancellationToken ct = default);

    Task<bool?> CambiarValidacionLugarAsync(int lugarId, bool validado, int adminId, CancellationToken ct = default);

    Task<List<CategoriaAdminDto>> ListarCategoriasAsync(CancellationToken ct = default);
    Task<List<CampusAdminDto>> ListarCampusActivosAsync(CancellationToken ct = default);
    Task<LugarDetalleAdminDto?> ObtenerLugarAsync(int lugarId, CancellationToken ct = default);

    Task<bool> NombreEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default);

    Task<int> CrearLugarAsync(DatosLugar datos, int adminId, CancellationToken ct = default);

    Task<bool> EditarLugarAsync(int lugarId, DatosLugar datos, int adminId, CancellationToken ct = default);

    Task<bool> LugarEnUsoAsync(int lugarId, CancellationToken ct = default);

    Task<bool> EliminarLugarAsync(int lugarId, int adminId, CancellationToken ct = default);

    Task<List<ReporteAdminDto>> ListarReportesAsync(CancellationToken ct = default);
    Task<RevisionReporte?> ResolverReporteAsync(int reporteId, string estado, string? respuesta, int adminId, CancellationToken ct = default);
    Task<List<TurnoConsultaRag>> ListarConsultasRagAsync(int limite, CancellationToken ct = default);
    Task<MetricasAdminDto> MetricasAsync(CancellationToken ct = default);
}
