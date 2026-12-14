using Breaku.Application.Horarios;
using Breaku.Domain.Rules;

namespace Breaku.Application.Admin;

/// <summary>
/// HU39: el administrador crea, edita y desactiva las zonas (campus) y las categorías del catálogo. Desactivar conserva
/// los lugares asociados: solo los saca de recomendaciones y de los formularios nuevos. Todo queda en el historial.
/// </summary>
public class AdminCatalogoService
{
    private readonly IAdminCatalogoRepository _repo;

    public AdminCatalogoService(IAdminCatalogoRepository repo) => _repo = repo;

    public Task<CatalogoAdminDto> ListarAsync(CancellationToken ct = default) => _repo.ListarAsync(ct);

    public async Task<ItemCreadoDto> CrearZonaAsync(GuardarZonaDto req, int adminId, CancellationToken ct = default)
    {
        var datos = ValidarZona(req);
        if (await _repo.NombreZonaEnUsoAsync(datos.Nombre, null, ct))
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeZonaRepetida);
        return new ItemCreadoDto(await _repo.CrearZonaAsync(datos, adminId, ct));
    }

    public async Task EditarZonaAsync(int zonaId, GuardarZonaDto req, int adminId, CancellationToken ct = default)
    {
        var datos = ValidarZona(req);
        if (await _repo.NombreZonaEnUsoAsync(datos.Nombre, zonaId, ct))
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeZonaRepetida);
        if (!await _repo.EditarZonaAsync(zonaId, datos, adminId, ct))
            throw new ReglaNegocioException("NO_ENCONTRADO", "La zona no existe.");
    }

    public async Task CambiarActivaZonaAsync(int zonaId, CambioActivaDto req, int adminId, CancellationToken ct = default)
    {
        if (req.Activa is not bool activa)
            throw new ReglaNegocioException("VALIDACION", "Indica si la zona queda activa.");
        if (await _repo.CambiarActivaZonaAsync(zonaId, activa, adminId, ct) is null)
            throw new ReglaNegocioException("NO_ENCONTRADO", "La zona no existe.");
    }

    public async Task<ItemCreadoDto> CrearCategoriaAsync(NuevaCategoriaDto req, int adminId, CancellationToken ct = default)
    {
        var nombre = ValidarCategoria(req);
        if (await _repo.NombreCategoriaEnUsoAsync(nombre, null, ct))
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeCategoriaRepetida);
        return new ItemCreadoDto(await _repo.CrearCategoriaAsync(nombre, adminId, ct));
    }

    public async Task EditarCategoriaAsync(int categoriaId, NuevaCategoriaDto req, int adminId, CancellationToken ct = default)
    {
        var nombre = ValidarCategoria(req);
        if (await _repo.NombreCategoriaEnUsoAsync(nombre, categoriaId, ct))
            throw new ReglaNegocioException("NOMBRE_REPETIDO", ReglasZonaCategoria.MensajeCategoriaRepetida);
        if (!await _repo.EditarCategoriaAsync(categoriaId, nombre, adminId, ct))
            throw new ReglaNegocioException("NO_ENCONTRADO", "La categoría no existe.");
    }

    public async Task CambiarActivaCategoriaAsync(int categoriaId, CambioActivaDto req, int adminId, CancellationToken ct = default)
    {
        if (req.Activa is not bool activa)
            throw new ReglaNegocioException("VALIDACION", "Indica si la categoría queda activa.");
        if (await _repo.CambiarActivaCategoriaAsync(categoriaId, activa, adminId, ct) is null)
            throw new ReglaNegocioException("NO_ENCONTRADO", "La categoría no existe.");
    }

    private static DatosZona ValidarZona(GuardarZonaDto req)
    {
        var datos = new DatosZona(ReglasZonaCategoria.LimpiarNombre(req.Nombre), req.Latitud, req.Longitud, req.RadioMaxM);
        if (ReglasZonaCategoria.ValidarZona(datos) is { } error) throw new ReglaNegocioException("VALIDACION", error);
        return datos;
    }

    private static string ValidarCategoria(NuevaCategoriaDto req)
    {
        var nombre = ReglasZonaCategoria.LimpiarNombre(req.Nombre);
        if (ReglasZonaCategoria.ValidarCategoria(nombre) is { } error) throw new ReglaNegocioException("VALIDACION", error);
        return nombre;
    }
}
