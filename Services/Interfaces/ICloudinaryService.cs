using Microsoft.AspNetCore.Http;

namespace TechStoreWebApi.Services.Interfaces;

public interface ICloudinaryService
{
    Task<string> UploadImageAsync(
        IFormFile file,
        string? customFolder = null,
        CancellationToken cancellationToken = default);
}
