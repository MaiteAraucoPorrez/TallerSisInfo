namespace Breaku.Application.DTOs;

public record ErrorMensajeDto(string Message);

public record ErrorNegocioDto(string Codigo, string Mensaje);

public record ErrorInesperadoDto(string Codigo, string Mensaje, string CodigoSeguimiento);

public record ErrorCuentaBloqueadaDto(string Message, string Codigo, string Motivo, DateTime? Hasta);
