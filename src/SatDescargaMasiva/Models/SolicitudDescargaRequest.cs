using System;

namespace SatDescargaMasiva.Models;

public class SolicitudDescargaRequest
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string? Folio { get; set; } // Representa el UUID (Folio Fiscal)
    public TipoDescarga TipoDescarga { get; set; } = TipoDescarga.Emitidos;
    public TipoCfdi TipoCfdi { get; set; } = TipoCfdi.Normal;
    public TipoSolicitud TipoSolicitud { get; set; } = TipoSolicitud.Cfdi;
    public EstadoComprobante EstadoComprobante { get; set; } = EstadoComprobante.Vigente;
}
