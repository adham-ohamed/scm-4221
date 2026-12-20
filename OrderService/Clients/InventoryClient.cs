using Grpc.Net.Client;

namespace OrderService.Clients;

public class InventoryClient
{
    private readonly InventoryService.Inventory.InventoryClient _client;

    public InventoryClient(string address)
    {
        var channel = GrpcChannel.ForAddress(address);
        _client = new InventoryService.Inventory.InventoryClient(channel);
    }

    public Task<InventoryService.AvailabilityReply> GetAvailabilityAsync(
        string resourceId)
    {
        return _client.GetAvailabilityAsync(
            new InventoryService.AvailabilityRequest
            {
                ResourceId = resourceId
            }).ResponseAsync;
    }

    public Task<InventoryService.AvailabilityReply> ReserveAsync(
        string resourceId, int quantity, string transactionId)
    {
        return _client.ReserveAsync(
            new InventoryService.ChangeRequest
            {
                ResourceId = resourceId,
                Quantity = quantity,
                TransactionId = transactionId
            }).ResponseAsync;
    }

    public Task<InventoryService.AvailabilityReply> AdjustAsync(
        string resourceId, int quantity, string transactionId)
    {
        return _client.AdjustAsync(
            new InventoryService.ChangeRequest
            {
                ResourceId = resourceId,
                Quantity = quantity,
                TransactionId = transactionId
            }).ResponseAsync;
    }

    public Task<InventoryService.AvailabilityReply> ReleaseAsync(
        string resourceId, string transactionId)
    {
        return _client.ReleaseAsync(
            new InventoryService.ChangeRequest
            {
                ResourceId = resourceId,
                TransactionId = transactionId
            }).ResponseAsync;
    }
}