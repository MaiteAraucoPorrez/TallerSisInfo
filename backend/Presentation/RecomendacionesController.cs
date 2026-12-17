using System.Security.Claims;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Application.Recomendaciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Breaku.Domain.Rules;

namespace Breaku.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/recomendaciones")]
[Tags("Recomendaciones")]
[Produces("application/json")]
public class RecomendacionesController : ControllerBase
{
    private readonly RecomendacionService _service;
    private readonly EnTuPuenteService _enTuPuente;
    private readonly ILogger<RecomendacionesController> _logger;

    public RecomendacionesController(RecomendacionService service, EnTuPuenteService enTuPuente, ILogger<RecomendacionesController> logger)
    {
        _service = service;
        _enTuPuente = enTuPuente;
        _logger = logger;
    }

    private int UsuarioId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    [HttpPost]
    [EnableRateLimiting(ReglasRendimiento.PoliticaIa)]
    [ProducesResponseType(typeof(RespuestaRecomendacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> Recomendar(SolicitudRecomendacionDto req, CancellationToken ct)
        => Ejecutar(async () => Ok(await _service.RecomendarAsync(UsuarioId, req, ct)));

    [HttpGet("en-tu-puente")]
    [ProducesResponseType(typeof(EnTuPuenteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> EnTuPuente([FromQuery] int puenteId, [FromQuery] string? entrada, [FromQuery] string? animo, CancellationToken ct)
        => Ejecutar(async () => Ok(await _enTuPuente.ListarAsync(UsuarioId, puenteId, entrada, animo, ct)));

    [HttpPatch("{id:long}/feedback")]
    [ProducesResponseType(typeof(FeedbackGuardadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> Feedback(long id, FeedbackRecomendacionDto req, CancellationToken ct)
        => Ejecutar(async () => Ok(await _service.GuardarFeedbackAsync(UsuarioId, id, req.Feedback, ct)));

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try { return await accion(); }
        catch (ReglaNegocioException ex)
        {
            var body = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo switch
            {
                "NO_ENCONTRADO" => NotFound(body),
                "ASISTENTE_NO_DISPONIBLE" => StatusCode(StatusCodes.Status503ServiceUnavailable, body),
                _ => BadRequest(body)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not UnauthorizedAccessException)
        {
            var traza = HttpContext.TraceIdentifier;
            _logger.LogError(ex, "Error inesperado en recomendaciones (traza {Traza})", traza);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
        }
    }
}
