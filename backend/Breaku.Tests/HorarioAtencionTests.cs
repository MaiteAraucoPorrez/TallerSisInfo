using Breaku.Application.Horarios;
using Breaku.Application.Lugares;
using Breaku.Application.Puentes;
using Breaku.Application.Recomendaciones;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Tests;

public class ReglasHorarioAtencionTests
{
    private static TimeOnly H(string hora) => TimeOnly.Parse(hora);

    private static ReglasHorarioAtencion.Horario? Horario(string abre, string cierra) => ReglasHorarioAtencion.Leer(H(abre), H(cierra));

    [Theory]
    [InlineData("08:00", "20:00", true)]
    [InlineData("07:00", "09:00", false)]
    [InlineData("13:00", "20:00", false)]
    [InlineData("07:00", "10:00", false)]
    [InlineData("12:00", "20:00", false)]
    [InlineData("08:00", "10:35", true)]
    [InlineData("08:00", "10:34", false)]
    [InlineData("11:25", "20:00", true)]
    [InlineData("11:26", "20:00", false)]
    [InlineData("10:30", "11:00", true)]
    public void Solo_alcanza_si_esta_abierto_lo_que_dura_la_actividad(string abre, string cierra, bool esperado)
        => Assert.Equal(esperado, ReglasHorarioAtencion.AlcanzaAIr(Horario(abre, cierra), H("10:00"), H("12:00"), 10, 30));

    [Fact]
    public void Sin_horario_no_se_descarta_y_no_es_lo_mismo_que_cerrado()
    {
        Assert.Null(ReglasHorarioAtencion.Leer(null, null));
        Assert.True(ReglasHorarioAtencion.AlcanzaAIr(null, H("10:00"), H("12:00"), 10, 30));
        Assert.Null(ReglasHorarioAtencion.CierraDurante(null, H("12:00")));
        Assert.Null(ReglasHorarioAtencion.AbreDurante(null, H("10:00")));
    }

    [Fact]
    public void Un_horario_a_medias_o_al_reves_cuenta_como_no_cargado()
    {
        Assert.Null(ReglasHorarioAtencion.Leer(H("08:00"), null));
        Assert.Null(ReglasHorarioAtencion.Leer(null, H("20:00")));
        Assert.Null(ReglasHorarioAtencion.Leer(H("20:00"), H("08:00")));
    }

    [Theory]
    [InlineData("11:30", "11:30")]
    [InlineData("12:00", null)]
    [InlineData("20:00", null)]
    public void Avisa_el_cierre_solo_si_es_antes_de_que_termine_el_puente(string cierra, string? esperado)
        => Assert.Equal(esperado, ReglasHorarioAtencion.CierraDurante(new(H("08:00"), H(cierra)), H("12:00"))?.ToString("HH:mm"));

    [Theory]
    [InlineData("10:30", "10:30")]
    [InlineData("10:00", null)]
    [InlineData("08:00", null)]
    public void Avisa_la_apertura_solo_si_es_despues_de_que_empiece_el_puente(string abre, string? esperado)
        => Assert.Equal(esperado, ReglasHorarioAtencion.AbreDurante(new(H(abre), H("20:00")), H("10:00"))?.ToString("HH:mm"));

    private static ReglasHorarioAtencion.Horario? DosTurnos() => ReglasHorarioAtencion.Leer(H("09:00"), H("12:00"), H("15:30"), H("20:30"));

    [Theory]
    [InlineData("09:30", "11:30", true)]
    [InlineData("12:00", "15:30", false)]
    [InlineData("11:45", "15:45", false)]
    [InlineData("13:00", "17:00", true)]
    [InlineData("17:00", "21:00", true)]
    [InlineData("11:00", "17:00", true)]
    [InlineData("20:15", "21:00", false)]
    public void Con_dos_turnos_alcanza_si_cabe_entero_en_alguno(string desde, string hasta, bool esperado)
        => Assert.Equal(esperado, ReglasHorarioAtencion.AlcanzaAIr(DosTurnos(), H(desde), H(hasta), 10, 30));

    [Theory]
    [InlineData("09:30", "11:30", null, null)]
    [InlineData("11:00", "14:00", null, "12:00")]
    [InlineData("13:00", "17:00", "15:30", null)]
    [InlineData("16:00", "21:00", null, "20:30")]
    [InlineData("11:50", "21:00", "15:30", "20:30")]
    public void Los_avisos_son_del_turno_al_que_alcanza_a_ir(string desde, string hasta, string? abre, string? cierra)
    {
        var puente = new Puente { HoraInicio = H(desde), HoraFin = H(hasta) };

        Assert.Equal(new HorarioLugarDto("09:00", "12:00", cierra, abre, "15:30", "20:30"), HorarioLugarDto.Para(DosTurnos(), puente, 10, 30));
    }

