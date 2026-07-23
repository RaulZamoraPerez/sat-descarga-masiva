using System;
using System.Threading;
using System.Threading.Tasks;
using SatDescargaMasiva.Models;

namespace SatDescargaMasiva;

public static class SatDownloadOrchestrator
{
    /// <summary>
    /// Realiza consultas periódicas asíncronas (polling) al SAT para verificar el estatus de una solicitud
    /// hasta que termine, sea rechazada, expire o exceda el tiempo límite de espera (timeout).
    /// </summary>
    public static async Task<VerificacionResult> PollUntilCompleteAsync(
        ISatDescargaMasivaClient client,
        SatCredentials credentials,
        string idSolicitud,
        TipoCfdi tipoCfdi,
        TimeSpan pollInterval,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        if (client == null) 
            throw new ArgumentNullException(nameof(client));
        
        if (credentials == null) 
            throw new ArgumentNullException(nameof(credentials));
        
        if (string.IsNullOrWhiteSpace(idSolicitud)) 
            throw new ArgumentException("El ID de solicitud es requerido para el polling.", nameof(idSolicitud));

        var request = new VerificacionRequest
        {
            IdSolicitud = idSolicitud,
            TipoCfdi = tipoCfdi
        };

        var startTime = DateTime.UtcNow;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await client.VerificarSolicitudDescargaAsync(credentials, request);

            // Si hay un error de red, de comunicación o un error transitorio del SAT (ej. "Error no controlado"),
            // no abortamos el bucle inmediatamente, sino que seguimos intentando hasta agotar el timeout.
            // Solo abortamos si es un fallo definitivo de estructura o seguridad (firma incorrecta).
            if (!result.IsSuccess)
            {
                if (result.CodigoEstatus == "SOAP_Error" || result.CodigoEstatus == "ErrorFormato")
                {
                    return result;
                }
                
                // Para errores transitorios del SAT, esperamos al siguiente intervalo y reintentamos.
            }
            else
            {
                // Si el SAT ya procesó (Terminada), rechazó o la solicitud venció, retornamos el estatus
                if (result.EstadoSolicitud == EstadoSolicitud.Terminada ||
                    result.EstadoSolicitud == EstadoSolicitud.Rechazada ||
                    result.EstadoSolicitud == EstadoSolicitud.Vencida)
                {
                    return result;
                }
            }

            // Si excedimos el tiempo límite definido
            if (DateTime.UtcNow - startTime > timeout)
            {
                return new VerificacionResult(
                    "Timeout", 
                    EstadoSolicitud.Desconocida, 
                    $"Se agotó el tiempo de espera ({timeout.TotalMinutes} minutos) antes de obtener una respuesta definitiva del SAT.",
                    result.IdPaquetes, 
                    result.NumeroCfdis, 
                    false
                );
            }

            // Esperar el intervalo configurado antes del siguiente reintento
            await Task.Delay(pollInterval, cancellationToken);
        }
    }
}
