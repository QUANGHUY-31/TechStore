namespace TechStoreWebApi.Services.Interfaces;

public interface INotificationWriter
{
    // Adds rows to the caller's scoped DbContext; caller saves and commits its transaction.
    Task EnqueueAsync(string eventKey, string type, string title, string body,
        string entityType, Guid entityId, CancellationToken ct);
}
