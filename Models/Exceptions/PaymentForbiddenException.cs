namespace TechStoreWebApi.Models.Exceptions;

public sealed class PaymentForbiddenException(string message) : Exception(message);
