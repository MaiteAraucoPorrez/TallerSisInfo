using System.Net;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Breaku.Domain.Rules;

namespace Breaku.Application.Auth;

/// <summary>
/// HU31: registro con correo @ucb.edu.bo y contraseña, y verificación del correo. La cuenta nace sin verificar y no entra
/// hasta abrir el enlace. Errores: <see cref="ReglaNegocioException"/> con VALIDACION, CUENTA_EXISTENTE, NO_DISPONIBLE,
/// ENLACE_INVALIDO o CORREO_NO_ENVIADO, y <see cref="DemasiadosEnviosException"/> si pide más correos de los permitidos.
/// </summary>
public class RegistroService
{
    private readonly IVerificacionCorreoRepository _repo;
    private readonly IHasherContrasenas _hasher;
    private readonly IEmailSender _correo;
    private readonly OpcionesVerificacion _opciones;
    private readonly TimeProvider _reloj;

    public RegistroService(IVerificacionCorreoRepository repo, IHasherContrasenas hasher, IEmailSender correo,
        OpcionesVerificacion opciones, TimeProvider? reloj = null)
    {
        _repo = repo;
        _hasher = hasher;
        _correo = correo;
        _opciones = opciones;
        _reloj = reloj ?? TimeProvider.System;
    }

    private DateTime Ahora => _reloj.GetUtcNow().UtcDateTime;

    public async Task<RegistroResponse> RegistrarAsync(RegistroRequest req, CancellationToken ct = default)
    {
        var error = ReglasRegistro.ValidarRegistro(req.Nombre, req.Correo, req.Contrasena, req.Confirmacion);
        if (error is not null) throw new ReglaNegocioException("VALIDACION", error);

        var correo = req.Correo!.Trim();
        var nombre = req.Nombre!.Trim();
        var hash = _hasher.Cifrar(req.Contrasena!);
        var ahora = Ahora;

        var existente = await _repo.BuscarUsuarioPorCorreoAsync(correo, ct);
        if (existente is null)
        {
            var nuevo = new Usuario
            {
                Nombre = nombre, Email = correo, PasswordHash = hash, Rol = "ESTUDIANTE", Activo = true, CorreoVerificado = false
            };
            existente = await _repo.CrearUsuarioAsync(nuevo, ct);
            if (existente is null)
            {
                // Otro registro con el mismo correo ganó por milisegundos: se trata como cuenta existente.
                existente = await _repo.BuscarUsuarioPorCorreoAsync(correo, ct)
                            ?? throw new ReglaNegocioException("NO_DISPONIBLE", ReglasRegistro.MensajeNoDisponible);
                return await ReintentarAsync(existente, nombre, hash, ahora, ct);
            }
            await EnviarEnlaceAsync(existente, ahora, ct);
        }
        else
        {
            return await ReintentarAsync(existente, nombre, hash, ahora, ct);
        }

        return new RegistroResponse(correo, ReglasRegistro.MensajeRevisaTuCorreo);
    }

    /// <summary>Ya había una cuenta con ese correo: si no estaba verificada se reemplazan sus datos y se manda otro enlace.</summary>
    private async Task<RegistroResponse> ReintentarAsync(Usuario existente, string nombre, string hash, DateTime ahora, CancellationToken ct)
    {
        // Baja, suspensión o desactivada: no puede registrarse de nuevo y el mensaje no dice por qué.
        if (await _repo.BloqueoAsync(existente, ahora, ct) is not null)
            throw new ReglaNegocioException("NO_DISPONIBLE", ReglasRegistro.MensajeNoDisponible);
        if (existente.CorreoVerificado)
            throw new ReglaNegocioException("CUENTA_EXISTENTE", ReglasRegistro.MensajeCuentaExistente);

        await ValidarLimiteAsync(existente.Id, ahora, ct);
        await _repo.ActualizarPendienteAsync(existente.Id, nombre, hash, ahora, ct);
        await EnviarEnlaceAsync(existente, ahora, ct);
        return new RegistroResponse(existente.Email, ReglasRegistro.MensajeRevisaTuCorreo);
    }

