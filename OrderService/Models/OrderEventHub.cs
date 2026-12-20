using System.Collections.Concurrent;
using System.Threading.Channels;

namespace OrderService.Models;

public class OrderEventHub
{
    private readonly ConcurrentDictionary<
        Guid, (string ResourceId, Channel<OrderEvent> Channel)>
        _subscribers = new();

    public (Guid Id, ChannelReader<OrderEvent> Reader) Subscribe(
        string resourceId)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<OrderEvent>();

        _subscribers[id] = (resourceId, channel);

        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        if (_subscribers.TryRemove(id, out var subscriber))
        {
            subscriber.Channel.Writer.TryComplete();
        }
    }

    public void Publish(OrderEvent orderEvent)
    {
        foreach (var subscriber in _subscribers.Values)
        {
            if (subscriber.ResourceId == orderEvent.ResourceId)
            {
                subscriber.Channel.Writer.TryWrite(orderEvent);
            }
        }
    }
}