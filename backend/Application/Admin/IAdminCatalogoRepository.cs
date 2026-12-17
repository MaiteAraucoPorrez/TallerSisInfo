using Breaku.Domain.Rules;

namespace Breaku.Application.Admin;

public interface IAdminCatalogoRepository
{
    Task<CatalogoAdminDto> ListarAsync(CancellationToken ct = default);

    Task<bool> NombreZonaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default);

    Task<bool> NombreCategoriaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default);

    Task<int> CrearZonaAsync(DatosZona datos, int adminId, CancellationToken ct = default);

    Task<bool> EditarZonaAsync(int zonaId, DatosZona datos, int adminId, CancellationToken ct = default);

    Task<bool?> CambiarActivaZonaAsync(int zonaId, bool activa, int adminId, CancellationToken ct = default);

    Task<int> CrearCategoriaAsync(string nombre, int adminId, CancellationToken ct = default);

    Task<bool> EditarCategoriaAsync(int categoriaId, string nombre, int adminId, CancellationToken ct = default);

    Task<bool?> CambiarActivaCategoriaAsync(int categoriaId, bool activa, int adminId, CancellationToken ct = default);
}
