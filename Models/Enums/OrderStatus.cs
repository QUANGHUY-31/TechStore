namespace TechStoreWebApi.Models.Enums
{
    public enum OrderStatus
    {
        PendingPayment = 1, // Chờ thanh toán
        Confirmed = 2,      // Đã xác nhận
        Packing = 3,        // Đóng gói
        ReadyToShip = 4,    // Đã tạo đơn, chờ lấy hàng
        Shipped = 5,        // Đang giao hàng
        Delivered = 6,      // Đã nhận hàng
        Completed = 7,      // Đã hoàn thành
        Cancelled = 8,      // Đã hủy
        DeliveryFailed = 9, // Giao hàng thất bại
        Returning = 10,     // Đang trả hàng
        Returned = 11       // Đã trả hàng
    }
}