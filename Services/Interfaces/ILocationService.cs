using TechStoreWebApi.DTOs.Location;

namespace TechStoreWebApi.Services.Interfaces;

public interface ILocationService
{
    /// <summary>Lấy danh sách tỉnh/thành từ danh mục GHN.</summary>
    Task<IReadOnlyList<LocationResponse>> GetProvincesAsync(
        CancellationToken cancellationToken);

    /// <summary>Lấy danh sách quận/huyện thuộc tỉnh được chỉ định.</summary>
    Task<IReadOnlyList<LocationResponse>> GetDistrictsAsync(
        int provinceId,
        CancellationToken cancellationToken);

    /// <summary>Lấy danh sách phường/xã thuộc quận/huyện được chỉ định.</summary>
    Task<IReadOnlyList<LocationResponse>> GetWardsAsync(
        int districtId,
        CancellationToken cancellationToken);
}
