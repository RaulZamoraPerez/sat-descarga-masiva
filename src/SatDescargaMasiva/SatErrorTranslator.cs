using System;

namespace SatDescargaMasiva;

public static class SatErrorTranslator
{
    /// <summary>
    /// Traduce un código de estatus del SAT a un mensaje descriptivo y amigable en español.
    /// </summary>
    public static string Translate(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) 
            return "Código vacío o no proporcionado.";

        return code switch
        {
            // Códigos generales de éxito / progreso
            "5000" => "Solicitud aceptada y recibida con éxito.",
            "5003" => "El paquete de descarga se encuentra listo y generado.",
            
            // Códigos de error y rechazo de autenticación / firma
            "300" => "Usuario no válido o firma digital incorrecta.",
            "301" => "XML mal formado. Verifica que la solicitud cumpla con el esquema requerido.",
            "302" => "Sello digital no válido o falló la verificación de la firma de la solicitud.",
            "303" => "El RFC del solicitante no coincide con el RFC del certificado digital de la e.firma.",
            "304" => "El certificado no se encuentra activo o no está vigente en la LCO (Lista de Contribuyentes Obligados) del SAT.",
            "305" => "El certificado digital ha sido revocado o no es válido para descargas masivas.",
            "401" => "No autorizado. El token de sesión no es válido, ha sido modificado o ya ha expirado.",
            "402" => "Ruta o servicio web no encontrado en los servidores del SAT.",
            
            // Códigos de error de solicitud y descarga masiva
            "5001" => "Tercero no autorizado. El RFC solicitante no tiene permisos para descargar los comprobantes del RFC emisor/receptor especificado (Falta el consentimiento o registro correspondiente).",
            "5002" => "Se ha agotado el límite de solicitudes permitidas para este RFC con los mismos criterios de fecha.",
            "5004" => "Error interno en los servidores de descarga del SAT al procesar y empaquetar los XMLs.",
            "5005" => "Ya existe una solicitud activa con los mismos criterios (RFC y rango de fechas). Por favor, espera a que finalice.",
            "5006" => "Error interno excepcional en los servidores de base de datos del SAT.",
            "5007" => "El rango de fechas solicitado es inválido o excede el límite permitido por el SAT (máximo 30 días para XMLs completos).",
            "5008" => "El ID de la solicitud especificado no existe o no corresponde a este RFC.",
            
            // Errores de red o HTTP comunes
            "HTTP_404" => "El servicio web del SAT no respondió (404 Not Found). Puede estar en mantenimiento temporal.",
            "HTTP_500" => "Error interno en el servidor del SAT (500 Internal Server Error).",
            "HTTP_503" => "El servicio web del SAT está temporalmente sobrecargado o fuera de servicio (503 Service Unavailable).",
            
            _ => $"Estatus del SAT: Código {code}."
        };
    }
}
