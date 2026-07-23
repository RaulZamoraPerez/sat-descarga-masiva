namespace SatDescargaMasiva.Models;

public record DescargaPaqueteResult(
    string CodigoEstatus,
    string Mensaje,
    byte[]? ArchivoZip,
    bool IsSuccess
);
