namespace TechStoreWebApi.Models.Exceptions;

public sealed class ShippingProviderException(string message) : Exception(message);
