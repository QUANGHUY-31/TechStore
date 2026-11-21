using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Implementations;
using TechStoreWebApi.Services.Models;
using Xunit;

namespace TechStoreWebApi.Tests;

public sealed class LocationServiceTests
{
    [Fact]
    public async Task GetProvinces_MapsAndCachesSortedResults()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":[{"ProvinceID":202,"ProvinceName":"Hồ Chí Minh"},{"ProvinceID":201,"ProvinceName":"Hà Nội"}]}""")));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);

        var first = await service.GetProvincesAsync(CancellationToken.None);
        var second = await service.GetProvincesAsync(CancellationToken.None);

        Assert.Equal(1, handler.RequestCount);
        Assert.Collection(
            first,
            item =>
            {
                Assert.Equal("201", item.Code);
                Assert.Equal("Hà Nội", item.Name);
            },
            item =>
            {
                Assert.Equal("202", item.Code);
                Assert.Equal("Hồ Chí Minh", item.Name);
            });
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task GetDistrictsAndWards_UsesGHNIdentifiersAndPreservesWardCode()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            var response = request.RequestUri!.AbsolutePath.EndsWith(
                "/district", StringComparison.Ordinal)
                ? """{"code":200,"data":[{"DistrictID":1485,"DistrictName":"Quận Cầu Giấy"}]}"""
                : """{"code":200,"data":[{"WardCode":"1A0601","WardName":"Phường Dịch Vọng"}]}""";
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, response));
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);

        var districts = await service.GetDistrictsAsync(
            201, CancellationToken.None);
        var wards = await service.GetWardsAsync(
            1485, CancellationToken.None);

        Assert.Equal("1485", Assert.Single(districts).Code);
        Assert.Equal("1A0601", Assert.Single(wards).Code);
        Assert.Equal("?province_id=201", handler.Requests[0]);
        Assert.Equal("?district_id=1485", handler.Requests[1]);
        Assert.All(handler.Headers, headers =>
        {
            Assert.Equal("test-token", headers["Token"]);
            Assert.Equal("12345", headers["ShopId"]);
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetDistricts_RejectsInvalidProvinceIdWithoutCallingGHN(
        int provinceId)
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"code":200,"data":[]}""")));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);

        await Assert.ThrowsAsync<ShippingBadRequestException>(() =>
            service.GetDistrictsAsync(provinceId, CancellationToken.None));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task GetProvinces_MapsGHNFailureToProviderException()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.BadGateway, "{}")));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);

        await Assert.ThrowsAsync<ShippingProviderException>(() =>
            service.GetProvincesAsync(CancellationToken.None));
    }

    private static LocationService CreateService(
        HttpMessageHandler handler,
        IMemoryCache cache) =>
        new(
            new HttpClient(handler),
            Options.Create(new GhnSettings
            {
                ApiBaseUrl = "https://dev-online-gateway.ghn.vn/shiip/public-api/",
                ApiToken = "test-token",
                ShopId = 12345
            }),
            cache);

    private static HttpResponseMessage JsonResponse(
        HttpStatusCode statusCode,
        string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public List<string> Requests { get; } = [];
        public List<IReadOnlyDictionary<string, string>> Headers { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            Requests.Add(request.RequestUri!.Query);
            Headers.Add(request.Headers.ToDictionary(
                header => header.Key,
                header => header.Value.Single(),
                StringComparer.OrdinalIgnoreCase));
            return send(request, cancellationToken);
        }
    }
}
