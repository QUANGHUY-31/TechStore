using System;

namespace TechStoreWebApi.Models.Entities.Payment
{
    public class PaymentEvent
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid PaymentId { get; set; }

        public string ProviderEventId { get; set; } = string.Empty;

        public string EventType { get; set; } = string.Empty;

        public bool SignatureValid { get; set; } = false;

        public string ProcessingStatus { get; set; } = "RECEIVED";

        public string? PayloadJson { get; set; }

        public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ProcessedAt { get; set; }

        public Payment Payment { get; set; } = null!;
    }
}