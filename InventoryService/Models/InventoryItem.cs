namespace InventoryService.Models;

public class InventoryItem
{
    public string ResourceId { get; set; } = "";
    public int Capacity { get; set; }
    public int Available { get; set; }
}