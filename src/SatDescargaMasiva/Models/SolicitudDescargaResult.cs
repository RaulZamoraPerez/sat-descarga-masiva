namespace SatDescargaMasiva.Models;

public record SolicitudDescargaResult(
    string IdSolicitud,
    string CodigoEstatus,
    string Mensaje,
    bool IsSuccess
);
