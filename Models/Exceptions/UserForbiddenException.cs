namespace TechStoreWebApi.Models.Exceptions;

public sealed class UserForbiddenException(string message) : Exception(message);
