using Breaku.Domain.Rules;

namespace Breaku.Application.Admin;

/// <summary>HU39: catálogo de zonas y categorías que gestiona el administrador.</summary>
public interface IAdminCatalogoRepository
{
    /// <summary>Todas las zonas y categorías, activas y desactivadas, con cuántos lugares tiene cada una.</summary>
    Task<CatalogoAdminDto> ListarAsync(CancellationToken ct = default);

    /// <summary>true si otra zona (distinta de <paramref name="excluirId"/>) ya tiene ese nombre.</summary>
    Task<bool> NombreZonaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default);

    /// <summary>true si otra categoría (distinta de <paramref name="excluirId"/>) ya tiene ese nombre.</summary>
    Task<bool> NombreCategoriaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default);

    /// <summary>Crea la zona activa y deja el CREATE en historial_cambio. Devuelve el id.</summary>
    Task<int> CrearZonaAsync(DatosZona datos, int adminId, CancellationToken ct = default);

    /// <summary>Edita la zona y deja el antes y el después en historial_cambio. false si no existe.</summary>
    Task<bool> EditarZonaAsync(int zonaId, DatosZona datos, int adminId, CancellationToken ct = default);

    /// <summary>
    /// Activa o desactiva la zona; devuelve el estado anterior, o null si no existe. No deja desactivar la última activa
    /// (<c>ULTIMA_ZONA</c>).
    /// </summary>
    Task<bool?> CambiarActivaZonaAsync(int zonaId, bool activa, int adminId, CancellationToken ct = default);

    /// <summary>Crea la categoría activa y deja el CREATE en historial_cambio. Devuelve el id.</summary>
    Task<int> CrearCategoriaAsync(string nombre, int adminId, CancellationToken ct = default);

    /// <summary>Edita la categoría y deja el antes y el después en historial_cambio. false si no existe.</summary>
    Task<bool> EditarCategoriaAsync(int categoriaId, string nombre, int adminId, CancellationToken ct = default);

    /// <summary>Activa o desactiva la categoría; devuelve el estado anterior, o null si no existe.</summary>
    Task<bool?> CambiarActivaCategoriaAsync(int categoriaId, bool activa, int adminId, CancellationToken ct = default);
}
