namespace TechStoreWebApi.Models.Exceptions;

public sealed class CatalogConflictException(string message) : Exception(message);
