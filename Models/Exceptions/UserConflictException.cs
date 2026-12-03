namespace TechStoreWebApi.Models.Exceptions;

public sealed class UserConflictException(string message) : Exception(message);
