namespace TechStoreWebApi.Models.Exceptions;

public sealed class InventoryBadRequestException(string message) : Exception(message);
