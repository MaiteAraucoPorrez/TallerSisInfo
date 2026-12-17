using Breaku.Application.Comunidades;
using Breaku.Application.Eventos;
using Breaku.Application.Horarios;
using Breaku.Application.Puentes;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Recomendaciones;

public sealed record EnTuPuenteDto(
    bool EsHoy,
    List<EventoEnPuenteDto> Eventos,
    List<ComunidadDescubrirDto> Comunidades,
    List<EventoEnPuenteDto> EventosFuera,
    List<ComunidadDescubrirDto> ComunidadesFuera)
{
    public EnTuPuenteDto(bool esHoy, List<EventoEnPuenteDto> eventos, List<ComunidadDescubrirDto> comunidades)
        : this(esHoy, eventos, comunidades, [], []) { }
}

public sealed class EnTuPuenteService
{
    private readonly IPuenteRepository _puentes;
    private readonly EventosEnPuenteService _eventos;
    private readonly DescubrirComunidadesService _comunidades;
    private readonly TimeProvider _reloj;
    private readonly EventoService? _eventosDeHoy;
    private readonly IEmparejadorTitulos? _emparejador;

    public EnTuPuenteService(IPuenteRepository puentes, EventosEnPuenteService eventos, DescubrirComunidadesService comunidades)
        : this(puentes, eventos, comunidades, TimeProvider.System) { }

    public EnTuPuenteService(IPuenteRepository puentes, EventosEnPuenteService eventos, DescubrirComunidadesService comunidades,
        TimeProvider reloj, EventoService? eventosDeHoy = null, IEmparejadorTitulos? emparejador = null)
    {
        _puentes = puentes;
        _eventos = eventos;
        _comunidades = comunidades;
        _reloj = reloj;
        _eventosDeHoy = eventosDeHoy;
        _emparejador = emparejador;
    }

    public async Task<EnTuPuenteDto> ListarAsync(
        int usuarioId, int puenteId, string? entrada = null, string? animo = null, CancellationToken ct = default)
    {
        var estadoAnimo = string.IsNullOrWhiteSpace(animo)
            ? null
            : ReglasAnimo.Normalizar(animo) ?? throw new ReglaNegocioException("VALIDACION", ReglasAnimo.MensajeInvalido);

        var puente = (await _puentes.ListarPorUsuarioAsync(usuarioId, ct)).FirstOrDefault(p => p.Id == puenteId)
                     ?? throw new ReglaNegocioException("NO_ENCONTRADO", "El puente no existe.");

        var ahoraLocal = ReglasNotificacion.AHoraLocal(_reloj.GetUtcNow().UtcDateTime);
        if (!ReglasEnTuPuente.EsHoy(puente.DiaSemana, ahoraLocal)) return new EnTuPuenteDto(false, [], []);

        var cabenEventos = (await _eventos.ListarAsync(usuarioId, ct))
            .Where(e => ReglasEnTuPuente.CabeEnElPuente(e.Inicio, e.Fin, puente.HoraInicio, puente.HoraFin))
            .ToList();

        var comunidadesDeHoy = (await _comunidades.ListarAsync(usuarioId, ct)).Comunidades
            .Where(c => c.MiEstado != "RECHAZADO")
            .ToList();
        var cabenComunidades = comunidadesDeHoy
            .Where(c => ReglasEnTuPuente.CabeEnElPuente(c.HoraInicio, c.HoraFin, puente.HoraInicio, puente.HoraFin))
            .ToList();

        if (string.IsNullOrWhiteSpace(entrada) && estadoAnimo is null) return new EnTuPuenteDto(true, cabenEventos, cabenComunidades);
        if (string.IsNullOrWhiteSpace(entrada))
        {
            var (sinLugar, fueraDelPuente) = await EventosDeHoyAsync(cabenEventos, puente.HoraInicio, puente.HoraFin, ct);
            return new EnTuPuenteDto(true,
                cabenEventos.Concat(sinLugar).Where(e => ConAnimo(e, estadoAnimo!)).ToList(),
                cabenComunidades,
                fueraDelPuente.Where(e => ConAnimo(e, estadoAnimo!)).ToList(),
                []);
        }

        var tema = LimpiarEntrada(entrada);
        if (tema is null) return new EnTuPuenteDto(true, [], [], [], []);

        var (eventosSinLugar, eventosFuera) = await EventosDeHoyAsync(cabenEventos, puente.HoraInicio, puente.HoraFin, ct);
        cabenEventos = cabenEventos.Concat(eventosSinLugar).ToList();
        var comunidadesFuera = comunidadesDeHoy.Where(c => cabenComunidades.All(a => a.Id != c.Id)).ToList();

        var candidatos = cabenEventos.Concat(eventosFuera).Select(e => new CandidatoTitulo($"E{e.Id}", "evento", Titulo(e.Titulo)))
            .Concat(cabenComunidades.Concat(comunidadesFuera).Select(c => new CandidatoTitulo($"C{c.Id}", "actividad", Titulo(c.Actividad))))
            .Where(c => c.Titulo.Length > 0 && !ReglasSeguridadIa.EsManipulacion(c.Titulo))
            .ToList();
        var elegidos = (await ElegirAsync(tema, candidatos, ct)).ToHashSet(StringComparer.Ordinal);

        return new EnTuPuenteDto(true,
            cabenEventos.Where(e => elegidos.Contains($"E{e.Id}")).ToList(),
            cabenComunidades.Where(c => elegidos.Contains($"C{c.Id}")).ToList(),
            eventosFuera.Where(e => elegidos.Contains($"E{e.Id}")).ToList(),
            comunidadesFuera.Where(c => elegidos.Contains($"C{c.Id}")).ToList());
    }

