using System.Text.Json;

namespace InventoryService.Models;

public class InventoryStore
{
    public List<InventoryItem> Items { get; }

    public object SyncRoot { get; } = new();

    public Dictionary<string, (string ResourceId, int Quantity)>
        Reservations { get; } = new();

    public InventoryStore(string configPath)
    {
        var json = File.ReadAllText(configPath);

        var config = JsonSerializer.Deserialize<AssignmentConfig>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        Items = config!.Resources.Select(r => new InventoryItem
        {
            ResourceId = r.Id,
            Capacity = r.Capacity,
            Available = r.Capacity
        }).ToList();
    }
}

public class AssignmentConfig
{
    public List<ResourceConfig> Resources { get; set; } = new();
}

public class ResourceConfig
{
    public string Id { get; set; } = "";
    public int Capacity { get; set; }
}