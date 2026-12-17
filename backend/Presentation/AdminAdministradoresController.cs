using System.Security.Claims;
using Breaku.Application.Admin;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Api.Controllers;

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

    [HttpGet("administradores")]
    [ProducesResponseType(typeof(List<AdministradorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> Listar(CancellationToken ct)
        => Responder(async () => Ok(await _service.ListarAsync(AdminId, ct)));

    [HttpPost("administradores")]
    [ProducesResponseType(typeof(AltaAdministradorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Agregar(AgregarAdministradorRequest req, CancellationToken ct)
        => Responder(async () => StatusCode(StatusCodes.Status201Created, await _service.AgregarAsync(AdminId, req, ct)));

    [HttpPatch("administradores/{id:int}")]
    [ProducesResponseType(typeof(AdministradorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> CambiarEstado(int id, CambiarEstadoAdministradorRequest req, CancellationToken ct)
        => Responder(async () => Ok(await _service.CambiarEstadoAsync(AdminId, id, req.Activo, ct)));

    [HttpPost("administradores/{id:int}/contrasena-temporal")]
    [ProducesResponseType(typeof(ContrasenaTemporalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> ContrasenaTemporal(int id, CancellationToken ct)
        => Responder(async () => Ok(await _service.NuevaContrasenaTemporalAsync(AdminId, id, ct)));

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
