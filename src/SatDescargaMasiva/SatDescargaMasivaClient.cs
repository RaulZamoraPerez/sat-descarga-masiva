using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SatDescargaMasiva.Caching;
using SatDescargaMasiva.Models;

namespace SatDescargaMasiva;

public class SatDescargaMasivaClient : ISatDescargaMasivaClient
{
    private static readonly HttpClient _defaultHttpClient = new();
    private readonly HttpClient _httpClient;
    private readonly ISatTokenCache _tokenCache;
    private readonly ILogger<SatDescargaMasivaClient> _logger;

    public SatDescargaMasivaClient(
        HttpClient? httpClient = null,
        ISatTokenCache? tokenCache = null,
        ILogger<SatDescargaMasivaClient>? logger = null)
    {
        _httpClient = httpClient ?? _defaultHttpClient;
        _tokenCache = tokenCache ?? new InMemorySatTokenCache();
        _logger = logger ?? NullLogger<SatDescargaMasivaClient>.Instance;
    }

    public async Task<SatTokenResult> GetTokenAsync(SatCredentials credentials, TipoCfdi tipoCfdi, bool forceRefresh = false)
    {
        string cacheKey = $"sat_token_{credentials.Rfc}_{tipoCfdi}";

        if (!forceRefresh)
        {
            var cachedToken = await _tokenCache.GetAsync(cacheKey);
            if (!string.IsNullOrEmpty(cachedToken))
            {
                _logger.LogDebug("[SatDescargaMasiva] Token obtenido desde caché para RFC={Rfc}, TipoCfdi={TipoCfdi}", credentials.Rfc, tipoCfdi);
                return new SatTokenResult(cachedToken, DateTime.UtcNow.AddMinutes(4), true, "5000", "Token recuperado de caché");
            }
        }

        return await AuthenticateWithSatDirectlyAsync(credentials, tipoCfdi, cacheKey);
    }

    private async Task<SatTokenResult> AuthenticateWithSatDirectlyAsync(SatCredentials credentials, TipoCfdi tipoCfdi, string cacheKey)
    {
        try
        {
            _logger.LogInformation("[SatDescargaMasiva] Iniciando autenticación directa con el SAT. RFC={Rfc}, TipoCfdi={TipoCfdi}", credentials.Rfc, tipoCfdi);

            var now = DateTime.UtcNow;
            var createdStr = now.ToString("yyyy-MM-ddTHH:mm:ss.000Z");
            var expiresStr = now.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ss.000Z");
            var tokenUuid = "uuid-" + Guid.NewGuid().ToString().ToLower() + "-1";
            var certBase64 = Convert.ToBase64String(credentials.Certificate.RawData);

            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            xmlDoc.LoadXml(SatXmlTemplates.GetAuthTemplate(createdStr, expiresStr, tokenUuid, certBase64));
            SatXmlSigner.SignAuthRequest(xmlDoc, credentials.Certificate, tokenUuid);

            var url = SatUrlProvider.GetAuthUrl(tipoCfdi);
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StringContent(xmlDoc.OuterXml, new UTF8Encoding(false), "text/xml");
            request.Headers.TryAddWithoutValidation("SOAPAction", "\"http://DescargaMasivaTerceros.gob.mx/IAutenticacion/Autentica\"");

            var response = await _httpClient.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("[SatDescargaMasiva] Autenticación fallida con código HTTP {Status}", (int)response.StatusCode);
                return new SatTokenResult("", DateTime.MinValue, false, $"HTTP_{(int)response.StatusCode}", "Error en respuesta HTTP del SAT");
            }

            var docRes = new XmlDocument();
            docRes.LoadXml(content);
            var resultNode = docRes.GetElementsByTagName("autenticaresult")[0] 
                          ?? docRes.GetElementsByTagName("AutenticaResult")[0];
            var token = resultNode?.InnerText ?? "";

            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("[SatDescargaMasiva] HTTP 200 de autenticación pero token vacío.");
                return new SatTokenResult("", DateTime.MinValue, false, "TokenVacio", "El SAT respondió con un token vacío.");
            }

            // Guardar en cache por 4 minutos (el token expira en 5 minutos en el SAT)
            await _tokenCache.SetAsync(cacheKey, token, TimeSpan.FromMinutes(4));
            _logger.LogInformation("[SatDescargaMasiva] Autenticación exitosa. Token obtenido (Largo={Length})", token.Length);

