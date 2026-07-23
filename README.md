<div align="center">
<img class="notranslate" translate="no" src="https://raw.githubusercontent.com/RaulZamoraPerez/sat-descarga-masiva/main/icon.png" alt="SatCatch Logo" width="128" height="128" />

# SatCatch

### Librería .NET para el Servicio de Descarga Masiva del SAT México

Compatibilidad nativa con .NET 8.0 y .NET 9.0 sin dependencias externas.

[![NuGet](https://img.shields.io/nuget/v/SatCatch.svg?style=flat-square&color=004880&label=NuGet)](https://www.nuget.org/packages/SatCatch)
[![Downloads](https://img.shields.io/nuget/dt/SatCatch.svg?style=flat-square&color=success)](https://www.nuget.org/packages/SatCatch)
[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%209.0-512BD4?style=flat-square)](#)
[![License](https://img.shields.io/badge/license-MIT-blue.svg?style=flat-square)](#licencia-y-exclusión-de-responsabilidad)

</div>

---

## Características de la Librería

* Cero dependencias externas: Desarrollada exclusivamente con las librerías oficiales de Microsoft.
* Caché automático de tokens: Reutiliza el token de acceso activo y evita peticiones redundantes al SAT utilizando la interfaz ISatTokenCache.
* Extracción flexible de XMLs: Permite realizar la descompresión directamente a disco con auto-limpieza del archivo ZIP o extraer en memoria para entornos serverless.
* Traducción de errores: Mapea códigos SOAP y HTTP del SAT a mensajes comprensibles en español.
* Orquestador asíncrono: Incluye lógica de consulta continua (polling) resiliente a fallos de red temporales y retrasos en la infraestructura del SAT.
* Multi-compatibilidad: Soporte para CFDI Normal, CFDI de Retenciones, búsquedas por fechas y consultas por Folio Fiscal (UUID).

---

## Instalación

Para instalar el paquete en su proyecto, ejecute el siguiente comando en la consola de NuGet:

```bash
dotnet add package SatCatch
```

---

## API Reference y Guía de Uso

### 1. Inicialización de Credenciales (SatCredentials)

La clase SatCredentials encapsula la e.firma. Implementa IDisposable para asegurar la liberación inmediata de los recursos criptográficos del sistema operativo.

```csharp
using SatDescargaMasiva;

// Cargar archivos en memoria
byte[] cerBytes = File.ReadAllBytes("ruta_certificado.cer");
byte[] keyBytes = File.ReadAllBytes("ruta_llave.key");
string password = "mi_contraseña";

using var credentials = SatCredentials.FromBytes(
    rfc: "PEGA730105IZ2",
    cerBytes: cerBytes,
    keyBytes: keyBytes,
    password: password
);
```

### 2. Inyección de Dependencias (ServiceCollection)

Para utilizar el cliente en aplicaciones ASP.NET Core o Worker Services, regístrelo mediante el método de extensión:

```csharp
using Microsoft.Extensions.DependencyInjection;

// Registra ISatDescargaMasivaClient y el caché en memoria por defecto
builder.Services.AddSatDescargaMasivaClient();
```

### 3. Cliente de Descarga Masiva (SatDescargaMasivaClient)

La clase SatDescargaMasivaClient es la interfaz principal para comunicarse con los servicios del SAT.

#### Solicitar Descarga (SolicitarDescargaAsync)

Inicia una solicitud de descarga masiva ante el SAT. Admite criterios por fechas o por Folio Fiscal (UUID).

```csharp
using SatDescargaMasiva.Models;

var client = new SatDescargaMasivaClient();

// Ejemplo A: Búsqueda por Rango de Fechas
var reqFechas = new SolicitudDescargaRequest
{
    FechaInicio = DateTime.Today.AddDays(-5),
    FechaFin = DateTime.Today,
    TipoDescarga = TipoDescarga.Recibidos,
    TipoCfdi = TipoCfdi.Normal,
    TipoSolicitud = TipoSolicitud.Cfdi,
    EstadoComprobante = EstadoComprobante.Vigente
};

var result = await client.SolicitarDescargaAsync(credentials, reqFechas);

if (result.IsSuccess)
{
    Console.WriteLine($"Solicitud Aceptada. IdSolicitud: {result.IdSolicitud}");
}
```

```csharp
// Ejemplo B: Búsqueda por Folio Fiscal (UUID)
var reqUuid = new SolicitudDescargaRequest
{
    Folio = "851C907A-ACD4-406D-A0A3-CC795EF7D651",
    FechaInicio = new DateTime(2022, 12, 1),
    FechaFin = new DateTime(2022, 12, 31),
    TipoDescarga = TipoDescarga.Emitidos,
    TipoCfdi = TipoCfdi.Normal,
    TipoSolicitud = TipoSolicitud.Cfdi
};

var result = await client.SolicitarDescargaAsync(credentials, reqUuid);
```

#### Verificar Solicitud (VerificarSolicitudDescargaAsync)

Consulta el estatus de procesamiento del SAT para un IdSolicitud específico.

```csharp
var verifRequest = new VerificacionRequest
{
    IdSolicitud = "id_solicitud_anterior",
    TipoCfdi = TipoCfdi.Normal
};

var verifResult = await client.VerificarSolicitudDescargaAsync(credentials, verifRequest);

if (verifResult.IsSuccess)
{
    Console.WriteLine($"Estado de solicitud: {verifResult.EstadoSolicitud}"); // Terminada, EnProceso, Aceptada
    Console.WriteLine($"Cantidad de XMLs: {verifResult.NumeroCfdis}");
    Console.WriteLine($"Paquetes a descargar: {verifResult.IdPaquetes.Count}");
}
```

#### Descargar Paquete (DescargarPaqueteAsync)

Descarga el archivo ZIP correspondiente a un IdPaquete una vez que la solicitud está en estado Terminada.

```csharp
var downloadReq = new DescargaPaqueteRequest
{
    IdPaquete = "paquete_id_obtenido",
    TipoCfdi = TipoCfdi.Normal
};

var downloadResult = await client.DescargarPaqueteAsync(credentials, downloadReq);

if (downloadResult.IsSuccess && downloadResult.ArchivoZip != null)
{
    // El archivo ZIP está listo como byte[]
    File.WriteAllBytes("paquete.zip", downloadResult.ArchivoZip);
}
```

---

### 4. Orquestación Asíncrona (SatDownloadOrchestrator)

Clase utilitaria para realizar consultas continuas (polling) al SAT en segundo plano hasta completar el procesamiento. Soporta la tolerancia y reintentos ante fallos temporales de comunicación o base de datos del SAT.

```csharp
using SatDescargaMasiva;

// Realiza consultas cada 60 segundos con un tiempo máximo de espera de 15 minutos
var orchestratorResult = await SatDownloadOrchestrator.PollUntilCompleteAsync(
    client,
    credentials,
    idSolicitud: "id_solicitud",
    TipoCfdi.Normal,
    pollInterval: TimeSpan.FromSeconds(60),
    timeout: TimeSpan.FromMinutes(15)
);

if (orchestratorResult.EstadoSolicitud == EstadoSolicitud.Terminada)
{
    Console.WriteLine("La solicitud ha sido procesada por el SAT.");
}
```

---

### 5. Descompresión de Paquetes (SatZipUtility)

Ofrece utilidades optimizadas para extraer comprobantes de los archivos ZIP del SAT.

#### Extracción física con limpieza automática

Extrae todos los archivos XML en una ruta específica y elimina el archivo ZIP de inmediato para optimizar espacio en disco.

```csharp
using SatDescargaMasiva;

List<string> rutasXmlExtraidos = SatZipUtility.ExtractZipFileToDirectory(
    zipFilePath: "ruta/archivo.zip",
    targetDirectory: "ruta/destino",
    deleteZipAfterExtraction: true // Elimina el archivo ZIP origen tras descomprimir
);
```

#### Extracción en memoria (Serverless)

Extrae los archivos XML directamente a memoria como strings. No requiere permisos de escritura en disco.

```csharp
using SatDescargaMasiva;

List<(string FileName, string XmlContent)> xmlsInMemory = SatZipUtility.ExtractXmlsInMemory(zipBytes);

foreach (var xml in xmlsInMemory)
{
    Console.WriteLine($"Archivo: {xml.FileName}");
    Console.WriteLine($"XML: {xml.XmlContent}");
}
```

---

### 6. Traducción de Errores (SatErrorTranslator)

Clase utilitaria para convertir códigos de error devueltos por los servicios del SAT en mensajes descriptivos en español.

```csharp
using SatDescargaMasiva;

string mensajeEnEspanol = SatErrorTranslator.Translate("5002");
// Retorna: "Se ha agotado el límite de solicitudes para este periodo."
```

---

## Caching Personalizado

Por defecto, la librería utiliza memoria (InMemorySatTokenCache). Para utilizar un caché compartido (por ejemplo, Redis o una Base de Datos), implemente la interfaz ISatTokenCache y regístrela en el contenedor de servicios:

```csharp
using System;
using System.Threading.Tasks;
using SatDescargaMasiva.Caching;

public class RedisTokenCache : ISatTokenCache
{
    public async Task<string?> GetAsync(string key)
    {
        // Obtener del servidor de Redis
    }

    public async Task SetAsync(string key, string token, TimeSpan expiration)
    {
        // Guardar en Redis con expiración
    }
}

// En el archivo de configuración de servicios (Program.cs)
builder.Services.AddSingleton<ISatTokenCache, RedisTokenCache>();
```

---

## Licencia y Exclusión de Responsabilidad

Este proyecto está licenciado bajo la Licencia MIT.

### Exclusión de Responsabilidad (Disclaimer)
Esta librería es una herramienta independiente y no tiene relación oficial, patrocinio ni respaldo del Servicio de Administración Tributaria (SAT) de México. El uso de esta librería es responsabilidad exclusiva del usuario. Los autores y colaboradores no se hacen responsables bajo ninguna circunstancia por errores en la declaración de impuestos, fallos del sistema, bloqueos de IP, sanciones del SAT, pérdidas de datos o cualquier otro perjuicio derivado de su utilización.