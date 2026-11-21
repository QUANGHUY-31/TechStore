namespace TechStoreWebApi.Models.Exceptions;

public sealed class InventoryConflictException(string message) : Exception(message);
