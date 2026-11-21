using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class OrderInventoryService : IOrderInventoryService
{
    public IReadOnlyList<InventoryTransaction> ConsumeReservations(
        Order order,
        OrderStatus currentStatus,
        Guid? changedByUserId,
        DateTime now)
    {
        var activeReservations = order.InventoryReservations
            .Where(reservation => reservation.Status == ReservationStatus.Active)
            .ToArray();
        if (activeReservations.Length != order.Items.Count)
        {
            throw new OrderConflictException(
                "Đơn hàng không có đủ reservation đang hoạt động.");
        }

        var transactions = new List<InventoryTransaction>(activeReservations.Length);
        foreach (var reservation in activeReservations)
        {
            var inventory = reservation.Variant.Inventory
                ?? throw new OrderConflictException(
                    "Không tìm thấy kho của biến thể đã giữ chỗ.");
            if (inventory.OnHand < reservation.Quantity ||
                inventory.Reserved < reservation.Quantity)
            {
                throw new OrderConflictException(
                    "Tồn kho không nhất quán khi xác nhận giao hàng.");
            }

            inventory.OnHand -= reservation.Quantity;
            inventory.Reserved -= reservation.Quantity;
            inventory.Version = checked(inventory.Version + 1);
            inventory.UpdatedAt = now;
            reservation.Status = ReservationStatus.Consumed;
            reservation.UpdatedAt = now;
            transactions.Add(CreateTransaction(
                reservation.VariantId,
                InventoryTransactionType.Sale,
                -reservation.Quantity,
                -reservation.Quantity,
                order.Id,
                changedByUserId,
                $"Xuất kho giao đơn hàng ở trạng thái {currentStatus}.",
                now));
        }

        return transactions;
    }

    public IReadOnlyList<InventoryTransaction> RestockReturnedItems(
        Order order,
        Guid? changedByUserId,
        DateTime now)
    {
        var transactions = new List<InventoryTransaction>(order.Items.Count);
        foreach (var item in order.Items)
        {
            var reservation = order.InventoryReservations.FirstOrDefault(
                candidate => candidate.OrderItemId == item.Id);
            if (reservation is null ||
                reservation.Status != ReservationStatus.Consumed)
            {
                throw new OrderConflictException(
                    "Không thể hoàn kho vì reservation của đơn hàng chưa được tiêu thụ.");
            }

            var inventory = reservation.Variant.Inventory
                ?? throw new OrderConflictException(
                    "Không tìm thấy kho của biến thể cần hoàn.");
            inventory.OnHand = checked(inventory.OnHand + item.Quantity);
            inventory.Version = checked(inventory.Version + 1);
            inventory.UpdatedAt = now;
            transactions.Add(CreateTransaction(
                item.VariantId,
                InventoryTransactionType.Return,
                item.Quantity,
                0,
                order.Id,
                changedByUserId,
                "Hoàn kho khi đơn hàng được chuyển sang Returned.",
                now));
        }

        return transactions;
    }

    private static InventoryTransaction CreateTransaction(
        Guid variantId,
        InventoryTransactionType type,
        int onHandDelta,
        int reservedDelta,
        Guid orderId,
        Guid? changedByUserId,
        string note,
        DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            VariantId = variantId,
            Type = type,
            OnHandDelta = onHandDelta,
            ReservedDelta = reservedDelta,
            OrderId = orderId,
            CreatedByUserId = changedByUserId,
            Note = note,
            CreatedAt = now
        };
}