    [Fact]
    public void Un_segundo_turno_mal_cargado_no_cuenta()
    {
        Assert.Null(ReglasHorarioAtencion.Leer(H("09:00"), H("12:00"), H("15:30"), null)!.Value.Segundo);
        Assert.Null(ReglasHorarioAtencion.Leer(H("09:00"), H("12:00"), H("11:00"), H("20:30"))!.Value.Segundo);
        Assert.Null(ReglasHorarioAtencion.Leer(null, null, H("15:30"), H("20:30")));
    }
}

public class HorarioEnRecomendacionesTests
{
    private const int Abierto = 1, CierraAntes = 2, Cerrado = 3, SinHorario = 4, AbreDespues = 5;

    private sealed class Lugares(bool soloCerrado = false) : ILugarRepository
    {
        public Task<Zona?> ObtenerZonaDelUsuarioAsync(int usuarioId, CancellationToken ct = default)
            => Task.FromResult<Zona?>(new Zona { Id = 1, Nombre = "Campus", Latitud = -17.37m, Longitud = -66.16m, RadioMaxM = 500 });

        public Task<List<Lugar>> ListarActivosAsync(CancellationToken ct = default)
        {
            List<Lugar> todos =
            [
                Crear(Abierto, "Coffee Break", new(8, 0), new(21, 0)),
                Crear(CierraAntes, "911 Fast Food", new(10, 30), new(14, 0)),
                Crear(Cerrado, "Cairo Restaurante", new(18, 0), new(22, 30)),
                Crear(SinHorario, "Latte", null, null),
                Crear(AbreDespues, "PokeLab", new(13, 30), new(21, 0)),
            ];
            return Task.FromResult(soloCerrado ? todos.Where(l => l.Id == Cerrado).ToList() : todos);
        }

        private static Lugar Crear(int id, string nombre, TimeOnly? abre, TimeOnly? cierra) => new()
        {
            Id = id,
            Nombre = nombre,
            Categoria = new Categoria { Id = 1, Nombre = "Comida" },
            Latitud = -17.37m,
            Longitud = -66.16m,
            DuracionEstimadaMin = 20,
            Estado = "ACTIVO",
            HoraApertura = abre,
            HoraCierre = cierra,
        };

        public Task<Dictionary<int, (int MeGusta, int NoMeSirve)>> ContarVotosAsync(IReadOnlyCollection<int> lugarIds, CancellationToken ct = default)
            => Task.FromResult(new Dictionary<int, (int, int)>());

        public Task<Dictionary<int, List<int>>> ListarEtiquetasDeLugaresAsync(IReadOnlyCollection<int> lugarIds, CancellationToken ct = default)
            => Task.FromResult(new Dictionary<int, List<int>>());

        public Task<List<ReglasAfinidad.VotoLugar>> ListarVotosDelUsuarioAsync(int usuarioId, CancellationToken ct = default)
            => Task.FromResult(new List<ReglasAfinidad.VotoLugar>());

        public Task<Dictionary<int, string>> ListarNombresEtiquetasAsync(CancellationToken ct = default)
            => Task.FromResult(new Dictionary<int, string>());
    }

    private sealed class Puentes : IPuenteRepository
    {
        public Task<List<Puente>> ListarPorUsuarioAsync(int usuarioId, CancellationToken ct = default)
            => Task.FromResult(new List<Puente> { new() { Id = 1, UsuarioId = usuarioId, DiaSemana = 1, HoraInicio = new(13, 0), HoraFin = new(15, 0) } });

