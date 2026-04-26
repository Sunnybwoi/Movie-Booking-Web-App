using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Movie_Booking_Web_App.Services;

// Code attribution:
// Code generation assisted by OpenAI ChatGPT (GPT-5 via Cursor), 2026.
public class BlobServices : IBlobServices
{
    private readonly BlobServiceClient _blobServiceClient;

    public BlobServices(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AzureStorage")
            ?? throw new InvalidOperationException("AzureStorage connection string is missing.");
        _blobServiceClient = new BlobServiceClient(connectionString);
    }

    public async Task<string> UploadImageBlobAsync(Stream fileStream, string fileName, string containerName)
    {
        // Gets/creates the target container and ensures blobs are publicly readable for image rendering in the UI.
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob);
        await containerClient.SetAccessPolicyAsync(PublicAccessType.Blob);

        // Generates a unique filename so uploads do not overwrite each other.
        var extension = Path.GetExtension(fileName);
        var blobName = $"{Guid.NewGuid():N}{extension}";
        var blobClient = containerClient.GetBlobClient(blobName);
        await blobClient.UploadAsync(fileStream, overwrite: true);

        return blobClient.Uri.ToString();
    }

    public async Task<string> DeleteImageBlobAsync(string fileName, string containerName)
    {
        // Attempts safe deletion; returns a simple status string for controller feedback.
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(fileName);
        var result = await blobClient.DeleteIfExistsAsync();
        return result.Value ? "Deleted" : "NotFound";
    }

    public async Task<Stream> ReplaceImageAsync(string fileName, string containerName)
    {
        // Returns blob content stream so callers can re-use or replace file content.
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(fileName);
        var response = await blobClient.DownloadStreamingAsync();
        return response.Value.Content;
    }
}
