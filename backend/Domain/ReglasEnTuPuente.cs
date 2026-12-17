using Breaku.Domain.Rules;

namespace Breaku.Domain;

public static class ReglasEnTuPuente
{
    public const int MinutosMinimosEnComun = 15;

    public const string MensajeFueraDelPuente = "Fuera de tu tiempo libre";
    public const string MensajeDentroDelPuente = "Es de hoy y cae dentro de tu puente.";

    public const int MaximoLargoTitulo = 80;

    public static bool EsHoy(short diaSemanaPuente, DateTime ahoraLocal) => diaSemanaPuente == DiaSemana(ahoraLocal);

    public static int DiaSemana(DateTime fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    public static int MinutosEnComun(string inicio, string fin, TimeOnly puenteInicio, TimeOnly puenteFin)
    {
        if (!TimeOnly.TryParse(inicio, out var desde) || !TimeOnly.TryParse(fin, out var hasta) || hasta <= desde) return 0;
        var comienzo = desde > puenteInicio ? desde : puenteInicio;
        var termina = hasta < puenteFin ? hasta : puenteFin;
        return termina > comienzo ? (int)(termina - comienzo).TotalMinutes : 0;
    }

    public static bool CabeEnElPuente(string inicio, string fin, TimeOnly puenteInicio, TimeOnly puenteFin)
        => MinutosEnComun(inicio, fin, puenteInicio, puenteFin) >= MinutosMinimosEnComun;

    private static readonly HashSet<string> PalabrasVacias = new(StringComparer.Ordinal)
    {
        "quiero", "quisiera", "necesito", "busco", "ganas", "para", "algo", "hacer", "unos", "unas", "como", "pero", "tengo",
        "ahora", "ahorita", "favor", "hoy", "mis", "del", "los", "las", "con", "por", "que", "una", "uno", "sin", "mas"
    };

    private const int PrefijoMinimo = 5;

    public static bool TituloParecido(string entrada, string titulo)
    {
        var palabrasTitulo = Palabras(titulo);
        return Palabras(entrada).Any(p => palabrasTitulo.Any(t => MismaPalabra(p, t)));
    }

    private static List<string> Palabras(string texto)
        => ReglasSeguridadIa.Normalizar(texto)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p.Length >= 4 && !PalabrasVacias.Contains(p))
            .ToList();

    private static bool MismaPalabra(string a, string b)
    {
        if (a == b) return true;
        var largo = 0;
        while (largo < a.Length && largo < b.Length && a[largo] == b[largo]) largo++;
        return largo >= PrefijoMinimo;
    }
}
