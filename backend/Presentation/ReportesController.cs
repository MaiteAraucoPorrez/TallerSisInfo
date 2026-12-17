using System.Security.Claims;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Application.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reportes")]
[Tags("Reportes")]
[Produces("application/json")]
public class ReportesController : ControllerBase
{
    private readonly ReporteService _service;
    private readonly ILogger<ReportesController> _logger;

    public ReportesController(ReporteService service, ILogger<ReportesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    private ObjectResult ErrorInesperado(Exception ex, string operacion)
    {
        var traza = HttpContext.TraceIdentifier;
        _logger.LogError(ex, "Error inesperado en {Operacion} (traza {Traza})", operacion, traza);
        return StatusCode(StatusCodes.Status500InternalServerError,
            new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
    }

    private int UsuarioId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    [HttpGet("lugares")]
    [ProducesResponseType(typeof(List<LugarReportableDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Lugares(CancellationToken ct) => Ok(await _service.ListarLugaresAsync(ct));

    [HttpGet("mios")]
    [ProducesResponseType(typeof(List<MiReporteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Mios(CancellationToken ct)
    {
        try
        {
            return Ok(await _service.ListarMiosAsync(UsuarioId, ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not UnauthorizedAccessException)
        {
            return ErrorInesperado(ex, "Mis reportes");
        }
    }

    [HttpPost]
    [ProducesResponseType(typeof(ReporteCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Crear(NuevoReporteDto req, CancellationToken ct)
    {
        try
        {
            return StatusCode(StatusCodes.Status201Created, await _service.CrearAsync(UsuarioId, req, ct));
        }
        catch (ReglaNegocioException ex)
        {
            var body = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo switch
            {
                "NO_ENCONTRADO" => NotFound(body),
                "YA_REPORTADO" or "DEMASIADOS_PENDIENTES" => Conflict(body),
                _ => BadRequest(body)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not UnauthorizedAccessException)
        {
            return ErrorInesperado(ex, "el envío de un reporte");
        }
    }
}
