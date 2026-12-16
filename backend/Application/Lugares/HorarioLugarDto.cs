using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Lugares;

/// <summary>
/// HU36: el horario de atención de un lugar y lo que conviene avisar para el puente consultado. Horas <c>HH:mm</c> de Bolivia.
/// Donde aparece, <c>null</c> quiere decir que el lugar no tiene horario cargado («Horario no disponible»).
/// </summary>
/// <param name="Apertura" example="10:30">Igual para todos los días.</param>
/// <param name="Cierre" example="14:00">Igual para todos los días.</param>
/// <param name="CierraALas" example="14:00">Solo si cierra antes de que termine el puente.</param>
/// <param name="AbreALas" example="null">Solo si todavía está cerrado cuando empieza el puente.</param>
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
