namespace TechStoreWebApi.Models.Exceptions;

public sealed class ChatException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