    private async Task<(List<EventoEnPuenteDto> Caben, List<EventoEnPuenteDto> Fuera)> EventosDeHoyAsync(
        List<EventoEnPuenteDto> cabenEnElPuente, TimeOnly puenteInicio, TimeOnly puenteFin, CancellationToken ct)
    {
        if (_eventosDeHoy is null) return ([], []);
        var hoy = await _eventosDeHoy.ListarPublicadosAsync("hoy", ct);
        var ahora = ReglasNotificacion.AHoraLocal(_reloj.GetUtcNow().UtcDateTime);
        var caben = new List<EventoEnPuenteDto>();
        var fuera = new List<EventoEnPuenteDto>();
        foreach (var e in hoy.Where(e => e.Inicio.Date == ahora.Date && cabenEnElPuente.All(c => c.Id != e.Id)))
        {
            var inicio = e.Inicio.ToString("HH:mm");
            var fin = e.Fin.ToString("HH:mm");
            var entra = ReglasEnTuPuente.CabeEnElPuente(inicio, fin, puenteInicio, puenteFin);
            var dto = new EventoEnPuenteDto(e.Id, e.Titulo, inicio, fin, e.Lugar, e.Asistencia, null,
                entra ? ReglasEnTuPuente.MensajeDentroDelPuente : ReglasEnTuPuente.MensajeFueraDelPuente, e.Animos);
            (entra ? caben : fuera).Add(dto);
        }

        return (caben, fuera);
    }

    private async Task<IReadOnlyList<string>> ElegirAsync(string tema, List<CandidatoTitulo> candidatos, CancellationToken ct)
    {
        if (candidatos.Count == 0) return [];
        var ids = candidatos.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        if (_emparejador is not null)
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(TimeSpan.FromMilliseconds(ReglasRendimiento.PresupuestoIaMs));
            try
            {
                return (await _emparejador.ElegirParecidosAsync(tema, candidatos, limite.Token))
                    .Where(ids.Contains)
                    .Take(PromptEmparejador.MaximoElegidos)
                    .ToList();
            }
            catch (Exception) when (!ct.IsCancellationRequested) { }
        }

        return candidatos.Where(c => ReglasEnTuPuente.TituloParecido(tema, c.Titulo)).Select(c => c.Id).ToList();
    }

    private static bool ConAnimo(EventoEnPuenteDto evento, string animo) => evento.Animos?.Contains(animo) == true;

    private static string? LimpiarEntrada(string? entrada)
    {
        if (string.IsNullOrWhiteSpace(entrada)) return null;
        var limpia = ReglasSeguridadIa.Sanear(entrada.Trim());
        if (limpia.Length == 0 || limpia.Length > ReglasRecomendacion.MaximoLargoEntrada) return null;
        return ReglasSeguridadIa.Evaluar(limpia) is null ? limpia : null;
    }

    private static string Titulo(string titulo)
    {
        var limpio = ReglasSeguridadIa.Sanear(titulo);
        return limpio.Length > ReglasEnTuPuente.MaximoLargoTitulo ? limpio[..ReglasEnTuPuente.MaximoLargoTitulo] : limpio;
    }
}
