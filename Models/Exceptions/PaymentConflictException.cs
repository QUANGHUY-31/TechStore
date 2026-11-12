namespace TechStoreWebApi.Models.Exceptions;

public sealed class PaymentConflictException(string message) : Exception(message);
