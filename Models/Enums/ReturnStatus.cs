namespace TechStoreWebApi.Models.Enums
{
    public enum ReturnStatus
    {
        Requested = 1, // Yêu cầu trả hàng
        Approved = 2, // Đã duyệt
        Rejected = 3, // Đã từ chối
        Returning = 4, // Đang trả hàng
        Received = 5, // Đã nhận hàng
        Completed = 6 // Đã hoàn thành
    }
}