namespace TechStoreWebApi.Models.Enums
{
    public enum ReservationStatus
    {
        Active = 1, // Đang hoạt động
        Consumed = 2, // Đã sử dụng
        Released = 3, // Đã giải phóng
        Expired = 4 // Hết hạn
    }
}