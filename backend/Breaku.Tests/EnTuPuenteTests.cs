using Breaku.Application.Comunidades;
using Breaku.Application.Eventos;
using Breaku.Application.Horarios;
using Breaku.Application.Lugares;
using Breaku.Application.Puentes;
using Breaku.Application.Recomendaciones;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Tests;

/// <summary>«También en tu puente»: eventos y comunidades de hoy que caben en el puente elegido en «Para ti».</summary>
public sealed class EnTuPuenteTests
{
    private const int UsuarioId = 7;

    // Jueves 3 de diciembre de 2026, 17:00 en Bolivia (21:00 UTC).
    private static readonly DateTimeOffset Ahora = new(2026, 12, 3, 21, 0, 0, TimeSpan.Zero);
    private static readonly TimeOnly Desde = new(17, 30), Hasta = new(21, 0);

    // ---------- Reglas ----------

    [Theory]
    [InlineData("08:00", "19:00", 90)]  // la feria empezó antes del puente: cuenta desde las 17:30
    [InlineData("18:00", "19:00", 60)]  // entera dentro del puente
    [InlineData("20:30", "22:00", 30)]  // sigue después del puente: cuenta hasta las 21:00
    [InlineData("12:00", "13:00", 0)]   // antes del puente
    [InlineData("21:00", "22:00", 0)]   // empieza justo cuando termina el puente
    [InlineData("19:00", "18:00", 0)]   // horas al revés
    [InlineData("tarde", "19:00", 0)]   // hora ilegible
    public void Minutos_en_comun_con_el_puente(string inicio, string fin, int esperados)
        => Assert.Equal(esperados, ReglasEnTuPuente.MinutosEnComun(inicio, fin, Desde, Hasta));

    [Theory]
    [InlineData("20:45", "22:00", true)]   // 15 min: alcanza
    [InlineData("20:50", "22:00", false)]  // 10 min: no alcanza
    public void Hacen_falta_al_menos_15_minutos_en_comun(string inicio, string fin, bool cabe)
        => Assert.Equal(cabe, ReglasEnTuPuente.CabeEnElPuente(inicio, fin, Desde, Hasta));

    [Fact]
    public void Solo_cuenta_el_puente_de_hoy()
    {
        var jueves = new DateTime(2026, 12, 3, 17, 0, 0);
        Assert.True(ReglasEnTuPuente.EsHoy(4, jueves));
        Assert.False(ReglasEnTuPuente.EsHoy(1, jueves));
        Assert.Equal(7, ReglasEnTuPuente.DiaSemana(new DateTime(2026, 12, 6)));
    }

    // ---------- Servicio ----------

    [Fact]
    public async Task Junta_el_evento_y_la_comunidad_que_caen_en_el_puente_de_hoy()
    {
        var servicio = Servicio(
            [EventoHoy(1, "Feria de Ciencias de la Salud", 8, 0, 19, 0), EventoHoy(2, "Charla de la mañana", 9, 0, 10, 0)],
            [Comunidad(10, "jugar cartas", 18, 0, 19, 0, creador: UsuarioId), Comunidad(11, "almuerzo", 12, 0, 13, 0, creador: 3)]);

        var r = await servicio.ListarAsync(UsuarioId, 62);

        Assert.True(r.EsHoy);
        Assert.Equal("Feria de Ciencias de la Salud", Assert.Single(r.Eventos).Titulo);
        var c = Assert.Single(r.Comunidades);
        Assert.Equal("jugar cartas", c.Actividad);
        Assert.True(c.EsMia);
    }

    [Fact]
    public async Task No_muestra_una_comunidad_que_el_estudiante_ya_rechazo()
    {
        var servicio = Servicio([], [Comunidad(10, "vóley", 18, 0, 19, 0, creador: 3, miEstado: "RECHAZADO")]);

        var r = await servicio.ListarAsync(UsuarioId, 62);

        Assert.Empty(r.Comunidades);
    }

    [Fact]
    public async Task Un_puente_de_otro_dia_no_trae_nada_y_no_consulta_eventos_ni_comunidades()
    {
        var eventos = new EventosFalsos([EventoHoy(1, "Feria", 8, 0, 19, 0)]);
        var comunidades = new ComunidadesFalsas([Comunidad(10, "jugar cartas", 18, 0, 19, 0, creador: UsuarioId)]);
        var servicio = Servicio(eventos, comunidades, diaDelPuente: 1);

        var r = await servicio.ListarAsync(UsuarioId, 62);

        Assert.False(r.EsHoy);
        Assert.Empty(r.Eventos);
        Assert.Empty(r.Comunidades);
        Assert.Equal(0, eventos.VecesListado);
        Assert.Equal(0, comunidades.VecesListado);
    }

