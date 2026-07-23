using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SatDescargaMasiva.Caching;
using SatDescargaMasiva.Models;
using Xunit;

namespace SatDescargaMasiva.Tests;

public class ClientTests
{
    [Fact]
    public void SatUrlProvider_ShouldReturnCorrectUrlsForCfdi()
    {
        // Act
        var authUrl = SatUrlProvider.GetAuthUrl(TipoCfdi.Normal);
        var requestUrl = SatUrlProvider.GetSolicitudUrl(TipoCfdi.Normal);
        var verifyUrl = SatUrlProvider.GetVerificacionUrl(TipoCfdi.Normal);
        var downloadUrl = SatUrlProvider.GetDescargaUrl(TipoCfdi.Normal);

        // Assert
        Assert.Contains("cfdidescargamasivasolicitud", authUrl);
        Assert.Contains("cfdidescargamasivasolicitud", requestUrl);
        Assert.Contains("cfdidescargamasivasolicitud", verifyUrl);
        Assert.Contains("cfdidescargamasiva.clouda.sat", downloadUrl);
    }

    [Fact]
    public void SatUrlProvider_ShouldReturnCorrectUrlsForRetenciones()
    {
        // Act
        var authUrl = SatUrlProvider.GetAuthUrl(TipoCfdi.Retenciones);
        var requestUrl = SatUrlProvider.GetSolicitudUrl(TipoCfdi.Retenciones);
        var verifyUrl = SatUrlProvider.GetVerificacionUrl(TipoCfdi.Retenciones);
        var downloadUrl = SatUrlProvider.GetDescargaUrl(TipoCfdi.Retenciones);

        // Assert
        Assert.Contains("retendescargamasivasolicitud", authUrl);
        Assert.Contains("retendescargamasivasolicitud", requestUrl);
        Assert.Contains("retendescargamasivasolicitud", verifyUrl);
        Assert.Contains("retendescargamasiva.clouda.sat", downloadUrl);
    }

    [Fact]
    public void SatXmlTemplates_GetAuthTemplate_ShouldMatchStructure()
    {
        // Arrange
        var created = "2026-07-23T00:00:00Z";
        var expires = "2026-07-23T00:05:00Z";
        var uuid = "some-uuid";
        var cert = "some-cert-base64";

        // Act
        var xml = SatXmlTemplates.GetAuthTemplate(created, expires, uuid, cert);

        // Assert
        Assert.Contains("<u:Created>2026-07-23T00:00:00Z</u:Created>", xml);
        Assert.Contains("<u:Expires>2026-07-23T00:05:00Z</u:Expires>", xml);
        Assert.Contains($"u:Id=\"{uuid}\"", xml);
        Assert.Contains(cert, xml);
    }

    [Fact]
    public void SatXmlTemplates_GetSolicitaDescargaTemplate_ShouldIncludeEstadoComprobante_WhenSet()
    {
        // Arrange
        var actionOp = "SolicitaDescargaEmitidos";
        var dateIni = "2026-07-01T00:00:00";
        var dateFin = "2026-07-15T00:00:00";
        var rfcField = "RfcEmisor";
        var rfc = "XAXX010101000";
        var tipoSol = "CFDI";

        // Act
        var xmlWithEstado = SatXmlTemplates.GetSolicitaDescargaTemplate(actionOp, null, dateIni, dateFin, rfcField, rfc, tipoSol, "Vigente");
        var xmlWithoutEstado = SatXmlTemplates.GetSolicitaDescargaTemplate(actionOp, null, dateIni, dateFin, rfcField, rfc, tipoSol, null);

        // Assert
        Assert.Contains("EstadoComprobante=\"Vigente\"", xmlWithEstado);
        Assert.DoesNotContain("EstadoComprobante", xmlWithoutEstado);
        Assert.Contains($"FechaInicial=\"{dateIni}\"", xmlWithEstado);
        Assert.Contains($"FechaFinal=\"{dateFin}\"", xmlWithEstado);
    }

