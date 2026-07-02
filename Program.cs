using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

class Program
{
    static async Task Main(string[] args)
    {
        string connectionString = "DefaultEndpointsProtocol=https;AccountName=forimg;AccountKey=zdQDkO4jC2KFDnrfvLfSTwwcXX/DdR/Bf1nMUSTiIvDN6I29cicwy/XDoGwUhGn9zPnPBn+kLHsm+AStHPFHTw==;EndpointSuffix=core.windows.net";
        
        string containerName = "gallery-project";
        string localFolderName = "local_photos";
        
        string localFolderPath = Path.Combine(Directory.GetCurrentDirectory(), localFolderName);
        string datePrefix = DateTime.Now.ToString("yyyy-MM-dd");

        if (!Directory.Exists(localFolderPath))
        {
            Console.WriteLine($"[Ошибка] Локальная папка не найдена по пути: {localFolderPath}");
            return;
        }

        BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
        BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        Console.WriteLine($"[Azure] Проверка контейнера '{containerName}'...");
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob); 

        string[] localFiles = Directory.GetFiles(localFolderPath);
        var mimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".png", "image/png" },
            { ".gif", "image/gif" },
            { ".bmp", "image/bmp" },
            { ".webp", "image/webp" },
            { ".svg", "image/svg+xml" }
        };

        foreach (string filePath in localFiles)
        {
            string fileName = Path.GetFileName(filePath);
            string blobName = $"{datePrefix}/{fileName}"; 

            BlobClient blobClient = containerClient.GetBlobClient(blobName);

            string extension = Path.GetExtension(filePath);

            if (!mimeTypes.TryGetValue(extension, out string contentType))
            {
                contentType = "application/octet-stream";
            }

            Console.WriteLine($"[Загрузка] Файл: {fileName} -> Тип: {contentType}");

            var blobHttpHeaders = new BlobHttpHeaders
            {
                ContentType = contentType
            };

            using (FileStream uploadFileStream = File.OpenRead(filePath))
            {
                await blobClient.UploadAsync(uploadFileStream, new BlobUploadOptions
                {
                    HttpHeaders = blobHttpHeaders
                });
            }
            Console.WriteLine($"[Успех] Загружен: {blobName}");
        }

        Console.WriteLine("\n" + new string('-', 60) + "\n");

        Console.WriteLine($"[Azure] Список всех файлов в контейнере '{containerName}':");
        Console.WriteLine(string.Format("| {0,-35} | {1,-15} | {2,-12} |", "Имя файла (Блоб)", "Тип данных", "Размер (КБ)"));
        Console.WriteLine(new string('-', 71));

        await foreach (BlobItem blobItem in containerClient.GetBlobsAsync()) {
            string contentType = blobItem.Properties.ContentType ?? "unknown";
            double sizeInKb = (blobItem.Properties.ContentLength ?? 0) / 1024.0;

            Console.WriteLine(string.Format("| {0,-35} | {1,-15} | {2,-12:F2} |", 
                blobItem.Name, 
                contentType, 
                sizeInKb));
        }
    }
}