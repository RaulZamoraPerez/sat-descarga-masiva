using System;

namespace SatDescargaMasiva;

internal static class SatXmlTemplates
{
    public static string GetAuthTemplate(string createdStr, string expiresStr, string tokenUuid, string certBase64)
    {
        return $"<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:u=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd\">" +
               $"<s:Header><o:Security s:mustUnderstand=\"1\" xmlns:o=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd\">" +
               $"<u:Timestamp u:Id=\"_0\"><u:Created>{createdStr}</u:Created><u:Expires>{expiresStr}</u:Expires></u:Timestamp>" +
               $"<o:BinarySecurityToken u:Id=\"{tokenUuid}\" ValueType=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-x509-token-profile-1.0#X509v3\" EncodingType=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-soap-message-security-1.0#Base64Binary\">{certBase64}</o:BinarySecurityToken>" +
               $"</o:Security></s:Header><s:Body><Autentica xmlns=\"http://DescargaMasivaTerceros.gob.mx\"/></s:Body></s:Envelope>";
    }

    public static string GetSolicitaDescargaTemplate(
        string actionOp, 
        string? folio,
        string fechaIniStr, 
        string fechaFinStr, 
        string rfcField, 
        string rfcSolicitante, 
        string tipoSolicitud, 
        string? estadoComprobante)
    {
        string folioAttr = !string.IsNullOrEmpty(folio) 
            ? $"Folio=\"{folio}\" " 
            : "";

        string estadoAttr = !string.IsNullOrEmpty(estadoComprobante) 
            ? $"EstadoComprobante=\"{estadoComprobante}\" " 
            : "";

        // Orden de atributos según especificación del SAT:
        // EstadoComprobante (opcional) -> FechaInicial -> FechaFinal -> Folio (opcional) -> TipoSolicitud -> RfcEmisor/RfcReceptor
        return $"<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:des=\"http://DescargaMasivaTerceros.sat.gob.mx\">" +
               $"<s:Header/><s:Body><des:{actionOp}><des:solicitud {estadoAttr}FechaInicial=\"{fechaIniStr}\" FechaFinal=\"{fechaFinStr}\" {folioAttr}TipoSolicitud=\"{tipoSolicitud}\" {rfcField}=\"{rfcSolicitante}\"/></des:{actionOp}></s:Body></s:Envelope>";
    }

    public static string GetVerificaSolicitudTemplate(string idSolicitud, string rfcSolicitante)
    {
        return $"<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:des=\"http://DescargaMasivaTerceros.sat.gob.mx\">" +
               $"<s:Header/><s:Body><des:VerificaSolicitudDescarga><des:solicitud IdSolicitud=\"{idSolicitud}\" RfcSolicitante=\"{rfcSolicitante}\"/></des:VerificaSolicitudDescarga></s:Body></s:Envelope>";
    }

    public static string GetDescargaPaqueteTemplate(string idPaquete, string rfcSolicitante)
    {
        return $"<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" xmlns:des=\"http://DescargaMasivaTerceros.sat.gob.mx\" xmlns:xd=\"http://www.w3.org/2000/09/xmldsig#\">" +
               $"<s:Header/><s:Body><des:PeticionDescargaMasivaTercerosEntrada><des:peticionDescarga IdPaquete=\"{idPaquete}\" RfcSolicitante=\"{rfcSolicitante}\"/></des:PeticionDescargaMasivaTercerosEntrada></s:Body></s:Envelope>";
    }
}
