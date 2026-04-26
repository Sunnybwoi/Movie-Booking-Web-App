namespace Movie_Booking_Web_App.Services
{
    public interface IBlobServices
    {
        Task <string> UploadImageBlobAsync(Stream fileStream, string fileName, string containerName);
        Task<string> DeleteImageBlobAsync(string fileName, string containerName);
        Task<Stream> ReplaceImageAsync(string fileName, string containerName);

    }
}
