using System.Net;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Auth;

/// <summary>
/// HU40: pedir el enlace y restablecer la contraseña. Errores de <see cref="RestablecerAsync"/>:
/// <see cref="ReglaNegocioException"/> con TOKEN_INVALIDO o VALIDACION. <see cref="PedirEnlaceAsync"/> no da errores de
/// negocio: responde siempre lo mismo.
/// </summary>
public class RestablecimientoService
{
    private readonly IVerificacionCorreoRepository _cuentas;
    private readonly IRestablecimientoRepository _repo;
    private readonly IHasherContrasenas _hasher;
    private readonly IEmailSender _correo;
    private readonly OpcionesVerificacion _opciones;
    private readonly TimeProvider _reloj;

    public RestablecimientoService(IVerificacionCorreoRepository cuentas, IRestablecimientoRepository repo,
        IHasherContrasenas hasher, IEmailSender correo, OpcionesVerificacion opciones, TimeProvider? reloj = null)
    {
        _cuentas = cuentas;
        _repo = repo;
        _hasher = hasher;
        _correo = correo;
        _opciones = opciones;
        _reloj = reloj ?? TimeProvider.System;
    }

    private DateTime Ahora => _reloj.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Manda el enlace solo si la cuenta existe, no está bloqueada (baja, suspensión o desactivada) y no superó el límite.
    /// En cualquier otro caso, y si el correo falla, responde igual.
    /// </summary>
    public async Task<MensajeResponse> PedirEnlaceAsync(OlvideContrasenaRequest req, CancellationToken ct = default)
    {
        var respuesta = new MensajeResponse(ReglasRestablecimiento.MensajePedido);
        var correo = req.Correo?.Trim();
        if (string.IsNullOrEmpty(correo)) return respuesta;

        var ahora = Ahora;
        var usuario = await _cuentas.BuscarUsuarioPorCorreoAsync(correo, ct);
        if (usuario is null || await _cuentas.BloqueoAsync(usuario, ahora, ct) is not null) return respuesta;

        var envios = await _repo.EnviosDesdeAsync(usuario.Id, ahora.AddHours(-1), ct);
        if (ReglasRegistro.EsperaParaEnviar(envios, ahora) is not null) return respuesta;

        var token = ReglasRegistro.GenerarToken();
        await _repo.GuardarTokenAsync(usuario.Id, ReglasRegistro.HashDelToken(token),
            ReglasRestablecimiento.Vencimiento(ahora), ahora, ct);
        try
        {
            var enlace = $"{_opciones.UrlFrontend.TrimEnd('/')}/restablecer-contrasena?token={token}";
            await _correo.EnviarAsync(Mensaje(usuario, enlace), ct);
        }
        catch (CorreoNoEnviadoException)
        {
            // Avisar el fallo revelaría que la cuenta existe. El remitente ya lo dejó en el log.
        }
        return respuesta;
    }

    /// <summary>
    /// Guarda la contraseña nueva. No inicia sesión. Un enlace inválido, vencido, usado o de una cuenta bloqueada da el
    /// mismo error; una contraseña que no cumple la regla no gasta el enlace.
    /// </summary>
    public async Task<MensajeResponse> RestablecerAsync(RestablecerContrasenaRequest req, CancellationToken ct = default)
    {
        var invalido = new ReglaNegocioException("TOKEN_INVALIDO", ReglasRestablecimiento.MensajeTokenInvalido);
        if (string.IsNullOrWhiteSpace(req.Token)) throw invalido;

        var ahora = Ahora;
        var token = await _repo.BuscarTokenAsync(ReglasRegistro.HashDelToken(req.Token.Trim()), ct) ?? throw invalido;
        if (ReglasRegistro.Estado(token.ExpiraEn, token.UsadoEn, ahora) != ReglasRegistro.EstadoToken.Valido) throw invalido;

        var usuario = await _cuentas.BuscarUsuarioPorIdAsync(token.UsuarioId, ct) ?? throw invalido;
        if (await _cuentas.BloqueoAsync(usuario, ahora, ct) is not null) throw invalido;

        // La confirmación la compara el formulario: acá solo llega la contraseña elegida.
        var error = ReglasCuenta.ValidarNueva(req.Nueva, req.Nueva);
        if (error is not null) throw new ReglaNegocioException("VALIDACION", error);

        if (!await _repo.RestablecerAsync(token.Id, usuario.Id, _hasher.Cifrar(req.Nueva!), ahora, ct)) throw invalido;
        return new MensajeResponse(ReglasRestablecimiento.MensajeActualizada);
    }

    private static MensajeCorreo Mensaje(Usuario usuario, string enlace)
    {
        var nombre = WebUtility.HtmlEncode(usuario.Nombre);
        var html = $"""
            <p>Hola {nombre},</p>
            <p>Pediste restablecer la contraseña de tu cuenta de BREAKU:</p>
            <p><a href="{enlace}">Elegir una contraseña nueva</a></p>
            <p>El enlace sirve una sola vez y vence en 1 hora. Si no lo pediste, ignora este correo: tu cuenta no cambia.</p>
            """;
        var texto = $"Hola {usuario.Nombre},\n\nPediste restablecer la contraseña de tu cuenta de BREAKU. Abre este enlace para elegir una nueva:\n{enlace}\n\n" +
                    "El enlace sirve una sola vez y vence en 1 hora. Si no lo pediste, ignora este correo: tu cuenta no cambia.";
        return new MensajeCorreo(usuario.Email, usuario.Nombre, "Restablece tu contraseña de BREAKU", html, texto);
    }
}
