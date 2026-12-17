using Breaku.Domain.Rules;

namespace Breaku.Domain;

public static class ReglasAlertasAdmin
{
    public const int IntentosParaAlerta = 3;
    public static readonly TimeSpan Ventana = TimeSpan.FromHours(24);

    public const int ReportesParaAlerta = 3;

    public const string MotivoSugeridoSospechoso = "Intentos repetidos bloqueados por seguridad";
    public const string MotivoSugeridoReportes = "Reportes acumulados";

    private const int LargoMaximoNombre = 60;

    public static DateTime InicioVentana(DateTime ahoraUtc) => ahoraUtc - Ventana;

    public static bool AlertarPorIntentos(int intentosEnVentana, bool esAdmin)
        => !esAdmin && intentosEnVentana >= IntentosParaAlerta;

    public static bool AlertarPorReportes(int personasQueReportaron, bool esAdmin)
        => !esAdmin && personasQueReportaron >= ReportesParaAlerta;

    public static bool CuentaComoIntento(string? modelo, string modeloCorreccionManual)
        => modelo is null || modelo == modeloCorreccionManual;

    public static string MensajeSospechoso(string nombre, int intentos, int? desdeUltimaAdvertencia = null)
    {
        var base_ = $"{Nombre(nombre)} tuvo {intentos} intentos bloqueados por seguridad en las últimas 24 horas";
        return desdeUltimaAdvertencia switch
        {
            null => base_ + ".",
            1 => base_ + "; 1 desde su última advertencia.",
            var n => base_ + $"; {n} desde su última advertencia."
        };
    }

    public static string MensajeReportes(string nombre, int personas)
        => $"{Nombre(nombre)} acumula reportes pendientes de {personas} personas distintas sobre sus comunidades o eventos.";

    private static string Nombre(string nombre)
    {
        var limpio = string.IsNullOrWhiteSpace(nombre) ? "Un estudiante" : nombre.Trim();
        return limpio.Length <= LargoMaximoNombre ? limpio : limpio[..(LargoMaximoNombre - 1)].TrimEnd() + "…";
    }
}
