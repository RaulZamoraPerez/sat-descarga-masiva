using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SatDescargaMasiva;
using SatDescargaMasiva.Models;

namespace TestApi;

public class SatDownloadWorker
{
    private readonly ISatDescargaMasivaClient _satClient;
    private readonly ILogger<SatDownloadWorker> _logger;

    public SatDownloadWorker(ISatDescargaMasivaClient satClient, ILogger<SatDownloadWorker> logger)
    {
        _satClient = satClient;
        _logger = logger;
    }

    public async Task ExecutePollingAndDownloadJobAsync(
        string rfc, 
        byte[] cerBytes, 
        byte[] keyBytes, 
        string password, 
        string idSolicitud, 
        string tipoDescargaStr)
    {
        _logger.LogInformation("[Worker] Iniciando polling en segundo plano para solicitud {IdSolicitud} (RFC: {Rfc})", idSolicitud, rfc);

        try
        {
            using var credentials = SatCredentials.FromBytes(rfc, cerBytes, keyBytes, password);

            var tipoCfdi = TipoCfdi.Normal;
            var pollInterval = TimeSpan.FromSeconds(30);
            var timeout = TimeSpan.FromMinutes(10);

            // Bucle de polling automático de la librería
            var statusResult = await SatDownloadOrchestrator.PollUntilCompleteAsync(
                _satClient, 
                credentials, 
                idSolicitud, 
                tipoCfdi, 
                pollInterval, 
                timeout
            );

            _logger.LogInformation("[Worker] Polling del SAT finalizó con Estado: {Estado} | Mensaje: {Msg}", statusResult.EstadoSolicitud, statusResult.Mensaje);

            if (statusResult.EstadoSolicitud == EstadoSolicitud.Terminada)
            {
                // Ruta para extraer los XMLs
                string targetDir = Path.Combine(AppContext.BaseDirectory, "xmls_descargados", rfc, idSolicitud);

                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                _logger.LogInformation("[Worker] {Count} paquetes generados por el SAT. Iniciando descargas...", statusResult.IdPaquetes.Count);

                foreach (var packageId in statusResult.IdPaquetes)
                {
                    _logger.LogInformation("[Worker] Descargando paquete ZIP {PackageId}...", packageId);
                    
                    var downloadResult = await _satClient.DescargarPaqueteAsync(credentials, new DescargaPaqueteRequest
                    {
                        IdPaquete = packageId,
                        TipoCfdi = tipoCfdi
                    });

                    if (downloadResult.IsSuccess && downloadResult.ArchivoZip != null)
                    {
                        string zipPath = Path.Combine(targetDir, $"{packageId}.zip");
                        await File.WriteAllBytesAsync(zipPath, downloadResult.ArchivoZip);

                        _logger.LogInformation("[Worker] Guardado {PackageId}.zip. Extrayendo XMLs y eliminando archivo ZIP...", packageId);
                        
                        // Usar el método utilitario físico que extrae XMLs y borra el ZIP origen
                        var xmls = SatZipUtility.ExtractZipFileToDirectory(zipPath, targetDir, deleteZipAfterExtraction: true);

                        _logger.LogInformation("[Worker] Paquete {PackageId} descomprimido con éxito. {Count} archivos XML guardados.", packageId, xmls.Count);
                    }
                    else
                    {
                        _logger.LogError("[Worker] Error al descargar paquete {PackageId}: {Msg}", packageId, downloadResult.Mensaje);
                    }
                }

                _logger.LogInformation("[Worker] === PROCESO TERMINADO CON ÉXITO. XMLs guardados en: {Dir} ===", targetDir);
            }
            else
            {
                _logger.LogWarning("[Worker] El SAT rechazó, expiró o no procesó la solicitud a tiempo. Estado final: {Estado}. Mensaje: {Msg}", 
                    statusResult.EstadoSolicitud, statusResult.Mensaje);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Worker] EXCEPCIÓN en proceso de segundo plano para solicitud {IdSolicitud}", idSolicitud);
        }
    }
}
