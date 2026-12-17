namespace Breaku.Domain.Rules;

public static class ReglasSesionesEvento
{
    public static readonly TimeSpan VentanaDeCreacion = TimeSpan.FromMinutes(10);

    public const int MaximoPorRevision = 20;

    public const string MensajeFaltanEventos = "Indica entre 1 y 20 eventos.";
    public const string MensajeDistintoAfiche = "Esos eventos no son del mismo afiche. Revísalos por separado.";

    public sealed record Candidato(int Id, int CreadorId, string Titulo, string Origen, DateTime InicioUtc, DateTime CreadoUtc);

    public readonly record struct Sesion(int Numero, int Total, int Grupo);

    public static Dictionary<int, Sesion> Agrupar(IEnumerable<Candidato> eventos)
    {
        var sesiones = new Dictionary<int, Sesion>();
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
