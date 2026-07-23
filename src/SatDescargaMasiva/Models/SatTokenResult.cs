using System;

namespace SatDescargaMasiva.Models;

public record SatTokenResult(
    string Token,
    DateTime Expiration,
    bool IsSuccess,
    string CodigoEstatus,
    string Mensaje
);
