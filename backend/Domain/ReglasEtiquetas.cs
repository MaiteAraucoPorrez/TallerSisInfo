using System.Text.RegularExpressions;

namespace Breaku.Domain.Rules;

public static class ReglasEtiquetas
{
    public const int LargoMaximoNombre = 50;

    public const string MensajeNombre = "El nombre de la etiqueta tiene que tener entre 1 y 50 caracteres.";
    public const string MensajeRepetida = "Ya existe una etiqueta con ese nombre.";
    public const string MensajeNoExiste = "Una de las etiquetas elegidas no existe en el catálogo.";
    public const string MensajeSinEtiqueta =
        "Elige al menos un tipo de actividad: sin eso el lugar no se puede activar ni recomendar.";

    public static string LimpiarNombre(string? nombre)
        => Regex.Replace(nombre ?? "", @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();

    public static string? ValidarNombre(string nombreLimpio)
        => nombreLimpio.Length is 0 or > LargoMaximoNombre ? MensajeNombre : null;

    public static List<int>? Normalizar(IEnumerable<int>? etiquetaIds) => etiquetaIds?.Distinct().Order().ToList();

    public static string? ValidarAsignacion(IReadOnlyCollection<int> etiquetaIds, IReadOnlyCollection<int> catalogo, bool quedaActivoYRecomendable)
    {
        if (etiquetaIds.Any(id => !catalogo.Contains(id))) return MensajeNoExiste;
        if (quedaActivoYRecomendable && etiquetaIds.Count == 0) return MensajeSinEtiqueta;
        return null;
    }

    public static bool PuedeActivarse(bool recomendable, int cantidadEtiquetas) => !recomendable || cantidadEtiquetas > 0;
}
