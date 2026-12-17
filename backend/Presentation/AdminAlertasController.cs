using Breaku.Application.Notificaciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Presentation.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/admin/alertas")]
[Tags("Administración")]
[Produces("application/json")]
public sealed class AdminAlertasController : ControllerBase
{
    private readonly AlertasAdminService _service;

    public AdminAlertasController(AlertasAdminService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(List<AlertaEstudianteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await _service.ListarAsync(ct));

    [HttpPatch("{usuarioId:int}/descartar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Descartar(int usuarioId, CancellationToken ct)
    {
        await _service.DescartarAsync(usuarioId, ct);
        return NoContent();
    }
}
