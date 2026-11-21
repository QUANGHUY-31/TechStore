using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class PaymentRepository(AppDbContext dbContext) : IPaymentRepository
{
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<Order?> GetOrderTrackedAsync(
        Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(order => order.ShippingAddress)
            .Include(order => order.Items)
                .ThenInclude(item => item.Variant)
            .Include(order => order.StatusHistories)
            .Include(order => order.Payments)
            .FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public Task<Order?> GetOrderForCustomerAsync(
        Guid orderId, Guid customerId, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking()
            .FirstOrDefaultAsync(
                order => order.Id == orderId && order.CustomerId == customerId,
                cancellationToken);

    public Task<bool> OrderExistsAsync(
        Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking()
            .AnyAsync(order => order.Id == orderId, cancellationToken);

    public async Task<IReadOnlyList<Payment>> GetForOrderAsync(
        Guid orderId, CancellationToken cancellationToken) =>
        await dbContext.Payments.AsNoTracking()
            .Where(payment => payment.OrderId == orderId)
            .OrderByDescending(payment => payment.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Payment>> GetForCustomerOrderAsync(
        Guid orderId, Guid customerId, CancellationToken cancellationToken) =>
        await dbContext.Payments.AsNoTracking()
            .Where(payment => payment.OrderId == orderId &&
                payment.Order.CustomerId == customerId)
            .OrderByDescending(payment => payment.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Payment?> GetByIdWithEventsAsync(
        Guid id, CancellationToken cancellationToken) =>
        dbContext.Payments.AsNoTracking()
            .Include(payment => payment.Events)
            .FirstOrDefaultAsync(payment => payment.Id == id, cancellationToken);

    public Task<Payment?> GetTrackedByIdAsync(
        Guid id, CancellationToken cancellationToken) =>
        dbContext.Payments
            .Include(payment => payment.Order)
                .ThenInclude(order => order.StatusHistories)
            .FirstOrDefaultAsync(payment => payment.Id == id, cancellationToken);

    public Task<Payment?> GetTrackedByReferenceAsync(
        string provider,
        string paymentReference,
        CancellationToken cancellationToken) =>
        dbContext.Payments
            .Include(payment => payment.Order)
                .ThenInclude(order => order.StatusHistories)
            .FirstOrDefaultAsync(payment =>
                payment.Provider == provider &&
                payment.PaymentReference == paymentReference,
                cancellationToken);

    public Task<bool> PaymentEventExistsAsync(
        string providerEventId, CancellationToken cancellationToken) =>
        dbContext.PaymentEvents.AsNoTracking()
            .AnyAsync(paymentEvent => paymentEvent.ProviderEventId == providerEventId,
                cancellationToken);

    public Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken) =>
        dbContext.Payments.AddAsync(payment, cancellationToken).AsTask();

    public Task AddEventAsync(
        PaymentEvent paymentEvent, CancellationToken cancellationToken) =>
        dbContext.PaymentEvents.AddAsync(paymentEvent, cancellationToken).AsTask();

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PaymentConflictException(
                "Đơn hàng hoặc giao dịch thanh toán vừa được cập nhật. Vui lòng tải lại.");
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new PaymentConflictException(
                "Mã tham chiếu hoặc sự kiện thanh toán đã được xử lý.");
        }
    }
}
