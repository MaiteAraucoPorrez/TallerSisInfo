namespace Breaku.Domain.Rules;

public static class ReglasPurga
{
    public enum Paso
    {
        ComunidadesCreadas = 1,
        Participaciones,
        Notificaciones,
        Conexiones,
        Eventos,
        Reportes,
        Recomendaciones,
        LugaresRecuperados,
        LogsAuditoria,
        Puentes,
        Horarios,
        HistorialCambio,
        VerificacionesCorreo,
        RestablecimientosContrasena,
        Sanciones,
        ReferenciasDeAutoria,
        Usuario
    }

    public static IReadOnlyList<Paso> Pasos(bool eliminarCuenta) =>
        Enum.GetValues<Paso>().Where(p => eliminarCuenta || (p != Paso.Sanciones && p != Paso.ReferenciasDeAutoria)).OrderBy(p => (int)p).ToList();

    public sealed record ParticipanteComunidad(int UsuarioId, string Estado, DateTime? RespondidoEn);

    public sealed record ComunidadCreada(int Id, string Estado, IReadOnlyList<ParticipanteComunidad> Participantes);

    public enum Destino { Eliminar, CambiarCreador }

    public sealed record DecisionComunidad(int ComunidadId, Destino Destino, int? NuevoCreadorId, int ConfirmadosRestantes);

    public static DecisionComunidad DecidirComunidad(int usuarioId, ComunidadCreada comunidad)
    {
        var otros = comunidad.Participantes
            .Where(p => p.UsuarioId != usuarioId && p.Estado == Participacion.EstadoConfirmado)
            .ToList();

        if (comunidad.Estado != ComunidadEfimera.EstadoActiva || otros.Count == 0)
            return new DecisionComunidad(comunidad.Id, Destino.Eliminar, null, 0);

        var nuevo = otros.OrderBy(p => p.RespondidoEn ?? DateTime.MaxValue).ThenBy(p => p.UsuarioId).First();
        return new DecisionComunidad(comunidad.Id, Destino.CambiarCreador, nuevo.UsuarioId, otros.Count);
    }
}
