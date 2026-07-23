# Script de PowerShell para probar la API local de descarga masiva con Hangfire (Nuevas Credenciales - Rango Reciente)

$url = "http://localhost:5000/api/descargar"
$baseDir = "c:\Users\Hewlett Packard\Desktop\proyectos\nuget\tests\TestApi\efirma"

$cerPath = Join-Path $baseDir "pega730105iz2.cer"
$keyPath = Join-Path $baseDir "Claveprivada_FIEL_PEGA730105IZ2_20240515_111502.key"

if (-not (Test-Path $cerPath) -or -not (Test-Path $keyPath)) {
    Write-Host "Error: No se encontraron los archivos de e.firma en la ruta $baseDir" -ForegroundColor Red
    exit
}

Write-Host "=== Enviando Peticion Multipart/Form-Data a la TestApi (PEGA730105IZ2 - Rango Reciente) ===" -ForegroundColor Cyan
Write-Host "URL: $url"
Write-Host "RFC: PEGA730105IZ2"

# Crear contenido de formulario multipart
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"
$bodyLines = @()

# Parametros Simples (Búsqueda por rango de fechas en Julio 2026)
$params = @{
    "rfc" = "PEGA730105IZ2"
    "password" = "gama0105"
    "tipoDescarga" = "Emitidos"
    "fechaInicio" = "2026-07-01"
    "fechaFin" = "2026-07-15"
}

foreach ($name in $params.Keys) {
    $bodyLines += "--$boundary"
    $bodyLines += "Content-Disposition: form-data; name=""$name"""
    $bodyLines += ""
    $bodyLines += $params[$name]
}

# Archivo .cer
$cerBytes = [System.IO.File]::ReadAllBytes($cerPath)
$cerEnc = [System.Text.Encoding]::GetEncoding('iso-8859-1').GetString($cerBytes)
$bodyLines += "--$boundary"
$bodyLines += "Content-Disposition: form-data; name=""cerFile""; filename=""pega730105iz2.cer"""
$bodyLines += "Content-Type: application/octet-stream"
$bodyLines += ""
$bodyLines += $cerEnc

# Archivo .key
$keyBytes = [System.IO.File]::ReadAllBytes($keyPath)
$keyEnc = [System.Text.Encoding]::GetEncoding('iso-8859-1').GetString($keyBytes)
$bodyLines += "--$boundary"
$bodyLines += "Content-Disposition: form-data; name=""keyFile""; filename=""Claveprivada_FIEL_PEGA730105IZ2_20240515_111502.key"""
$bodyLines += "Content-Type: application/octet-stream"
$bodyLines += ""
$bodyLines += $keyEnc

$bodyLines += "--$boundary--"
$bodyLines += ""

$body = [System.Text.Encoding]::GetEncoding('iso-8859-1').GetBytes(($bodyLines -join $LF))

try {
    $response = Invoke-RestMethod -Uri $url -Method Post -ContentType "multipart/form-data; boundary=$boundary" -Body $body -TimeoutSec 30
    Write-Host "`n=== RESPUESTA EXITOSA DE LA API ===" -ForegroundColor Green
    $response | ConvertTo-Json
    Write-Host "`nPara monitorear el Job de Hangfire en segundo plano, abre:" -ForegroundColor Yellow
    Write-Host "g http://localhost:5000/hangfire" -ForegroundColor Green
} catch {
    Write-Host "`n=== ERROR EN LA PETICION ===" -ForegroundColor Red
    $_.Exception.Message
    if ($_.ErrorDetails) { $_.ErrorDetails }
}
