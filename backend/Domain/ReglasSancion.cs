using System.Security.Cryptography;

namespace Breaku.Domain.Rules;

public static class ReglasSancion
{
    public const int AdvertenciasParaSuspension = 3;
    public const int DiasSuspensionPorDefecto = 7;
    public const int LargoMaximoMotivo = 500;
    public const int LargoMaximoAviso = 200;
    public const string NombreCuentaDeBaja = "Cuenta dada de baja";

    public const string Normal = "ACTIVO";
    public const string Suspendida = "SUSPENDIDO";
    public const string DadaDeBaja = "BAJA";
    public const string Desactivada = "DESACTIVADA";

    public const string CodigoCuentaSancionada = "CUENTA_SANCIONADA";

    public const string ErrorValidacion = "VALIDACION";
    public const string ErrorNoEncontrado = "NO_ENCONTRADO";
    public const string ErrorNoSancionable = "NO_SANCIONABLE";
    public const string ErrorYaSuspendido = "YA_SUSPENDIDO";
    public const string ErrorYaDeBaja = "YA_DADO_DE_BAJA";
    public const string ErrorYaLevantada = "YA_LEVANTADA";
    public const string ErrorBajaNoSeLevanta = "BAJA_DEFINITIVA";

    public const string MensajeTipo = "El tipo de sanción tiene que ser ADVERTENCIA, SUSPENSION o BAJA.";
    public const string MensajeFaltaMotivo = "Escribe el motivo de la sanción.";
    public const string MensajeMotivoLargo = "El motivo puede tener hasta 500 caracteres.";
    public const string MensajeHastaFuturo = "La fecha de fin de la suspensión tiene que ser posterior a ahora.";
    public const string MensajeHastaSobra = "Solo la suspensión lleva fecha de fin.";
    public const string MensajeUsuarioNoExiste = "El usuario no existe.";
    public const string MensajeSancionNoExiste = "La sanción no existe.";
    public const string MensajeReporteNoExiste = "El reporte no existe.";
    public const string MensajeUnoMismo = "No puedes sancionarte a ti mismo.";
    public const string MensajeEsAdmin = "No se puede sancionar a un administrador.";
    public const string MensajeYaSuspendido = "El usuario ya está suspendido. Levanta la suspensión para aplicar otra.";
    public const string MensajeYaDeBaja = "El usuario ya está dado de baja.";
    public const string MensajeYaLevantada = "La sanción ya estaba levantada.";
    public const string MensajeBajaNoSeLevanta = "La baja es definitiva: no se puede levantar.";

    public sealed record Registro(int Id, string Tipo, string Motivo, DateTime CreadoEn, DateTime? Hasta, DateTime? LevantadaEn);

    public sealed record BloqueoCuenta(string Tipo, string Motivo, DateTime? Hasta);

    public static bool EstaVigente(Registro s, DateTime ahoraUtc) =>
        s.LevantadaEn is null
        && (s.Tipo == Sancion.TipoBaja || (s.Tipo == Sancion.TipoSuspension && s.Hasta is { } hasta && hasta > ahoraUtc));

    public static int ContarAdvertencias(IEnumerable<Registro> sanciones) =>
        sanciones.Count(s => s.Tipo == Sancion.TipoAdvertencia && s.LevantadaEn is null);

    public static string SiguienteSugerida(int advertencias) =>
        advertencias >= AdvertenciasParaSuspension ? Sancion.TipoSuspension : Sancion.TipoAdvertencia;

    public static BloqueoCuenta? BloqueoVigente(bool activo, IEnumerable<Registro> sanciones, DateTime ahoraUtc)
    {
        var lista = sanciones.ToList();
        if (!activo)
        {
            var baja = lista.Where(s => s.Tipo == Sancion.TipoBaja && s.LevantadaEn is null)
                .OrderByDescending(s => s.CreadoEn).FirstOrDefault();
            return baja is null
                ? new BloqueoCuenta(Desactivada, ReglasCuenta.MensajeInactiva, null)
                : new BloqueoCuenta(Sancion.TipoBaja, baja.Motivo, null);
        }

        var suspension = lista.Where(s => s.Tipo == Sancion.TipoSuspension && EstaVigente(s, ahoraUtc))
            .OrderByDescending(s => s.Hasta).FirstOrDefault();
        return suspension is null ? null : new BloqueoCuenta(Sancion.TipoSuspension, suspension.Motivo, suspension.Hasta);
    }

