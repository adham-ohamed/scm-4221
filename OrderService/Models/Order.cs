namespace OrderService.Models;

public class Order
{
    public string Id { get; set; } = "";
    public string ResourceId { get; set; } = "";
    public int Quantity { get; set; }
}

public class OrderRequest
{
    public string ResourceId { get; set; } = "";
    public int Quantity { get; set; }
}