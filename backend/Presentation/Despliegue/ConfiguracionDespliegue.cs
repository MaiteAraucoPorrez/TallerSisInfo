namespace Breaku.Presentation.Despliegue;

public static class ConfiguracionDespliegue
{
    public static string[] Origenes(string? valor) =>
        (valor ?? string.Empty)
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(o => o.TrimEnd('/'))
            .Where(o => o.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static bool DetrasDeProxy(string? render, string? detrasDeProxy) =>
        EsVerdadero(render) || EsVerdadero(detrasDeProxy);

    private static bool EsVerdadero(string? valor) =>
        string.Equals(valor?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
}
