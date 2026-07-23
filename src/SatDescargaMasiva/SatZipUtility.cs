using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace SatDescargaMasiva;

public static class SatZipUtility
{
    /// <summary>
    /// Descomprime todos los archivos XML de un paquete ZIP descargado del SAT directamente en un directorio físico.
    /// Sobreescribe los archivos si ya existen.
    /// </summary>
    public static List<string> ExtractXmlsToDirectory(byte[] zipBytes, string targetDirectory)
    {
        if (zipBytes == null || zipBytes.Length == 0) 
            throw new ArgumentException("Los bytes del archivo ZIP están vacíos.", nameof(zipBytes));
        
        if (string.IsNullOrWhiteSpace(targetDirectory)) 
            throw new ArgumentException("El directorio de destino no puede estar vacío o contener espacios.", nameof(targetDirectory));

        if (!Directory.Exists(targetDirectory))
        {
            Directory.CreateDirectory(targetDirectory);
        }

        var extractedFiles = new List<string>();

        using var memoryStream = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(memoryStream, ZipArchiveMode.Read);

        foreach (var entry in archive.Entries)
        {
            // Extraer solo archivos XML (ignorar directorios u otros formatos que pudiera incluir el SAT)
            if (entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            {
                var destinationPath = Path.Combine(targetDirectory, entry.Name);
                
                // Extraer el archivo al destino sobreescribiendo si ya existe
                entry.ExtractToFile(destinationPath, overwrite: true);
                extractedFiles.Add(destinationPath);
            }
        }

        return extractedFiles;
    }

    /// <summary>
    /// Lee y extrae el contenido de todos los archivos XML de un paquete ZIP del SAT directamente en memoria (sin escribir archivos en disco).
    /// </summary>
    public static List<(string FileName, string XmlContent)> ExtractXmlsInMemory(byte[] zipBytes)
    {
        if (zipBytes == null || zipBytes.Length == 0) 
            throw new ArgumentException("Los bytes del archivo ZIP están vacíos.", nameof(zipBytes));

        var extractedData = new List<(string FileName, string XmlContent)>();

        using var memoryStream = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(memoryStream, ZipArchiveMode.Read);

        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            {
                using var entryStream = entry.Open();
                using var reader = new StreamReader(entryStream, Encoding.UTF8);
                string content = reader.ReadToEnd();
                extractedData.Add((entry.Name, content));
            }
        }

        return extractedData;
    }

    /// <summary>
    /// Descomprime un archivo ZIP físico de paquetes del SAT, guarda todos los XMLs en un directorio de destino,
    /// y opcionalmente elimina el archivo ZIP original.
    /// </summary>
    public static List<string> ExtractZipFileToDirectory(string zipFilePath, string targetDirectory, bool deleteZipAfterExtraction = true)
    {
        if (string.IsNullOrWhiteSpace(zipFilePath))
            throw new ArgumentException("La ruta del archivo ZIP es requerida.", nameof(zipFilePath));
        
        if (!File.Exists(zipFilePath))
            throw new FileNotFoundException("El archivo ZIP especificado no existe.", zipFilePath);
        
        if (string.IsNullOrWhiteSpace(targetDirectory))
            throw new ArgumentException("El directorio de destino es requerido.", nameof(targetDirectory));

        byte[] zipBytes = File.ReadAllBytes(zipFilePath);
        var extractedFiles = ExtractXmlsToDirectory(zipBytes, targetDirectory);

        if (deleteZipAfterExtraction)
        {
            File.Delete(zipFilePath);
        }

        return extractedFiles;
    }
}
