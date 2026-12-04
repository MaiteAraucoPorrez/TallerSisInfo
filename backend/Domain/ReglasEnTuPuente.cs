namespace Breaku.Domain;

/// <summary>
/// «Para ti» también muestra los eventos y las comunidades que caen dentro del puente elegido. El RAG solo conoce lugares
/// del catálogo: sin esto, «Quiero ir a una feria» o «Quiero jugar cartas» quedaban vacíos aunque hubiera un evento o un grupo
/// a esa hora.
/// </summary>
public static class ReglasEnTuPuente
{
    /// <summary>Menos de 15 min en común no alcanza para ir y volver: no se muestra.</summary>
    public const int MinutosMinimosEnComun = 15;

    /// <summary>Solo el puente de hoy: los eventos y las comunidades son de una fecha, los puentes se repiten cada semana.</summary>
    public static bool EsHoy(short diaSemanaPuente, DateTime ahoraLocal) => diaSemanaPuente == DiaSemana(ahoraLocal);

    /// <summary>1 = lunes … 6 = sábado, como el horario; el domingo es 7 (nunca hay clases ni puentes).</summary>
    public static int DiaSemana(DateTime fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    /// <summary>Minutos que se cruzan una actividad («HH:mm») y el puente. Con horas que no se pueden leer, 0.</summary>
    public static int MinutosEnComun(string inicio, string fin, TimeOnly puenteInicio, TimeOnly puenteFin)
    {
        if (!TimeOnly.TryParse(inicio, out var desde) || !TimeOnly.TryParse(fin, out var hasta) || hasta <= desde) return 0;
        var comienzo = desde > puenteInicio ? desde : puenteInicio;
        var termina = hasta < puenteFin ? hasta : puenteFin;
        return termina > comienzo ? (int)(termina - comienzo).TotalMinutes : 0;
    }

    public static bool CabeEnElPuente(string inicio, string fin, TimeOnly puenteInicio, TimeOnly puenteFin)
        => MinutosEnComun(inicio, fin, puenteInicio, puenteFin) >= MinutosMinimosEnComun;
}
