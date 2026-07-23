namespace SatDescargaMasiva.Models;

public class DescargaPaqueteRequest
{
    public string IdPaquete { get; set; } = string.Empty;
    public TipoCfdi TipoCfdi { get; set; } = TipoCfdi.Normal;
    public TipoSolicitud TipoSolicitud { get; set; } = TipoSolicitud.Cfdi;
}
