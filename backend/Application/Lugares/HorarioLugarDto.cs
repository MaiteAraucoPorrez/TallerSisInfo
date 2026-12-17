using System.Globalization;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Lugares;

public record HorarioLugarDto(string Apertura, string Cierre, string? CierraALas, string? AbreALas, string? Apertura2 = null, string? Cierre2 = null)
{
    public static HorarioLugarDto? Para(ReglasHorarioAtencion.Horario? horario, Puente puente, int trasladoIdaVueltaMin, int duracionMin)
    {
        if (horario is not { } h) return null;
        var turno = ReglasHorarioAtencion.TurnoQueAlcanza(h, puente.HoraInicio, puente.HoraFin, trasladoIdaVueltaMin, duracionMin);
        return new HorarioLugarDto(Hora(h.Primero.Apertura)!, Hora(h.Primero.Cierre)!,
            Hora(ReglasHorarioAtencion.CierraDurante(turno, puente.HoraFin)),
            Hora(ReglasHorarioAtencion.AbreDurante(turno, puente.HoraInicio)),
            Hora(h.Segundo?.Apertura), Hora(h.Segundo?.Cierre));
    }

    private static string? Hora(TimeOnly? hora) => hora?.ToString("HH:mm", CultureInfo.InvariantCulture);
}
