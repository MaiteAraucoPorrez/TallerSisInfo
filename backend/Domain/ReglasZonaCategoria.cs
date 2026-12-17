using System.Text.RegularExpressions;

namespace Breaku.Domain.Rules;

public sealed record DatosZona(string Nombre, decimal? Latitud, decimal? Longitud, int? RadioMaxM);

public static class ReglasZonaCategoria
{
    public const int LargoMaximoZona = 80;
    public const int LargoMaximoCategoria = 50;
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

    public static bool EsUltimaActiva(int zonaId, IReadOnlyCollection<int> zonasActivas) => zonasActivas.All(id => id == zonaId);

    public static string LimpiarNombre(string? nombre)
        => Regex.Replace(nombre ?? "", @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();

    public static string? ValidarZona(DatosZona datos)
    {
        if (LimpiarNombre(datos.Nombre).Length is 0 or > LargoMaximoZona) return MensajeNombreZona;
        if (datos.Latitud is not decimal lat || datos.Longitud is not decimal lng || lat is < -90 or > 90 || lng is < -180 or > 180)
            return MensajeUbicacion;
        if (datos.RadioMaxM is not int radio || radio is < RadioMinimoM or > RadioMaximoM) return MensajeRadio;
        return null;
    }

    public static string? ValidarCategoria(string nombreLimpio)
        => nombreLimpio.Length is 0 or > LargoMaximoCategoria ? MensajeNombreCategoria : null;
}