    [Fact]
    public async Task Un_puente_ajeno_o_inexistente_es_404()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => Servicio([], []).ListarAsync(UsuarioId, 999));
        Assert.Equal("NO_ENCONTRADO", ex.Codigo);
    }

    // ---------- Armado ----------

    private static EnTuPuenteService Servicio(List<EventoParaPuente> eventos, List<ComunidadActiva> comunidades)
        => Servicio(new EventosFalsos(eventos), new ComunidadesFalsas(comunidades));

    private static EnTuPuenteService Servicio(EventosFalsos eventos, ComunidadesFalsas comunidades, short diaDelPuente = 4)
    {
        var reloj = new RelojFijo(Ahora);
        var puentes = new PuentesFalsos(new Puente
        {
            Id = 62, UsuarioId = UsuarioId, DiaSemana = diaDelPuente, HoraInicio = Desde, HoraFin = Hasta,
            Tipo = Puente.TipoDespuesDeClases
        });
        return new EnTuPuenteService(puentes,
            new EventosEnPuenteService(eventos, new LugaresFalsos(), puentes, reloj),
            new DescubrirComunidadesService(comunidades, reloj),
            reloj);
    }

    private static DateTime Utc(int hora, int minuto) => new DateTimeOffset(2026, 12, 3, hora, minuto, 0, TimeSpan.FromHours(-4)).UtcDateTime;

    private static EventoParaPuente EventoHoy(int id, string titulo, int hIni, int mIni, int hFin, int mFin) => new(
        new Evento
        {
            Id = id, Titulo = titulo, LugarId = 5, Estado = Evento.EstadoPublicado, Asistencia = ReglasEvento.AsistenciaLibre, VisitaMin = 15, VisitaMax = 60,
            Inicio = Utc(hIni, mIni), Fin = Utc(hFin, mFin)
        },
        new Lugar { Id = 5, Nombre = "PB bloque A", Latitud = -17.37m, Longitud = -66.16m });

    private static ComunidadActiva Comunidad(int id, string actividad, int hIni, int mIni, int hFin, int mFin, int creador,
        string? miEstado = null)
        => new(id, creador, "Ana Pérez", actividad, Utc(hIni, mIni), Utc(hFin, mFin), 7, 1, true, miEstado);

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    private sealed class PuentesFalsos(params Puente[] puentes) : IPuenteRepository
    {
        public Task<List<Puente>> ListarPorUsuarioAsync(int usuarioId, CancellationToken ct = default) => Task.FromResult(puentes.ToList());
        public Task ReemplazarAsync(int usuarioId, IReadOnlyList<Puente> nuevos, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class ComunidadesFalsas(List<ComunidadActiva> filas) : IDescubrirComunidadesRepository
    {
        public int VecesListado { get; private set; }

        public Task<Usuario?> ObtenerUsuarioAsync(int usuarioId, CancellationToken ct = default) => Task.FromResult<Usuario?>(new Usuario
        {
            Id = UsuarioId, Nombre = "Estudiante Dev", Activo = true, VisibleMatching = true, ZonaActualId = 2,
            ZonaActual = new Zona { Id = 2, Nombre = "Campus UCB Cochabamba", Activa = true }
        });

        public Task<List<ComunidadActiva>> ListarActivasAsync(int usuarioId, int? deOtrosEnZona, DateTime ahoraUtc, DateTime hastaUtc,
            int maximo, CancellationToken ct = default)
        {
            VecesListado++;
            return Task.FromResult(filas);
        }

        public Task<bool> PuedeVerAsync(int usuarioId, int comunidadId, int? deOtrosEnZona, DateTime ahoraUtc, CancellationToken ct = default)
            => throw new NotSupportedException();
    }

    private sealed class LugaresFalsos : ILugarRepository
    {
        public Task<Zona?> ObtenerZonaDelUsuarioAsync(int usuarioId, CancellationToken ct = default) => Task.FromResult<Zona?>(new Zona
        {
            Id = 2, Nombre = "Campus", Latitud = -17.37m, Longitud = -66.16m, RadioMaxM = 2_000
        });

        public Task<List<Lugar>> ListarActivosAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Dictionary<int, (int MeGusta, int NoMeSirve)>> ContarVotosAsync(
            IReadOnlyCollection<int> lugarIds, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Dictionary<int, List<int>>> ListarEtiquetasDeLugaresAsync(
            IReadOnlyCollection<int> lugarIds, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<List<ReglasAfinidad.VotoLugar>> ListarVotosDelUsuarioAsync(int usuarioId, CancellationToken ct = default)
            => throw new NotSupportedException();
        public Task<Dictionary<int, string>> ListarNombresEtiquetasAsync(CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class EventosFalsos(List<EventoParaPuente> publicados) : IEventoRepository
    {
        public int VecesListado { get; private set; }

        public Task<List<EventoParaPuente>> ListarPublicadosHoyAsync(DateTime desdeUtc, DateTime hastaUtc, DateTime ahoraUtc,
            CancellationToken ct = default)
        {
            VecesListado++;
            return Task.FromResult(publicados);
        }

        public Task<List<Lugar>> ListarLugaresDisponiblesAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Lugar?> ObtenerLugarAsync(int lugarId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> CrearAsync(Evento evento, byte[]? imagen, string? tipoMime, bool aplicarLimiteDiario,
            DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<List<ReglasEvento.CandidatoDuplicado>> BuscarCandidatosDuplicadoAsync(
            DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<List<EventoListado>> ListarMiosAsync(int usuarioId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Evento?> ObtenerMioAsync(int eventoId, int usuarioId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task GuardarCambiosAsync(Evento evento, byte[]? imagen, string? tipoMime, bool quitarImagen = false,
            CancellationToken ct = default) => throw new NotSupportedException();
        public Task<FotoEvento?> ObtenerImagenAsync(int eventoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<List<EventoListado>> ListarPublicadosAsync(DateTime ahoraUtc, DateTime hastaUtc, CancellationToken ct = default)
            => throw new NotSupportedException();
        public Task<EventoListado?> ObtenerPublicadoAsync(int eventoId, DateTime ahoraUtc, CancellationToken ct = default)
            => throw new NotSupportedException();
        public Task<List<EventoListado>> ListarPendientesAsync(DateTime ahoraUtc, CancellationToken ct = default)
            => throw new NotSupportedException();
        public Task<List<EventoRechazado>> ListarRechazadosAsync(int maximo, CancellationToken ct = default)
            => throw new NotSupportedException();
        public Task<ResultadoModeracionEvento> ModerarAsync(ModeracionEvento moderacion, CancellationToken ct = default)
            => throw new NotSupportedException();
    }
}
