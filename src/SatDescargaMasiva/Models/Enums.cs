namespace SatDescargaMasiva.Models;

public enum TipoCfdi
{
    Normal,
    Retenciones
}

public enum TipoSolicitud
{
    Cfdi,
    Metadata
}

public enum TipoDescarga
{
    Emitidos,
    Recibidos
}

public enum EstadoComprobante
{
    Vigente,
    Cancelado,
    Todos
}

public enum EstadoSolicitud
{
    Terminada = 3,
    EnProceso = 1,
    Aceptada = 2,
    Rechazada = 4,
    Vencida = 5,
    Desconocida = 0
}
