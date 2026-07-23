using System.Collections.Generic;

namespace SatDescargaMasiva.Models;

public record VerificacionResult(
    string CodigoEstatus,
    EstadoSolicitud EstadoSolicitud,
    string Mensaje,
    List<string> IdPaquetes,
    int NumeroCfdis,
    bool IsSuccess
);
