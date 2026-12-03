namespace TechStoreWebApi.Models.Exceptions;

public sealed class CatalogNotFoundException(string message) : Exception(message);
