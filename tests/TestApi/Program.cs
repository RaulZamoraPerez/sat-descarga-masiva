using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Hangfire;
using Hangfire.MemoryStorage;
using SatDescargaMasiva;
using SatDescargaMasiva.Models;
using TestApi;

var builder = WebApplication.CreateBuilder(args);

// 1. Registrar Cliente de Descarga Masiva del SAT
builder.Services.AddSatDescargaMasivaClient();

// 2. Registrar el Worker de Hangfire
builder.Services.AddScoped<SatDownloadWorker>();

// 3. Configurar Hangfire con Almacenamiento en Memoria (Lite/No DB)
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseMemoryStorage());

builder.Services.AddHangfireServer();

var app = builder.Build();

// 4. Agregar Dashboard de Hangfire para visualización en tiempo real
app.UseHangfireDashboard("/hangfire");

app.UseHttpsRedirection();

// Endpoint de prueba básico
app.MapGet("/", () => Results.Text("API de Prueba SAT Descarga Masiva corriendo.\nAccede a /hangfire para ver la cola de segundo plano."));

// Endpoint POST para iniciar el flujo de solicitud y descarga asíncrona
app.MapPost("/api/descargar", async (HttpRequest request, IBackgroundJobClient backgroundJobs, ISatDescargaMasivaClient satClient) =>
{
    try
    {
        var form = await request.ReadFormAsync();
        
        string rfc = form["rfc"].ToString();
        string password = form["password"].ToString();
        string tipoDescargaStr = form["tipoDescarga"].ToString(); // "Emitidos" o "Recibidos"
        string uuid = form["folio"].ToString(); // Opcional (Folio Fiscal)

        var cerFile = form.Files["cerFile"];
        var keyFile = form.Files["keyFile"];

        if (string.IsNullOrEmpty(rfc) || string.IsNullOrEmpty(password) || cerFile == null || keyFile == null)
        {
            return Results.BadRequest(new { success = false, message = "Faltan parámetros obligatorios (rfc, password, cerFile, keyFile)." });
        }

        // Leer fechas opcionales
        DateTime fechaInicio = DateTime.Today.AddDays(-5);
        DateTime fechaFin = DateTime.Today;
        if (DateTime.TryParse(form["fechaInicio"], out var dtIni)) fechaInicio = dtIni;
        if (DateTime.TryParse(form["fechaFin"], out var dtFin)) fechaFin = dtFin;

        // Convertir archivos a bytes
        using var cerMs = new MemoryStream();
        await cerFile.CopyToAsync(cerMs);
        byte[] cerBytes = cerMs.ToArray();

        using var keyMs = new MemoryStream();
        await keyFile.CopyToAsync(keyMs);
        byte[] keyBytes = keyMs.ToArray();

        // 1. Inicializar credenciales y solicitar descarga masiva
        using var credentials = SatCredentials.FromBytes(rfc, cerBytes, keyBytes, password);

        var solicitRequest = new SolicitudDescargaRequest
        {
            Folio = string.IsNullOrEmpty(uuid) ? null : uuid,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            TipoDescarga = tipoDescargaStr.Equals("Recibidos", StringComparison.OrdinalIgnoreCase) ? TipoDescarga.Recibidos : TipoDescarga.Emitidos,
            TipoCfdi = TipoCfdi.Normal,
            TipoSolicitud = TipoSolicitud.Cfdi
        };

        var satResponse = await satClient.SolicitarDescargaAsync(credentials, solicitRequest);

        if (!satResponse.IsSuccess)
        {
            return Results.Json(new { success = false, message = satResponse.Mensaje, code = satResponse.CodigoEstatus }, statusCode: 400);
        }

        // 2. Programar el Job de Hangfire pasándole las credenciales en bytes para correr el polling y la extracción en segundo plano
        string jobId = backgroundJobs.Enqueue<SatDownloadWorker>(
            x => x.ExecutePollingAndDownloadJobAsync(rfc, cerBytes, keyBytes, password, satResponse.IdSolicitud, tipoDescargaStr)
        );

        return Results.Ok(new
        {
            success = true,
            message = "Solicitud aceptada por el SAT. Se programó el Job de Hangfire en segundo plano para verificar y descargar los XMLs.",
            idSolicitud = satResponse.IdSolicitud,
            hangfireJobId = jobId,
            verificarDashboardEn = "/hangfire"
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new { success = false, message = $"Error en el servidor: {ex.Message}" }, statusCode: 500);
    }
})
.DisableAntiforgery();

app.Run();
