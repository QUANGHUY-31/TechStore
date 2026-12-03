using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace TechStoreWebApi.DTOs.Catalog;

/// <summary>Yêu cầu upload file ảnh sản phẩm lên Cloudinary và lưu DB.</summary>
public sealed record UploadProductImageRequest
{
    /// <summary>File ảnh cần upload (jpg, png, webp, tối đa 5MB).</summary>
    [Required]
    public required IFormFile File { get; init; }

    /// <summary>Mã sản phẩm cha cần gắn ảnh.</summary>
    [Required]
    public Guid ProductId { get; init; }

    /// <summary>Mã biến thể sản phẩm; null nếu là ảnh chung.</summary>
    public Guid? VariantId { get; init; }

    /// <summary>Có phải ảnh đại diện chính của sản phẩm hay không.</summary>
    public bool IsPrimary { get; init; } = false;

    /// <summary>Thứ tự hiển thị ảnh.</summary>
    [Range(0, int.MaxValue)]
    public int SortOrder { get; init; } = 0;
}
