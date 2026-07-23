namespace SatDescargaMasiva.Models;

public class VerificacionRequest
{
    public string IdSolicitud { get; set; } = string.Empty;
    public TipoCfdi TipoCfdi { get; set; } = TipoCfdi.Normal;
    public TipoSolicitud TipoSolicitud { get; set; } = TipoSolicitud.Cfdi;
}
