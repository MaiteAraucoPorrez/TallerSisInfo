
namespace Breaku.Domain.Rules;

public static class ReglasReporte
{
    public const string Pendiente = "PENDIENTE";
    public const string Resuelto = "RESUELTO";
    public const string Descartado = "DESCARTADO";

    public const string MensajeDecisionInvalida = "El estado tiene que ser RESUELTO o DESCARTADO.";
    public const string MensajeNoExiste = "El reporte no existe.";
    public const string MensajeYaRevisado = "Este reporte ya fue revisado.";

    public static string? LeerDecision(string? estado)
    {
        var limpio = estado?.Trim().ToUpperInvariant();
        return limpio is Resuelto or Descartado ? limpio : null;
    }

    public static bool SePuedeRevisar(string estadoActual) => estadoActual == Pendiente;

    public const string MotivoErrorApp = "ERROR_APP";
    public const string MotivoSugerencia = "SUGERENCIA";
    public const string MotivoLugarIncorrecto = "LUGAR_INCORRECTO";
    public const string MotivoComunidadInapropiada = "COMUNIDAD_INAPROPIADA";
    public const string MotivoEventoInapropiado = "EVENTO_INAPROPIADO";

    public static readonly string[] MotivosDelEstudiante =
        [MotivoErrorApp, MotivoSugerencia, MotivoLugarIncorrecto, MotivoComunidadInapropiada, MotivoEventoInapropiado];

    public const string ObjetoLugar = "LUGAR";
    public const string ObjetoComunidad = "COMUNIDAD";
    public const string ObjetoEvento = "EVENTO";

    public const int LargoMinimoDescripcion = 10;
    public const int LargoMaximoDescripcion = 500;
    public const int MaximoPendientesPorEstudiante = 5;
    public const int LargoMaximoRespuesta = 500;
    public const int LargoMaximoAviso = 200;

    public const string MensajeMotivo = "Elige el tipo de reporte.";
    public const string MensajeFaltaLugar = "Elige el lugar que tiene la información incorrecta.";
    public const string MensajeFaltaComunidad = "Falta la comunidad que quieres reportar.";
    public const string MensajeFaltaEvento = "Falta el evento que quieres reportar.";
    public const string MensajeObjetoQueNoCorresponde =
        "Este tipo de reporte no va con ese objeto: un lugar va con «Información incorrecta», una comunidad con «Comunidad inapropiada» y un evento con «Evento inapropiado».";
    public const string MensajeDescripcionCorta = "Cuéntanos un poco más: al menos 10 caracteres.";
    public const string MensajeDescripcionLarga = "Puedes escribir hasta 500 caracteres.";
    public const string MensajeLugarNoExiste = "Ese lugar no existe.";
    public const string MensajeComunidadNoExiste = "Esa comunidad no existe.";
    public const string MensajeEventoNoExiste = "Ese evento no existe.";
    public const string MensajeYaReportado = "Ya reportaste este lugar y todavía lo estamos revisando.";
    public const string MensajeYaReportadaComunidad = "Ya reportaste esta comunidad y todavía la estamos revisando.";
    public const string MensajeYaReportadoEvento = "Ya reportaste este evento y todavía lo estamos revisando.";
    public const string MensajeDemasiados = "Ya tienes 5 reportes pendientes. Espera a que los revisemos antes de enviar otro.";
    public const string MensajeRespuestaLarga = "La respuesta puede tener hasta 500 caracteres.";

    public static string? LeerMotivo(string? motivo)
    {
        var limpio = motivo?.Trim().ToUpperInvariant();
        return limpio is not null && MotivosDelEstudiante.Contains(limpio) ? limpio : null;
    }

    public static string? ObjetoDelMotivo(string motivo) => motivo switch
    {
        MotivoLugarIncorrecto => ObjetoLugar,
        MotivoComunidadInapropiada => ObjetoComunidad,
        MotivoEventoInapropiado => ObjetoEvento,
        _ => null
    };

    public static string? ValidarNuevo(string? motivo, int? lugarId, string? descripcion)
        => ValidarNuevo(motivo, lugarId, null, null, descripcion);

    public static string? ValidarNuevo(string? motivo, int? lugarId, int? comunidadId, int? eventoId, string? descripcion)
    {
        var m = LeerMotivo(motivo);
        if (m is null) return MensajeMotivo;

        var esperado = ObjetoDelMotivo(m);
        if (esperado == ObjetoLugar && lugarId is null or <= 0) return MensajeFaltaLugar;
        if (esperado == ObjetoComunidad && comunidadId is null or <= 0) return MensajeFaltaComunidad;
        if (esperado == ObjetoEvento && eventoId is null or <= 0) return MensajeFaltaEvento;
        if ((esperado != ObjetoLugar && lugarId is not null)
            || (esperado != ObjetoComunidad && comunidadId is not null)
            || (esperado != ObjetoEvento && eventoId is not null))
            return MensajeObjetoQueNoCorresponde;

        var largo = descripcion?.Trim().Length ?? 0;
        if (largo < LargoMinimoDescripcion) return MensajeDescripcionCorta;
        if (largo > LargoMaximoDescripcion) return MensajeDescripcionLarga;
        return null;
    }

    public static string MensajeYaReportadoDe(string objeto) => objeto switch
    {
        ObjetoComunidad => MensajeYaReportadaComunidad,
        ObjetoEvento => MensajeYaReportadoEvento,
        _ => MensajeYaReportado
    };

    public static string? LimpiarRespuesta(string? respuesta)
        => string.IsNullOrWhiteSpace(respuesta) ? null : respuesta.Trim();

    public static string? ValidarRespuesta(string? respuestaLimpia)
        => respuestaLimpia is not null && respuestaLimpia.Length > LargoMaximoRespuesta ? MensajeRespuestaLarga : null;

    public static string EtiquetaMotivo(string motivo) => motivo switch
    {
        MotivoErrorApp => "Algo no funciona",
        MotivoSugerencia => "Sugerencia",
        MotivoLugarIncorrecto => "Información de un lugar",
        MotivoComunidadInapropiada => "Comunidad inapropiada",
        MotivoEventoInapropiado => "Evento inapropiado",
        _ => "Reporte"
    };

    public static string MensajeAviso(string motivo, string decision, string? respuesta)
    {
        var verbo = decision == Descartado ? "descartado" : "resuelto";
        var base_ = $"Tu reporte «{EtiquetaMotivo(motivo)}» fue {verbo}.";
        if (string.IsNullOrWhiteSpace(respuesta)) return base_;

        const string prefijo = " Respuesta: «";
        const string cierre = "»";
        var espacio = LargoMaximoAviso - base_.Length - prefijo.Length - cierre.Length;
        var texto = respuesta.Trim().ReplaceLineEndings(" ");
        if (texto.Length > espacio) texto = texto[..(espacio - 1)].TrimEnd() + "…";
        return base_ + prefijo + texto + cierre;
    }
}
