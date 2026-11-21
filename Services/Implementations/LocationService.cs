using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TechStoreWebApi.DTOs.Location;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class LocationService(
    HttpClient httpClient,
    IOptions<GhnSettings> options,
    IMemoryCache memoryCache) : ILocationService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);
    private static readonly StringComparer VietnameseNameComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    private readonly GhnSettings _settings = options.Value;

    public Task<IReadOnlyList<LocationResponse>> GetProvincesAsync(
        CancellationToken cancellationToken) =>
        GetCachedAsync<GhnProvince>(
            "locations_provinces",
            "master-data/province",
            static data => data.Select(item => new LocationResponse(
                    item.ProvinceID.ToString(CultureInfo.InvariantCulture),
                    item.ProvinceName))
                .ToArray(),
            cancellationToken);

    public Task<IReadOnlyList<LocationResponse>> GetDistrictsAsync(
        int provinceId,
        CancellationToken cancellationToken)
    {
        if (provinceId <= 0)
        {
            throw new ShippingBadRequestException(
                "provinceId phải là số nguyên dương.");
        }

        return GetCachedAsync<GhnDistrict>(
            $"locations_districts_{provinceId}",
            $"master-data/district?province_id={provinceId}",
            static data => data.Select(item => new LocationResponse(
                    item.DistrictID.ToString(CultureInfo.InvariantCulture),
                    item.DistrictName))
                .ToArray(),
            cancellationToken);
    }

    public Task<IReadOnlyList<LocationResponse>> GetWardsAsync(
        int districtId,
        CancellationToken cancellationToken)
    {
        if (districtId <= 0)
        {
            throw new ShippingBadRequestException(
                "districtId phải là số nguyên dương.");
        }

        return GetCachedAsync<GhnWard>(
            $"locations_wards_{districtId}",
            $"master-data/ward?district_id={districtId}",
            static data => data.Select(item => new LocationResponse(
                    item.WardCode,
                    item.WardName))
                .ToArray(),
            cancellationToken);
    }

    private async Task<IReadOnlyList<LocationResponse>> GetCachedAsync<TGhnLocation>(
        string cacheKey,
        string relativeUri,
        Func<IReadOnlyList<TGhnLocation>, LocationResponse[]> map,
        CancellationToken cancellationToken)
    {
        if (memoryCache.TryGetValue(cacheKey, out LocationResponse[]? cached) &&
            cached is not null)
        {
            return cached;
        }

        var data = await SendAsync<TGhnLocation[]>(
            relativeUri, cancellationToken);
        var result = map(data)
            .OrderBy(location => location.Name, VietnameseNameComparer)
            .ToArray();
        memoryCache.Set(cacheKey, result, CacheDuration);
        return result;
    }

    private async Task<TData> SendAsync<TData>(
        string relativeUri,
        CancellationToken cancellationToken)
    {
        var baseUri = ValidateApiSettings();
        using var request = new HttpRequestMessage(
            HttpMethod.Get, new Uri(baseUri, relativeUri));
        request.Headers.TryAddWithoutValidation("Token", _settings.ApiToken.Trim());
        request.Headers.TryAddWithoutValidation(
            "ShopId",
            _settings.ShopId!.Value.ToString(CultureInfo.InvariantCulture));

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ShippingProviderException(
                "GHN không phản hồi trước thời hạn yêu cầu danh mục địa chỉ.");
        }
        catch (HttpRequestException)
        {
            throw new ShippingProviderException(
                "Không thể kết nối đến dịch vụ danh mục địa chỉ GHN.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new ShippingProviderException(
                    $"GHN trả về HTTP {(int)response.StatusCode} khi lấy danh mục địa chỉ.");
            }

            GhnEnvelope<TData> envelope;
            try
            {
                envelope = await response.Content.ReadFromJsonAsync<GhnEnvelope<TData>>(
                    JsonOptions, cancellationToken)
                    ?? throw new JsonException("Empty GHN response.");
            }
            catch (JsonException)
            {
                throw new ShippingProviderException(
                    "GHN trả về phản hồi JSON danh mục địa chỉ không hợp lệ.");
            }

            if (envelope.Code != StatusCodes.Status200OK ||
                envelope.Data is null)
            {
                throw new ShippingProviderException(
                    $"GHN từ chối yêu cầu danh mục địa chỉ: {envelope.Message ?? "mã phản hồi không hợp lệ"}.");
            }

            return envelope.Data;
        }
    }

    private Uri ValidateApiSettings()
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiToken))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:ApiToken.");
        }

        if (!_settings.ShopId.HasValue || _settings.ShopId.Value <= 0)
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:ShopId phải là số nguyên dương.");
        }

        if (!Uri.TryCreate(_settings.ApiBaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps ||
            baseUri.Host is not (
                "dev-online-gateway.ghn.vn" or "online-gateway.ghn.vn") ||
            baseUri.AbsolutePath.TrimEnd('/') != "/shiip/public-api" ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment))
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:ApiBaseUrl phải là URL HTTPS hợp lệ của GHN.");
        }

        var normalized = baseUri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
            ? baseUri.AbsoluteUri
            : $"{baseUri.AbsoluteUri}/";
        return new Uri(normalized, UriKind.Absolute);
    }

    /// <summary>Phản hồi chuẩn của API danh mục GHN.</summary>
    private sealed record GhnEnvelope<TData>(
        [property: JsonPropertyName("code")] int? Code,
        [property: JsonPropertyName("message")] string? Message,
        [property: JsonPropertyName("data")] TData? Data);

    /// <summary>Dữ liệu tỉnh/thành do GHN trả về.</summary>
    private sealed record GhnProvince(
        [property: JsonPropertyName("ProvinceID")] int ProvinceID,
        [property: JsonPropertyName("ProvinceName")] string ProvinceName);

    /// <summary>Dữ liệu quận/huyện do GHN trả về.</summary>
    private sealed record GhnDistrict(
        [property: JsonPropertyName("DistrictID")] int DistrictID,
        [property: JsonPropertyName("DistrictName")] string DistrictName);

    /// <summary>Dữ liệu phường/xã do GHN trả về.</summary>
    private sealed record GhnWard(
        [property: JsonPropertyName("WardCode")] string WardCode,
        [property: JsonPropertyName("WardName")] string WardName);
}
