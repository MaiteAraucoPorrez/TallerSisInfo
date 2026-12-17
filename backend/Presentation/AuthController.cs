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

    [HttpPost("registro")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(RegistroResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> Registro([FromBody] RegistroRequest request, CancellationToken ct)
        => Ejecutar(async () => StatusCode(StatusCodes.Status201Created, await _registro.RegistrarAsync(request, ct)));

    [HttpPost("verificar-correo")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<IActionResult> VerificarCorreo([FromBody] VerificarCorreoRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _registro.VerificarAsync(request, ct)));

    [HttpPost("reenviar-verificacion")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public Task<IActionResult> ReenviarVerificacion([FromBody] ReenviarVerificacionRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _registro.ReenviarAsync(request, ct)));

    [HttpPost("olvide-contrasena")]
    [EnableRateLimiting(ReglasCuenta.PoliticaLogin)]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    public Task<IActionResult> OlvideContrasena([FromBody] OlvideContrasenaRequest request, CancellationToken ct)
        => Ejecutar(async () => Ok(await _restablecimiento.PedirEnlaceAsync(request, ct)));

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

    private ObjectResult Problema(int estado, string codigo, string detalle, int? esperaSegundos = null)
    {
        var problema = new ProblemDetails { Status = estado, Title = codigo, Detail = detalle };
        problema.Extensions["codigo"] = codigo;
        if (esperaSegundos is not null) problema.Extensions["esperaSegundos"] = esperaSegundos;
        return new ObjectResult(problema) { StatusCode = estado, ContentTypes = { "application/problem+json" } };
    }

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
