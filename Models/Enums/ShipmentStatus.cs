namespace TechStoreWebApi.Models.Enums
{
    public enum ShipmentStatus
    {
        Created = 1,
        ReadyForPickup = 2,
        PickedUp = 3,
        InTransit = 4,
        Delivering = 5,
        Delivered = 6,
        DeliveryFailed = 7,
        Returning = 8,
        Returned = 9,
        Cancelled = 10
    }
}