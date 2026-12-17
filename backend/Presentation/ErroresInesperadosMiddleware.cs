using Breaku.Application.DTOs;

namespace Breaku.Presentation;

public sealed class ErroresInesperadosMiddleware
{
    public const string Codigo = "ERROR_INESPERADO";

    private readonly RequestDelegate _next;
    private readonly ILogger<ErroresInesperadosMiddleware> _logger;

    public ErroresInesperadosMiddleware(RequestDelegate next, ILogger<ErroresInesperadosMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex) when (DebeResponderse(ex, context))
        {
            var seguimiento = context.TraceIdentifier;
            _logger.LogError(ex, "Error inesperado en {Metodo} {Ruta} (seguimiento {Seguimiento})",
                context.Request.Method, context.Request.Path.Value, seguimiento);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ErrorInesperadoDto(
                Codigo, $"No pudimos completar la operación. Código de seguimiento: {seguimiento}.", seguimiento));
        }
    }

    public static bool DebeResponderse(Exception ex, HttpContext context)
        => !context.Response.HasStarted
           && !(ex is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
           && ex is not BadHttpRequestException;
}
