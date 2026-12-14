using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class DashboardRepository(AppDbContext dbContext) : IDashboardRepository
{
    public async Task<DashboardOverviewData> GetOverviewAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var qualifyingOrders = QualifyingOrders(fromUtc, toUtc);
        var totalRevenue = await qualifyingOrders
            .Select(order => order.GrandTotal)
            .SumAsync(cancellationToken);
        var totalPaidOrders = await qualifyingOrders.CountAsync(cancellationToken);

        var pendingProcessingOrders = await dbContext.Orders.AsNoTracking()
            .CountAsync(order =>
                order.Status == OrderStatus.Confirmed ||
                order.Status == OrderStatus.Packing ||
                order.Status == OrderStatus.ReadyToShip,
                cancellationToken);
        var shippingOrders = await dbContext.Orders.AsNoTracking()
            .CountAsync(order => order.Status == OrderStatus.Shipped, cancellationToken);
        var newCustomersCount = await dbContext.Users.AsNoTracking()
            .CountAsync(user => user.CreatedAt >= fromUtc && user.CreatedAt <= toUtc,
                cancellationToken);
        var lowStockVariantsCount = await dbContext.ProductVariants.AsNoTracking()
            .CountAsync(variant =>
                variant.Status == "ACTIVE" &&
                variant.Inventory != null &&
                variant.Inventory.OnHand - variant.Inventory.Reserved <=
                variant.Inventory.LowStockThreshold,
                cancellationToken);
        var pendingReturnsCount = await dbContext.Returns.AsNoTracking()
            .CountAsync(returnRequest => returnRequest.Status == ReturnStatus.Requested,
                cancellationToken);
        var draftGoodsReceiptsCount = await dbContext.GoodsReceipts.AsNoTracking()
            .CountAsync(receipt => receipt.Status == GoodsReceiptStatus.Draft,
                cancellationToken);

        return new DashboardOverviewData(
            totalRevenue,
            totalPaidOrders,
            pendingProcessingOrders,
            shippingOrders,
            newCustomersCount,
            lowStockVariantsCount,
            pendingReturnsCount,
            draftGoodsReceiptsCount);
    }

    public async Task<IReadOnlyList<RevenuePeriodData>> GetRevenueAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string groupBy,
        CancellationToken cancellationToken)
    {
        var orderGroups = await GetOrderRevenueByPeriodAsync(
            fromUtc, toUtc, groupBy, cancellationToken);
        var itemGroups = await GetItemQuantitiesByPeriodAsync(
            fromUtc, toUtc, groupBy, cancellationToken);

        var quantitiesByPeriod = itemGroups.ToDictionary(
            group => (group.Year, group.Month, group.Day),
            group => group.ItemsSold);
        return orderGroups
            .Select(group => group with
            {
                ItemsSold = quantitiesByPeriod.GetValueOrDefault(
                    (group.Year, group.Month, group.Day))
            })
            .OrderBy(group => group.Year)
            .ThenBy(group => group.Month)
            .ThenBy(group => group.Day)
            .ToArray();
    }

    public async Task<IReadOnlyList<VariantSalesData>> GetTopSellingVariantsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        CancellationToken cancellationToken)
    {
        var sales =
            from item in dbContext.OrderItems.AsNoTracking()
            join order in QualifyingOrders(fromUtc, toUtc)
                on item.OrderId equals order.Id
            group item by item.VariantId
            into items
            select new
            {
                VariantId = items.Key,
                QuantitySold = items.Sum(item => item.Quantity),
                Revenue = items.Sum(item => item.LineTotal)
            };
        return await (
                from summary in sales
                join variant in dbContext.ProductVariants.AsNoTracking()
                    on summary.VariantId equals variant.Id
                where variant.Status == "ACTIVE"
                orderby summary.QuantitySold descending,
                    summary.Revenue descending,
                    variant.Id
                select new VariantSalesData(
                    variant.Id,
                    variant.ProductId,
                    variant.Sku,
                    variant.Product.Name,
                    variant.VariantName,
                    variant.Price,
                    summary.QuantitySold,
                    summary.Revenue,
                    variant.Inventory == null
                        ? 0
                        : variant.Inventory.OnHand - variant.Inventory.Reserved))
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<VariantSalesData>> GetLeastSellingVariantsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int limit,
        CancellationToken cancellationToken)
    {
        var salesRows = await (
                from item in dbContext.OrderItems.AsNoTracking()
                join order in QualifyingOrders(fromUtc, toUtc)
                    on item.OrderId equals order.Id
                group item by item.VariantId
                into items
                select new
                {
                    VariantId = items.Key,
                    QuantitySold = items.Sum(item => item.Quantity),
                    Revenue = items.Sum(item => item.LineTotal)
                })
            .ToListAsync(cancellationToken);

        var salesByVariant = salesRows.ToDictionary(row => row.VariantId);

        var activeVariants = await dbContext.ProductVariants.AsNoTracking()
            .Where(variant =>
                variant.Status == "ACTIVE" &&
                variant.Product.Status == "ACTIVE")
            .Select(variant => new
            {
                variant.Id,
                variant.ProductId,
                variant.Sku,
                ProductName = variant.Product.Name,
                variant.VariantName,
                variant.Price,
                AvailableStock = variant.Inventory == null
                    ? 0
                    : variant.Inventory.OnHand - variant.Inventory.Reserved
            })
            .ToListAsync(cancellationToken);

        return activeVariants
            .Select(variant =>
            {
                var hasSales = salesByVariant.TryGetValue(variant.Id, out var summary);
                return new VariantSalesData(
                    variant.Id,
                    variant.ProductId,
                    variant.Sku,
                    variant.ProductName,
                    variant.VariantName,
                    variant.Price,
                    hasSales ? summary!.QuantitySold : 0,
                    hasSales ? summary!.Revenue : 0m,
                    variant.AvailableStock);
            })
            .OrderBy(item => item.QuantitySold)
            .ThenByDescending(item => item.AvailableStock)
            .ThenBy(item => item.VariantId)
            .Take(limit)
            .ToArray();
    }

    public async Task<IReadOnlyList<OrderStatusSummaryData>> GetOrderStatusSummaryAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var rows = await dbContext.Orders.AsNoTracking()
            .Where(order => order.CreatedAt >= fromUtc && order.CreatedAt <= toUtc)
            .GroupBy(order => order.Status)
            .Select(group => new
            {
                Status = group.Key,
                OrderCount = group.Count(),
                TotalAmount = group.Sum(order => order.GrandTotal)
            })
            .OrderBy(summary => summary.Status)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new OrderStatusSummaryData(
                row.Status, row.OrderCount, row.TotalAmount))
            .ToArray();
    }

    public async Task<IReadOnlyList<CatalogRevenueData>> GetCategoryRevenueAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var orders = QualifyingOrders(fromUtc, toUtc);
        var rows = await (
                from item in dbContext.OrderItems.AsNoTracking()
                join order in orders on item.OrderId equals order.Id
                group item by new
                {
                    item.Variant.Product.Category.Id,
                    item.Variant.Product.Category.Name
                }
                into items
                select new
                {
                    items.Key.Id,
                    items.Key.Name,
                    QuantitySold = items.Sum(item => item.Quantity),
                    Revenue = items.Sum(item => item.LineTotal)
                })
            .OrderByDescending(category => category.Revenue)
            .ThenBy(category => category.Name)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new CatalogRevenueData(
                row.Id, row.Name, row.QuantitySold, row.Revenue))
            .ToArray();
    }

    public async Task<IReadOnlyList<CatalogRevenueData>> GetBrandRevenueAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        var orders = QualifyingOrders(fromUtc, toUtc);
        var rows = await (
                from item in dbContext.OrderItems.AsNoTracking()
                join order in orders on item.OrderId equals order.Id
                group item by new
                {
                    item.Variant.Product.Brand.Id,
                    item.Variant.Product.Brand.Name
                }
                into items
                select new
                {
                    items.Key.Id,
                    items.Key.Name,
                    QuantitySold = items.Sum(item => item.Quantity),
                    Revenue = items.Sum(item => item.LineTotal)
                })
            .OrderByDescending(brand => brand.Revenue)
            .ThenBy(brand => brand.Name)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new CatalogRevenueData(
                row.Id, row.Name, row.QuantitySold, row.Revenue))
            .ToArray();
    }

    private IQueryable<Order> QualifyingOrders(DateTime fromUtc, DateTime toUtc) =>
        dbContext.Orders.AsNoTracking()
            .Where(order =>
                order.Status != OrderStatus.PendingPayment &&
                order.Status != OrderStatus.Cancelled &&
                order.Status != OrderStatus.DeliveryFailed &&
                order.Status != OrderStatus.Returning &&
                order.Status != OrderStatus.Returned &&
                (order.Status == OrderStatus.Delivered ||
                 order.Status == OrderStatus.Completed ||
                 order.Payments.Any(payment => payment.Status == PaymentStatus.Paid)) &&
                (order.CompletedAt ?? order.CreatedAt) >= fromUtc &&
                (order.CompletedAt ?? order.CreatedAt) <= toUtc);

    private Task<List<RevenuePeriodData>> GetOrderRevenueByPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string groupBy,
        CancellationToken cancellationToken)
    {
        var orders = QualifyingOrders(fromUtc, toUtc);
        if (groupBy == "day")
        {
            return orders.GroupBy(order => new
                {
                    Year = (order.CompletedAt ?? order.CreatedAt).Year,
                    Month = (order.CompletedAt ?? order.CreatedAt).Month,
                    Day = (order.CompletedAt ?? order.CreatedAt).Day
                })
                .Select(group => new RevenuePeriodData(
                    group.Key.Year,
                    group.Key.Month,
                    group.Key.Day,
                    group.Sum(order => order.GrandTotal),
                    group.Count(),
                    0))
                .ToListAsync(cancellationToken);
        }

        if (groupBy == "month")
        {
            return orders.GroupBy(order => new
                {
                    Year = (order.CompletedAt ?? order.CreatedAt).Year,
                    Month = (order.CompletedAt ?? order.CreatedAt).Month
                })
                .Select(group => new RevenuePeriodData(
                    group.Key.Year,
                    group.Key.Month,
                    1,
                    group.Sum(order => order.GrandTotal),
                    group.Count(),
                    0))
                .ToListAsync(cancellationToken);
        }

        return orders.GroupBy(order => (order.CompletedAt ?? order.CreatedAt).Year)
            .Select(group => new RevenuePeriodData(
                group.Key,
                1,
                1,
                group.Sum(order => order.GrandTotal),
                group.Count(),
                0))
            .ToListAsync(cancellationToken);
    }

    private Task<List<RevenueItemPeriodData>> GetItemQuantitiesByPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string groupBy,
        CancellationToken cancellationToken)
    {
        var items =
            from item in dbContext.OrderItems.AsNoTracking()
            join order in QualifyingOrders(fromUtc, toUtc)
                on item.OrderId equals order.Id
            select new
            {
                PeriodDate = order.CompletedAt ?? order.CreatedAt,
                item.Quantity
            };

        if (groupBy == "day")
        {
            return items.GroupBy(item => new
                {
                    Year = item.PeriodDate.Year,
                    Month = item.PeriodDate.Month,
                    Day = item.PeriodDate.Day
                })
                .Select(group => new RevenueItemPeriodData(
                    group.Key.Year,
                    group.Key.Month,
                    group.Key.Day,
                    group.Sum(item => item.Quantity)))
                .ToListAsync(cancellationToken);
        }

        if (groupBy == "month")
        {
            return items.GroupBy(item => new
                {
                    Year = item.PeriodDate.Year,
                    Month = item.PeriodDate.Month
                })
                .Select(group => new RevenueItemPeriodData(
                    group.Key.Year,
                    group.Key.Month,
                    1,
                    group.Sum(item => item.Quantity)))
                .ToListAsync(cancellationToken);
        }

        return items.GroupBy(item => item.PeriodDate.Year)
            .Select(group => new RevenueItemPeriodData(
                group.Key,
                1,
                1,
                group.Sum(item => item.Quantity)))
            .ToListAsync(cancellationToken);
    }

    private sealed record RevenueItemPeriodData(
        int Year, int Month, int Day, int ItemsSold);
}
