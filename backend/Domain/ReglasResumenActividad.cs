using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Breaku.Domain.Rules;

public static class ReglasResumenActividad
{
    public const string MensajeResumenDistinto = "Los datos no coinciden con el resumen que confirmaste. Revísalo y vuelve a confirmar.";
    public const string MensajeOtroDia = "Ese resumen es de otro día. Vuelve a escribir tu actividad.";

    private sealed record Json(
        [property: JsonPropertyName("actividad")] string? Actividad,
        [property: JsonPropertyName("horaInicio")] string? HoraInicio,
        [property: JsonPropertyName("duracionMin")] int? DuracionMin,
        [property: JsonPropertyName("maxParticipantes")] int? MaxParticipantes);

    public static string Serializar(DatosActividad datos)
        => JsonSerializer.Serialize(new Json(datos.Actividad, datos.HoraInicio?.ToString("HH:mm", CultureInfo.InvariantCulture),
            datos.DuracionMin, datos.MaxParticipantes));

    public static DatosActividad? Leer(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var j = JsonSerializer.Deserialize<Json>(json);
            return j is null ? null : new DatosActividad(j.Actividad, ReglasExtraccion.LeerHora(j.HoraInicio), j.DuracionMin, j.MaxParticipantes);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool Coinciden(DatosActividad resumen, DatosActividad pedido)
        => string.Equals(resumen.Actividad?.Trim(), pedido.Actividad?.Trim(), StringComparison.OrdinalIgnoreCase)
           && resumen.HoraInicio == pedido.HoraInicio
           && resumen.DuracionMin == pedido.DuracionMin
           && resumen.MaxParticipantes == pedido.MaxParticipantes;

    public static bool EsDeHoy(DateTime creadoUtc, DateTime ahoraUtc)
        => ReglasNotificacion.AHoraLocal(creadoUtc).Date == ReglasNotificacion.AHoraLocal(ahoraUtc).Date;
}
