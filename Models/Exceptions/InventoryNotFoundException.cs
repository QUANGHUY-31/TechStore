namespace TechStoreWebApi.Models.Exceptions;

public sealed class InventoryNotFoundException(string message) : Exception(message);
