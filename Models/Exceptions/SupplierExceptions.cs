namespace TechStoreWebApi.Models.Exceptions;

public sealed class SupplierNotFoundException(string message) : Exception(message);
public sealed class SupplierConflictException(string message) : Exception(message);
public sealed class SupplierBadRequestException(string message) : Exception(message);
public sealed class GoodsReceiptNotFoundException(string message) : Exception(message);
public sealed class GoodsReceiptConflictException(string message) : Exception(message);
public sealed class GoodsReceiptBadRequestException(string message) : Exception(message);
