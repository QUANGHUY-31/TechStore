namespace TechStoreWebApi.Models.Exceptions;

public sealed class ShippingConflictException(string message) : Exception(message);
