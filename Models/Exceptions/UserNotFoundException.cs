namespace TechStoreWebApi.Models.Exceptions;

public sealed class UserNotFoundException(string message) : Exception(message);
