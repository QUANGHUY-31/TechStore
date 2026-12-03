namespace TechStoreWebApi.Models.Exceptions;

public sealed class CatalogForbiddenException(string message) : Exception(message);
