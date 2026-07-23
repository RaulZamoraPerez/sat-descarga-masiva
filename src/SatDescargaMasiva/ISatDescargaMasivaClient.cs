using System.Threading.Tasks;
using SatDescargaMasiva.Models;

namespace SatDescargaMasiva;

public interface ISatDescargaMasivaClient
{
    /// <summary>
    /// Obtiene un token de autenticación del SAT. Usa el caché de tokens si está disponible, 
    /// a menos que se fuerce la renovación con <paramref name="forceRefresh"/>.
    /// </summary>
    Task<SatTokenResult> GetTokenAsync(SatCredentials credentials, TipoCfdi tipoCfdi, bool forceRefresh = false);

    /// <summary>
    /// Realiza una solicitud de descarga masiva ante el SAT.
    /// El token de autenticación se resolverá automáticamente desde el caché.
    /// </summary>
    Task<SolicitudDescargaResult> SolicitarDescargaAsync(SatCredentials credentials, SolicitudDescargaRequest request);

    /// <summary>
    /// Realiza una solicitud de descarga masiva usando un token pre-obtenido.
    /// </summary>
    Task<SolicitudDescargaResult> SolicitarDescargaAsync(string token, SatCredentials credentials, SolicitudDescargaRequest request);

    /// <summary>
    /// Verifica el estado de una solicitud de descarga masiva.
    /// El token de autenticación se resolverá automáticamente desde el caché.
    /// </summary>
    Task<VerificacionResult> VerificarSolicitudDescargaAsync(SatCredentials credentials, VerificacionRequest request);

    /// <summary>
    /// Verifica el estado de una solicitud de descarga masiva usando un token pre-obtenido.
    /// </summary>
    Task<VerificacionResult> VerificarSolicitudDescargaAsync(string token, SatCredentials credentials, VerificacionRequest request);

    /// <summary>
    /// Descarga un paquete específico.
    /// El token de autenticación se resolverá automáticamente desde el caché.
    /// </summary>
    Task<DescargaPaqueteResult> DescargarPaqueteAsync(SatCredentials credentials, DescargaPaqueteRequest request);

    /// <summary>
    /// Descarga un paquete específico usando un token pre-obtenido.
    /// </summary>
    Task<DescargaPaqueteResult> DescargarPaqueteAsync(string token, SatCredentials credentials, DescargaPaqueteRequest request);
}
