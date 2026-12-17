using Breaku.Api.Hubs;
using Breaku.Application.DTOs;
using Breaku.Application.Sanciones;
using Breaku.Domain.Rules;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;

namespace Breaku.Presentation;

public static class SesionSancionada
{
    public const string ClaveItem = "breaku.cuenta_sancionada";

    public static async Task ValidarTokenAsync(TokenValidatedContext context)
    {
        var usuarioId = UsuarioIdProvider.Leer(context.Principal);
        var validador = context.HttpContext.RequestServices.GetRequiredService<IValidadorSesion>();
        var resultado = usuarioId is null ? new ResultadoSesion(false) : await validador.ValidarAsync(usuarioId.Value, context.HttpContext.RequestAborted);
        var tokenSinVerificar = context.Principal?.HasClaim(ReglasCuenta.ClaimCorreoSinVerificar, "true") == true;
        if (resultado.Permitido && !ReglasCuenta.SesionVigente(tokenSinVerificar, resultado.CorreoVerificado))
        {
            context.Fail("La sesión se abrió antes de verificar el correo.");
            return;
        }
        if (resultado.Permitido) return;

        if (resultado.Mensaje is { } mensaje) context.HttpContext.Items[ClaveItem] = mensaje;
        context.Fail("La cuenta no puede usar la plataforma.");
    }

    public static async Task ResponderDesafioAsync(JwtBearerChallengeContext context)
    {
        if (context.HttpContext.Items[ClaveItem] is not string mensaje) return;

        context.HandleResponse();
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate = "Bearer error=\"invalid_token\"";
        await context.Response.WriteAsJsonAsync(new ErrorNegocioDto(ReglasSancion.CodigoCuentaSancionada, mensaje), context.HttpContext.RequestAborted);
    }
}
