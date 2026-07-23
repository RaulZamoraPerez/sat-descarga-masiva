using System;
using SatDescargaMasiva.Models;

namespace SatDescargaMasiva;

public static class SatUrlProvider 
{
    private const string CFDI_SOLICITUD_BASE = "cfdidescargamasivasolicitud.clouda.sat.gob.mx";
    private const string CFDI_DESCARGA_BASE = "cfdidescargamasiva.clouda.sat.gob.mx";
    private const string RETEN_SOLICITUD_BASE = "retendescargamasivasolicitud.clouda.sat.gob.mx";
    private const string RETEN_DESCARGA_BASE = "retendescargamasiva.clouda.sat.gob.mx";

    public static string GetAuthUrl(TipoCfdi tipoCfdi) =>
        IsRetencion(tipoCfdi)
            ? $"https://{RETEN_SOLICITUD_BASE}/Autenticacion/Autenticacion.svc"
            : $"https://{CFDI_SOLICITUD_BASE}/Autenticacion/Autenticacion.svc";

    public static string GetSolicitudUrl(TipoCfdi tipoCfdi) =>
        IsRetencion(tipoCfdi)
            ? $"https://{RETEN_SOLICITUD_BASE}/SolicitaDescargaService.svc"
            : $"https://{CFDI_SOLICITUD_BASE}/SolicitaDescargaService.svc";

    public static string GetVerificacionUrl(TipoCfdi tipoCfdi) =>
        IsRetencion(tipoCfdi)
            ? $"https://{RETEN_SOLICITUD_BASE}/VerificaSolicitudDescargaService.svc"
            : $"https://{CFDI_SOLICITUD_BASE}/VerificaSolicitudDescargaService.svc";

    public static string GetDescargaUrl(TipoCfdi tipoCfdi) =>
        IsRetencion(tipoCfdi)
            ? $"https://{RETEN_DESCARGA_BASE}/DescargaMasivaService.svc"
            : $"https://{CFDI_DESCARGA_BASE}/DescargaMasivaService.svc";

    private static bool IsRetencion(TipoCfdi tipoCfdi) =>
        tipoCfdi == TipoCfdi.Retenciones;
}
