namespace Breaku.Application.Eventos;

public record PaginasPdf(int TotalPaginas, List<byte[]> Jpeg);

public interface IConvertidorPdf
{
    PaginasPdf Renderizar(byte[] pdf, int maxPaginas, int ladoMaxPx, int calidad);
}