    [Fact]
    public void SatXmlTemplates_GetSolicitaDescargaTemplate_ShouldSupportFolio()
    {
        // Arrange
        var actionOp = "SolicitaDescargaEmitidos";
        var rfcField = "RfcEmisor";
        var rfc = "XAXX010101000";
        var tipoSol = "CFDI";
        var folio = "851C907A-ACD4-406D-A0A3-CC795EF7D651";
        var dateIni = "2026-07-01T00:00:00";
        var dateFin = "2026-07-15T00:00:00";

        // Act
        var xml = SatXmlTemplates.GetSolicitaDescargaTemplate(actionOp, folio, dateIni, dateFin, rfcField, rfc, tipoSol, null);

        // Assert
        Assert.Contains($"Folio=\"{folio}\"", xml);
        Assert.Contains($"TipoSolicitud=\"{tipoSol}\"", xml);
        Assert.Contains($"{rfcField}=\"{rfc}\"", xml);
        Assert.Contains($"FechaInicial=\"{dateIni}\"", xml);
        Assert.Contains($"FechaFinal=\"{dateFin}\"", xml);
        Assert.DoesNotContain("EstadoComprobante", xml);
    }

    [Fact]
    public async Task InMemorySatTokenCache_ShouldStoreAndRetrieveTokens()
    {
        // Arrange
        var cache = new InMemorySatTokenCache();
        var key = "test_key";
        var token = "my_secure_token";

        // Act & Assert
        var empty = await cache.GetAsync(key);
        Assert.Null(empty);

        await cache.SetAsync(key, token, TimeSpan.FromSeconds(2));
        var retrieved = await cache.GetAsync(key);
        Assert.Equal(token, retrieved);

        // Expire the token in cache
        await Task.Delay(2100);
        var expired = await cache.GetAsync(key);
        Assert.Null(expired);
    }

    [Fact]
    public void ServiceCollectionExtensions_ShouldRegisterClientAndDependencies()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddLogging(); // required by SatDescargaMasivaClient logger
        services.AddSatDescargaMasivaClient();
        var provider = services.BuildServiceProvider();

        // Assert
        var cache = provider.GetService<ISatTokenCache>();
        var client = provider.GetService<ISatDescargaMasivaClient>();

        Assert.NotNull(cache);
        Assert.NotNull(client);
        Assert.IsType<InMemorySatTokenCache>(cache);
        Assert.IsType<SatDescargaMasivaClient>(client);
    }

    [Fact]
    public void SatErrorTranslator_ShouldTranslateKnownCodes()
    {
        // Act
        var successMsg = SatErrorTranslator.Translate("5000");
        var throttleMsg = SatErrorTranslator.Translate("5002");
        var activeMsg = SatErrorTranslator.Translate("5005");
        var unknownMsg = SatErrorTranslator.Translate("9999");

        // Assert
        Assert.Contains("aceptada", successMsg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("límite", throttleMsg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("activa", activeMsg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("9999", unknownMsg);
    }

    [Fact]
    public void SatZipUtility_ShouldExtractXmlsInMemory()
    {
        // Arrange
        using var memoryStream = new System.IO.MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(memoryStream, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            var demoEntry = archive.CreateEntry("cfdi_demo.xml");
            using var writer = new System.IO.StreamWriter(demoEntry.Open());
            writer.Write("<cfdi:Comprobante Version=\"4.0\"></cfdi:Comprobante>");
        }

        byte[] zipBytes = memoryStream.ToArray();

        // Act
        var results = SatZipUtility.ExtractXmlsInMemory(zipBytes);

        // Assert
        Assert.Single(results);
        Assert.Equal("cfdi_demo.xml", results[0].FileName);
        Assert.Contains("Version=\"4.0\"", results[0].XmlContent);
    }

    [Fact]
    public void SatZipUtility_ShouldExtractZipFileAndOptionalDelete()
    {
        // Arrange
        var tempZipFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".zip");
        var tempExtractDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        using (var fileStream = new FileStream(tempZipFile, FileMode.Create))
        using (var archive = new System.IO.Compression.ZipArchive(fileStream, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            var demoEntry = archive.CreateEntry("cfdi_file_test.xml");
            using var writer = new System.IO.StreamWriter(demoEntry.Open());
            writer.Write("<cfdi:Comprobante Version=\"4.0\"></cfdi:Comprobante>");
        }

        // Act
        var extractedFiles = SatZipUtility.ExtractZipFileToDirectory(tempZipFile, tempExtractDir, deleteZipAfterExtraction: true);

        // Assert
        Assert.Single(extractedFiles);
        Assert.True(File.Exists(extractedFiles[0]));
        Assert.False(File.Exists(tempZipFile)); // Original ZIP file should be deleted

        // Clean up extracted files
        if (Directory.Exists(tempExtractDir))
        {
            Directory.Delete(tempExtractDir, true);
        }
    }
}
