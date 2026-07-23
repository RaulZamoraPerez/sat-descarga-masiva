using System;
using System.IO;
using System.Threading.Tasks;
using SatDescargaMasiva;
using SatDescargaMasiva.Models;

namespace PruebaConexion;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Iniciando Pruebas de Multi-Compatibilidad (CFDI Normal y Retenciones) ===");

        string rfc = "PEGA730105IZ2";
        string password = "gama0105";
        string baseDir = @"c:\Users\Hewlett Packard\Desktop\proyectos\nuget";
        
        string cerPath = Path.Combine(baseDir, "tests", "TestApi", "efirma", "pega730105iz2.cer");
        string keyPath = Path.Combine(baseDir, "tests", "TestApi", "efirma", "Claveprivada_FIEL_PEGA730105IZ2_20240515_111502.key");

        if (!File.Exists(cerPath) || !File.Exists(keyPath))
        {
            Console.WriteLine("[Error] Archivos no encontrados.");
            return;
        }

        try
        {
            byte[] cerBytes = await File.ReadAllBytesAsync(cerPath);
            byte[] keyBytes = await File.ReadAllBytesAsync(keyPath);

            using var credentials = SatCredentials.FromBytes(rfc, cerBytes, keyBytes, password);
            var client = new SatDescargaMasivaClient();

            // 1. Probar Autenticación CFDI Normal
            Console.WriteLine("\n[Prueba 1] Autenticación para CFDI Normal...");
            var tokenNormal = await client.GetTokenAsync(credentials, TipoCfdi.Normal);
            if (tokenNormal.IsSuccess)
            {
                Console.WriteLine($" 👉 [ÉXITO] Token Normal obtenido: {tokenNormal.Token.Substring(0, 40)}...");
            }
            else
            {
                Console.WriteLine($" 👉 [FALLO] Código: {tokenNormal.CodigoEstatus} | Mensaje: {tokenNormal.Mensaje}");
            }

            // 2. Probar Autenticación CFDI Retenciones
            Console.WriteLine("\n[Prueba 2] Autenticación para CFDI Retenciones (Endpoint Separado)...");
            var tokenRet = await client.GetTokenAsync(credentials, TipoCfdi.Retenciones);
            if (tokenRet.IsSuccess)
            {
                Console.WriteLine($" 👉 [ÉXITO] Token Retenciones obtenido: {tokenRet.Token.Substring(0, 40)}...");
            }
            else
            {
                Console.WriteLine($" 👉 [FALLO] Código: {tokenRet.CodigoEstatus} | Mensaje: {tokenRet.Mensaje}");
            }

            // Rango de fechas de prueba
            DateTime inicio = new DateTime(2025, 9, 24, 0, 0, 0);
            DateTime fin = new DateTime(2025, 9, 26, 23, 59, 59);

            // 3. Probar Solicitud CFDI Normal (Emitidos)
            Console.WriteLine("\n[Prueba 3] Solicitud de Descarga para CFDI Normal (Emitidos)...");
            var reqNormal = new SolicitudDescargaRequest
            {
                FechaInicio = inicio,
                FechaFin = fin,
                TipoDescarga = TipoDescarga.Emitidos,
                TipoCfdi = TipoCfdi.Normal,
                TipoSolicitud = TipoSolicitud.Cfdi,
                EstadoComprobante = EstadoComprobante.Vigente
            };
            var solNormal = await client.SolicitarDescargaAsync(credentials, reqNormal);
            if (solNormal.IsSuccess)
            {
                Console.WriteLine($" 👉 [ÉXITO] Solicitud creada. IdSolicitud: {solNormal.IdSolicitud} | Código SAT: {solNormal.CodigoEstatus}");
            }
            else
            {
                Console.WriteLine($" 👉 [RESPUESTA/RECHAZO] Código SAT: {solNormal.CodigoEstatus} | Mensaje: {solNormal.Mensaje}");
            }

            // 4. Probar Solicitud CFDI Retenciones (Emitidos)
            Console.WriteLine("\n[Prueba 4] Solicitud de Descarga para CFDI Retenciones (Emitidos - Endpoint Separado)...");
            var reqRet = new SolicitudDescargaRequest
            {
                FechaInicio = inicio,
                FechaFin = fin,
                TipoDescarga = TipoDescarga.Emitidos,
                TipoCfdi = TipoCfdi.Retenciones,
                TipoSolicitud = TipoSolicitud.Cfdi
            };
            var solRet = await client.SolicitarDescargaAsync(credentials, reqRet);
            if (solRet.IsSuccess)
            {
                Console.WriteLine($" 👉 [ÉXITO] Solicitud creada. IdSolicitud: {solRet.IdSolicitud} | Código SAT: {solRet.CodigoEstatus}");
            }
            else
            {
                Console.WriteLine($" 👉 [RESPUESTA/RECHAZO] Código SAT: {solRet.CodigoEstatus} | Mensaje: {solRet.Mensaje}");
            }

            Console.WriteLine("\n==================================================");
            Console.WriteLine("¡PRUEBAS DE MULTI-COMPATIBILIDAD COMPLETADAS!");
            Console.WriteLine("==================================================");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error inesperado: {ex.Message}");
        }
    }
}
