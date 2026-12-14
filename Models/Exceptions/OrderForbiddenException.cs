namespace TechStoreWebApi.Models.Exceptions;

public sealed class OrderForbiddenException(string message) : Exception(message);
