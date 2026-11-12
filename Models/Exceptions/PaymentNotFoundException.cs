namespace TechStoreWebApi.Models.Exceptions;

public sealed class PaymentNotFoundException(string message) : Exception(message);
