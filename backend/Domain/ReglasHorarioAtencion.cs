namespace Breaku.Domain.Rules;

public static class ReglasHorarioAtencion
{
    public readonly record struct Turno(TimeOnly Apertura, TimeOnly Cierre);

    public readonly record struct Horario(Turno Primero, Turno? Segundo = null)
    {
        public IEnumerable<Turno> Turnos => Segundo is { } segundo ? [Primero, segundo] : [Primero];
    }

    public static Horario? Leer(TimeOnly? apertura, TimeOnly? cierre, TimeOnly? apertura2 = null, TimeOnly? cierre2 = null)
    {
        if (LeerTurno(apertura, cierre) is not { } primero) return null;
        var segundo = LeerTurno(apertura2, cierre2);
        return new Horario(primero, segundo is { } s && s.Apertura > primero.Cierre ? s : null);
    }

    public static bool AlcanzaAIr(Horario? horario, TimeOnly puenteInicio, TimeOnly puenteFin, int trasladoIdaVueltaMin, int duracionActividadMin)
        => horario is null || TurnoQueAlcanza(horario, puenteInicio, puenteFin, trasladoIdaVueltaMin, duracionActividadMin) is not null;

    public static Turno? TurnoQueAlcanza(Horario? horario, TimeOnly puenteInicio, TimeOnly puenteFin, int trasladoIdaVueltaMin, int duracionActividadMin)
    {
        if (horario is not { } h) return null;
        var ida = trasladoIdaVueltaMin / 2.0;
        foreach (var turno in h.Turnos)
        {
            var llega = Math.Max(Minutos(puenteInicio) + ida, Minutos(turno.Apertura));
            var seVa = Math.Min(Minutos(puenteFin) - ida, Minutos(turno.Cierre));
            if (seVa - llega >= duracionActividadMin) return turno;
        }
        return null;
    }

    public static TimeOnly? CierraDurante(Turno? turno, TimeOnly puenteFin)
        => turno is { } t && t.Cierre < puenteFin ? t.Cierre : null;

    public static TimeOnly? AbreDurante(Turno? turno, TimeOnly puenteInicio)
        => turno is { } t && t.Apertura > puenteInicio ? t.Apertura : null;

    private static Turno? LeerTurno(TimeOnly? apertura, TimeOnly? cierre)
        => apertura is { } abre && cierre is { } cierra && cierra > abre ? new Turno(abre, cierra) : null;

    private static double Minutos(TimeOnly hora) => hora.ToTimeSpan().TotalMinutes;
}
