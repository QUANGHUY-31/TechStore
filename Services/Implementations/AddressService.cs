using TechStoreWebApi.DTOs.Address;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class AddressService(
    IAddressRepository repository,
    ICurrentUserService currentUserService) : IAddressService
{
    public async Task<IReadOnlyList<AddressResponse>> ListAsync(
        CancellationToken cancellationToken)
    {
        var addresses = await repository.ListByUserAsync(RequireUserId(), cancellationToken);
        return addresses.Select(ToResponse).ToArray();
    }

    public async Task<AddressResponse?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var address = await repository.GetByIdForUserAsync(
            id, RequireUserId(), cancellationToken);
        return address is null ? null : ToResponse(address);
    }

    public async Task<AddressResponse> CreateAsync(
        AddressRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        if (request.IsDefault)
        {
            await repository.ClearDefaultForUserAsync(userId, null, cancellationToken);
        }

        var now = DateTime.UtcNow;
        var address = new Address
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ReceiverName = RequiredTrimmed(request.ReceiverName, nameof(request.ReceiverName)),
            ReceiverPhone = RequiredTrimmed(request.ReceiverPhone, nameof(request.ReceiverPhone)),
            Province = RequiredTrimmed(request.Province, nameof(request.Province)),
            ProvinceCode = RequiredTrimmed(request.ProvinceCode, nameof(request.ProvinceCode)),
            District = RequiredTrimmed(request.District, nameof(request.District)),
            DistrictCode = RequiredTrimmed(request.DistrictCode, nameof(request.DistrictCode)),
            Ward = RequiredTrimmed(request.Ward, nameof(request.Ward)),
            WardCode = RequiredTrimmed(request.WardCode, nameof(request.WardCode)),
            AddressLine = RequiredTrimmed(request.AddressLine, nameof(request.AddressLine)),
            IsDefault = request.IsDefault,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddAsync(address, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(address);
    }

    public async Task<AddressResponse?> UpdateAsync(
        Guid id, AddressRequest request, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        var address = await repository.GetTrackedByIdForUserAsync(
            id, userId, cancellationToken);
        if (address is null)
        {
            return null;
        }

        if (request.IsDefault)
        {
            await repository.ClearDefaultForUserAsync(userId, id, cancellationToken);
        }

        address.ReceiverName = RequiredTrimmed(request.ReceiverName, nameof(request.ReceiverName));
        address.ReceiverPhone = RequiredTrimmed(request.ReceiverPhone, nameof(request.ReceiverPhone));
        address.Province = RequiredTrimmed(request.Province, nameof(request.Province));
        address.ProvinceCode = RequiredTrimmed(request.ProvinceCode, nameof(request.ProvinceCode));
        address.District = RequiredTrimmed(request.District, nameof(request.District));
        address.DistrictCode = RequiredTrimmed(request.DistrictCode, nameof(request.DistrictCode));
        address.Ward = RequiredTrimmed(request.Ward, nameof(request.Ward));
        address.WardCode = RequiredTrimmed(request.WardCode, nameof(request.WardCode));
        address.AddressLine = RequiredTrimmed(request.AddressLine, nameof(request.AddressLine));
        address.IsDefault = request.IsDefault;
        address.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(address);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var address = await repository.GetTrackedByIdForUserAsync(
            id, RequireUserId(), cancellationToken);
        if (address is null)
        {
            return false;
        }

        repository.Remove(address);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException("Không xác định được người dùng hiện tại.");

    private static string RequiredTrimmed(string value, string parameterName)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed)
            ? throw new ArgumentException("Giá trị không được để trống.", parameterName)
            : trimmed;
    }

    private static AddressResponse ToResponse(Address address) =>
        new(
            address.Id,
            address.ReceiverName,
            address.ReceiverPhone,
            address.Province,
            address.ProvinceCode,
            address.District,
            address.DistrictCode,
            address.Ward,
            address.WardCode,
            address.AddressLine,
            address.IsDefault,
            AsUtcOffset(address.CreatedAt),
            AsUtcOffset(address.UpdatedAt));

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
