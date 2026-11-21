namespace TechStoreWebApi.Models.Enums
{
    public enum PaymentStatus
    {
        Pending = 1, // Chờ thanh toán
        Paid = 2, // Đã thanh toán
        Failed = 3, // Thanh toán thất bại
        Expired = 4, // Thanh toán hết hạn
        Refunded = 5 // Đã hoàn trả
    }
}