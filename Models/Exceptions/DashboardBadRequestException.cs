namespace TechStoreWebApi.Models.Exceptions;

public sealed class DashboardBadRequestException(string message) : Exception(message);
