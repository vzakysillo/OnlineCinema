using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;

namespace OnlineCinema.Services
{
    public class AzureBlobService
    {
        private readonly BlobContainerClient _container;

        public string GetBlobSasUrl(string blobName, string folder = "posters", int validHours = 1)
        {
            var blobClient = _container.GetBlobClient(NormalizeBlobPath(folder, blobName));

            if (!_container.CanGenerateSasUri)
                throw new InvalidOperationException("Cannot generate SAS for this storage account.");

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _container.Name,
                BlobName = blobClient.Name,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddHours(validHours)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            var sasUri = blobClient.GenerateSasUri(sasBuilder);
            return sasUri.ToString();
        }

        public AzureBlobService(IConfiguration configuration)
        {
            var conn = configuration["AzureBlob:ConnectionString"]
                       ?? configuration.GetConnectionString("AzureBlob");
            var containerName = configuration["AzureBlob:ContainerName"] ?? "vzakysillo";

            if (string.IsNullOrWhiteSpace(conn))
                throw new ArgumentException("Azure Blob connection string не найден в конфигурации.");

            var serviceClient = new BlobServiceClient(conn);
            _container = serviceClient.GetBlobContainerClient(containerName);
            _container.CreateIfNotExists(PublicAccessType.None);
        }

        private string NormalizeBlobPath(string folder, string blobName)
        {
            if (string.IsNullOrEmpty(folder)) return blobName;
            folder = folder.Trim('/').Trim();
            return $"{folder}/{blobName}";
        }

        public async Task<string> UploadAsync(Stream content, string blobName, string folder = "posters")
        {
            var path = NormalizeBlobPath(folder, blobName);
            var blob = _container.GetBlobClient(path);
            content.Position = 0;
            await blob.UploadAsync(content, overwrite: true);
            return blob.Uri.ToString();
        }

        public async Task<string> UploadFileAsync(string filePath, string blobName, string folder = "posters")
        {
            using var fs = File.OpenRead(filePath);
            return await UploadAsync(fs, blobName, folder);
        }

        public async Task DeleteAsync(string blobName, string folder = "posters")
        {
            var path = NormalizeBlobPath(folder, blobName);
            var blob = _container.GetBlobClient(path);
            await blob.DeleteIfExistsAsync();
        }

        public async Task<IEnumerable<string>> ListAllAsync(string folder = "posters")
        {
            var prefix = folder?.Trim('/') + "/";
            var result = new List<string>();
            await foreach (var item in _container.GetBlobsAsync(prefix: prefix))
            {
                result.Add(item.Name);
            }
            return result;
        }

        public string GetBlobUrl(string blobName, string folder = "posters")
        {
            var path = NormalizeBlobPath(folder, blobName);
            return _container.GetBlobClient(path).Uri.ToString();
        }

        public async Task<MigrationResult> MigrateWwwrootAsync(string wwwrootPath, bool deleteLocalAfterUpload = false, string folder = "posters")
        {
            var res = new MigrationResult();
            if (string.IsNullOrWhiteSpace(wwwrootPath) || !Directory.Exists(wwwrootPath))
            {
                res.Failed.Add($"wwwroot path '{wwwrootPath}' not found");
                return res;
            }

            var files = Directory.GetFiles(wwwrootPath, "*.*", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                try
                {
                    var fileName = Path.GetFileName(file);
                    var blobPath = NormalizeBlobPath(folder, fileName);

                    using var fs = File.OpenRead(file);
                    var blob = _container.GetBlobClient(blobPath);
                    await blob.UploadAsync(fs, overwrite: true);
                    res.Uploaded.Add(blob.Uri.ToString());

                    if (deleteLocalAfterUpload)
                    {
                        try { File.Delete(file); } catch { }
                    }

                    res.UploadedCount++;
                }
                catch (Exception ex)
                {
                    res.Failed.Add($"{file} -> {ex.Message}");
                }
            }

            return res;
        }
    }


    public class MigrationResult
    {
        public int UploadedCount { get; set; }
        public List<string> Uploaded { get; set; } = new();
        public List<string> Failed { get; set; } = new();
    }
}
