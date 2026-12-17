namespace Breaku.Application.Admin;

public record GuardarZonaDto(string? Nombre, decimal? Latitud, decimal? Longitud, int? RadioMaxM);

public record ZonaAdminDto(int Id, string Nombre, decimal Latitud, decimal Longitud, int RadioMaxM, bool Activa, int Lugares);

public record CategoriaGestionDto(int Id, string Nombre, bool Activa, int Lugares);

public record CatalogoAdminDto(List<ZonaAdminDto> Zonas, List<CategoriaGestionDto> Categorias);

public record NuevaCategoriaDto(string? Nombre);

public record CambioActivaDto(bool? Activa);

public record ItemCreadoDto(int Id);
