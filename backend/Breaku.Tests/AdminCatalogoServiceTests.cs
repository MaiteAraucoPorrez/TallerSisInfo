using Breaku.Application.Admin;
using Breaku.Application.Horarios;
using Breaku.Domain.Rules;

namespace Breaku.Tests;

/// <summary>HU39: el servicio del catálogo valida antes de tocar la base y devuelve los códigos del contrato.</summary>
public class AdminCatalogoServiceTests
{
    private sealed class RepositorioFalso : IAdminCatalogoRepository
    {
        public Dictionary<int, string> Zonas { get; } = new() { [1] = "Campus UCB La Paz" };
        public Dictionary<int, string> Categorias { get; } = new() { [2] = "Comida" };
        public List<(string Accion, int Id, object Datos)> Llamadas { get; } = [];

        public Task<CatalogoAdminDto> ListarAsync(CancellationToken ct = default)
            => Task.FromResult(new CatalogoAdminDto(
                [new ZonaAdminDto(1, "Campus UCB La Paz", -16.52m, -68.11m, 800, true, 4)],
                [new CategoriaGestionDto(2, "Comida", true, 7)]));

        public Task<bool> NombreZonaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default)
            => Task.FromResult(Zonas.Any(z => z.Value == nombre && z.Key != excluirId));

        public Task<bool> NombreCategoriaEnUsoAsync(string nombre, int? excluirId, CancellationToken ct = default)
            => Task.FromResult(Categorias.Any(c => c.Value == nombre && c.Key != excluirId));

        public Task<int> CrearZonaAsync(DatosZona datos, int adminId, CancellationToken ct = default)
        {
            Llamadas.Add(("crear-zona", 0, datos));
            return Task.FromResult(99);
        }

        public Task<bool> EditarZonaAsync(int zonaId, DatosZona datos, int adminId, CancellationToken ct = default)
        {
            Llamadas.Add(("editar-zona", zonaId, datos));
            return Task.FromResult(true);
        }

        public Task<bool?> CambiarActivaZonaAsync(int zonaId, bool activa, int adminId, CancellationToken ct = default)
        {
            Llamadas.Add(("activa-zona", zonaId, activa));
            return Task.FromResult<bool?>(true);
        }

        public Task<int> CrearCategoriaAsync(string nombre, int adminId, CancellationToken ct = default)
        {
            Llamadas.Add(("crear-categoria", 0, nombre));
            return Task.FromResult(98);
        }

        public Task<bool> EditarCategoriaAsync(int categoriaId, string nombre, int adminId, CancellationToken ct = default)
        {
            Llamadas.Add(("editar-categoria", categoriaId, nombre));
            return Task.FromResult(true);
        }

