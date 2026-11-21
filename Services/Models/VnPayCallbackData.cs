namespace TechStoreWebApi.Services.Models;

public sealed record VnPayCallbackData(
    bool SignatureValid,
    bool PayloadValid,
    bool TmnCodeMatches,
    string? TxnRef,
    string? TransactionNo,
    string? Amount,
    string? ResponseCode,
    string? TransactionStatus,
    string? FailureMessage,
    string PayloadJson)
{
    public string EventId =>
        $"VNPAY:{TxnRef}:{TransactionNo}:{Amount}:{ResponseCode}:{TransactionStatus}";
}
