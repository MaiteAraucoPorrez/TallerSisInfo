namespace Breaku.Domain.Rules;

/// <summary>
/// HU36: el horario de atención de un lugar frente al puente del estudiante. Todo va en hora de Bolivia: así se guardan tanto
/// <c>lugar.hora_apertura</c>/<c>hora_cierre</c> como <c>puente.hora_inicio</c>/<c>hora_fin</c> (columnas <c>TIME</c>, sin
/// fecha), por eso no hay nada que convertir desde UTC ni se usa el reloj del servidor.
/// </summary>
public static class ReglasHorarioAtencion
{
    /// <summary>El horario de un lugar, igual para todos los días.</summary>
    public readonly record struct Horario(TimeOnly Apertura, TimeOnly Cierre);

    /// <summary>Null = el lugar no tiene horario cargado, que no es lo mismo que estar cerrado.</summary>
    public static Horario? Leer(TimeOnly? apertura, TimeOnly? cierre)
        => apertura is { } abre && cierre is { } cierra && cierra > abre ? new Horario(abre, cierra) : null;

    /// <summary>
    /// Si el estudiante encuentra el lugar abierto el tiempo que dura la actividad, contando la caminata: llega después del
    /// trayecto de ida (o cuando abre) y termina antes de que cierre (o a tiempo para volver a clases). Un lugar cerrado
    /// durante todo el puente nunca alcanza; uno que cierra cinco minutos después de empezar el puente, tampoco. Sin horario
    /// cargado no se descarta.
    /// </summary>
    public static bool AlcanzaAIr(Horario? horario, TimeOnly puenteInicio, TimeOnly puenteFin, int trasladoIdaVueltaMin, int duracionActividadMin)
    {
        if (horario is not { } h) return true;
        var ida = trasladoIdaVueltaMin / 2.0;
        var llega = Math.Max(Minutos(puenteInicio) + ida, Minutos(h.Apertura));
        var seVa = Math.Min(Minutos(puenteFin) - ida, Minutos(h.Cierre));
        return seVa - llega >= duracionActividadMin;
    }

    /// <summary>La hora de cierre si cierra antes de que termine el puente («Cierra a las HH:mm»); si no, null.</summary>
    public static TimeOnly? CierraDurante(Horario? horario, TimeOnly puenteFin)
        => horario is { } h && h.Cierre < puenteFin ? h.Cierre : null;

    /// <summary>La hora de apertura si todavía está cerrado cuando empieza el puente («Abre a las HH:mm»); si no, null.</summary>
    public static TimeOnly? AbreDurante(Horario? horario, TimeOnly puenteInicio)
        => horario is { } h && h.Apertura > puenteInicio ? h.Apertura : null;

    private static double Minutos(TimeOnly hora) => hora.ToTimeSpan().TotalMinutes;
}
