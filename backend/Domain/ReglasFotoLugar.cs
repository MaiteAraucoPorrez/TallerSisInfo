namespace Breaku.Domain.Rules;

public static class ReglasFotoLugar
{
    public const int BytesMaximos = 2 * 1024 * 1024;

    public const string MensajeVacia = "Elige una foto para el lugar.";
    public const string MensajeGrande = "La foto no puede superar los 2 MB.";
    public const string MensajeTipo = "La foto tiene que ser JPG, PNG o WebP.";
    public const string MensajeSinFoto = "Este lugar no tiene foto.";

    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string Webp = "image/webp";

    public static string? TipoReal(ReadOnlySpan<byte> contenido)
    {
        if (contenido.Length >= 3 && contenido[0] == 0xFF && contenido[1] == 0xD8 && contenido[2] == 0xFF) return Jpeg;
        if (contenido.Length >= 8 && contenido[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return Png;
        if (contenido.Length >= 12 && contenido[..4].SequenceEqual("RIFF"u8) && contenido[8..12].SequenceEqual("WEBP"u8)) return Webp;
        return null;
    }

    public static (string? Tipo, string? Error) Validar(byte[]? contenido)
    {
        if (contenido is null || contenido.Length == 0) return (null, MensajeVacia);
        if (contenido.Length > BytesMaximos) return (null, MensajeGrande);
        var tipo = TipoReal(contenido);
        return tipo is null ? (null, MensajeTipo) : (tipo, null);
    }

    public static DateTime Version(DateTime ahoraUtc) => new(ahoraUtc.Ticks - ahoraUtc.Ticks % 10, DateTimeKind.Utc);

    public static string? Url(int lugarId, DateTime? actualizada)
        => actualizada is { } a ? $"/api/lugares/{lugarId}/foto?v={a.Ticks}" : null;
}
