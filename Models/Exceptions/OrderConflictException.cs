namespace TechStoreWebApi.Models.Exceptions;

public sealed class OrderConflictException(string message) : Exception(message);