    public static string EstadoVisible(BloqueoCuenta? bloqueo) => bloqueo?.Tipo switch
    {
        null => Normal,
        Sancion.TipoSuspension => Suspendida,
        Sancion.TipoBaja => DadaDeBaja,
        _ => Desactivada
    };

    public static string MensajeBloqueo(BloqueoCuenta bloqueo) => bloqueo.Tipo switch
    {
        Sancion.TipoSuspension when bloqueo.Hasta is { } hasta =>
            $"Tu cuenta está suspendida hasta el {ReglasNotificacion.AHoraLocal(hasta):dd/MM/yyyy HH:mm}. Motivo: {bloqueo.Motivo}",
        Sancion.TipoSuspension => $"Tu cuenta está suspendida. Motivo: {bloqueo.Motivo}",
        Sancion.TipoBaja => $"Tu cuenta fue dada de baja. Motivo: {bloqueo.Motivo}",
        _ => bloqueo.Motivo
    };

    public static string? LeerTipo(string? tipo)
    {
        var limpio = tipo?.Trim().ToUpperInvariant();
        return limpio is Sancion.TipoAdvertencia or Sancion.TipoSuspension or Sancion.TipoBaja ? limpio : null;
    }

    public sealed record SancionValida(string Tipo, string Motivo, DateTime? Hasta);

    public static (SancionValida? Valida, string? Error) Validar(string? tipo, string? motivo, DateTime? hasta, DateTime ahoraUtc)
    {
        var tipoLeido = LeerTipo(tipo);
        if (tipoLeido is null) return (null, MensajeTipo);

        var motivoLimpio = motivo?.Trim() ?? "";
        if (motivoLimpio.Length == 0) return (null, MensajeFaltaMotivo);
        if (motivoLimpio.Length > LargoMaximoMotivo) return (null, MensajeMotivoLargo);

        if (tipoLeido != Sancion.TipoSuspension)
            return hasta is null ? (new SancionValida(tipoLeido, motivoLimpio, null), null) : (null, MensajeHastaSobra);

        var fin = hasta is null ? ahoraUtc.AddDays(DiasSuspensionPorDefecto) : hasta.Value.ToUniversalTime();
        return fin > ahoraUtc ? (new SancionValida(tipoLeido, motivoLimpio, fin), null) : (null, MensajeHastaFuturo);
    }

    public static string? ValidarObjetivo(int adminId, int usuarioId, string rolDelUsuario)
    {
        if (adminId == usuarioId) return MensajeUnoMismo;
        return rolDelUsuario == "ADMIN" ? MensajeEsAdmin : null;
    }

    public static (string Codigo, string Mensaje)? ValidarEstado(string tipo, BloqueoCuenta? bloqueo)
    {
        if (bloqueo is not null && bloqueo.Tipo != Sancion.TipoSuspension) return (ErrorYaDeBaja, MensajeYaDeBaja);
        if (tipo == Sancion.TipoSuspension && bloqueo is not null) return (ErrorYaSuspendido, MensajeYaSuspendido);
        return null;
    }

    public static (string Codigo, string Mensaje)? ValidarLevantar(Registro sancion)
    {
        if (sancion.Tipo == Sancion.TipoBaja) return (ErrorBajaNoSeLevanta, MensajeBajaNoSeLevanta);
        if (sancion.LevantadaEn is not null) return (ErrorYaLevantada, MensajeYaLevantada);
        return null;
    }

    public static string MensajeAdvertencia(string motivo)
    {
        var texto = $"Recibiste una advertencia: {motivo.Trim()}";
        return texto.Length <= LargoMaximoAviso ? texto : texto[..(LargoMaximoAviso - 1)] + "…";
    }

    public static string HashInutilizable() => "!baja!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
}
