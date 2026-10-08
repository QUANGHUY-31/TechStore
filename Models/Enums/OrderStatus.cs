namespace TechStoreWebApi.Models.Enums
{
    public enum OrderStatus
    {
        PendingPayment = 1,
        Confirmed = 2,
        Packing = 3,
        ReadyToShip = 4,
        Shipped = 5,
        Delivered = 6,
        Completed = 7,
        Cancelled = 8,
        DeliveryFailed = 9,
        Returning = 10,
        Returned = 11
    }
}