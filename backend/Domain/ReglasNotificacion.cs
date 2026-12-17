namespace Breaku.Domain.Rules;

public static class ReglasNotificacion
{
    public static readonly TimeSpan DesfaseBolivia = TimeSpan.FromHours(-4);

    public const int MinutosRestantesMinimos = 10;

    public static readonly TimeSpan Puntualidad = TimeSpan.FromMinutes(1);

    public static DateTime AHoraLocal(DateTime ahoraUtc) => ahoraUtc + DesfaseBolivia;

    public static int DiaSemana(DateOnly fecha) => (int)fecha.DayOfWeek;

    public static bool DebeAvisarse(TimeOnly inicioPuente, TimeOnly finPuente, TimeOnly ahora)
        => ahora >= inicioPuente && (finPuente - ahora).TotalMinutes >= MinutosRestantesMinimos;

    public static TimeOnly DesdeCuandoContar(TimeOnly inicioPuente, TimeOnly ahora)
        => ahora - inicioPuente < Puntualidad ? inicioPuente : new TimeOnly(ahora.Hour, ahora.Minute);

    public static int DuracionMinutos(TimeOnly inicio, TimeOnly fin) => (int)(fin - inicio).TotalMinutes;

    public static string Mensaje(TimeOnly inicio, TimeOnly fin)
        => $"¡Puente disponible! Tienes {FormatearDuracion(DuracionMinutos(inicio, fin))} libres, de {inicio:HH\\:mm} a {fin:HH\\:mm}.";

    public static string MensajeEnCurso(TimeOnly ahora, TimeOnly fin)
        => $"¡Estás en un puente! Te quedan {FormatearDuracion(DuracionMinutos(ahora, fin))} libres, hasta las {fin:HH\\:mm}.";

    public static string MensajeDespuesDeClases(TimeOnly inicio, TimeOnly fin)
        => $"¡Terminaste tus clases! Tienes {FormatearDuracion(DuracionMinutos(inicio, fin))} libres, hasta las {fin:HH\\:mm}.";

    private static string FormatearDuracion(int minutos)
    {
        var (horas, resto) = (minutos / 60, minutos % 60);
        if (horas == 0) return $"{resto} min";
        return resto == 0 ? $"{horas} h" : $"{horas} h {resto} min";
    }
}
