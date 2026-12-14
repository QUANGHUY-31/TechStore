namespace TechStoreWebApi.Services.Models;

public sealed record ChatAiTurn(string Role, string Content, bool HasAttachment);
public sealed record ChatProductContext(
    Guid Id, string ProductName, string VariantName, string Sku, decimal Price,
    int WarrantyMonths, int? AvailableStock, DateTime CheckedAtUtc,
    IReadOnlyList<ChatSpecification> Specifications);
public sealed record ChatSpecification(string Name, string Value, string? Unit);
public sealed record ChatAiContext(
    IReadOnlyList<ChatAiTurn> History, ChatProductContext? Product);
public sealed record ChatAiResult(string Action, string Reply)
{
    public const string ReplyAction = "REPLY";
    public const string HandoffAction = "HANDOFF";
    public const string UnavailableAction = "UNAVAILABLE";
    public static ChatAiResult Unavailable() => new(UnavailableAction, string.Empty);
}
