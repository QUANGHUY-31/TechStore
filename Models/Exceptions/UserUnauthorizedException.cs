namespace TechStoreWebApi.Models.Exceptions;

public sealed class UserUnauthorizedException(string message) : Exception(message);
