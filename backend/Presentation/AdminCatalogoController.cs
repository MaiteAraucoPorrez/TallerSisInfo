using System.Security.Claims;
using Breaku.Application.Admin;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Domain.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Api.Controllers;

/// <summary>HU39: alta, edición y desactivación de zonas (campus) y categorías del catálogo.</summary>
[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/admin")]
[Tags("Administración · Catálogo")]
[Produces("application/json")]
public class AdminCatalogoController : ControllerBase
{
    private readonly AdminCatalogoService _service;
    private readonly ILogger<AdminCatalogoController> _logger;

    public AdminCatalogoController(AdminCatalogoService service, ILogger<AdminCatalogoController> logger)
    {
        _service = service;
        _logger = logger;
    }

    private int AdminId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    private ObjectResult ErrorInesperado(Exception ex, string operacion)
    {
        var traza = HttpContext.TraceIdentifier;
        _logger.LogError(ex, "Error inesperado en {Operacion} (traza {Traza})", operacion, traza);
        return StatusCode(StatusCodes.Status500InternalServerError,
            new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
    }

    private async Task<IActionResult> Responder(Func<Task<IActionResult>> accion)
    {
        try
        {
            return await accion();
        }
        catch (ReglaNegocioException ex)
        {
            var body = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo switch
            {
                "NO_ENCONTRADO" => NotFound(body),
                "NOMBRE_REPETIDO" or "EN_USO" or ReglasZonaCategoria.ErrorUltimaZona => Conflict(body),
                _ => BadRequest(body)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not UnauthorizedAccessException)
        {
            return ErrorInesperado(ex, "el catálogo de zonas y categorías");
        }
    }

    /// <summary>HU39: zonas y categorías del catálogo, activas y desactivadas, con cuántos lugares tiene cada una.</summary>
    /// <remarks>Las desactivadas siguen en el catálogo para que el admin pueda reactivarlas o editarlas.</remarks>
    /// <response code="200">El catálogo completo.</response>
    /// <response code="500">Error inesperado (<c>ERROR_INESPERADO</c>, con el código de seguimiento).</response>
    [HttpGet("catalogo")]
    [ProducesResponseType(typeof(CatalogoAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> Catalogo(CancellationToken ct)
        => Responder(async () => Ok(await _service.ListarAsync(ct)));

    /// <summary>HU39: agrega una zona (campus). Solo un administrador.</summary>
    /// <remarks>
    /// Ejemplo de petición:
    /// <code>
    /// { "nombre": "Campus UCB Cochabamba", "latitud": -17.371672, "longitud": -66.143916, "radioMaxM": 500 }
    /// </code>
    /// </remarks>
    /// <response code="201">Zona creada (<c>{ "id": … }</c>).</response>
    /// <response code="400">Datos inválidos (<c>VALIDACION</c>).</response>
    /// <response code="409">Ya existe una zona con ese nombre (<c>NOMBRE_REPETIDO</c>).</response>
    /// <response code="500">Error inesperado (<c>ERROR_INESPERADO</c>).</response>
    [HttpPost("zonas")]
    [ProducesResponseType(typeof(ItemCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> CrearZona(GuardarZonaDto req, CancellationToken ct)
        => Responder(async () => StatusCode(StatusCodes.Status201Created, await _service.CrearZonaAsync(req, AdminId, ct)));

    /// <summary>HU39: edita el nombre, el centro o el radio de una zona. Queda el antes y el después en el historial.</summary>
    /// <response code="204">Zona actualizada.</response>
    /// <response code="400">Datos inválidos (<c>VALIDACION</c>).</response>
    /// <response code="404">La zona no existe (<c>NO_ENCONTRADO</c>).</response>
    /// <response code="409">Ya hay otra zona con ese nombre (<c>NOMBRE_REPETIDO</c>).</response>
    [HttpPut("zonas/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> EditarZona(int id, GuardarZonaDto req, CancellationToken ct)
        => Responder(async () => { await _service.EditarZonaAsync(id, req, AdminId, ct); return NoContent(); });

    /// <summary>HU39: activa o desactiva una zona sin borrarla; sus lugares se conservan.</summary>
    /// <remarks>Una zona desactivada deja de ofrecerse al elegir campus y de contar para ubicar lugares nuevos.</remarks>
    /// <response code="204">Zona actualizada.</response>
    /// <response code="400">Falta el campo <c>activa</c> (<c>VALIDACION</c>).</response>
    /// <response code="404">La zona no existe (<c>NO_ENCONTRADO</c>).</response>
    /// <response code="409">Es la única zona activa (<c>ULTIMA_ZONA</c>).</response>
    [HttpPatch("zonas/{id:int}/activa")]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> CambiarActivaZona(int id, CambioActivaDto req, CancellationToken ct)
        => Responder(async () => { await _service.CambiarActivaZonaAsync(id, req, AdminId, ct); return NoContent(); });

    /// <summary>HU39: agrega una categoría al catálogo. Solo un administrador.</summary>
    /// <remarks>Ejemplo de petición: <code>{ "nombre": "Voluntariado" }</code></remarks>
    /// <response code="201">Categoría creada (<c>{ "id": … }</c>).</response>
    /// <response code="400">Nombre vacío o de más de 50 caracteres (<c>VALIDACION</c>).</response>
    /// <response code="409">Ya existe una categoría con ese nombre (<c>NOMBRE_REPETIDO</c>).</response>
    [HttpPost("categorias")]
    [ProducesResponseType(typeof(ItemCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> CrearCategoria(NuevaCategoriaDto req, CancellationToken ct)
        => Responder(async () => StatusCode(StatusCodes.Status201Created, await _service.CrearCategoriaAsync(req, AdminId, ct)));

    /// <summary>HU39: renombra una categoría. Queda el antes y el después en el historial.</summary>
    /// <response code="204">Categoría actualizada.</response>
    /// <response code="400">Nombre vacío o de más de 50 caracteres (<c>VALIDACION</c>).</response>
    /// <response code="404">La categoría no existe (<c>NO_ENCONTRADO</c>).</response>
    /// <response code="409">Ya hay otra categoría con ese nombre (<c>NOMBRE_REPETIDO</c>).</response>
    [HttpPut("categorias/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> EditarCategoria(int id, NuevaCategoriaDto req, CancellationToken ct)
        => Responder(async () => { await _service.EditarCategoriaAsync(id, req, AdminId, ct); return NoContent(); });

    /// <summary>HU39: activa o desactiva una categoría sin borrarla; sus lugares se conservan.</summary>
    /// <remarks>Una categoría desactivada deja de ofrecerse en los formularios nuevos de lugares.</remarks>
    /// <response code="204">Categoría actualizada.</response>
    /// <response code="400">Falta el campo <c>activa</c> (<c>VALIDACION</c>).</response>
    /// <response code="404">La categoría no existe (<c>NO_ENCONTRADO</c>).</response>
    [HttpPatch("categorias/{id:int}/activa")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> CambiarActivaCategoria(int id, CambioActivaDto req, CancellationToken ct)
        => Responder(async () => { await _service.CambiarActivaCategoriaAsync(id, req, AdminId, ct); return NoContent(); });
}
