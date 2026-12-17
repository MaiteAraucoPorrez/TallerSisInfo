namespace Breaku.Domain;

public static class ReglasAnimo
{
    public static readonly IReadOnlyList<string> Valores = ["cansado", "enfocado", "energia", "social"];

    public const string MensajeInvalido = "El estado de ánimo no es válido. Elige entre cansado, enfocado, energía o social.";

    public static string? Normalizar(string? animo)
    {
        var limpio = animo?.Trim().ToLowerInvariant().Replace('í', 'i');
        return limpio is not null && Valores.Contains(limpio) ? limpio : null;
    }

    public static (List<string> Animos, string? Error) Normalizar(IEnumerable<string>? animos)
    {
        var resultado = new List<string>();
        foreach (var texto in animos ?? [])
        {
            if (string.IsNullOrWhiteSpace(texto)) continue;
            var animo = Normalizar(texto);
            if (animo is null) return ([], MensajeInvalido);
            if (!resultado.Contains(animo)) resultado.Add(animo);
        }

        return (resultado, null);
    }
}
