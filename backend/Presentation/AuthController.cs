using Breaku.Application.Auth;
using Breaku.Application.Common.Interfaces;
using Breaku.Application.Horarios;
using Breaku.Application.DTOs;
using Breaku.Application.DTOs.Auth;
using Breaku.Domain.Rules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Breaku.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly RegistroService _registro;
    private readonly RestablecimientoService _restablecimiento;

    public AuthController(IAuthService authService, RegistroService registro, RestablecimientoService restablecimiento)
    {
        _authService = authService;
        _registro = registro;
        _restablecimiento = restablecimiento;
    }

    /// <summary>HU31: crea la cuenta de estudiante (sin verificar) y manda el enlace de verificación al correo.</summary>
    /// <remarks>Correo @ucb.edu.bo y contraseña de al menos 8 caracteres. La cuenta no entra hasta abrir el enlace (24 h, un solo uso).</remarks>
    /// <response code="201">Cuenta creada; se envió el correo.</response>
    /// <response code="400">Datos inválidos (<c>VALIDACION</c>).</response>
    /// <response code="409">Ya existe una cuenta con ese correo (<c>CUENTA_EXISTENTE</c>) o no se puede crear (<c>NO_DISPONIBLE</c>).</response>
    /// <response code="429">Pidió demasiados correos para esta cuenta; <c>Retry-After</c> y <c>esperaSegundos</c> dicen cuánto esperar.</response>
    /// <response code="503">No se pudo enviar el correo (<c>CORREO_NO_ENVIADO</c>); la cuenta quedó creada y puede pedir el reenvío.</response>
    [HttpPost("registro")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(RegistroResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> Registro([FromBody] RegistroRequest request, CancellationToken ct)
        => Ejecutar(async () => StatusCode(StatusCodes.Status201Created, await _registro.RegistrarAsync(request, ct)));

    /// <summary>HU31: abre el enlace del correo. Es POST (no GET) para que los antivirus que abren los enlaces no gasten el único uso.</summary>
    /// <response code="200">Correo verificado.</response>
    /// <response code="400">Enlace inválido, vencido o ya usado (<c>ENLACE_INVALIDO</c>).</response>
    [HttpPost("verificar-correo")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<IActionResult> VerificarCorreo([FromBody] VerificarCorreoRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _registro.VerificarAsync(request, ct)));

    /// <summary>HU31: manda un enlace nuevo y deja vencidos los anteriores. Máximo 1 por minuto y 5 por hora por cuenta.</summary>
    /// <remarks>Responde 200 lo mismo exista o no la cuenta, para no revelar qué correos están registrados.</remarks>
    /// <response code="200">Si había una cuenta pendiente de verificar, se mandó el correo.</response>
    /// <response code="400">Correo no institucional (<c>VALIDACION</c>).</response>
    /// <response code="429">Pidió demasiados correos; <c>Retry-After</c> y <c>esperaSegundos</c> dicen cuánto esperar.</response>
    /// <response code="503">No se pudo enviar el correo (<c>CORREO_NO_ENVIADO</c>).</response>
    [HttpPost("reenviar-verificacion")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> ReenviarVerificacion([FromBody] ReenviarVerificacionRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _registro.ReenviarAsync(request, ct)));

    /// <summary>HU40: manda un enlace para restablecer la contraseña (1 h, un solo uso). Pedir otro invalida los anteriores.</summary>
    /// <remarks>
    /// Responde siempre 200 con el mismo mensaje, exista o no la cuenta. Solo envía si la cuenta existe, no tiene baja ni
    /// suspensión ni está desactivada, y no superó 1 correo por minuto y 5 por hora.
    /// </remarks>
    /// <response code="200">Pedido recibido.</response>
    [HttpPost("olvide-contrasena")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    public Task<IActionResult> OlvideContrasena([FromBody] OlvideContrasenaRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _restablecimiento.PedirEnlaceAsync(request, ct)));

    /// <summary>HU40: guarda la contraseña nueva con el token del correo. No inicia sesión.</summary>
    /// <response code="200">Contraseña actualizada; si el correo no estaba verificado, queda verificado.</response>
    /// <response code="400">Enlace inválido, vencido o usado (<c>TOKEN_INVALIDO</c>) o contraseña que no cumple la regla (<c>VALIDACION</c>).</response>
    [HttpPost("restablecer-contrasena")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<IActionResult> RestablecerContrasena([FromBody] RestablecerContrasenaRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _restablecimiento.RestablecerAsync(request, ct)));

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try
        {
            return await accion();
        }
        catch (DemasiadosEnviosException ex)
        {
            var segundos = (int)Math.Ceiling(ex.Espera.TotalSeconds);
            Response.Headers.RetryAfter = segundos.ToString();
            return Problema(StatusCodes.Status429TooManyRequests, "DEMASIADOS_ENVIOS", ex.Message, segundos);
        }
        catch (ReglaNegocioException ex)
        {
            var estado = ex.Codigo switch
            {
                "CUENTA_EXISTENTE" or "NO_DISPONIBLE" => StatusCodes.Status409Conflict,
                "CORREO_NO_ENVIADO" => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status400BadRequest
            };
            return Problema(estado, ex.Codigo, ex.Message);
        }
    }

    /// <summary>ProblemDetails (RFC 9457): el frontend muestra <c>detail</c>; <c>codigo</c> dice qué pasó.</summary>
    private ObjectResult Problema(int estado, string codigo, string detalle, int? esperaSegundos = null)
    {
        var problema = new ProblemDetails { Status = estado, Title = codigo, Detail = detalle };
        problema.Extensions["codigo"] = codigo;
        if (esperaSegundos is not null) problema.Extensions["esperaSegundos"] = esperaSegundos;
        return new ObjectResult(problema) { StatusCode = estado, ContentTypes = { "application/problem+json" } };
    }

    /// <summary>Entra con Google: el frontend manda el token que le dio Google Identity Services.</summary>
    /// <remarks>
    /// Solo cuentas @ucb.edu.bo con el correo verificado. Si ya hay una cuenta con ese correo, se enlaza; si no, se crea
    /// como estudiante (sin contraseña: la puede crear en Perfil → Seguridad). El administrador entra solo con contraseña.
    /// </remarks>
    /// <response code="200">Sesión iniciada (mismo cuerpo que el login).</response>
    /// <response code="400">Cuenta no institucional, correo sin verificar, administrador o cuenta desactivada.</response>
    /// <response code="401">El token de Google no es válido o venció.</response>
    /// <response code="503">Falta GOOGLE_CLIENT_ID en el servidor.</response>
    [HttpPost("google")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorMensajeDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorMensajeDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorCuentaBloqueadaDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorMensajeDto), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Google([FromBody] LoginGoogleRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _authService.LoginConGoogleAsync(request.Credencial, ct));
        }
        catch (CuentaBloqueadaException ex)
        {
            return CuentaBloqueada(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorMensajeDto(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ErrorMensajeDto(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ErrorMensajeDto(ex.Message));
        }
    }

    [HttpPost("login")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorMensajeDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorMensajeDto), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorCuentaBloqueadaDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var faltanCampos = ReglasCuenta.ValidarLogin(request.Email, request.Password);
        if (faltanCampos is not null) return BadRequest(new ErrorMensajeDto(faltanCampos));

        try
        {
            var result = await _authService.LoginAsync(request);
            return Ok(result);
        }
        catch (CorreoSinVerificarException ex)
        {
            // HU31: 403 con ProblemDetails y codigo CORREO_SIN_VERIFICAR; el frontend ofrece «Reenviar correo».
            return Problema(StatusCodes.Status403Forbidden, "CORREO_SIN_VERIFICAR", ex.Message);
        }
        catch (CuentaBloqueadaException ex)
        {
            return CuentaBloqueada(ex);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorMensajeDto(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ErrorMensajeDto(ex.Message));
        }
    }

    /// <summary>HU28: 403 con el motivo y, si la hay, la fecha de fin de la suspensión (UTC).</summary>
    private ObjectResult CuentaBloqueada(CuentaBloqueadaException ex)
    {
        var codigo = ex.Bloqueo.Tipo switch
        {
            "SUSPENSION" => "CUENTA_SUSPENDIDA",
            "BAJA" => "CUENTA_DADA_DE_BAJA",
            _ => "CUENTA_DESACTIVADA"
        };
        return StatusCode(StatusCodes.Status403Forbidden, new ErrorCuentaBloqueadaDto(ex.Message, codigo, ex.Bloqueo.Motivo, ex.Bloqueo.Hasta));
    }
}
