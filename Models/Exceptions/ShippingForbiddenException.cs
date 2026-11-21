namespace TechStoreWebApi.Models.Exceptions;

public sealed class ShippingForbiddenException(string message) : Exception(message);
