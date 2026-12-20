using Grpc.Core;
using InventoryService.Models;

namespace InventoryService.Services;

public class InventoryServiceImpl : Inventory.InventoryBase
{
    private readonly InventoryStore _store;

    public InventoryServiceImpl(InventoryStore store)
    {
        _store = store;
    }

    private InventoryItem FindItem(string id)
    {
        return _store.Items.FirstOrDefault(x => x.ResourceId == id)
            ?? throw new RpcException(new Status(
                StatusCode.NotFound, "Resource not found."));
    }

    private static AvailabilityReply Reply(InventoryItem item)
    {
        return new AvailabilityReply
        {
            ResourceId = item.ResourceId,
            Capacity = item.Capacity,
            Available = item.Available
        };
    }

    public override Task<AvailabilityReply> GetAvailability(
        AvailabilityRequest request, ServerCallContext context)
    {
        lock (_store.SyncRoot)
        {
            return Task.FromResult(Reply(FindItem(request.ResourceId)));
        }
    }

    public override Task<AvailabilityReply> Reserve(
        ChangeRequest request, ServerCallContext context)
    {
        lock (_store.SyncRoot)
        {
            var item = FindItem(request.ResourceId);

            if (request.Quantity <= 0 ||
                string.IsNullOrWhiteSpace(request.TransactionId))
                throw new RpcException(new Status(
                    StatusCode.InvalidArgument, "Invalid reservation."));

            if (_store.Reservations.ContainsKey(request.TransactionId))
                throw new RpcException(new Status(
                    StatusCode.AlreadyExists, "Transaction already exists."));

            int minimum = item.ResourceId == "4221-R1" ? 2 : 0;

            if (request.Quantity > item.Available - minimum)
                throw new RpcException(new Status(
                    StatusCode.FailedPrecondition, "Insufficient inventory."));

            item.Available -= request.Quantity;

            _store.Reservations.Add(
                request.TransactionId,
                (item.ResourceId, request.Quantity));

            return Task.FromResult(Reply(item));
        }
    }
public override Task<AvailabilityReply> Adjust(
    ChangeRequest request, ServerCallContext context)
{
    lock (_store.SyncRoot)
    {
        if (request.Quantity <= 0)
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Quantity must be positive."));

        if (!_store.Reservations.TryGetValue(
            request.TransactionId, out var reservation) ||
            reservation.ResourceId != request.ResourceId)
            throw new RpcException(new Status(
                StatusCode.NotFound, "Reservation not found."));

        var item = FindItem(request.ResourceId);
        int difference = request.Quantity - reservation.Quantity;
        int minimum = item.ResourceId == "4221-R1" ? 2 : 0;

        if (difference > item.Available - minimum)
            throw new RpcException(new Status(
                StatusCode.FailedPrecondition, "Insufficient inventory."));

        item.Available -= difference;

        _store.Reservations[request.TransactionId] =
            (item.ResourceId, request.Quantity);

        return Task.FromResult(Reply(item));
    }
}

public override Task<AvailabilityReply> Release(
    ChangeRequest request, ServerCallContext context)
{
    lock (_store.SyncRoot)
    {
        if (!_store.Reservations.TryGetValue(
            request.TransactionId, out var reservation) ||
            reservation.ResourceId != request.ResourceId)
            throw new RpcException(new Status(
                StatusCode.NotFound, "Reservation not found."));

        var item = FindItem(reservation.ResourceId);

        item.Available += reservation.Quantity;
        _store.Reservations.Remove(request.TransactionId);

        return Task.FromResult(Reply(item));
    }
}}