using Breaku.Domain.Rules;

namespace Breaku.Tests;

/// <summary>HU39: qué se puede guardar en el catálogo de zonas y categorías.</summary>
public class ReglasZonaCategoriaTests
{
    private static DatosZona Zona(string? nombre = "Campus UCB Cochabamba", decimal? lat = -17.371672m,
        decimal? lng = -66.143916m, int? radio = 500)
        => new(nombre ?? "", lat, lng, radio);

    [Fact]
    public void Una_zona_completa_es_valida() => Assert.Null(ReglasZonaCategoria.ValidarZona(Zona()));

    [Fact]
    public void El_nombre_de_la_zona_se_limpia_de_espacios_de_mas()
        => Assert.Equal("Campus UCB", ReglasZonaCategoria.LimpiarNombre("  Campus   UCB "));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void El_nombre_de_la_zona_es_obligatorio(string? nombre)
        => Assert.Equal(ReglasZonaCategoria.MensajeNombreZona, ReglasZonaCategoria.ValidarZona(Zona(nombre)));

    [Fact]
    public void Un_nombre_de_zona_de_mas_de_80_caracteres_no_se_acepta()
        => Assert.Equal(ReglasZonaCategoria.MensajeNombreZona, ReglasZonaCategoria.ValidarZona(Zona(new string('a', 81))));

    [Theory]
    [InlineData(-90.1, -66)]
    [InlineData(91, -66)]
    [InlineData(-17, -180.1)]
    [InlineData(-17, 180.1)]
    public void Unas_coordenadas_fuera_de_rango_no_se_aceptan(double lat, double lng)
        => Assert.Equal(ReglasZonaCategoria.MensajeUbicacion,
            ReglasZonaCategoria.ValidarZona(Zona(lat: (decimal)lat, lng: (decimal)lng)));

    [Fact]
    public void Sin_coordenadas_o_radio_no_se_acepta()
        => Assert.Equal(ReglasZonaCategoria.MensajeUbicacion, ReglasZonaCategoria.ValidarZona(Zona(lat: null)));

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    [InlineData(10001)]
    public void Un_radio_fuera_de_50_a_10000_metros_no_se_acepta(int radio)
        => Assert.Equal(ReglasZonaCategoria.MensajeRadio, ReglasZonaCategoria.ValidarZona(Zona(radio: radio)));

    [Theory]
    [InlineData(2, new[] { 2 }, true)]
    [InlineData(2, new[] { 1, 2 }, false)]
    [InlineData(2, new[] { 1 }, false)]
    public void No_se_puede_quedar_sin_ninguna_zona_activa(int zonaId, int[] activas, bool esUltima)
        => Assert.Equal(esUltima, ReglasZonaCategoria.EsUltimaActiva(zonaId, activas));

    [Fact]
    public void Una_categoria_valida_no_da_error() => Assert.Null(ReglasZonaCategoria.ValidarCategoria("Estudio"));

    [Fact]
    public void La_categoria_no_puede_estar_vacia_o_ser_muy_larga()
    {
        Assert.Equal(ReglasZonaCategoria.MensajeNombreCategoria, ReglasZonaCategoria.ValidarCategoria(""));
        Assert.Equal(ReglasZonaCategoria.MensajeNombreCategoria, ReglasZonaCategoria.ValidarCategoria(new string('a', 51)));
    }
}
