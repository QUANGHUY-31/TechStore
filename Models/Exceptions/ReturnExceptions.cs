namespace TechStoreWebApi.Models.Exceptions;

public sealed class ReturnNotFoundException(string message) : Exception(message);
public sealed class ReturnConflictException(string message) : Exception(message);
public sealed class ReturnBadRequestException(string message) : Exception(message);
public sealed class ReturnForbiddenException(string message) : Exception(message);
