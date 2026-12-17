using System.Security.Claims;
using Breaku.Application.Admin;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Presentation.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/admin/comunidades")]
[Tags("Administración")]
[Produces("application/json")]
public sealed class AdminComunidadesController : ControllerBase
{
    private readonly ModeracionComunidadesService _service;

    public AdminComunidadesController(ModeracionComunidadesService service) => _service = service;

    private int AdminId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    [HttpGet]
    [ProducesResponseType(typeof(List<ComunidadAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> Listar([FromQuery] string? estado, CancellationToken ct)
        => Ejecutar(async () => Ok(await _service.ListarAsync(estado, ct)));

    [HttpPatch("{id:int}/baja")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Quitar(int id, QuitarComunidadRequest request, CancellationToken ct)
        => Ejecutar(async () =>
        {
            await _service.QuitarAsync(id, AdminId, request, ct);
            return NoContent();
        });

    [HttpPatch("{id:int}/restauracion")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Restaurar(int id, CancellationToken ct)
        => Ejecutar(async () =>
        {
            await _service.RestaurarAsync(id, ct);
            return NoContent();
        });

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try
        {
            return await accion();
        }
        catch (ReglaNegocioException ex)
        {
            var error = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo switch
            {
                ReglasModeracionComunidad.ErrorNoEncontrada => NotFound(error),
                ReglasModeracionComunidad.ErrorEstado or ReglasModeracionComunidad.ErrorReporteYaRevisado => Conflict(error),
                _ => BadRequest(error)
            };
        }
    }
}
