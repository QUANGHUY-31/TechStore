using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class CloudinaryService(IOptions<CloudinarySettings> options)
    : ICloudinaryService
{
    private const long MaximumFileSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    public async Task<string> UploadImageAsync(
        IFormFile file,
        string? customFolder = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        ValidateFile(file);

        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.CloudName) ||
            string.IsNullOrWhiteSpace(settings.ApiKey) ||
            string.IsNullOrWhiteSpace(settings.ApiSecret))
        {
            throw new InvalidOperationException(
                "Cloudinary chưa được cấu hình đầy đủ. Hãy cấu hình CloudName, ApiKey và ApiSecret.");
        }

        var folder = string.IsNullOrWhiteSpace(customFolder)
            ? settings.Folder
            : customFolder.Trim();
        if (string.IsNullOrWhiteSpace(folder))
        {
            folder = "techstore/products";
        }

        var cloudinary = new Cloudinary(new Account(
            settings.CloudName,
            settings.ApiKey,
            settings.ApiSecret))
        {
            Api =
            {
                Secure = true
            }
        };

        await using var stream = file.OpenReadStream();
        var uploadResult = await cloudinary.UploadAsync(new ImageUploadParams
        {
            File = new FileDescription(file.FileName, stream),
            Folder = folder,
            Transformation = new Transformation()
                .FetchFormat("auto")
                .Quality("auto")
        }, cancellationToken);

        if (uploadResult.Error is not null)
        {
            throw new InvalidOperationException(
                $"Cloudinary upload failed: {uploadResult.Error.Message}");
        }

        return uploadResult.SecureUrl?.ToString()
            ?? throw new InvalidOperationException(
                "Cloudinary completed the upload without returning a secure URL.");
    }

    private static void ValidateFile(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException(
                "Chỉ chấp nhận ảnh có định dạng .jpg, .jpeg, .png hoặc .webp.",
                nameof(file));
        }

        if (file.Length is <= 0 or > MaximumFileSize)
        {
            throw new ArgumentException(
                "Kích thước ảnh phải lớn hơn 0 và không vượt quá 5 MB.",
                nameof(file));
        }
    }
}
