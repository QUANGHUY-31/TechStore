namespace TechStoreWebApi.Models.Enums
{
    public enum ShipmentStatus
    {
        Created = 1, // Tạo đơn hàng
        ReadyForPickup = 2, // Đã tạo đơn, chờ lấy hàng
        PickedUp = 3, // Đã lấy hàng
        InTransit = 4, // Đang vận chuyển
        Delivering = 5, // Đang giao hàng
        Delivered = 6, // Đã giao hàng
        DeliveryFailed = 7, // Giao hàng thất bại
        Returning = 8, // Đang trả hàng
        Returned = 9, // Đã trả hàng
        Cancelled = 10 // Đã hủy
    }
}