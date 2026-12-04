using Breaku.Application.Comunidades;
using Breaku.Application.Eventos;
using Breaku.Application.Horarios;
using Breaku.Application.Puentes;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Recomendaciones;

/// <param name="EsHoy">Falso si el puente elegido es de otro día: los eventos y las comunidades son de hoy.</param>
public sealed record EnTuPuenteDto(bool EsHoy, List<EventoEnPuenteDto> Eventos, List<ComunidadDescubrirDto> Comunidades);

/// <summary>
/// Lo que pasa en el puente elegido, además de los lugares del RAG: eventos publicados (HU25) y comunidades abiertas (Descubrir).
/// No llama a la IA ni escribe nada; reutiliza los servicios de eventos y de Descubrir, que ya aplican sus reglas de
/// visibilidad (sede, matching, eventos publicados), y solo filtra por el puente.
/// </summary>
public sealed class EnTuPuenteService
{
    private readonly IPuenteRepository _puentes;
    private readonly EventosEnPuenteService _eventos;
    private readonly DescubrirComunidadesService _comunidades;
    private readonly TimeProvider _reloj;

    public EnTuPuenteService(IPuenteRepository puentes, EventosEnPuenteService eventos, DescubrirComunidadesService comunidades)
        : this(puentes, eventos, comunidades, TimeProvider.System) { }

    public EnTuPuenteService(IPuenteRepository puentes, EventosEnPuenteService eventos, DescubrirComunidadesService comunidades,
        TimeProvider reloj)
    {
        _puentes = puentes;
        _eventos = eventos;
        _comunidades = comunidades;
        _reloj = reloj;
    }

    public async Task<EnTuPuenteDto> ListarAsync(int usuarioId, int puenteId, CancellationToken ct = default)
    {
        var puente = (await _puentes.ListarPorUsuarioAsync(usuarioId, ct)).FirstOrDefault(p => p.Id == puenteId)
                     ?? throw new ReglaNegocioException("NO_ENCONTRADO", "El puente no existe.");

        var ahoraLocal = ReglasNotificacion.AHoraLocal(_reloj.GetUtcNow().UtcDateTime);
        if (!ReglasEnTuPuente.EsHoy(puente.DiaSemana, ahoraLocal)) return new EnTuPuenteDto(false, [], []);

        var eventos = (await _eventos.ListarAsync(usuarioId, ct))
            .Where(e => ReglasEnTuPuente.CabeEnElPuente(e.Inicio, e.Fin, puente.HoraInicio, puente.HoraFin))
            .ToList();

        var comunidades = (await _comunidades.ListarAsync(usuarioId, ct)).Comunidades
            .Where(c => c.MiEstado != "RECHAZADO")
            .Where(c => ReglasEnTuPuente.CabeEnElPuente(c.HoraInicio, c.HoraFin, puente.HoraInicio, puente.HoraFin))
            .ToList();

        return new EnTuPuenteDto(true, eventos, comunidades);
    }
}
