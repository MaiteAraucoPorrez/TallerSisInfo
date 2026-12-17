namespace Breaku.Domain.Rules;

public static class ReglasHorarioAtencion
{
    public readonly record struct Horario(TimeOnly Apertura, TimeOnly Cierre);

    public static Horario? Leer(TimeOnly? apertura, TimeOnly? cierre)
        => apertura is { } abre && cierre is { } cierra && cierra > abre ? new Horario(abre, cierra) : null;

    public static bool AlcanzaAIr(Horario? horario, TimeOnly puenteInicio, TimeOnly puenteFin, int trasladoIdaVueltaMin, int duracionActividadMin)
    {
        if (horario is not { } h) return true;
        var ida = trasladoIdaVueltaMin / 2.0;
        var llega = Math.Max(Minutos(puenteInicio) + ida, Minutos(h.Apertura));
        var seVa = Math.Min(Minutos(puenteFin) - ida, Minutos(h.Cierre));
        return seVa - llega >= duracionActividadMin;
    }

    public static TimeOnly? CierraDurante(Horario? horario, TimeOnly puenteFin)
        => horario is { } h && h.Cierre < puenteFin ? h.Cierre : null;

    public static TimeOnly? AbreDurante(Horario? horario, TimeOnly puenteInicio)
        => horario is { } h && h.Apertura > puenteInicio ? h.Apertura : null;

    private static double Minutos(TimeOnly hora) => hora.ToTimeSpan().TotalMinutes;
}
