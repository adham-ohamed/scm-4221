namespace OrderService.Models;

public record OrderEvent(
    string TransactionId,
    string ResourceId,
    string EventType,
    int RemainingCapacity
);