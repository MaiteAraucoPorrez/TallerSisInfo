namespace Breaku.Domain.Rules;

public static class ReglasPuente
{
    public const string MensajeRatoFuera = "Ese rato no cae dentro del puente.";

    /// <summary>La parte del puente entre esas horas, o null si no se cruzan. No modifica el original.</summary>
    public static Puente? Recortar(Puente p, TimeOnly desde, TimeOnly hasta)
    {
        var inicio = desde > p.HoraInicio ? desde : p.HoraInicio;
        var fin = hasta < p.HoraFin ? hasta : p.HoraFin;
        return fin <= inicio
            ? null
            : new Puente { Id = p.Id, UsuarioId = p.UsuarioId, DiaSemana = p.DiaSemana, HoraInicio = inicio, HoraFin = fin, Tipo = p.Tipo };
    }

    public const int MinutosMinimos = 45;

    public static bool EsPuente(TimeOnly finClase, TimeOnly inicioSiguiente, int minutosMinimos = MinutosMinimos)
        => (inicioSiguiente.ToTimeSpan() - finClase.ToTimeSpan()).TotalMinutes >= minutosMinimos;

    public static bool QuedaTiempoDespuesDeClases(TimeOnly finUltimaClase)
        => EsPuente(finUltimaClase, ReglasHorario.FinMasTarde);
}