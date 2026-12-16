using System.Text.RegularExpressions;

namespace Breaku.Domain.Rules;

/// <summary>Datos de una zona (campus) que crea o edita el administrador.</summary>
/// <param name="Nombre">Nombre único del campus.</param>
/// <param name="Latitud">Centro del campus, entre -90 y 90.</param>
/// <param name="Longitud">Centro del campus, entre -180 y 180.</param>
/// <param name="RadioMaxM">Radio de búsqueda en metros.</param>
public sealed record DatosZona(string Nombre, decimal? Latitud, decimal? Longitud, int? RadioMaxM);

/// <summary>
/// HU39: reglas puras del catálogo que administra el admin. Una zona se desactiva en vez de borrarse (los estudiantes y el
/// historial la siguen referenciando); una categoría también, porque lugar.categoria_id no permite borrarla.
/// </summary>
public static class ReglasZonaCategoria
{
    public const int LargoMaximoZona = 80;    // zona.nombre es VARCHAR(80)
    public const int LargoMaximoCategoria = 50; // categoria.nombre es VARCHAR(50)
    public const int RadioMinimoM = 50;
    public const int RadioMaximoM = 10000;

    public const string MensajeNombreZona = "El nombre de la zona tiene que tener entre 1 y 80 caracteres.";
    public const string MensajeNombreCategoria = "El nombre de la categoría tiene que tener entre 1 y 50 caracteres.";
    public const string MensajeUbicacion = "Indica una latitud entre -90 y 90, una longitud entre -180 y 180 y su radio.";
    public const string MensajeRadio = "El radio tiene que ser de 50 a 10000 metros.";
    public const string MensajeZonaRepetida = "Ya existe una zona con ese nombre.";
    public const string MensajeCategoriaRepetida = "Ya existe una categoría con ese nombre.";

    public const string ErrorUltimaZona = "ULTIMA_ZONA";
    public const string MensajeUltimaZona =
        "Es la única zona activa: sin ella, ningún estudiante recibiría recomendaciones. Activa otra antes de desactivarla.";

    /// <summary>Si al desactivar esa zona no quedaría ninguna activa.</summary>
    public static bool EsUltimaActiva(int zonaId, IReadOnlyCollection<int> zonasActivas) => zonasActivas.All(id => id == zonaId);

    /// <summary>Sin espacios de más: «  Campus   UCB » → «Campus UCB».</summary>
    public static string LimpiarNombre(string? nombre)
        => Regex.Replace(nombre ?? "", @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();

    /// <summary>El primer problema de la zona, o <c>null</c> si se puede guardar.</summary>
    public static string? ValidarZona(DatosZona datos)
    {
        if (LimpiarNombre(datos.Nombre).Length is 0 or > LargoMaximoZona) return MensajeNombreZona;
        if (datos.Latitud is not decimal lat || datos.Longitud is not decimal lng || lat is < -90 or > 90 || lng is < -180 or > 180)
            return MensajeUbicacion;
        if (datos.RadioMaxM is not int radio || radio is < RadioMinimoM or > RadioMaximoM) return MensajeRadio;
        return null;
    }

    /// <summary>El primer problema de la categoría, o <c>null</c> si se puede guardar.</summary>
    public static string? ValidarCategoria(string nombreLimpio)
        => nombreLimpio.Length is 0 or > LargoMaximoCategoria ? MensajeNombreCategoria : null;
}
