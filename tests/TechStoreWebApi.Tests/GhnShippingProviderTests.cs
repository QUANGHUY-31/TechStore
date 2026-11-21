using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using TechStoreWebApi.DTOs.Shipping;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Implementations;
using TechStoreWebApi.Services.Implementations.Providers;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;
using Xunit;

namespace TechStoreWebApi.Tests;

public sealed class GhnShippingProviderTests
{
    [Fact]
    public async Task CalculateFee_PostsGHNRequestAndReturnsTotal()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{"total":20900}}""")));
        var provider = CreateProvider(handler);

        var fee = await provider.CalculateAsync(
            CreateFeeRequest(codValue: 0),
            CancellationToken.None);

        Assert.Equal(20900m, fee);
        var sentRequest = handler.Requests.Single();
        Assert.EndsWith(
            "/shipping-order/fee", sentRequest.RequestUri!.AbsolutePath);
        Assert.Equal("unit-test-token", sentRequest.Headers["Token"].Single());
        Assert.Equal("12345", sentRequest.Headers["ShopId"].Single());
        using var requestJson = JsonDocument.Parse(sentRequest.Body!);
        var body = requestJson.RootElement;
        Assert.Equal(678, body.GetProperty("from_district_id").GetInt32());
        Assert.Equal("TEST-WARD-FROM", body.GetProperty("from_ward_code").GetString());
        Assert.Equal(3695, body.GetProperty("to_district_id").GetInt32());
        Assert.Equal("WARD-A12", body.GetProperty("to_ward_code").GetString());
        Assert.Equal(2, body.GetProperty("service_type_id").GetInt32());
        Assert.Equal(500, body.GetProperty("weight").GetInt32());
        Assert.Equal(11, body.GetProperty("length").GetInt32());
        Assert.Equal(20, body.GetProperty("width").GetInt32());
        Assert.Equal(5, body.GetProperty("height").GetInt32());
        Assert.Equal(0, body.GetProperty("cod_value").GetInt32());
        Assert.Equal("Test Product", body.GetProperty("items")[0]
            .GetProperty("name").GetString());
    }

    [Fact]
    public async Task CalculateFee_UsesHeavyServiceAndCodValue()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{"total":31500}}""")));
        var provider = CreateProvider(handler);

        var fee = await provider.CalculateAsync(
            CreateFeeRequest(codValue: 125000, weightGrams: 20_000),
            CancellationToken.None);

        Assert.Equal(31500m, fee);
        using var requestJson = JsonDocument.Parse(handler.Requests.Single().Body!);
        Assert.Equal(5, requestJson.RootElement.GetProperty("service_type_id").GetInt32());
        Assert.Equal(125000, requestJson.RootElement.GetProperty("cod_value").GetInt32());
    }

    [Fact]
    public async Task CalculateFee_RejectsResponseWithoutTotal()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{}}""")));
        var provider = CreateProvider(handler);

        await Assert.ThrowsAsync<ShippingProviderException>(() =>
            provider.CalculateAsync(
                CreateFeeRequest(codValue: 0),
                CancellationToken.None));
    }

    [Fact]
    public void ValidateCreateShipment_RequiresApiConfiguration()
    {
        var provider = CreateProvider(
            new StubHttpMessageHandler((_, _) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}"))),
            new GhnSettings());

        Assert.Throws<ShippingProviderUnavailableException>(() =>
            provider.ValidateCreateShipment(
                new Shipment(),
                CreateOrder(),
                CreateOptions(0)));
    }

    [Fact]
    public void ValidateCreateShipment_RequiresExplicitSenderAddress()
    {
        var settings = CreateSettings();
        settings.FromAddress = string.Empty;
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}")));
        var provider = CreateProvider(handler, settings);
        var order = CreateOrder();

        Assert.Throws<ShippingProviderUnavailableException>(() =>
            provider.ValidateCreateShipment(
                new Shipment { Order = order },
                order,
                CreateOptions(0)));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CreateShipment_MapsGHNContractAndReturnsFeeAndEta()
    {
        string? createBody = null;
        var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith(
                    "/available-services", StringComparison.Ordinal))
            {
                return JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":[{"service_type_id":2}]}""");
            }

            Assert.EndsWith("/shipping-order/create", request.RequestUri.AbsolutePath);
            Assert.Equal("unit-test-token", request.Headers.GetValues("Token").Single());
            Assert.Equal("12345", request.Headers.GetValues("ShopId").Single());
            createBody = await request.Content!.ReadAsStringAsync(ct);
            return JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{"order_code":"GHN-TEST-1","total_fee":25000,"expected_delivery_time":"2026-11-20T10:00:00Z"}}""");
        });
        var provider = CreateProvider(handler);
        var order = CreateOrder();

        var result = await provider.CreateShipmentAsync(
            new Shipment { Order = order },
            order,
            CreateOptions(codAmount: 0),
            CancellationToken.None);

        Assert.Equal("GHN-TEST-1", result.ProviderOrderCode);
        Assert.Equal("GHN-TEST-1", result.TrackingCode);
        Assert.Equal("2", result.ServiceCode);
        Assert.Equal(25000m, result.ShippingFee);
        Assert.Equal(
            DateTime.Parse("2026-11-20T10:00:00Z").ToUniversalTime(),
            result.EstimatedDeliveryAt);

        using var requestJson = JsonDocument.Parse(createBody!);
        var root = requestJson.RootElement;
        Assert.Equal(1, root.GetProperty("payment_type_id").GetInt32());
        Assert.Equal("ORD-TEST-1", root.GetProperty("client_order_code").GetString());
        Assert.False(root.GetProperty("is_new_to_address").GetBoolean());
        Assert.Equal("22 Test Street", root.GetProperty("from_address").GetString());
        Assert.Equal("Test Ward", root.GetProperty("from_ward_name").GetString());
        Assert.Equal("Test District", root.GetProperty("from_district_name").GetString());
        Assert.Equal("Test Province", root.GetProperty("from_province_name").GetString());
        Assert.False(root.GetProperty("is_new_from_address").GetBoolean());
        Assert.Equal(11, root.GetProperty("length").GetInt32());
        Assert.Equal(20, root.GetProperty("width").GetInt32());
        Assert.Equal(5, root.GetProperty("height").GetInt32());
        Assert.Equal(500, root.GetProperty("weight").GetInt32());
        Assert.Equal(0, root.GetProperty("cod_amount").GetInt32());
        Assert.Equal(1, root.GetProperty("items").GetArrayLength());

        var availableServicesRequest = handler.Requests[0];
        using var serviceJson = JsonDocument.Parse(availableServicesRequest.Body!);
        Assert.Equal(12345, serviceJson.RootElement.GetProperty("shop_id").GetInt32());
        Assert.Equal(678, serviceJson.RootElement.GetProperty("from_district").GetInt32());
        Assert.Equal(3695, serviceJson.RootElement.GetProperty("to_district").GetInt32());
    }

    [Fact]
    public async Task CreateShipment_KeepsWardCodeAsString()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                request.RequestUri!.AbsolutePath.EndsWith(
                    "/available-services", StringComparison.Ordinal)
                    ? """{"code":200,"data":[{"service_type_id":2}]}"""
                    : """{"code":200,"data":{"order_code":"GHN-TEST-1","total_fee":25000}}""")));
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        order.ShippingAddress.WardCode = "WARD-A12";

        await provider.CreateShipmentAsync(
            new Shipment { Order = order },
            order,
            CreateOptions(codAmount: 0),
            CancellationToken.None);

        using var requestJson = JsonDocument.Parse(handler.Requests[1].Body!);
        Assert.Equal(
            "WARD-A12",
            requestJson.RootElement.GetProperty("to_ward_code").GetString());
    }

    [Fact]
    public void CreateShipment_RejectsInvalidOrderDataBeforeCallingGHN()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}")));
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        order.ShippingAddress.DistrictCode = "not-a-ghn-district";

        Assert.Throws<ShippingBadRequestException>(() =>
            provider.ValidateCreateShipment(
                new Shipment { Order = order },
                order,
                CreateOptions(0)));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task CreateShipment_MapsGHNValidationFailureToBadRequest()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
            Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith(
                    "/available-services", StringComparison.Ordinal)
                ? JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":[{"service_type_id":2}]}""")
                : JsonResponse(
                    HttpStatusCode.BadRequest,
                    """{"code":400,"message":"invalid"}""")));
        var provider = CreateProvider(handler);
        var order = CreateOrder();

        await Assert.ThrowsAsync<ShippingBadRequestException>(() =>
            provider.CreateShipmentAsync(
                new Shipment { Order = order },
                order,
                CreateOptions(0),
                CancellationToken.None));
    }

    [Fact]
    public async Task CreateShipment_MapsTimeoutToProviderFailure()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException()));
        var provider = CreateProvider(handler);
        var order = CreateOrder();

        await Assert.ThrowsAsync<ShippingProviderException>(() =>
            provider.CreateShipmentAsync(
                new Shipment { Order = order },
                order,
                CreateOptions(0),
                CancellationToken.None));
    }

    [Fact]
    public async Task GetTracking_MapsGHNStatusAndTimestamp()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Contains("order_code=GHN-TEST-1", request.RequestUri!.Query);
            return Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{"order_code":"GHN-TEST-1","status":"delivering","updated_date":"2026-11-18T02:00:00Z","leadtime":"2026-11-20T10:00:00Z"}}"""));
        });
        var provider = CreateProvider(handler);

        var result = await provider.GetTrackingAsync(
            "GHN-TEST-1", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(ShipmentStatus.Delivering, result.InternalStatus);
        Assert.Equal("delivering", result.ProviderStatus);
        Assert.Equal(DateTimeKind.Utc, result.OccurredAt.Kind);
    }

    [Fact]
    public async Task CancelShipment_OnlyReportsConfirmedCancellation()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
            Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith(
                    "/cancel", StringComparison.Ordinal)
                ? JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":[{"order_code":"GHN-TEST-1","result":false,"message":"not cancellable"}]}""")
                : JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":{"order_code":"GHN-TEST-1","status":"delivering","updated_date":"2026-11-18T02:00:00Z"}}""")));
        var provider = CreateProvider(handler);

        var result = await provider.CancelShipmentAsync(
            new Shipment { ProviderOrderCode = "GHN-TEST-1" },
            CancellationToken.None);

        Assert.False(result.Cancelled);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task CancelShipment_AcceptsGHNConfirmation()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":[{"order_code":"GHN-TEST-1","result":true,"message":"OK"}]}""")));
        var provider = CreateProvider(handler);

        var result = await provider.CancelShipmentAsync(
            new Shipment { ProviderOrderCode = "GHN-TEST-1" },
            CancellationToken.None);

        Assert.True(result.Cancelled);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Webhook_ValidatesCustomHeaderAndMapsGHNEvent()
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var context = new DefaultHttpContext();
        context.Request.Headers["X-GHN-Webhook-Secret"] = secret;
        var provider = CreateProvider(
            new StubHttpMessageHandler((_, _) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}"))),
            CreateSettings(secret),
            context);
        using var payload = JsonDocument.Parse(CreateWebhookJson(
            "switch_status", "picked", "2026-11-18T02:00:00Z"));

        var result = await provider.ProcessWebhookAsync(
            payload.RootElement, CancellationToken.None);

        Assert.Equal("GHN-TEST-1", result.ProviderOrderCode);
        Assert.Equal("ORD-TEST-1", result.ClientOrderCode);
        Assert.Equal(ShipmentStatus.PickedUp, result.InternalStatus);
        Assert.Equal("GHN:switch_status:picked", result.ProviderStatus);
    }

    [Fact]
    public async Task Webhook_RejectsInvalidHeaderAndMissingFields()
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var context = new DefaultHttpContext();
        context.Request.Headers["X-GHN-Webhook-Secret"] = "wrong";
        var provider = CreateProvider(
            new StubHttpMessageHandler((_, _) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}"))),
            CreateSettings(secret),
            context);
        using var payload = JsonDocument.Parse("{}");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            provider.ProcessWebhookAsync(
                payload.RootElement, CancellationToken.None));

        context.Request.Headers["X-GHN-Webhook-Secret"] = secret;
        await Assert.ThrowsAsync<ShippingBadRequestException>(() =>
            provider.ProcessWebhookAsync(
                payload.RootElement, CancellationToken.None));
    }

    [Theory]
    [InlineData(PaymentMethod.Cod, PaymentStatus.Pending, 1000)]
    [InlineData(PaymentMethod.Online, PaymentStatus.Paid, 0)]
    public async Task ShipmentService_SendsOnlyOutstandingCodAmount(
        PaymentMethod method,
        PaymentStatus paymentStatus,
        int expectedCodAmount)
    {
        string? createBody = null;
        var handler = CreateCreateOrderHandler(body => createBody = body);
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        order.Payments.Add(new Payment
        {
            Method = method,
            Status = paymentStatus,
            Amount = 1000
        });
        var repository = new FakeShipmentRepository(order);
        var service = CreateShipmentService(
            repository,
            new[] { provider });

        var result = await service.CreateAsync(
            CreateShipmentRequestFor(order.Id),
            CancellationToken.None);

        Assert.Equal("GHN-TEST-1", result.TrackingCode);
        using var json = JsonDocument.Parse(createBody!);
        Assert.Equal(
            expectedCodAmount,
            json.RootElement.GetProperty("cod_amount").GetInt32());
        Assert.Equal(ShipmentStatus.Created.ToString(), result.Status);
        Assert.Equal(OrderStatus.ReadyToShip, order.Status);
        Assert.Equal(25000m, result.ShippingFee);
    }

    [Fact]
    public async Task ShipmentService_RetriesPendingCreateWithSameClientOrderCode()
    {
        var createCalls = 0;
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith(
                    "/available-services", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":[{"service_type_id":2}]}"""));
            }

            createCalls++;
            return Task.FromResult(createCalls == 1
                ? JsonResponse(
                    HttpStatusCode.InternalServerError,
                    """{"code":500,"message":"temporary"}""")
                : JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":{"order_code":"GHN-TEST-1","total_fee":25000}}"""));
        });
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        order.Payments.Add(new Payment
        {
            Method = PaymentMethod.Cod,
            Status = PaymentStatus.Pending,
            Amount = order.GrandTotal
        });
        var repository = new FakeShipmentRepository(order);
        var service = CreateShipmentService(repository, new[] { provider });
        var request = CreateShipmentRequestFor(order.Id);

        await Assert.ThrowsAsync<ShippingProviderException>(() =>
            service.CreateAsync(request, CancellationToken.None));
        var provisionalId = Assert.Single(repository.Shipments).Id;
        var completed = await service.CreateAsync(
            request, CancellationToken.None);

        Assert.Equal(provisionalId, completed.Id);
        Assert.Single(repository.Shipments);
        Assert.Equal(2, createCalls);
        Assert.All(
            handler.Requests.Where(requestMessage =>
                requestMessage.RequestUri!.AbsolutePath.EndsWith(
                    "/shipping-order/create", StringComparison.Ordinal)),
            requestMessage => Assert.Equal(
                "ORD-TEST-1",
                JsonDocument.Parse(requestMessage.Body!).RootElement
                    .GetProperty("client_order_code").GetString()));
    }

    [Fact]
    public async Task ShipmentService_WebhookDuplicateAndOutOfOrderDoNotRepeatSideEffects()
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var context = new DefaultHttpContext();
        context.Request.Headers["X-GHN-Webhook-Secret"] = secret;
        var provider = CreateProvider(
            new StubHttpMessageHandler((_, _) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}"))),
            CreateSettings(secret),
            context);
        var order = CreateOrder();
        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            Order = order,
            OrderId = order.Id,
            Provider = "GHN",
            ProviderOrderCode = "GHN-TEST-1",
            TrackingCode = "GHN-TEST-1",
            Status = ShipmentStatus.ReadyForPickup,
            StatusHistories =
            [
                new ShipmentStatusHistory
                {
                    Id = Guid.NewGuid(),
                    ProviderStatus = "GHN:create:ready_to_pick",
                    InternalStatus = ShipmentStatus.ReadyForPickup,
                    OccurredAt = DateTime.Parse("2026-11-18T01:00:00Z").ToUniversalTime()
                }
            ]
        };
        order.Shipments.Add(shipment);
        var repository = new FakeShipmentRepository(order, shipment);
        var inventoryService = new FakeOrderInventoryService();
        var service = CreateShipmentService(
            repository, new[] { provider }, inventoryService);
        using var pickedPayload = JsonDocument.Parse(CreateWebhookJson(
            "switch_status", "picked", "2026-11-18T02:00:00Z"));

        var first = await service.ProcessWebhookAsync(
            "GHN", pickedPayload.RootElement, CancellationToken.None);
        var historyCountAfterFirst = shipment.StatusHistories.Count;
        var orderHistoryCountAfterFirst = order.StatusHistories.Count;
        var duplicate = await service.ProcessWebhookAsync(
            "GHN", pickedPayload.RootElement, CancellationToken.None);

        using var stalePayload = JsonDocument.Parse(CreateWebhookJson(
            "switch_status", "ready_to_pick", "2026-11-18T01:30:00Z"));
        var stale = await service.ProcessWebhookAsync(
            "GHN", stalePayload.RootElement, CancellationToken.None);

        Assert.True(first.Accepted);
        Assert.True(duplicate.Duplicate);
        Assert.True(stale.Ignored);
        Assert.Equal(ShipmentStatus.PickedUp, shipment.Status);
        Assert.Equal(historyCountAfterFirst, shipment.StatusHistories.Count);
        Assert.Equal(orderHistoryCountAfterFirst, order.StatusHistories.Count);
        Assert.Equal(1, inventoryService.ConsumeCount);
        Assert.Single(repository.InventoryTransactions);
    }

    [Fact]
    public async Task ShipmentService_WebhookRejectsUnknownShipment()
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var context = new DefaultHttpContext();
        context.Request.Headers["X-GHN-Webhook-Secret"] = secret;
        var provider = CreateProvider(
            new StubHttpMessageHandler((_, _) =>
                Task.FromResult(JsonResponse(HttpStatusCode.OK, "{}"))),
            CreateSettings(secret),
            context);
        var service = CreateShipmentService(
            new FakeShipmentRepository(CreateOrder()),
            new[] { provider });
        using var payload = JsonDocument.Parse(CreateWebhookJson(
            "switch_status", "picked", "2026-11-18T02:00:00Z"));

        await Assert.ThrowsAsync<ShippingNotFoundException>(() =>
            service.ProcessWebhookAsync(
                "GHN", payload.RootElement, CancellationToken.None));
    }

    [Fact]
    public async Task ShipmentService_GHNTrackingRefreshPersistsStatusOnce()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{"order_code":"GHN-TEST-1","status":"picked","updated_date":"2026-11-18T02:00:00Z"}}""")));
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            Order = order,
            OrderId = order.Id,
            Provider = "GHN",
            ProviderOrderCode = "GHN-TEST-1",
            TrackingCode = "GHN-TEST-1",
            Status = ShipmentStatus.ReadyForPickup
        };
        order.Shipments.Add(shipment);
        var repository = new FakeShipmentRepository(order, shipment);
        var inventoryService = new FakeOrderInventoryService();
        var service = CreateShipmentService(
            repository, new[] { provider }, inventoryService);

        var first = await service.GetTrackingAsync(
            "GHN-TEST-1", CancellationToken.None);
        var firstHistoryCount = shipment.StatusHistories.Count;
        var second = await service.GetTrackingAsync(
            "GHN-TEST-1", CancellationToken.None);

        Assert.Equal(ShipmentStatus.PickedUp.ToString(), first.Status);
        Assert.Equal(ShipmentStatus.PickedUp.ToString(), second.Status);
        Assert.Equal(firstHistoryCount, shipment.StatusHistories.Count);
        Assert.Equal(1, inventoryService.ConsumeCount);
        Assert.Single(repository.InventoryTransactions);
    }

    [Fact]
    public async Task ShipmentService_GHNRejectedCancellationDoesNotChangeLocalStatus()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
            Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith(
                    "/cancel", StringComparison.Ordinal)
                ? JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":[{"order_code":"GHN-TEST-1","result":false,"message":"not cancellable"}]}""")
                : JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":{"order_code":"GHN-TEST-1","status":"delivering","updated_date":"2026-11-18T02:00:00Z"}}""")));
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            Order = order,
            OrderId = order.Id,
            Provider = "GHN",
            ProviderOrderCode = "GHN-TEST-1",
            TrackingCode = "GHN-TEST-1",
            Status = ShipmentStatus.Created
        };
        var repository = new FakeShipmentRepository(order, shipment);
        var service = CreateShipmentService(repository, new[] { provider });

        await Assert.ThrowsAsync<ShippingConflictException>(() =>
            service.CancelAsync(shipment.Id, CancellationToken.None));

        Assert.Equal(ShipmentStatus.Created, shipment.Status);
        Assert.Empty(shipment.StatusHistories);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public async Task ShipmentService_GHNConfirmedCancellationChangesShipmentOnly()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":[{"order_code":"GHN-TEST-1","result":true,"message":"OK"}]}""")));
        var provider = CreateProvider(handler);
        var order = CreateOrder();
        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            Order = order,
            OrderId = order.Id,
            Provider = "GHN",
            ProviderOrderCode = "GHN-TEST-1",
            TrackingCode = "GHN-TEST-1",
            Status = ShipmentStatus.Created
        };
        var repository = new FakeShipmentRepository(order, shipment);
        var service = CreateShipmentService(repository, new[] { provider });

        await service.CancelAsync(shipment.Id, CancellationToken.None);

        Assert.Equal(ShipmentStatus.Cancelled, shipment.Status);
        Assert.Single(shipment.StatusHistories);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Empty(order.StatusHistories);
    }

    [Fact]
    public async Task ShipmentService_ManualProviderStillCreatesInternalTracking()
    {
        var order = CreateOrder();
        var repository = new FakeShipmentRepository(order);
        var service = CreateShipmentService(
            repository, new IShippingProvider[] { new ManualShippingProvider() });

        var result = await service.CreateAsync(
            new CreateShipmentRequest
            {
                OrderId = order.Id,
                Provider = "MANUAL"
            },
            CancellationToken.None);

        Assert.StartsWith("TRACK-MANUAL-", result.TrackingCode);
        Assert.Equal("MANUAL", result.Provider);
        Assert.Equal(OrderStatus.ReadyToShip, order.Status);
    }

    private static ShipmentService CreateShipmentService(
        FakeShipmentRepository repository,
        IEnumerable<IShippingProvider> providers,
        FakeOrderInventoryService? inventoryService = null) =>
        new(
            repository,
            new FakeCurrentUserService(),
            inventoryService ?? new FakeOrderInventoryService(),
            providers);

    private static CreateShipmentRequest CreateShipmentRequestFor(Guid orderId) =>
        new()
        {
            OrderId = orderId,
            Provider = "GHN",
            RequiredNote = "KHONGCHOXEMHANG"
        };

    private static ShippingFeeCalculationRequest CreateFeeRequest(
        decimal codValue,
        int weightGrams = 500) =>
        new(
            "1",
            "3695",
            "WARD-A12",
            [
                new ShippingFeeItem(
                    "Test Product",
                    "TEST-SKU",
                    1,
                    weightGrams,
                    10.1m,
                    20,
                    5)
            ],
            codValue);

    private static ShippingCreationOptions CreateOptions(int codAmount) =>
        new(
            codAmount,
            "KHONGCHOXEMHANG",
            null,
            null,
            null);

    private static GhnShippingProvider CreateProvider(
        HttpMessageHandler handler,
        GhnSettings? settings = null,
        HttpContext? context = null) =>
        new(
            new HttpClient(handler),
            Options.Create(settings ?? CreateSettings()),
            new HttpContextAccessor { HttpContext = context });

    private static GhnSettings CreateSettings(string? webhookSecret = null) =>
        new()
        {
            ApiBaseUrl = "https://dev-online-gateway.ghn.vn/shiip/public-api/",
            ApiToken = "unit-test-token",
            ShopId = 12345,
            PickupDistrictId = 678,
            FromWardCode = "TEST-WARD-FROM",
            CancelReasonCode = "GHN-CO003",
            WebhookHeaderName = "X-GHN-Webhook-Secret",
            FromAddress = "22 Test Street",
            FromWardName = "Test Ward",
            FromDistrictName = "Test District",
            FromProvinceName = "Test Province",
            WebhookSecret = webhookSecret ??
                Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        };

    private static Order CreateOrder()
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderCode = "ORD-TEST-1",
            Status = OrderStatus.Confirmed,
            Subtotal = 1000,
            GrandTotal = 1000,
            ShippingFee = 0,
            ShippingAddress = new OrderShippingAddress
            {
                ReceiverName = "Test Receiver",
                ReceiverPhone = "0900000000",
                Province = "Test Province",
                ProvinceCode = "1",
                District = "Test District",
                DistrictCode = "3695",
                Ward = "Test Ward",
                WardCode = "1",
                AddressLine = "1 Test Street"
            }
        };
        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            Sku = "TEST-SKU",
            WeightGrams = 500,
            LengthCm = 10.1m,
            WidthCm = 20,
            HeightCm = 5
        };
        order.Items.Add(new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            VariantId = variant.Id,
            SkuSnapshot = variant.Sku,
            ProductNameSnapshot = "Test Product",
            UnitPrice = 1000,
            Quantity = 1,
            LineTotal = 1000,
            Variant = variant
        });
        return order;
    }

    private static string CreateWebhookJson(
        string eventType,
        string status,
        string time) =>
        $$"""
          {
            "ShopID": 12345,
            "Time": "{{time}}",
            "OrderCode": "GHN-TEST-1",
            "ClientOrderCode": "ORD-TEST-1",
            "Type": "{{eventType}}",
            "Description": "test",
            "Status": "{{status}}",
            "Reason": "",
            "ReasonCode": "",
            "CODAmount": 0,
            "CODTransferDate": null,
            "Weight": 500,
            "ConvertedWeight": 500,
            "Length": 11,
            "Width": 20,
            "Height": 5,
            "PaymentType": 1,
            "IsPartialReturn": false,
            "PartialReturnCode": "",
            "Fee": {},
            "TotalFee": 25000,
            "Warehouse": "",
            "ShipperName": "",
            "ShipperPhone": "",
            "PodURL": ""
          }
          """;

    private static HttpResponseMessage JsonResponse(
        HttpStatusCode statusCode,
        string json) =>
        new(statusCode)
        {
            Content = new StringContent(
                json, Encoding.UTF8, "application/json")
        };

    private static StubHttpMessageHandler CreateCreateOrderHandler(
        Action<string> onCreateBody) =>
        new(async (request, ct) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith(
                    "/available-services", StringComparison.Ordinal))
            {
                return JsonResponse(
                    HttpStatusCode.OK,
                    """{"code":200,"data":[{"service_type_id":2}]}""");
            }

            onCreateBody(await request.Content!.ReadAsStringAsync(ct));
            return JsonResponse(
                HttpStatusCode.OK,
                """{"code":200,"data":{"order_code":"GHN-TEST-1","total_fee":25000}}""");
        });

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(new CapturedRequest(
                request.Method,
                request.RequestUri,
                request.Headers.ToDictionary(
                    header => header.Key,
                    header => header.Value.ToArray(),
                    StringComparer.OrdinalIgnoreCase),
                request.Content is null
                    ? null
                    : await request.Content.ReadAsStringAsync(cancellationToken)));
            return await send(request, cancellationToken);
        }
    }

    private sealed record CapturedRequest(
        HttpMethod Method,
        Uri? RequestUri,
        IReadOnlyDictionary<string, string[]> Headers,
        string? Body);

    private sealed class FakeShipmentRepository : IShipmentRepository
    {
        public FakeShipmentRepository(Order order, params Shipment[] initialShipments)
        {
            Order = order;
            Shipments = [.. initialShipments];
        }

        public Order Order { get; }
        public List<Shipment> Shipments { get; }
        public List<InventoryTransaction> InventoryTransactions { get; } = [];

        public Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken cancellationToken) =>
            operation(cancellationToken);

        public Task<Order?> GetOrderTrackedForShipmentAsync(
            Guid orderId,
            CancellationToken cancellationToken) =>
            Task.FromResult<Order?>(Order.Id == orderId ? Order : null);

        public Task<Shipment?> GetPendingGhnShipmentForOrderAsync(
            Guid orderId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.FirstOrDefault(shipment =>
                shipment.OrderId == orderId &&
                shipment.Provider == "GHN" &&
                (shipment.ProviderOrderCode is null ||
                 Order.Status is OrderStatus.Confirmed or OrderStatus.Packing) &&
                shipment.Status is ShipmentStatus.Created or ShipmentStatus.ReadyForPickup));

        public Task<Guid?> GetOrderCustomerIdAsync(
            Guid orderId,
            CancellationToken cancellationToken) =>
            Task.FromResult<Guid?>(
                orderId == Order.Id ? Order.CustomerId : null);

        public Task<bool> HasNonCancelledShipmentForOrderAsync(
            Guid orderId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.Any(shipment =>
                shipment.OrderId == orderId &&
                shipment.Status != ShipmentStatus.Cancelled));

        public Task<IReadOnlyList<Shipment>> GetForOrderAsync(
            Guid orderId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Shipment>>(
                Shipments.Where(shipment => shipment.OrderId == orderId).ToArray());

        public Task<Shipment?> GetByIdForReadAsync(
            Guid shipmentId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.SingleOrDefault(
                shipment => shipment.Id == shipmentId));

        public Task<Shipment?> GetTrackedByIdAsync(
            Guid shipmentId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.SingleOrDefault(
                shipment => shipment.Id == shipmentId));

        public Task<Shipment?> GetTrackedByProviderOrderCodeAsync(
            string provider,
            string providerOrderCode,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.FirstOrDefault(shipment =>
                shipment.Provider == provider &&
                shipment.ProviderOrderCode == providerOrderCode));

        public Task<Shipment?> GetTrackedByProviderClientOrderCodeAsync(
            string provider,
            string clientOrderCode,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.FirstOrDefault(shipment =>
                shipment.Provider == provider &&
                shipment.Order.OrderCode == clientOrderCode));

        public Task<Shipment?> GetByTrackingCodeAsync(
            string trackingCode,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments.FirstOrDefault(
                shipment => shipment.TrackingCode == trackingCode));

        public Task<bool> WebhookEventExistsAsync(
            Guid shipmentId,
            string providerStatusPrefix,
            DateTime occurredAt,
            CancellationToken cancellationToken) =>
            Task.FromResult(Shipments
                .Where(shipment => shipment.Id == shipmentId)
                .SelectMany(shipment => shipment.StatusHistories)
                .Any(history =>
                    history.ProviderStatus.StartsWith(
                        providerStatusPrefix, StringComparison.Ordinal) &&
                    history.OccurredAt == occurredAt));

        public Task AddAsync(
            Shipment shipment,
            CancellationToken cancellationToken)
        {
            Shipments.Add(shipment);
            return Task.CompletedTask;
        }

        public Task AddInventoryTransactionsAsync(
            IEnumerable<InventoryTransaction> transactions,
            CancellationToken cancellationToken)
        {
            InventoryTransactions.AddRange(transactions);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public bool IsAuthenticated => true;
        public Guid? UserId { get; } = Guid.NewGuid();
        public string? Email => "admin@example.invalid";
        public bool IsInRole(string roleName) =>
            roleName is "OWNER" or "ADMIN";
    }

    private sealed class FakeOrderInventoryService : IOrderInventoryService
    {
        public int ConsumeCount { get; private set; }

        public IReadOnlyList<InventoryTransaction> ConsumeReservations(
            Order order,
            OrderStatus currentStatus,
            Guid? changedByUserId,
            DateTime now)
        {
            ConsumeCount++;
            return
            [
                new InventoryTransaction
                {
                    Id = Guid.NewGuid(),
                    Type = InventoryTransactionType.Sale,
                    OnHandDelta = 0,
                    ReservedDelta = -1
                }
            ];
        }

        public IReadOnlyList<InventoryTransaction> RestockReturnedItems(
            Order order,
            Guid? changedByUserId,
            DateTime now) => [];
    }
}