        public Task<bool?> CambiarActivaCategoriaAsync(int categoriaId, bool activa, int adminId, CancellationToken ct = default)
        {
            Llamadas.Add(("activa-categoria", categoriaId, activa));
            return Task.FromResult<bool?>(true);
        }
    }

    private static GuardarZonaDto Zona(string? nombre = "Campus UCB Cochabamba")
        => new(nombre, -17.371672m, -66.143916m, 500);

    [Fact]
    public async Task Listar_devuelve_el_catalogo_con_activas_y_desactivadas()
    {
        var catalogo = await new AdminCatalogoService(new RepositorioFalso()).ListarAsync();
        Assert.Single(catalogo.Zonas);
        Assert.Single(catalogo.Categorias);
        Assert.Equal(4, catalogo.Zonas[0].Lugares);
        Assert.Equal(7, catalogo.Categorias[0].Lugares);
    }

    [Fact]
    public async Task Crear_una_zona_valida_guarda_el_nombre_limpio_y_devuelve_el_id()
    {
        var repo = new RepositorioFalso();
        var creada = await new AdminCatalogoService(repo).CrearZonaAsync(Zona("  Campus   UCB Cochabamba  "), 1);

        Assert.Equal(99, creada.Id);
        var datos = Assert.IsType<DatosZona>(Assert.Single(repo.Llamadas).Datos);
        Assert.Equal("Campus UCB Cochabamba", datos.Nombre);
        Assert.Equal(500, datos.RadioMaxM);
    }

    [Fact]
    public async Task Un_nombre_de_zona_que_ya_existe_no_llega_a_la_base()
    {
        var repo = new RepositorioFalso();
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => new AdminCatalogoService(repo).CrearZonaAsync(Zona("Campus UCB La Paz"), 1));

        Assert.Equal("NOMBRE_REPETIDO", ex.Codigo);
        Assert.Equal(ReglasZonaCategoria.MensajeZonaRepetida, ex.Message);
        Assert.Empty(repo.Llamadas);
    }

    [Fact]
    public async Task Unos_datos_de_zona_invalidos_no_llegan_a_la_base()
    {
        var repo = new RepositorioFalso();
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => new AdminCatalogoService(repo).CrearZonaAsync(new GuardarZonaDto("Campus", -91m, -66m, 500), 1));

        Assert.Equal("VALIDACION", ex.Codigo);
        Assert.Equal(ReglasZonaCategoria.MensajeUbicacion, ex.Message);
        Assert.Empty(repo.Llamadas);
    }

    [Fact]
    public async Task Editar_una_zona_con_el_mismo_nombre_que_ya_tiene_esta_permitido()
    {
        var repo = new RepositorioFalso();
        await new AdminCatalogoService(repo).EditarZonaAsync(1, Zona("Campus UCB La Paz"), 1);
        Assert.Equal("editar-zona", Assert.Single(repo.Llamadas).Accion);
    }

    [Fact]
    public async Task Cambiar_el_estado_de_una_zona_sin_el_campo_activa_es_validacion()
    {
        var repo = new RepositorioFalso();
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => new AdminCatalogoService(repo).CambiarActivaZonaAsync(1, new CambioActivaDto(null), 1));

        Assert.Equal("VALIDACION", ex.Codigo);
        Assert.Empty(repo.Llamadas);
    }

    [Fact]
    public async Task Desactivar_una_zona_envia_false_al_repositorio()
    {
        var repo = new RepositorioFalso();
        await new AdminCatalogoService(repo).CambiarActivaZonaAsync(1, new CambioActivaDto(false), 1);

        var llamada = Assert.Single(repo.Llamadas);
        Assert.Equal("activa-zona", llamada.Accion);
        Assert.Equal(false, llamada.Datos);
    }

    [Fact]
    public async Task Crear_una_categoria_repetida_responde_conflicto()
    {
        var repo = new RepositorioFalso();
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => new AdminCatalogoService(repo).CrearCategoriaAsync(new NuevaCategoriaDto("Comida"), 1));

        Assert.Equal("NOMBRE_REPETIDO", ex.Codigo);
        Assert.Empty(repo.Llamadas);
    }

    [Fact]
    public async Task Crear_una_categoria_valida_guarda_el_nombre_limpio()
    {
        var repo = new RepositorioFalso();
        var creada = await new AdminCatalogoService(repo).CrearCategoriaAsync(new NuevaCategoriaDto("  Voluntariado "), 1);

        Assert.Equal(98, creada.Id);
        Assert.Equal("Voluntariado", Assert.Single(repo.Llamadas).Datos);
    }

    [Fact]
    public async Task Editar_una_categoria_vacia_no_llega_a_la_base()
    {
        var repo = new RepositorioFalso();
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(
            () => new AdminCatalogoService(repo).EditarCategoriaAsync(2, new NuevaCategoriaDto("   "), 1));

        Assert.Equal("VALIDACION", ex.Codigo);
        Assert.Empty(repo.Llamadas);
    }

    [Fact]
    public async Task Desactivar_una_categoria_envia_false_al_repositorio()
    {
        var repo = new RepositorioFalso();
        await new AdminCatalogoService(repo).CambiarActivaCategoriaAsync(2, new CambioActivaDto(false), 1);

        var llamada = Assert.Single(repo.Llamadas);
        Assert.Equal("activa-categoria", llamada.Accion);
        Assert.Equal(false, llamada.Datos);
    }
}
