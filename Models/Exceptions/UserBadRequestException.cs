namespace TechStoreWebApi.Models.Exceptions;

public sealed class UserBadRequestException(string message) : Exception(message);
