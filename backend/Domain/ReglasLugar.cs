using System.Text.RegularExpressions;

namespace Breaku.Domain.Rules;

public sealed record DatosLugar(
    string? Nombre,
    string? Descripcion,
    int? CategoriaId,
    decimal? Latitud,
    decimal? Longitud,
    int? DuracionEstimadaMin,
    TimeOnly? HoraApertura,
    TimeOnly? HoraCierre,
    int? MinAPieDesdeBloqueA,
    IReadOnlyList<int>? EtiquetaIds = null,
    TimeOnly? HoraApertura2 = null,
    TimeOnly? HoraCierre2 = null);

public readonly record struct CampusRef(string Nombre, decimal Latitud, decimal Longitud, int RadioMaxM);

public static class ReglasLugar
{
    public const int LargoMinimoNombre = 3;
    public const int LargoMaximoNombre = 100;
    public const int LargoMaximoDescripcion = 500;
    public const int DuracionMinima = 1;
    public const int DuracionMaxima = 240;
    public const int MinutosAPieMaximos = 60;

    public const string MensajeNombre = "El nombre tiene que tener entre 3 y 100 caracteres.";
    public const string MensajeDescripcion = "La descripción puede tener hasta 500 caracteres.";
    public const string MensajeCategoria = "Elige una categoría.";
    public const string MensajeUbicacion = "Indica la latitud y la longitud del lugar.";
    public const string MensajeFueraDelCampus = "El lugar tiene que estar dentro de un campus activo.";
    public const string MensajeDuracion = "La duración estimada tiene que ser de 1 a 240 minutos.";
    public const string MensajeHorario = "Indica la apertura y el cierre, y que cierre después de abrir (o deja los dos vacíos).";
    public const string MensajeSegundoTurno = "El segundo turno tiene que abrir después de que cierre el primero, y cerrar después de abrir.";
    public const string MensajeMinutosAPie = "Los minutos a pie tienen que ser de 0 a 60.";
    public const string MensajeNombreRepetido = "Ya hay un lugar con ese nombre.";
    public const string MensajeEnUso = "Este lugar ya se usó en recomendaciones, reportes o comunidades. Desactívalo en lugar de eliminarlo.";

    public static string LimpiarNombre(string? nombre)
        => Regex.Replace(nombre ?? "", @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();

    public static string? LimpiarDescripcion(string? descripcion)
        => string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();

    public static string? Validar(DatosLugar d, IReadOnlyCollection<CampusRef> campusActivos, bool exigirCampusActivo = true)
    {
        var nombre = LimpiarNombre(d.Nombre);
        if (nombre.Length is < LargoMinimoNombre or > LargoMaximoNombre) return MensajeNombre;
        if (LimpiarDescripcion(d.Descripcion)?.Length > LargoMaximoDescripcion) return MensajeDescripcion;
        if (d.CategoriaId is null or <= 0) return MensajeCategoria;

        if (d.Latitud is not decimal lat || d.Longitud is not decimal lng || lat is < -90 or > 90 || lng is < -180 or > 180)
            return MensajeUbicacion;
        if (exigirCampusActivo && !DentroDeAlgunCampus(lat, lng, campusActivos)) return MensajeFueraDelCampus;

        if (d.DuracionEstimadaMin is not int duracion || duracion is < DuracionMinima or > DuracionMaxima) return MensajeDuracion;
        if ((d.HoraApertura is null) != (d.HoraCierre is null)) return MensajeHorario;
        if (d.HoraApertura is { } abre && d.HoraCierre is { } cierra && cierra <= abre) return MensajeHorario;
        if ((d.HoraApertura2 is null) != (d.HoraCierre2 is null)) return MensajeSegundoTurno;
        if (d.HoraApertura2 is { } abre2 && d.HoraCierre2 is { } cierra2
            && (d.HoraCierre is not { } cierraPrimero || abre2 <= cierraPrimero || cierra2 <= abre2)) return MensajeSegundoTurno;
        if (d.MinAPieDesdeBloqueA is < 0 or > MinutosAPieMaximos) return MensajeMinutosAPie;
        return null;
    }

    public static bool DentroDeAlgunCampus(decimal latitud, decimal longitud, IEnumerable<CampusRef> campusActivos)
        => campusActivos.Any(c => ReglasBusquedaLugares.DistanciaMetros(c.Latitud, c.Longitud, latitud, longitud) <= c.RadioMaxM);
}
