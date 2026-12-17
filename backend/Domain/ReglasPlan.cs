namespace Breaku.Domain.Rules;

public static class ReglasPlan
{
    public const short ParticipantesPlan = 2;

    public const int MinutosMinimosRestantes = 15;

    public const int MaximoMinutos = 240;

    public const int MaximoLargoActividad = 100;
    public const int MaximoLargoAviso = 200;

    public const string ErrorSinTramo = "SIN_TRAMO";
    public const string MensajeSinTramo = "Hoy ya no les queda un rato libre en común. Prueben otro día.";
    public const string ErrorLugarNoViable = "LUGAR_NO_VIABLE";
    public const string MensajeLugarNoViable = "Ese lugar no está entre las opciones para ese rato. Elige otro.";
    public const string ErrorFueraDelTramo = "FUERA_DEL_TRAMO";
    public const string MensajeFueraDelTramo = "Eso no cae en el rato libre que comparten hoy.";
    public const string ErrorYaInvitado = "YA_INVITADO";
    public const string MensajeYaInvitado = "Ya está invitado (o ya va) a esa comunidad.";
    public const string ErrorCompleta = "COMPLETA";
    public const string MensajeCompleta = "Esa comunidad ya está completa.";
    public const string ErrorCruce = "CRUCE";
    public const string MensajePrivada = "Es un plan con una conexión: para sumar a alguien, invítalo desde «Libres contigo».";

    public readonly record struct Tramo(int MiPuenteId, TimeOnly Inicio, TimeOnly Fin)
    {
        public int Minutos => (int)(Fin.ToTimeSpan() - Inicio.ToTimeSpan()).TotalMinutes;
    }

    public static List<Tramo> TramosDeHoy(IEnumerable<(int Id, ReglasMatching.Franja Franja)> misPuentes,
        IEnumerable<ReglasMatching.Franja> susPuentes, int diaHoy, TimeOnly ahora)
    {
        var suyos = susPuentes.Where(f => f.DiaSemana == diaHoy).ToList();
        var desde = RedondearArriba(ahora, 5);
        var tramos = new List<Tramo>();

        foreach (var (id, mia) in misPuentes.Where(p => p.Franja.DiaSemana == diaHoy))
        foreach (var suya in suyos)
        {
            if (ReglasMatching.Cruce(mia, suya) is not { } enComun) continue;
            var inicio = enComun.Inicio > desde ? enComun.Inicio : desde;
            if ((enComun.Fin.ToTimeSpan() - inicio.ToTimeSpan()).TotalMinutes < MinutosMinimosRestantes) continue;
            var tope = inicio.AddMinutes(MaximoMinutos);
            var fin = enComun.Fin < tope || tope < inicio ? enComun.Fin : tope;
            tramos.Add(new Tramo(id, inicio, fin));
        }

        return tramos
            .DistinctBy(t => (t.MiPuenteId, t.Inicio))
            .OrderBy(t => t.Inicio)
            .ThenBy(t => t.MiPuenteId)
            .ToList();
    }

    public static List<Tramo> QuitarOcupados(IEnumerable<Tramo> tramos, IReadOnlyCollection<(TimeOnly Inicio, TimeOnly Fin)> ocupados)
    {
        var libres = new List<Tramo>();
        foreach (var tramo in tramos)
        {
            var pedazos = new List<Tramo> { tramo };
            foreach (var (oIni, oFin) in ocupados.OrderBy(o => o.Inicio))
                pedazos = pedazos.SelectMany(p => Restar(p, oIni, oFin)).ToList();
            libres.AddRange(pedazos.Where(p => p.Minutos >= MinutosMinimosRestantes));
        }
        return libres.OrderBy(t => t.Inicio).ThenBy(t => t.MiPuenteId).ToList();
    }

    private static IEnumerable<Tramo> Restar(Tramo t, TimeOnly oIni, TimeOnly oFin)
    {
        if (oFin <= t.Inicio || oIni >= t.Fin) { yield return t; yield break; }
        if (oIni > t.Inicio) yield return t with { Fin = oIni };
        if (oFin < t.Fin) yield return t with { Inicio = oFin };
    }

    public static TimeOnly RedondearArriba(TimeOnly hora, int paso)
    {
        var minutos = hora.Hour * 60 + hora.Minute + (hora.Second > 0 || hora.Millisecond > 0 ? 1 : 0);
        var redondeado = (minutos + paso - 1) / paso * paso;
        return redondeado >= 24 * 60 ? new TimeOnly(23, 55) : new TimeOnly(redondeado / 60, redondeado % 60);
    }

    public static bool SeSuperpone(TimeOnly inicio, TimeOnly fin, Tramo tramo) => inicio < tramo.Fin && fin > tramo.Inicio;

    public static bool CaeEnAlgunTramo(TimeOnly inicio, TimeOnly fin, IEnumerable<Tramo> tramos)
        => tramos.Any(t => SeSuperpone(inicio, fin, t));

    public static Tramo? Elegir(IEnumerable<Tramo> tramos, int puenteId, TimeOnly? inicio, TimeOnly? fin)
        => tramos.Where(t => t.MiPuenteId == puenteId && (inicio is not { } i || fin is not { } f || SeSuperpone(i, f, t)))
            .Select(t => (Tramo?)t).FirstOrDefault();

    public static string ActividadDelPlan(string lugar) => Recortar($"Plan en {lugar.Trim()}", MaximoLargoActividad);

    public static string TextoOriginal(string nombreConexion) => $"Plan con {nombreConexion.Trim()} desde Libres contigo";

    public static string MensajePlan(string quien, string lugar, TimeOnly inicio, TimeOnly fin)
        => Aviso(l => $"{quien} te propone un plan: {l}, hoy de {Hora(inicio)} a {Hora(fin)}. ¿Vas?", lugar);

    public static string MensajeInvitacionComunidad(string quien, string actividad, TimeOnly inicio, TimeOnly fin)
        => Aviso(a => $"{quien} te invita a «{a}», hoy de {Hora(inicio)} a {Hora(fin)}.", actividad);

    public static string MensajeInvitacionEvento(string quien, string titulo, TimeOnly inicio, TimeOnly fin)
        => Aviso(t => $"{quien} te invita al evento «{t}», hoy de {Hora(inicio)} a {Hora(fin)}.", titulo);

    public static string MensajeCruce(string actividad) => $"A esa hora ya vas a «{actividad}».";

    private static string Hora(TimeOnly t) => t.ToString("HH:mm");

    private static string Aviso(Func<string, string> armar, string variable)
    {
        var mensaje = armar(variable);
        if (mensaje.Length <= MaximoLargoAviso) return mensaje;
        var sobra = mensaje.Length - MaximoLargoAviso + 1;
        return armar(variable[..Math.Max(1, variable.Length - sobra)].TrimEnd() + "…");
    }

    private static string Recortar(string texto, int maximo) => texto.Length <= maximo ? texto : texto[..(maximo - 1)].TrimEnd() + "…";
}
