using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Services.Interfaces;

public interface IOrderInventoryService
{
    IReadOnlyList<InventoryTransaction> ConsumeReservations(
        Order order,
        OrderStatus currentStatus,
        Guid? changedByUserId,
        DateTime now);

    IReadOnlyList<InventoryTransaction> RestockReturnedItems(
        Order order,
        Guid? changedByUserId,
        DateTime now);
}
