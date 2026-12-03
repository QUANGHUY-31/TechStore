using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Catalog;

/// <summary>Payload for creating a product variant.</summary>
public sealed record CreateProductVariantRequest
{
    /// <summary>Sản phẩm cha.</summary>
    [Required]
    public Guid ProductId { get; init; }

    /// <summary>SKU sản phẩm con.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Sku { get; init; }

    /// <summary>Tên hiển thị của biến thể.</summary>
    [Required, StringLength(250, MinimumLength = 1)]
    public required string VariantName { get; init; }

    /// <summary>Giá bán của biến thể con.</summary>
    [Range(typeof(decimal), "0", "9999999999999999")]
    public decimal Price { get; init; }

    /// <summary>Trọng lượng của biến thể con.</summary>
    [Range(1, int.MaxValue)]
    public int WeightGrams { get; init; }

    /// <summary>Chiều dài của gói hàng tính bằng centimeter.</summary>
    [Range(0.01, 99999999.0)]
    public decimal LengthCm { get; init; }

    /// <summary>Chiều rộng của gói hàng tính bằng centimeter.</summary>
    [Range(0.01, 99999999.0)]
    public decimal WidthCm { get; init; }

    /// <summary>Chiều cao của gói hàng tính bằng centimeter.</summary>
    [Range(0.01, 99999999.0)]
    public decimal HeightCm { get; init; }
}

/// <summary>Payload for updating a product variant.</summary>
public sealed record UpdateProductVariantRequest
{
    /// <summary>The globally unique SKU.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Sku { get; init; }

    /// <summary>Tên hiển thị của biến thể.</summary>
    [Required, StringLength(250, MinimumLength = 1)]
    public required string VariantName { get; init; }

    /// <summary>Giá bán của biến thể con.</summary>
    [Range(typeof(decimal), "0", "9999999999999999")]
    public decimal Price { get; init; }

    /// <summary>Trọng lượng của biến thể con.</summary>
    [Range(1, int.MaxValue)]
    public int WeightGrams { get; init; }

    /// <summary>Chiều dài của gói hàng tính bằng centimeter.</summary>
    [Range(typeof(decimal), "0.01", "99999999")]
    public decimal LengthCm { get; init; }

    /// <summary>Chiều rộng của gói hàng tính bằng centimeter.</summary>
    [Range(typeof(decimal), "0.01", "99999999")]
    public decimal WidthCm { get; init; }

    /// <summary>Chiều cao của gói hàng tính bằng centimeter.</summary>
    [Range(typeof(decimal), "0.01", "99999999")]
    public decimal HeightCm { get; init; }

    /// <summary>Trạng thái của biến thể con.</summary>
    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }
}

/// <summary>Payload for updating only the product variant status.</summary>
public sealed record UpdateProductVariantStatusRequest
{
    /// <summary>The product variant status (ACTIVE or INACTIVE).</summary>
    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }
}

/// <summary>A product variant returned by the API.</summary>
/// <param name="Id">The variant identifier.</param>
/// <param name="ProductId">The parent product identifier.</param>
/// <param name="Sku">The globally unique SKU.</param>
/// <param name="VariantName">The variant display name.</param>
/// <param name="Price">The selling price.</param>
/// <param name="WeightGrams">The shipping weight in grams.</param>
/// <param name="LengthCm">The package length in centimeters.</param>
/// <param name="WidthCm">The package width in centimeters.</param>
/// <param name="HeightCm">The package height in centimeters.</param>
/// <param name="Status">The variant status.</param>
/// <param name="CreatedAt">The UTC creation timestamp.</param>
/// <param name="UpdatedAt">The UTC last-update timestamp.</param>
public sealed record ProductVariantResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    string VariantName,
    decimal Price,
    int WeightGrams,
    decimal LengthCm,
    decimal WidthCm,
    decimal HeightCm,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
