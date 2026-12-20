namespace OrderService.Models;

public class OrderStore
{
    public Dictionary<string, Order> Orders { get; } = new();

    public SemaphoreSlim SyncRoot { get; } = new(1, 1);
}