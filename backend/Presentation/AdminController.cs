using System.Security.Claims;
using Breaku.Application.Admin;
using Breaku.Application.DTOs;
using Breaku.Application.Horarios;
using Breaku.Application.Lugares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Breaku.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/admin")]
[Tags("Administración")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private const long LimiteFoto = Breaku.Domain.Rules.ReglasFotoLugar.BytesMaximos + 512 * 1024;

    private readonly AdminService _service;
    private readonly FotoLugarService _fotos;
    private readonly ILogger<AdminController> _logger;

    public AdminController(AdminService service, FotoLugarService fotos, ILogger<AdminController> logger)
    {
        _service = service;
        _fotos = fotos;
        _logger = logger;
    }

    private ObjectResult ErrorInesperado(Exception ex, string operacion)
    {
        var traza = HttpContext.TraceIdentifier;
        _logger.LogError(ex, "Error inesperado en {Operacion} (traza {Traza})", operacion, traza);
        return StatusCode(StatusCodes.Status500InternalServerError,
            new ErrorNegocioDto("ERROR_INESPERADO", $"No pudimos completar la operación. Código de seguimiento: {traza}."));
    }

    private int AdminId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")
                  ?? throw new UnauthorizedAccessException());

    [HttpGet("resumen")]
    [ProducesResponseType(typeof(ResumenAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Resumen(CancellationToken ct) => Ok(await _service.ResumenAsync(ct));

    [HttpGet("lugares")]
    [ProducesResponseType(typeof(List<LugarAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Lugares(CancellationToken ct) => Ok(await _service.ListarLugaresAsync(ct));

    [HttpPatch("lugares/{id:int}/estado")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(int id, CambioEstadoLugarDto req, CancellationToken ct)
    {
        try
        {
            await _service.CambiarEstadoLugarAsync(id, req, AdminId, ct);
            return NoContent();
        }
        catch (ReglaNegocioException ex)
        {
            var body = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo == "NO_ENCONTRADO" ? NotFound(body) : BadRequest(body);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not UnauthorizedAccessException)
        {
            return ErrorInesperado(ex, "el cambio de estado de un lugar");
        }
    }

    [HttpPatch("lugares/{id:int}/validacion")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarValidacion(int id, CambioValidacionLugarDto req, CancellationToken ct)
    {
        try
        {
            await _service.CambiarValidacionLugarAsync(id, req, AdminId, ct);
            return NoContent();
        }
        catch (ReglaNegocioException ex)
        {
            var body = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo == "NO_ENCONTRADO" ? NotFound(body) : BadRequest(body);
        }
    }

    [HttpGet("categorias")]
    [ProducesResponseType(typeof(List<CategoriaAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Categorias(CancellationToken ct) => Ok(await _service.ListarCategoriasAsync(ct));

    [HttpGet("campus")]
    [ProducesResponseType(typeof(List<CampusAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Campus(CancellationToken ct) => Ok(await _service.ListarCampusAsync(ct));

    [HttpGet("etiquetas")]
    [ProducesResponseType(typeof(List<EtiquetaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> Etiquetas(CancellationToken ct) => Responder(async () => Ok(await _service.ListarEtiquetasAsync(ct)));

    [HttpPost("etiquetas")]
    [ProducesResponseType(typeof(EtiquetaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> CrearEtiqueta(NuevaEtiquetaDto req, CancellationToken ct)
        => Responder(async () => StatusCode(StatusCodes.Status201Created, await _service.CrearEtiquetaAsync(req, ct)));

    [HttpGet("lugares/{id:int}")]
    [ProducesResponseType(typeof(LugarDetalleAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> Lugar(int id, CancellationToken ct)
        => Responder(async () => Ok(await _service.ObtenerLugarAsync(id, ct)));

    [HttpPost("lugares")]
    [ProducesResponseType(typeof(LugarCreadoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> CrearLugar(GuardarLugarDto req, CancellationToken ct)
        => Responder(async () => StatusCode(StatusCodes.Status201Created, await _service.CrearLugarAsync(req, AdminId, ct)));

    [HttpPut("lugares/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> EditarLugar(int id, GuardarLugarDto req, CancellationToken ct)
        => Responder(async () => { await _service.EditarLugarAsync(id, req, AdminId, ct); return NoContent(); });

    [HttpDelete("lugares/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    public Task<IActionResult> EliminarLugar(int id, CancellationToken ct)
        => Responder(async () => { await _service.EliminarLugarAsync(id, AdminId, ct); return NoContent(); });

    [HttpPut("lugares/{id:int}/foto")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(LimiteFoto)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimiteFoto)]
    [ProducesResponseType(typeof(FotoGuardadaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> SubirFoto(int id, IFormFile? foto, CancellationToken ct) => Responder(async () =>
    {
        if (foto is null || foto.Length == 0) throw new ReglaNegocioException("VALIDACION", Breaku.Domain.Rules.ReglasFotoLugar.MensajeVacia);
        if (foto.Length > Breaku.Domain.Rules.ReglasFotoLugar.BytesMaximos)
            throw new ReglaNegocioException("VALIDACION", Breaku.Domain.Rules.ReglasFotoLugar.MensajeGrande);

        using var memoria = new MemoryStream();
        await foto.CopyToAsync(memoria, ct);
        return Ok(await _fotos.SubirAsync(id, memoria.ToArray(), AdminId, ct));
    });

    [HttpDelete("lugares/{id:int}/foto")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    public Task<IActionResult> QuitarFoto(int id, CancellationToken ct)
        => Responder(async () => { await _fotos.EliminarAsync(id, AdminId, ct); return NoContent(); });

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
                "NOMBRE_REPETIDO" or "EN_USO" => Conflict(body),
                _ => BadRequest(body)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not UnauthorizedAccessException)
        {
            return ErrorInesperado(ex, "el catálogo de lugares");
        }
    }

    [HttpGet("reportes")]
    [ProducesResponseType(typeof(List<ReporteAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reportes(CancellationToken ct)
    {
        try
        {
            return Ok(await _service.ListarReportesAsync(ct));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ErrorInesperado(ex, "la bandeja de reportes");
        }
    }

    [HttpPatch("reportes/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorNegocioDto), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ResolverReporte(int id, ResolverReporteDto req, CancellationToken ct)
    {
        try
        {
            await _service.ResolverReporteAsync(id, req, AdminId, ct);
            return NoContent();
        }
        catch (ReglaNegocioException ex)
        {
            var body = new ErrorNegocioDto(ex.Codigo, ex.Message);
            return ex.Codigo switch
            {
                "NO_ENCONTRADO" => NotFound(body),
                "YA_REVISADO" => Conflict(body),
                _ => BadRequest(body)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ErrorInesperado(ex, "la revisión de un reporte");
        }
    }

    [HttpGet("auditoria-rag")]
    [ProducesResponseType(typeof(List<ConsultaRagAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AuditoriaRag([FromQuery] int? limite, CancellationToken ct)
        => Ok(await _service.ListarConsultasRagAsync(limite, ct));

    [HttpGet("metricas")]
    [ProducesResponseType(typeof(MetricasAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Metricas(CancellationToken ct) => Ok(await _service.MetricasAsync(ct));
}