        public Task ReemplazarAsync(int usuarioId, IReadOnlyList<Puente> nuevos, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Asistente(params int[] ids) : IAsistenteIa
    {
        public PromptRag? Prompt { get; private set; }

        public Task<RespuestaAsistente> GenerarAsync(PromptRag prompt, CancellationToken ct = default)
        {
            Prompt = prompt;
            return Task.FromResult(new RespuestaAsistente("falso", "{}", ids.Select(id => new SugerenciaAsistente(id, "Va con lo que buscas.")).ToList()));
        }
    }

    private sealed class AsistenteCaido : IAsistenteIa
    {
        public Task<RespuestaAsistente> GenerarAsync(PromptRag prompt, CancellationToken ct = default) => throw new HttpRequestException("caído");
    }

    private sealed class Guardadas : IRecomendacionRepository
    {
        public LogAuditoriaRag? Log { get; private set; }

        public Task GuardarAsync(LogAuditoriaRag log, IReadOnlyList<Recomendacion> recomendaciones, CancellationToken ct = default)
        {
            Log = log;
            return Task.CompletedTask;
        }

        public Task<Recomendacion?> ObtenerDeUsuarioAsync(long id, int usuarioId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task GuardarFeedbackAsync(Recomendacion recomendacion, string feedback, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private static BusquedaLugaresService Busqueda(bool soloCerrado = false) => new(new Lugares(soloCerrado), new Puentes());

    [Fact]
    public async Task Un_lugar_cerrado_todo_el_puente_ni_siquiera_llega_a_la_ia()
    {
        var ia = new Asistente(Abierto, Cerrado);
        var guardadas = new Guardadas();

        var r = await new RecomendacionService(new Puentes(), Busqueda(), ia, guardadas).RecomendarAsync(1, new(1, null));

        Assert.DoesNotContain("Cairo Restaurante", ia.Prompt!.Usuario);
        Assert.Contains("911 Fast Food", ia.Prompt.Usuario);
        Assert.DoesNotContain(guardadas.Log!.LugaresRecuperados, l => l.LugarId == Cerrado);
        Assert.Equal([Abierto], r.Recomendaciones.Select(x => x.LugarId));
    }

    [Fact]
    public async Task Cada_recomendacion_trae_su_horario_y_sus_avisos()
    {
        async Task<HorarioLugarDto?> HorarioDe(int lugarId) =>
            Assert.Single((await new RecomendacionService(new Puentes(), Busqueda(), new Asistente(lugarId), new Guardadas())
                .RecomendarAsync(1, new(1, null))).Recomendaciones).Horario;

        Assert.Equal(new HorarioLugarDto("08:00", "21:00", null, null), await HorarioDe(Abierto));
        Assert.Equal(new HorarioLugarDto("10:30", "14:00", "14:00", null), await HorarioDe(CierraAntes));
        Assert.Equal(new HorarioLugarDto("13:30", "21:00", null, "13:30"), await HorarioDe(AbreDespues));
        Assert.Null(await HorarioDe(SinHorario));
    }

    [Fact]
    public async Task El_plan_b_sin_ia_tampoco_recomienda_lugares_cerrados_y_trae_el_horario()
    {
        var r = await new RecomendacionService(new Puentes(), Busqueda(), new AsistenteCaido(), new Guardadas()).RecomendarAsync(1, new(1, null));

        Assert.NotEmpty(r.Recomendaciones);
        Assert.DoesNotContain(r.Recomendaciones, x => x.LugarId == Cerrado);
        Assert.Equal("14:00", r.Recomendaciones.Single(x => x.LugarId == CierraAntes).Horario!.CierraALas);
    }

    [Fact]
    public async Task Si_todo_esta_cerrado_responde_sin_resultados_sin_llamar_a_la_ia()
    {
        var ia = new Asistente(Cerrado);

        var r = await new RecomendacionService(new Puentes(), Busqueda(soloCerrado: true), ia, new Guardadas()).RecomendarAsync(1, new(1, null));

        Assert.Equal(RecomendacionService.EstadoRespuestaSinResultados, r.Estado);
        Assert.Null(ia.Prompt);
    }

    [Fact]
    public async Task Los_lugares_viables_usan_el_mismo_filtro_y_traen_el_horario()
    {
        var r = await Busqueda().BuscarParaPuenteAsync(1, 1);

        Assert.Equal([Abierto, CierraAntes, SinHorario, AbreDespues], r.Lugares.Select(l => l.LugarId).Order());
        Assert.Equal("14:00", r.Lugares.Single(l => l.LugarId == CierraAntes).Horario!.CierraALas);
        Assert.Null(r.Lugares.Single(l => l.LugarId == SinHorario).Horario);
    }

    [Fact]
    public async Task Con_una_parte_del_puente_se_mira_el_horario_de_ese_rato()
    {
        var tarde = await Busqueda().BuscarParaPuenteAsync(1, 1, (new(14, 0), new(15, 0)));
        Assert.DoesNotContain(tarde.Lugares, l => l.LugarId == CierraAntes);
        Assert.Contains(tarde.Lugares, l => l.LugarId == AbreDespues && l.Horario!.AbreALas is null);
        Assert.Equal(60, tarde.MinutosDisponibles);

        var temprano = await Busqueda().BuscarParaPuenteAsync(1, 1, (new(12, 0), new(14, 0)));
        Assert.Null(temprano.Lugares.Single(l => l.LugarId == CierraAntes).Horario!.CierraALas);
        Assert.DoesNotContain(temprano.Lugares, l => l.LugarId == Cerrado);
        Assert.Equal(60, temprano.MinutosDisponibles);
    }

    [Fact]
    public async Task Un_rato_fuera_del_puente_se_rechaza()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Busqueda().BuscarParaPuenteAsync(1, 1, (new(16, 0), new(17, 0))));
        Assert.Equal("VALIDACION", ex.Codigo);
    }
}
