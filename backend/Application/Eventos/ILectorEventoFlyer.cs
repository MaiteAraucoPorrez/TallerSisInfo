using Breaku.Domain.Rules;

namespace Breaku.Application.Eventos;

public record ImagenFlyer(byte[] Bytes, string TipoMime);

public record SolicitudLecturaEvento(string Instrucciones, IReadOnlyList<ImagenFlyer> Imagenes, string? Texto);

public record LecturaEvento(string Modelo, string TextoCrudo, EventoLeido Evento);

public interface ILectorEventoFlyer
{
    Task<LecturaEvento> LeerAsync(SolicitudLecturaEvento solicitud, CancellationToken ct = default);
}
