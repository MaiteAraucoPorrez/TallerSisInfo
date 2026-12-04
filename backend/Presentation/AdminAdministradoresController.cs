using System.Security.Claims;
using Breaku.Application.Admin;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Api.Controllers;

/// <summary>
/// Cuentas de administración (una por persona) y la actividad de los admins: quién aprobó, rechazó, resolvió o sancionó qué.
/// </summary>
[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/admin")]
[Tags("Administración · Administradores")]
[Produces("application/json")]
public class AdminAdministradoresController : ControllerBase
{
    private readonly AdministradoresService _service;
    private readonly ILogger<AdminAdministradoresController> _logger;

    public AdminAdministradoresController(AdministradoresService service, ILogger<AdminAdministradoresController> logger)
    {
        _service = service;
        _logger = logger;
    }

    private int AdminId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    /// <summary>Las cuentas de administración, activas primero, con quién las agregó.</summary>
    [HttpGet("administradores")]
    [ProducesResponseType(typeof(List<AdministradorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> Listar(CancellationToken ct)
        => Responder(async () => Ok(await _service.ListarAsync(AdminId, ct)));

    /// <summary>
    /// Agrega una cuenta de administración con correo @ucb.edu.bo y devuelve una contraseña temporal (se muestra una sola vez;
    /// la persona la cambia al entrar).
    /// </summary>
    /// <response code="201">Cuenta creada, con la contraseña temporal.</response>
    /// <response code="400">Nombre o correo inválidos.</response>
    /// <response code="409">Ese correo ya tiene una cuenta (`YA_EXISTE`).</response>
    [HttpPost("administradores")]
    [ProducesResponseType(typeof(AltaAdministradorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Agregar(AgregarAdministradorRequest req, CancellationToken ct)
        => Responder(async () => StatusCode(StatusCodes.Status201Created, await _service.AgregarAsync(AdminId, req, ct)));

    /// <summary>Desactiva o reactiva una cuenta de administración (no la propia; siempre queda al menos un admin activo).</summary>
    /// <response code="400">Intentaste desactivar tu propia cuenta (`A_TI_MISMO`).</response>
    /// <response code="404">No es una cuenta de administración.</response>
    /// <response code="409">Es el último administrador activo (`ULTIMO_ADMIN`).</response>
    [HttpPatch("administradores/{id:int}")]
    [ProducesResponseType(typeof(AdministradorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> CambiarEstado(int id, CambiarEstadoAdministradorRequest req, CancellationToken ct)
        => Responder(async () => Ok(await _service.CambiarEstadoAsync(AdminId, id, req.Activo, ct)));

    /// <summary>Genera una contraseña temporal nueva para un colega que olvidó la suya (la propia se cambia en «Mi cuenta»).</summary>
    [HttpPost("administradores/{id:int}/contrasena-temporal")]
    [ProducesResponseType(typeof(ContrasenaTemporalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> ContrasenaTemporal(int id, CancellationToken ct)
        => Responder(async () => Ok(await _service.NuevaContrasenaTemporalAsync(AdminId, id, ct)));

    /// <summary>Quién hizo qué: lugares, eventos, cuentas, reportes y sanciones, lo más reciente primero.</summary>
    /// <param name="adminId">Solo lo de este administrador.</param>
    /// <param name="limite">Cuántos movimientos (60 por defecto, máximo 200).</param>
    /// <param name="ct">Cancelación de la petición.</param>
    [HttpGet("actividad")]
    [ProducesResponseType(typeof(List<MovimientoAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> Actividad([FromQuery] int? adminId, [FromQuery] int? limite, CancellationToken ct)
        => Responder(async () => Ok(await _service.ActividadAsync(adminId, limite, ct)));

    private async Task<IActionResult> Responder(Func<Task<IActionResult>> accion)
    {
        try
        {
            return await accion();
        }
        catch (ReglaNegocioException ex)
        {
            var cuerpo = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo switch
            {
                ReglasAdministradores.ErrorNoEncontrado => NotFound(cuerpo),
                ReglasAdministradores.ErrorYaExiste or ReglasAdministradores.ErrorUltimoAdmin => Conflict(cuerpo),
                _ => BadRequest(cuerpo)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var traza = HttpContext.TraceIdentifier;
            _logger.LogError(ex, "Error inesperado en la gestión de administradores (traza {Traza})", traza);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
        }
    }
}
