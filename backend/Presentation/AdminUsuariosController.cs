using Breaku.Application.Notificaciones;
using System.Security.Claims;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Application.Sanciones;
using Breaku.Domain.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/admin/usuarios")]
[Tags("Administración · Usuarios y sanciones")]
[Produces("application/json")]
public class AdminUsuariosController : ControllerBase
{
    private readonly SancionService _service;
    private readonly ILogger<AdminUsuariosController> _logger;
    private readonly IAvisosAdmin? _avisos;

    public AdminUsuariosController(SancionService service, ILogger<AdminUsuariosController> logger, IAvisosAdmin? avisos = null)
    {
        _service = service;
        _logger = logger;
        _avisos = avisos;
    }

    private int AdminId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    [HttpGet]
    [ProducesResponseType(typeof(List<UsuarioListaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> Listar([FromQuery] string? buscar, [FromQuery] int? limite, CancellationToken ct)
        => Responder(async () => Ok(await _service.ListarAsync(buscar, limite, ct)));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(UsuarioDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> Obtener(int id, CancellationToken ct)
        => Responder(async () => Ok(await _service.ObtenerAsync(id, ct)));

    [HttpPost("{id:int}/sanciones")]
    [ProducesResponseType(typeof(SancionAplicadaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Sancionar(int id, [FromBody] SancionarUsuarioDto req, CancellationToken ct)
        => Responder(async () =>
        {
            var aplicada = await _service.AplicarAsync(AdminId, id, req, ct);
            if (_avisos is not null) await _avisos.AlertasResueltasAsync(id, ct);
            return Created($"/api/admin/usuarios/{id}", aplicada);
        });

    [HttpPost("{id:int}/sanciones/{sancionId:int}/levantar")]
    [ProducesResponseType(typeof(SancionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Levantar(int id, int sancionId, CancellationToken ct)
        => Responder(async () => Ok(await _service.LevantarAsync(AdminId, id, sancionId, ct)));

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
                ReglasSancion.ErrorNoEncontrado => NotFound(cuerpo),
                ReglasSancion.ErrorYaSuspendido or ReglasSancion.ErrorYaDeBaja or ReglasSancion.ErrorYaLevantada
                    or ReglasSancion.ErrorBajaNoSeLevanta => Conflict(cuerpo),
                _ => BadRequest(cuerpo)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var traza = HttpContext.TraceIdentifier;
            _logger.LogError(ex, "Error inesperado en la gestión de usuarios y sanciones (traza {Traza})", traza);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
        }
    }
}