            return new SatTokenResult(token, now.AddMinutes(5), true, "5000", "Autenticación exitosa");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SatDescargaMasiva] Excepción al autenticar con el SAT para RFC={Rfc}, TipoCfdi={TipoCfdi}", credentials.Rfc, tipoCfdi);
            return new SatTokenResult("", DateTime.MinValue, false, "Excepcion", ex.Message);
        }
    }

    public async Task<SolicitudDescargaResult> SolicitarDescargaAsync(SatCredentials credentials, SolicitudDescargaRequest request)
    {
        var tokenResult = await GetTokenAsync(credentials, request.TipoCfdi);
        if (!tokenResult.IsSuccess)
        {
            return new SolicitudDescargaResult("", tokenResult.CodigoEstatus, $"Error de autenticación: {tokenResult.Mensaje}", false);
        }
        return await SolicitarDescargaAsync(tokenResult.Token, credentials, request);
    }

    public async Task<SolicitudDescargaResult> SolicitarDescargaAsync(string token, SatCredentials credentials, SolicitudDescargaRequest request)
    {
        try
        {
            bool isRecibidos = request.TipoDescarga == TipoDescarga.Recibidos;
            string actionOp = isRecibidos ? "SolicitaDescargaRecibidos" : "SolicitaDescargaEmitidos";
            string soapAction = $"\"http://DescargaMasivaTerceros.sat.gob.mx/ISolicitaDescargaService/{actionOp}\"";
            
            string fechaIniStr = request.FechaInicio.ToString("yyyy-MM-ddTHH:mm:ss");
            string fechaFinStr = request.FechaFin.ToString("yyyy-MM-ddTHH:mm:ss");
            string rfcField = isRecibidos ? "RfcReceptor" : "RfcEmisor";

            string tipoSolStr = request.TipoSolicitud == TipoSolicitud.Metadata ? "Metadata" : "CFDI";
            string? estadoCompStr = request.EstadoComprobante switch
            {
                EstadoComprobante.Vigente => "Vigente",
                EstadoComprobante.Cancelado => "Cancelado",
                _ => null
            };

            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            xmlDoc.LoadXml(SatXmlTemplates.GetSolicitaDescargaTemplate(
                actionOp, 
                request.Folio,
                fechaIniStr, 
                fechaFinStr, 
                rfcField, 
                credentials.Rfc, 
                tipoSolStr, 
                estadoCompStr));

            SatXmlSigner.SignRequest(xmlDoc, credentials.Certificate, "des:solicitud");

            var url = SatUrlProvider.GetSolicitudUrl(request.TipoCfdi);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Content = new StringContent(xmlDoc.OuterXml, Encoding.UTF8, "text/xml");
            httpRequest.Headers.TryAddWithoutValidation("SOAPAction", soapAction);
            httpRequest.Headers.TryAddWithoutValidation("Authorization", $"WRAP access_token=\"{token}\"");

            var response = await _httpClient.SendAsync(httpRequest);
            var respContent = await response.Content.ReadAsStringAsync();

            var respDoc = new XmlDocument();
            respDoc.LoadXml(respContent);

            var resNode = respDoc.GetElementsByTagName($"{actionOp}Result")[0] 
                       ?? respDoc.GetElementsByTagName("SolicitaDescargaResult")[0]
                       ?? respDoc.GetElementsByTagName("SolicitaDescargaEmitidosResult")[0]
                       ?? respDoc.GetElementsByTagName("SolicitaDescargaRecibidosResult")[0];

            if (resNode == null)
            {
                var faultNode = respDoc.GetElementsByTagName("s:Fault")[0] ?? respDoc.GetElementsByTagName("Fault")[0];
                if (faultNode != null)
                {
                    var faultCode = faultNode["faultcode"]?.InnerText ?? "Desconocido";
                    var faultString = faultNode["faultstring"]?.InnerText ?? "Error SOAP interno del SAT";
                    _logger.LogWarning("[SatDescargaMasiva] Solicitud rechazada por SOAP Fault. Código: {Code}, Mensaje: {Msg}", faultCode, faultString);
                    return new SolicitudDescargaResult("", $"SOAP_{faultCode}", faultString, false);
                }

                return new SolicitudDescargaResult("", "ErrorFormato", "La respuesta del SAT no tiene el formato esperado.", false);
            }

            var idSolicitud = resNode.Attributes?["IdSolicitud"]?.Value ?? "";
            var codEstatus = resNode.Attributes?["CodEstatus"]?.Value ?? "";
            var mensaje = resNode.Attributes?["Mensaje"]?.Value ?? "";

            bool isSuccess = codEstatus == "5000";

            return new SolicitudDescargaResult(idSolicitud, codEstatus, mensaje, isSuccess);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SatDescargaMasiva] Excepción al solicitar descarga para RFC={Rfc}", credentials.Rfc);
            return new SolicitudDescargaResult("", "Excepcion", ex.Message, false);
        }
    }

    public async Task<VerificacionResult> VerificarSolicitudDescargaAsync(SatCredentials credentials, VerificacionRequest request)
    {
        var tokenResult = await GetTokenAsync(credentials, request.TipoCfdi);
        if (!tokenResult.IsSuccess)
        {
            return new VerificacionResult(tokenResult.CodigoEstatus, EstadoSolicitud.Desconocida, $"Error de autenticación: {tokenResult.Mensaje}", new List<string>(), 0, false);
        }
        return await VerificarSolicitudDescargaAsync(tokenResult.Token, credentials, request);
    }

    public async Task<VerificacionResult> VerificarSolicitudDescargaAsync(string token, SatCredentials credentials, VerificacionRequest request)
    {
        try
        {
            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            xmlDoc.LoadXml(SatXmlTemplates.GetVerificaSolicitudTemplate(request.IdSolicitud, credentials.Rfc));

            SatXmlSigner.SignRequest(xmlDoc, credentials.Certificate, "des:solicitud");

            var url = SatUrlProvider.GetVerificacionUrl(request.TipoCfdi);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Content = new StringContent(xmlDoc.OuterXml, Encoding.UTF8, "text/xml");
            httpRequest.Headers.TryAddWithoutValidation("SOAPAction", "\"http://DescargaMasivaTerceros.sat.gob.mx/IVerificaSolicitudDescargaService/VerificaSolicitudDescarga\"");
            httpRequest.Headers.TryAddWithoutValidation("Authorization", $"WRAP access_token=\"{token}\"");

            var response = await _httpClient.SendAsync(httpRequest);
            var content = await response.Content.ReadAsStringAsync();

            var respDoc = new XmlDocument();
            respDoc.LoadXml(content);

            var resNode = respDoc.GetElementsByTagName("VerificaSolicitudDescargaResult")[0] as XmlElement;
            if (resNode == null)
            {
                var faultNode = respDoc.GetElementsByTagName("s:Fault")[0] ?? respDoc.GetElementsByTagName("Fault")[0];
                if (faultNode != null)
                {
                    var faultString = faultNode["faultstring"]?.InnerText ?? "Error SOAP interno del SAT";
                    return new VerificacionResult("SOAP_Error", EstadoSolicitud.Desconocida, faultString, new List<string>(), 0, false);
                }
                return new VerificacionResult("ErrorFormato", EstadoSolicitud.Desconocida, "La respuesta del SAT no tiene el formato esperado.", new List<string>(), 0, false);
            }

            var codEstatus = resNode.GetAttribute("CodEstatus");
            var estadoSolStr = resNode.GetAttribute("EstadoSolicitud");
            var mensaje = resNode.GetAttribute("Mensaje");

            var numCfdisAttr = resNode.GetAttribute("NumeroCFDIs");
            int.TryParse(numCfdisAttr, out var numCfdis);

            var packageIds = respDoc.GetElementsByTagName("IdPaquete").Cast<XmlNode>().Select(n => n.InnerText).ToList();
            if (!packageIds.Any())
            {
                var idsNode = respDoc.GetElementsByTagName("IdsPaquetes")[0];
                if (idsNode != null && !string.IsNullOrEmpty(idsNode.InnerText))
                {
                    packageIds.Add(idsNode.InnerText);
                }
            }

            var estadoSolicitud = ParseEstadoSolicitud(estadoSolStr);
            bool isSuccess = codEstatus == "5000";

            return new VerificacionResult(codEstatus, estadoSolicitud, mensaje, packageIds, numCfdis, isSuccess);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SatDescargaMasiva] Excepción al verificar solicitud {IdSolicitud}", request.IdSolicitud);
            return new VerificacionResult("Excepcion", EstadoSolicitud.Desconocida, ex.Message, new List<string>(), 0, false);
        }
    }

    public async Task<DescargaPaqueteResult> DescargarPaqueteAsync(SatCredentials credentials, DescargaPaqueteRequest request)
    {
        var tokenResult = await GetTokenAsync(credentials, request.TipoCfdi);
        if (!tokenResult.IsSuccess)
        {
            return new DescargaPaqueteResult(tokenResult.CodigoEstatus, $"Error de autenticación: {tokenResult.Mensaje}", null, false);
        }
        return await DescargarPaqueteAsync(tokenResult.Token, credentials, request);
    }

    public async Task<DescargaPaqueteResult> DescargarPaqueteAsync(string token, SatCredentials credentials, DescargaPaqueteRequest request)
    {
        try
        {
            var xmlDoc = new XmlDocument { PreserveWhitespace = true };
            xmlDoc.LoadXml(SatXmlTemplates.GetDescargaPaqueteTemplate(request.IdPaquete, credentials.Rfc));

            SatXmlSigner.SignRequest(xmlDoc, credentials.Certificate, "des:peticionDescarga");

            var url = SatUrlProvider.GetDescargaUrl(request.TipoCfdi);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Content = new StringContent(xmlDoc.OuterXml, new UTF8Encoding(false), "text/xml");
            
            httpRequest.Headers.TryAddWithoutValidation("SOAPAction", "\"http://DescargaMasivaTerceros.sat.gob.mx/IDescargaMasivaTercerosService/Descargar\"");
            
            var hostName = new Uri(url).Host;
            httpRequest.Headers.Host = hostName;
            httpRequest.Headers.Add("Authorization", $"WRAP access_token=\"{token}\"");

            var response = await _httpClient.SendAsync(httpRequest);
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return new DescargaPaqueteResult($"HTTP_{(int)response.StatusCode}", content, null, false);
            }

            var respDoc = new XmlDocument();
            respDoc.LoadXml(content);

            var headerResp = respDoc.GetElementsByTagName("h:respuesta")[0] 
                          ?? respDoc.GetElementsByTagName("respuesta")[0];

            if (headerResp != null)
            {
                var cod = headerResp.Attributes?["CodEstatus"]?.Value;
                var msg = headerResp.Attributes?["Mensaje"]?.Value;

                if (!string.IsNullOrEmpty(cod) && cod != "5000")
                {
                    _logger.LogWarning("[SatDescargaMasiva] El SAT devolvió error en Header de descarga para paquete {PackageId}: {CodEstatus} - {Mensaje}", 
                        request.IdPaquete, cod, msg);
                    return new DescargaPaqueteResult(cod, msg ?? "Error en Header", null, false);
                }
            }

            var resNode = respDoc.GetElementsByTagName("DescargarResult")[0]
                       ?? respDoc.GetElementsByTagName("RespuestaDescargaMasivaTercerosSalida")[0];

            var pkgNode = respDoc.GetElementsByTagName("Paquete")[0];
            var pkg = pkgNode?.InnerText;

            var codEstatus = resNode?.Attributes?["CodEstatus"]?.Value 
                          ?? headerResp?.Attributes?["CodEstatus"]?.Value 
                          ?? "Error";

            var mensaje = resNode?.Attributes?["Mensaje"]?.Value 
                       ?? headerResp?.Attributes?["Mensaje"]?.Value 
                       ?? "Sin mensaje";

            if (!string.IsNullOrEmpty(pkg))
            {
                return new DescargaPaqueteResult("5000", "Exito", Convert.FromBase64String(pkg), true);
            }

            return new DescargaPaqueteResult(codEstatus, mensaje, null, false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SatDescargaMasiva] Excepción al descargar paquete {PackageId}", request.IdPaquete);
            return new DescargaPaqueteResult("Excepcion", ex.Message, null, false);
        }
    }

    private EstadoSolicitud ParseEstadoSolicitud(string value)
    {
        return value switch
        {
            "1" => EstadoSolicitud.Aceptada,
            "2" => EstadoSolicitud.EnProceso,
            "3" => EstadoSolicitud.Terminada,
            "4" => EstadoSolicitud.Rechazada,
            "5" => EstadoSolicitud.Vencida,
            _ => int.TryParse(value, out var intVal) && Enum.IsDefined(typeof(EstadoSolicitud), intVal) 
                 ? (EstadoSolicitud)intVal 
                 : EstadoSolicitud.Desconocida
        };
    }
}
