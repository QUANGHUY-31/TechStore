namespace TechStoreWebApi.Models.Exceptions;

public sealed class CartConflictException(string message) : Exception(message);
