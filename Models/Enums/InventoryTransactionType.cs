namespace TechStoreWebApi.Models.Enums
{
    public enum InventoryTransactionType
    {
        Import = 1, // Nhập kho
        Reserve = 2, // Đặt hàng
        ReservationRelease = 3, // Giải phóng đặt hàng
        Sale = 4, // Bán hàng
        Return = 5, // Trả hàng
        Adjustment = 6 // Điều chỉnh
    }
}