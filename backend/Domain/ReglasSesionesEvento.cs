namespace Breaku.Domain.Rules;

/// <summary>
/// HU34: reconoce las fechas de un mismo afiche («Sesión 2 de 3») para mostrarlas y revisarlas juntas. Al confirmar un afiche, la
/// app crea un evento por fecha, uno tras otro: las que comparten creador, título y momento de creación son del mismo afiche.
/// No hace falta guardar nada más en la base, y sirve también para los eventos que ya existían.
/// </summary>
public static class ReglasSesionesEvento
{
    /// <summary>Tiempo máximo entre la primera y la última fecha creada del mismo afiche (con margen por la foto y una red lenta).</summary>
    public static readonly TimeSpan VentanaDeCreacion = TimeSpan.FromMinutes(10);

    /// <summary>Tope de eventos que se revisan en un solo pedido (un afiche trae 5 fechas como máximo).</summary>
    public const int MaximoPorRevision = 20;

    public const string MensajeFaltanEventos = "Indica entre 1 y 20 eventos.";
    public const string MensajeDistintoAfiche = "Esos eventos no son del mismo afiche. Revísalos por separado.";

    /// <summary>Lo que hace falta de un evento para saber si es una fecha de un afiche con varias.</summary>
    public sealed record Candidato(int Id, int CreadorId, string Titulo, string Origen, DateTime InicioUtc, DateTime CreadoUtc);

    /// <param name="Numero">1 es la fecha más cercana.</param>
    /// <param name="Total">Cuántas fechas siguen en pie.</param>
    /// <param name="Grupo">El id más bajo del grupo: igual en todas sus fechas.</param>
    public readonly record struct Sesion(int Numero, int Total, int Grupo);

    /// <summary>La sesión de cada evento que es parte de un afiche con dos fechas o más. Los demás no aparecen.</summary>
    public static Dictionary<int, Sesion> Agrupar(IEnumerable<Candidato> eventos)
    {
        var sesiones = new Dictionary<int, Sesion>();
        // Los del formulario se cargan de a uno: no salen de un afiche. El admin no distingue origen (siempre ADMIN).
        var porTitulo = eventos
            .Where(e => e.Origen != Evento.OrigenFormulario)
            .GroupBy(e => (e.CreadorId, Titulo: ReglasEvento.NormalizarTexto(e.Titulo)));

        foreach (var mismos in porTitulo)
        {
            var tanda = new List<Candidato>();
            foreach (var evento in mismos.OrderBy(e => e.CreadoUtc).ThenBy(e => e.Id))
            {
                if (tanda.Count > 0 && evento.CreadoUtc - tanda[0].CreadoUtc > VentanaDeCreacion)
                {
                    Numerar(tanda, sesiones);
                    tanda = [];
                }
                tanda.Add(evento);
            }
            Numerar(tanda, sesiones);
        }
        return sesiones;
    }

    private static void Numerar(List<Candidato> tanda, Dictionary<int, Sesion> sesiones)
    {
        if (tanda.Count < 2) return;
        var grupo = tanda.Min(e => e.Id);
        var ordenadas = tanda.OrderBy(e => e.InicioUtc).ThenBy(e => e.Id).ToList();
        for (var i = 0; i < ordenadas.Count; i++)
            sesiones[ordenadas[i].Id] = new Sesion(i + 1, ordenadas.Count, grupo);
    }
}
