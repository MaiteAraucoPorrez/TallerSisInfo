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

    /// <summary>
    /// Eventos y comunidades de hoy que caben en el puente elegido: «También en tu puente» de «Para ti». Con `entrada` (el chat)
    /// deja solo lo que trata del mismo tema, y lo que no cabe en el puente va aparte en `eventosFuera` y `comunidadesFuera`.
    /// </summary>
    /// <response code="200">Las listas, vacías si no hay nada o si el puente es de otro día (`esHoy` en falso).</response>
    /// <response code="404">El puente no existe o no es tuyo.</response>
    [HttpGet("en-tu-puente")]
    [ProducesResponseType(typeof(EnTuPuenteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> EnTuPuente([FromQuery] int puenteId, [FromQuery] string? entrada, CancellationToken ct)
        => Ejecutar(async () => Ok(await _enTuPuente.ListarAsync(UsuarioId, puenteId, entrada, ct)));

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
            // HU30: un error que no esperábamos (por ejemplo, al leer el historial) responde 500 controlado y trazable.
            var traza = HttpContext.TraceIdentifier;
            _logger.LogError(ex, "Error inesperado en recomendaciones (traza {Traza})", traza);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
        }
    }
}
