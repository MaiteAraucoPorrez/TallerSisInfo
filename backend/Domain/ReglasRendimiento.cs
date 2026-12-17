namespace Breaku.Domain.Rules;

public static class ReglasRendimiento
{
    public const int ObjetivoRecomendacionMs = 3500;

    public const int PresupuestoIaMs = 2800;

    public const string ModeloRespaldo = "respaldo-sin-ia";

    public const int ConsultasIaPorMinuto = 10;
    public const string PoliticaIa = "ia";
    public const string CodigoDemasiadasConsultas = "DEMASIADAS_SOLICITUDES";
    public const string MensajeDemasiadasConsultas = "Hiciste muchas consultas seguidas. Espera un minuto y vuelve a intentarlo.";

    public const string MensajeRespaldo =
        "El asistente estaba muy solicitado, así que te mostramos las opciones más cercanas para tu puente.";

    private static readonly string[] Explicaciones =
    [
        "Es la opción más cercana: llegas rápido y te queda tiempo libre en tu puente.",
        "También queda cerca y alcanzas a ir y volver dentro de tu puente.",
        "Otra opción cercana que entra en tu tiempo libre."
    ];

    private static readonly string[] ExplicacionesPersonalizadas =
    [
        "Va con el tipo de lugares que más te gustan y entra en tu tiempo libre.",
        "También encaja con lo que sueles elegir y alcanzas a ir y volver dentro de tu puente.",
        "Otra opción que entra en tu tiempo libre."
    ];

    public sealed record Candidato(int LugarId, int TiempoTrasladoMin, int DistanciaM, int DuracionEstimadaMin, int Afinidad = 0);

    public static List<(int LugarId, string Explicacion)> Respaldo(IEnumerable<Candidato> candidatos, int minutosDisponibles,
        bool personalizado = false)
    {
        var textos = personalizado ? ExplicacionesPersonalizadas : Explicaciones;
        return candidatos
            .DistinctBy(c => c.LugarId)
            .OrderBy(c => EntraEnElPuente(c, minutosDisponibles) ? 0 : 1)
            .ThenByDescending(c => c.Afinidad)
            .ThenBy(c => c.TiempoTrasladoMin)
            .ThenBy(c => c.DistanciaM)
            .ThenBy(c => c.LugarId)
            .Take(ReglasRecomendacion.MaximoRecomendaciones)
            .Select((c, i) => (c.LugarId, textos[i]))
            .ToList();
    }

    public static bool EntraEnElPuente(Candidato c, int minutosDisponibles)
        => c.TiempoTrasladoMin * 2 + c.DuracionEstimadaMin <= minutosDisponibles;

    public static bool DentroDelObjetivo(int latenciaMs) => latenciaMs < ObjetivoRecomendacionMs;

    public static int? Percentil(IReadOnlyCollection<int> valores, double percentil)
    {
        if (valores.Count == 0) return null;
        var ordenados = valores.Order().ToArray();
        var indice = Math.Clamp((int)Math.Ceiling(ordenados.Length * percentil) - 1, 0, ordenados.Length - 1);
        return ordenados[indice];
    }
}
