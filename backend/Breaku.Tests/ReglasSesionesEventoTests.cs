using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Tests;

/// <summary>HU34: qué eventos son fechas de un mismo afiche.</summary>
public class ReglasSesionesEventoTests
{
    private static readonly DateTime Base = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    private static ReglasSesionesEvento.Candidato E(int id, int dia, double minutos = 0, int creador = 1, string titulo = "Ciclo ODS",
        string origen = Evento.OrigenFlyer)
        => new(id, creador, titulo, origen, Base.AddDays(dia), Base.AddMinutes(minutos));

    [Fact]
    public void Se_numeran_por_fecha_aunque_se_hayan_creado_en_otro_orden()
    {
        var s = ReglasSesionesEvento.Agrupar([E(10, 5), E(11, 1, 0.1), E(12, 3, 0.2)]);
        Assert.Equal(new(3, 3, 10), s[10]);
        Assert.Equal(new(1, 3, 10), s[11]);
        Assert.Equal(new(2, 3, 10), s[12]);
    }

    [Fact]
    public void Un_evento_suelto_no_tiene_sesion() => Assert.Empty(ReglasSesionesEvento.Agrupar([E(1, 1)]));

    [Fact]
    public void Otro_creador_otro_titulo_o_el_formulario_no_se_agrupan()
        => Assert.Empty(ReglasSesionesEvento.Agrupar(
            [E(1, 1), E(2, 2, creador: 2), E(3, 3, titulo: "Feria"), E(4, 4, origen: Evento.OrigenFormulario)]));

    [Fact]
    public void Tildes_mayusculas_y_espacios_del_titulo_no_separan()
        => Assert.Equal(2, ReglasSesionesEvento.Agrupar([E(1, 1, titulo: "Música en el patio"), E(2, 2, titulo: " MUSICA  en el patio")]).Count);

    [Fact]
    public void El_mismo_afiche_subido_otro_dia_es_otro_grupo()
    {
        var s = ReglasSesionesEvento.Agrupar([E(1, 1), E(2, 2, 10), E(3, 3, 10.1), E(4, 4, 11)]);
        Assert.Equal((2, 1), (s[2].Total, s[2].Grupo));
        Assert.Equal((2, 3), (s[4].Total, s[4].Grupo));
    }

    [Fact]
    public void Los_del_admin_tambien_se_agrupan()
        => Assert.Equal(2, ReglasSesionesEvento.Agrupar([E(1, 1, origen: Evento.OrigenAdmin), E(2, 2, origen: Evento.OrigenAdmin)]).Count);
}
