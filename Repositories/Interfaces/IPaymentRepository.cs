using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface IPaymentRepository
{
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);
    Task<Order?> GetOrderTrackedAsync(Guid orderId, CancellationToken cancellationToken);
    Task<Order?> GetOrderForCustomerAsync(
        Guid orderId, Guid customerId, CancellationToken cancellationToken);
    Task<bool> OrderExistsAsync(Guid orderId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Payment>> GetForOrderAsync(
        Guid orderId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Payment>> GetForCustomerOrderAsync(
        Guid orderId, Guid customerId, CancellationToken cancellationToken);
    Task<Payment?> GetByIdWithEventsAsync(Guid id, CancellationToken cancellationToken);
    Task<Payment?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Payment?> GetTrackedByReferenceAsync(
        string provider, string paymentReference, CancellationToken cancellationToken);
    Task<bool> PaymentEventExistsAsync(string providerEventId, CancellationToken cancellationToken);
    Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken);
    Task AddEventAsync(PaymentEvent paymentEvent, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
