namespace TechStoreWebApi.Models.Exceptions;

public sealed class ShippingProviderUnavailableException(string message) : Exception(message);
