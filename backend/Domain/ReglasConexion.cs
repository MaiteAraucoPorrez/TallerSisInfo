namespace Breaku.Domain.Rules;

public static class ReglasConexion
{
    public const string Pendiente = "PENDIENTE";
    public const string Aceptada = "ACEPTADA";
    public const string Rechazada = "RECHAZADA";

    public const int MaximoPendientesEnviados = 5;

    public const string ErrorYaExiste = "YA_EXISTE";
    public const string ErrorDemasiados = "DEMASIADOS_PENDIENTES";
    public const string ErrorNoCoinciden = "NO_COINCIDEN";
    public const string ErrorYaRespondida = "YA_RESPONDIDA";

    public const string MensajeDemasiados =
        "Ya tienes 5 saludos esperando respuesta. Espera a que te respondan antes de saludar a alguien más.";
    public const string MensajeNoCoinciden =
        "Ya no coinciden en ese puente: puede que alguno haya cambiado su horario o su test.";
    public const string MensajeYaRespondida = "Ya respondiste a este saludo.";

    private static readonly string[] Dias = ["", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];

    public static string Dia(int diaSemana) => diaSemana is >= 1 and <= 6 ? Dias[diaSemana] : "";

    public static string MensajeYaExiste(string estado, bool laEnvieYo) => (estado, laEnvieYo) switch
    {
        (Aceptada, _) => "Ya están conectados: busca su correo en «Tus conexiones».",
        (Pendiente, false) => "Esta persona ya te saludó: respóndele en «Te quieren conocer».",
        (Rechazada, false) => "Ya respondiste al saludo de esta persona.",
        _ => "Ya saludaste a esta persona.",
    };

    public static string MensajeSolicitada(string nombreCorto, int afinidad, int diaSemana, TimeOnly inicio, TimeOnly fin) =>
        Recortar($"{nombreCorto} ({afinidad} % de afinidad) quiere coincidir contigo el {Dia(diaSemana)} " +
                 $"de {inicio:HH\\:mm} a {fin:HH\\:mm}. Respóndele en Libres contigo.");

    public static string MensajeAceptada(string nombreCorto, int diaSemana, TimeOnly inicio, TimeOnly fin) =>
        Recortar($"{nombreCorto} aceptó tu saludo. Ya pueden ver su correo para verse el {Dia(diaSemana)} " +
                 $"de {inicio:HH\\:mm} a {fin:HH\\:mm}.");

    public static string? ErrorAlResponder(string estadoActual, bool soyDestinatario)
    {
        if (!soyDestinatario) return "NO_ENCONTRADO";
        return estadoActual == Pendiente ? null : ErrorYaRespondida;
    }

    private static string Recortar(string texto) => texto.Length <= 200 ? texto : texto[..199] + "…";
}
