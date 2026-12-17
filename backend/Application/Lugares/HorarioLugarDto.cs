using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Lugares;

public record HorarioLugarDto(string Apertura, string Cierre, string? CierraALas, string? AbreALas)
{
    public static HorarioLugarDto? Para(ReglasHorarioAtencion.Horario? horario, Puente puente)
        => horario is not { } h
            ? null
            : new HorarioLugarDto(Hora(h.Apertura)!, Hora(h.Cierre)!,
                Hora(ReglasHorarioAtencion.CierraDurante(h, puente.HoraFin)),
                Hora(ReglasHorarioAtencion.AbreDurante(h, puente.HoraInicio)));

    private static string? Hora(TimeOnly? hora) => hora?.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}
