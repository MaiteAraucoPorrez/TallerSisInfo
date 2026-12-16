namespace Breaku.Application.Admin;

/// <summary>HU39: una zona (campus) para crearla o editarla desde el panel.</summary>
/// <param name="Nombre" example="Campus UCB Cochabamba">De 1 a 80 caracteres; único.</param>
/// <param name="Latitud" example="-17.371672">Centro del campus.</param>
/// <param name="Longitud" example="-66.143916">Centro del campus.</param>
/// <param name="RadioMaxM" example="500">Radio de búsqueda, de 50 a 10000 metros.</param>
public record GuardarZonaDto(string? Nombre, decimal? Latitud, decimal? Longitud, int? RadioMaxM);

/// <summary>HU39: zona del catálogo para gestionarla (incluye las desactivadas).</summary>
/// <param name="Id" example="3">Identificador.</param>
/// <param name="Nombre" example="Campus UCB Cochabamba">Nombre único.</param>
/// <param name="Latitud" example="-17.371672">Centro del campus.</param>
/// <param name="Longitud" example="-66.143916">Centro del campus.</param>
/// <param name="RadioMaxM" example="500">Radio de búsqueda en metros.</param>
/// <param name="Activa" example="true">false si el admin la desactivó.</param>
/// <param name="Lugares" example="13">Lugares dentro de su radio, para avisar antes de desactivarla.</param>
public record ZonaAdminDto(int Id, string Nombre, decimal Latitud, decimal Longitud, int RadioMaxM, bool Activa, int Lugares);

/// <summary>HU39: categoría del catálogo para gestionarla (incluye las desactivadas).</summary>
/// <param name="Id" example="2">Identificador.</param>
/// <param name="Nombre" example="Estudio">Nombre único.</param>
/// <param name="Activa" example="true">false si el admin la desactivó.</param>
/// <param name="Lugares" example="4">Lugares que la usan, para avisar antes de desactivarla.</param>
public record CategoriaGestionDto(int Id, string Nombre, bool Activa, int Lugares);

/// <summary>HU39: catálogo completo para el panel de administración.</summary>
public record CatalogoAdminDto(List<ZonaAdminDto> Zonas, List<CategoriaGestionDto> Categorias);

/// <summary>HU39: categoría nueva para el catálogo.</summary>
/// <param name="Nombre" example="Voluntariado">De 1 a 50 caracteres; única.</param>
public record NuevaCategoriaDto(string? Nombre);

/// <summary>HU39: si una zona o categoría queda activa.</summary>
/// <param name="Activa" example="false">true para reactivar, false para desactivar.</param>
public record CambioActivaDto(bool? Activa);

/// <summary>HU39: identificador del elemento recién creado.</summary>
public record ItemCreadoDto(int Id);
