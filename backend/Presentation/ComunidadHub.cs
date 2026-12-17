using System.Security.Claims;
using Breaku.Application.Comunidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Breaku.Api.Hubs;

[Authorize]
public sealed class ComunidadHub : Hub
{
    private readonly DescubrirComunidadesService _descubrir;

    public ComunidadHub(DescubrirComunidadesService descubrir) => _descubrir = descubrir;

    public async Task Suscribirse(int comunidadId)
    {
        if (comunidadId <= 0)
            throw new HubException("El identificador de comunidad no es válido.");

        if (UsuarioId() is not int usuarioId || !await _descubrir.PuedeVerAsync(usuarioId, comunidadId, Context.ConnectionAborted))
            throw new HubException("No puedes seguir esta comunidad.");

        await Groups.AddToGroupAsync(Context.ConnectionId, Grupo(comunidadId));
    }

    public Task Desuscribirse(int comunidadId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, Grupo(comunidadId));

    public async Task SeguirDescubrir()
    {
        if (UsuarioId() is not int usuarioId) throw new HubException("Sesión no válida.");
        if (await _descubrir.ZonaParaSeguirAsync(usuarioId, Context.ConnectionAborted) is int zonaId)
            await Groups.AddToGroupAsync(Context.ConnectionId, GrupoZona(zonaId));
    }

    private int? UsuarioId() => UsuarioIdProvider.Leer(Context.User);

    public const string EventoComunidadActualizada = "comunidadActualizada";
    public const string EventoComunidades = "comunidadesCambiaron";
    public const string EventoAvisos = "avisosCambiaron";

    public static string Grupo(int comunidadId) => $"comunidad:{comunidadId}";

    public static string GrupoZona(int zonaId) => $"zona:{zonaId}";
}

public sealed class UsuarioIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => Leer(connection.User)?.ToString();

    public static int? Leer(ClaimsPrincipal? usuario)
    {
        var claim = usuario?.FindFirstValue(ClaimTypes.NameIdentifier) ?? usuario?.FindFirstValue("sub");
        return int.TryParse(claim, out var id) ? id : null;
    }
}

public sealed record ComunidadEstadoActualizado(int ComunidadId, string Estado, int Confirmados);