    /// <summary>
    /// Abre el enlace del correo. Un enlace inválido, vencido, ya usado o de una cuenta bloqueada da el mismo error
    /// (ENLACE_INVALIDO): no se dice cuál de los casos fue.
    /// </summary>
    public async Task<MensajeResponse> VerificarAsync(VerificarCorreoRequest req, CancellationToken ct = default)
    {
        var invalido = new ReglaNegocioException("ENLACE_INVALIDO", ReglasRegistro.MensajeEnlaceInvalido);
        if (string.IsNullOrWhiteSpace(req.Token)) throw invalido;

        var ahora = Ahora;
        var token = await _repo.BuscarTokenAsync(ReglasRegistro.HashDelToken(req.Token.Trim()), ct) ?? throw invalido;
        if (ReglasRegistro.Estado(token.ExpiraEn, token.UsadoEn, ahora) != ReglasRegistro.EstadoToken.Valido) throw invalido;

        var usuario = await _repo.BuscarUsuarioPorIdAsync(token.UsuarioId, ct) ?? throw invalido;
        if (await _repo.BloqueoAsync(usuario, ahora, ct) is not null) throw invalido;
        if (!await _repo.VerificarAsync(token.Id, usuario.Id, ahora, ct)) throw invalido;

        return new MensajeResponse(ReglasRegistro.MensajeCuentaVerificada);
    }

    /// <summary>
    /// Manda otro enlace y deja vencidos los anteriores. Responde lo mismo exista o no la cuenta (o ya esté verificada o
    /// bloqueada), salvo cuando pide más correos de los permitidos.
    /// </summary>
    public async Task<MensajeResponse> ReenviarAsync(ReenviarVerificacionRequest req, CancellationToken ct = default)
    {
        var correo = req.Correo?.Trim();
        if (!ReglasCuenta.EsInstitucional(correo))
            throw new ReglaNegocioException("VALIDACION", ReglasRegistro.MensajeCorreoNoInstitucional);

        var ahora = Ahora;
        var usuario = await _repo.BuscarUsuarioPorCorreoAsync(correo!, ct);
        if (usuario is not null && !usuario.CorreoVerificado && await _repo.BloqueoAsync(usuario, ahora, ct) is null)
        {
            await ValidarLimiteAsync(usuario.Id, ahora, ct);
            await EnviarEnlaceAsync(usuario, ahora, ct);
        }
        return new MensajeResponse(ReglasRegistro.MensajeReenvio);
    }

    private async Task ValidarLimiteAsync(int usuarioId, DateTime ahora, CancellationToken ct)
    {
        var envios = await _repo.EnviosDesdeAsync(usuarioId, ahora.AddHours(-1), ct);
        if (ReglasRegistro.EsperaParaEnviar(envios, ahora) is { } espera)
            throw new DemasiadosEnviosException(espera, ReglasRegistro.MensajeEspera(espera));
    }

    private async Task EnviarEnlaceAsync(Usuario usuario, DateTime ahora, CancellationToken ct)
    {
        var token = ReglasRegistro.GenerarToken();
        await _repo.GuardarTokenAsync(usuario.Id, ReglasRegistro.HashDelToken(token), ReglasRegistro.Vencimiento(ahora), ahora, ct);

        var enlace = $"{_opciones.UrlFrontend.TrimEnd('/')}/verificar-correo?token={token}";
        try
        {
            await _correo.EnviarAsync(Mensaje(usuario, enlace), ct);
        }
        catch (CorreoNoEnviadoException)
        {
            // La cuenta queda creada y sin verificar: puede pedir el reenvío.
            throw new ReglaNegocioException("CORREO_NO_ENVIADO", ReglasRegistro.MensajeCorreoNoEnviado);
        }
    }

    private static MensajeCorreo Mensaje(Usuario usuario, string enlace)
    {
        var nombre = WebUtility.HtmlEncode(usuario.Nombre);
        var horas = ReglasRegistro.HorasDeVigencia;
        var html = $"""
            <p>Hola {nombre},</p>
            <p>Para terminar de crear tu cuenta de BREAKU, confirma tu correo institucional:</p>
            <p><a href="{enlace}">Verificar mi correo</a></p>
            <p>El enlace sirve una sola vez y vence en {horas} horas. Si no creaste una cuenta en BREAKU, ignora este correo.</p>
            """;
        var texto = $"Hola {usuario.Nombre},\n\nPara terminar de crear tu cuenta de BREAKU, confirma tu correo institucional abriendo este enlace:\n{enlace}\n\n" +
                    $"El enlace sirve una sola vez y vence en {horas} horas. Si no creaste una cuenta en BREAKU, ignora este correo.";
        return new MensajeCorreo(usuario.Email, usuario.Nombre, "Verifica tu correo de BREAKU", html, texto);
    }
}
