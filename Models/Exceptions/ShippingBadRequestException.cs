namespace TechStoreWebApi.Models.Exceptions;

public sealed class ShippingBadRequestException(string message) : Exception(message);
