namespace TechStoreWebApi.Models.Exceptions;

public sealed class PaymentGatewayUnavailableException(string message) : Exception(message);
