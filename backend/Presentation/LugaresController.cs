using System.Security.Claims;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Application.Lugares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Presentation.Controllers;

[ApiController]
[Authorize]
[Route("api/lugares")]
[Tags("Lugares")]
[Produces("application/json")]
public class LugaresController : ControllerBase
{
    private readonly BusquedaLugaresService _service;
    private readonly FotoLugarService _fotos;

    public LugaresController(BusquedaLugaresService service, FotoLugarService fotos)
    {
        _service = service;
        _fotos = fotos;
    }

    private int UsuarioId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    [HttpGet("viables")]
    [ProducesResponseType(typeof(ResultadoBusquedaLugaresDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Viables([FromQuery] int puenteId, [FromQuery] TimeOnly? desde, [FromQuery] TimeOnly? hasta, CancellationToken ct)
    {
        if (puenteId <= 0)
            return BadRequest(new ErrorNegocioDto("VALIDACION", "Indica el puente con el parámetro puenteId."));
        if (desde is null != hasta is null)
            return BadRequest(new ErrorNegocioDto("VALIDACION", "Indica las dos horas (desde y hasta) o ninguna."));

        try
        {
            return Ok(await _service.BuscarParaPuenteAsync(UsuarioId, puenteId,
                desde is { } d && hasta is { } h ? (d, h) : null, ct));
        }
        catch (ReglaNegocioException ex) when (ex.Codigo == "VALIDACION")
        {
            return BadRequest(new ErrorNegocioDto(ex.Codigo, ex.Message));
        }
        catch (ReglaNegocioException ex)
        {
            return NotFound(new ErrorNegocioDto(ex.Codigo, ex.Message));
        }
    }

    [AllowAnonymous]
    [HttpGet("{id:int}/foto")]
    [Produces("image/jpeg", "image/png", "image/webp", "application/json")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Foto(int id, CancellationToken ct)
    {
        try
        {
            var foto = await _fotos.ObtenerAsync(id, ct);
            Response.Headers.CacheControl = Request.Query.ContainsKey("v") ? "public, max-age=31536000, immutable" : "public, max-age=300";
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(foto.Contenido, foto.TipoMime);
        }
        catch (ReglaNegocioException ex)
        {
            return NotFound(new ErrorNegocioDto(ex.Codigo, ex.Message));
        }
    }
}
