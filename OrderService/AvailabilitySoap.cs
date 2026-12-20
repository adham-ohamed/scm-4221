using CoreWCF;
using Grpc.Core;
using OrderService.Clients;

namespace OrderService;

[ServiceContract]
public interface IAvailabilitySoap
{
    [OperationContract]
    Task<int> GetAvailableUnitsAsync(string resourceId);
}

public class AvailabilitySoap : IAvailabilitySoap
{
    private readonly InventoryClient _inventory;

    public AvailabilitySoap(InventoryClient inventory)
    {
        _inventory = inventory;
    }

    public async Task<int> GetAvailableUnitsAsync(string resourceId)
    {
        try
        {
            var result = await _inventory.GetAvailabilityAsync(resourceId);
            return result.Available;
        }
        catch (RpcException ex)
            when (ex.StatusCode == StatusCode.NotFound)
        {
            throw new FaultException("Resource not found.");
        }
    }
}