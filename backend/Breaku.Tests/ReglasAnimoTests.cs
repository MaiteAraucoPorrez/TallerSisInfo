using Breaku.Domain;
using Xunit;

namespace Breaku.Tests;

public class ReglasAnimoTests
{
    [Theory]
    [InlineData("cansado", "cansado")]
    [InlineData("  Enfocado ", "enfocado")]
    [InlineData("ENERGÍA", "energia")]
    [InlineData("social", "social")]
    [InlineData("feliz", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Un_animo_se_normaliza_o_se_descarta(string? entrada, string? esperado)
        => Assert.Equal(esperado, ReglasAnimo.Normalizar(entrada));

    [Fact]
    public void Una_lista_se_normaliza_sin_repetidos_ni_vacios()
    {
        var (animos, error) = ReglasAnimo.Normalizar(["social", "", "Social", "cansado", " "]);

        Assert.Null(error);
        Assert.Equal(["social", "cansado"], animos);
    }

    [Fact]
    public void Sin_animos_la_lista_queda_vacia_y_sin_error()
    {
        var (deNulo, errorDeNulo) = ReglasAnimo.Normalizar((IEnumerable<string>?)null);
        var (deVacio, errorDeVacio) = ReglasAnimo.Normalizar(new List<string>());

        Assert.Empty(deNulo);
        Assert.Null(errorDeNulo);
        Assert.Empty(deVacio);
        Assert.Null(errorDeVacio);
    }

    [Fact]
    public void Un_animo_desconocido_en_la_lista_es_un_error()
    {
        var (animos, error) = ReglasAnimo.Normalizar(["social", "aburrido"]);

        Assert.Empty(animos);
        Assert.Equal(ReglasAnimo.MensajeInvalido, error);
    }
}
