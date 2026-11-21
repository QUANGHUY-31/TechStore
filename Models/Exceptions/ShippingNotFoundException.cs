namespace TechStoreWebApi.Models.Exceptions;

public sealed class ShippingNotFoundException(string message) : Exception(message);
