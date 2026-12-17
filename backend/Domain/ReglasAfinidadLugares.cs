namespace Breaku.Domain.Rules;

public static partial class ReglasAfinidad
{
    public const string MeGusta = "LIKE";
    public const string NoMeSirve = "DISLIKE";

    public const int PesoMeGusta = 1;
    public const int PesoNoMeSirve = -2;

    public const int DiasSinRepetirNoMeSirve = 30;

    public const int MinimoFeedbacks = 3;

    public const int MaximoEtiquetasEnResumen = 3;

    public sealed record VotoLugar(int LugarId, string Feedback, DateTime FechaUtc, IReadOnlyCollection<int> Etiquetas);

    public sealed record CandidatoAfinidad(int LugarId, string Nombre, int DistanciaM, IReadOnlyCollection<int> Etiquetas);

    public sealed record Perfil(bool Personaliza, IReadOnlyDictionary<int, int> PesosPorEtiqueta, IReadOnlySet<int> LugaresVetados)
    {
        public static readonly Perfil Vacio = new(false, new Dictionary<int, int>(), new HashSet<int>());
    }

    public static Perfil ArmarPerfil(IEnumerable<VotoLugar> votos, DateTime ahoraUtc)
    {
        var validos = votos.Where(v => v.Feedback is MeGusta or NoMeSirve).ToList();
        if (validos.Count < MinimoFeedbacks) return Perfil.Vacio;

        var pesos = new Dictionary<int, int>();
        foreach (var voto in validos)
            foreach (var etiqueta in voto.Etiquetas.Distinct())
                pesos[etiqueta] = pesos.GetValueOrDefault(etiqueta) + (voto.Feedback == MeGusta ? PesoMeGusta : PesoNoMeSirve);

        var desde = ahoraUtc.AddDays(-DiasSinRepetirNoMeSirve);
        var vetados = validos.Where(v => v.Feedback == NoMeSirve && v.FechaUtc >= desde).Select(v => v.LugarId).ToHashSet();

        return new Perfil(true, pesos, vetados);
    }

    public static int Puntaje(IReadOnlyCollection<int> etiquetasDelLugar, Perfil perfil)
        => perfil.Personaliza ? etiquetasDelLugar.Distinct().Sum(e => perfil.PesosPorEtiqueta.GetValueOrDefault(e)) : 0;

    public static List<T> Ordenar<T>(IEnumerable<T> candidatos, Func<T, CandidatoAfinidad> datos, Perfil perfil)
    {
        var lista = candidatos.Select(c => (Item: c, Datos: datos(c)));
        if (!perfil.Personaliza)
            return lista.OrderBy(x => x.Datos.DistanciaM).ThenBy(x => x.Datos.Nombre).Select(x => x.Item).ToList();

        return lista
            .Where(x => !perfil.LugaresVetados.Contains(x.Datos.LugarId))
            .OrderByDescending(x => Puntaje(x.Datos.Etiquetas, perfil))
            .ThenBy(x => x.Datos.DistanciaM)
            .ThenBy(x => x.Datos.Nombre, StringComparer.Ordinal)
            .ThenBy(x => x.Datos.LugarId)
            .Select(x => x.Item)
            .ToList();
    }

    public sealed record ResumenPreferencias(IReadOnlyList<string> LeGustan, IReadOnlyList<string> PrefiereEvitar);

    public static ResumenPreferencias? Resumir(Perfil perfil, IReadOnlyDictionary<int, string> nombresEtiquetas)
    {
        if (!perfil.Personaliza) return null;

        List<string> Nombres(IEnumerable<KeyValuePair<int, int>> pesos) => pesos
            .Where(p => nombresEtiquetas.ContainsKey(p.Key))
            .Select(p => (Nombre: nombresEtiquetas[p.Key], Peso: Math.Abs(p.Value)))
            .OrderByDescending(p => p.Peso).ThenBy(p => p.Nombre, StringComparer.Ordinal)
            .Take(MaximoEtiquetasEnResumen)
            .Select(p => p.Nombre)
            .ToList();

        var gustan = Nombres(perfil.PesosPorEtiqueta.Where(p => p.Value > 0));
        var evitar = Nombres(perfil.PesosPorEtiqueta.Where(p => p.Value < 0));
        return gustan.Count == 0 && evitar.Count == 0 ? null : new ResumenPreferencias(gustan, evitar);
    }
}
