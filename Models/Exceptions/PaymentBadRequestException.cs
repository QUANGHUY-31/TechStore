namespace TechStoreWebApi.Models.Exceptions;

public sealed class PaymentBadRequestException(string message) : Exception(message);
