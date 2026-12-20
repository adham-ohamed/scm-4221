using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using OrderService.Models;

namespace OrderService;

public static class OrderSocket
{
    public static void MapOrderSocket(this WebApplication app)
    {
        app.UseWebSockets();

        app.Map("/ws", async (
            HttpContext context, OrderEventHub hub) =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                return;
            }

            using var socket =
                await context.WebSockets.AcceptWebSocketAsync();

            Guid subscriptionId = Guid.Empty;

            try
            {
                var buffer = new byte[4096];

                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    context.RequestAborted);

                if (result.MessageType != WebSocketMessageType.Text
                    || !result.EndOfMessage)
                    return;

                var json = Encoding.UTF8.GetString(
                    buffer, 0, result.Count);

                using var document = JsonDocument.Parse(json);

                if (!document.RootElement.TryGetProperty(
                    "resourceId", out var property))
                    return;

                var resourceId = property.GetString();

                if (resourceId != "4221-R1" &&
                    resourceId != "4221-R2" &&
                    resourceId != "4221-R3")
                {
                    var error = Encoding.UTF8.GetBytes(
                        "{\"type\":\"error\",\"message\":\"Invalid resource\"}");

                    await socket.SendAsync(
                        new ArraySegment<byte>(error),
                        WebSocketMessageType.Text, true,
                        context.RequestAborted);

                    return;
                }

                var subscription = hub.Subscribe(resourceId);
                subscriptionId = subscription.Id;

                var ack = Encoding.UTF8.GetBytes(
                    JsonSerializer.Serialize(new
                    {
                        type = "subscribed",
                        resourceId
                    }));

                await socket.SendAsync(
                    new ArraySegment<byte>(ack),
                    WebSocketMessageType.Text, true,
                    context.RequestAborted);

                await foreach (var item in subscription.Reader
                    .ReadAllAsync(context.RequestAborted))
                {
                    var bytes = JsonSerializer.SerializeToUtf8Bytes(
                        item, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                        });

                    await socket.SendAsync(
                        new ArraySegment<byte>(bytes),
                        WebSocketMessageType.Text, true,
                        context.RequestAborted);
                }
            }
            catch (JsonException)
            {
                // The subscription message was not valid JSON.
            }
            catch (OperationCanceledException)
            {
                // The connection ended.
            }
            catch (WebSocketException)
            {
                // The connection was interrupted.
            }
            finally
            {
                if (subscriptionId != Guid.Empty)
                    hub.Unsubscribe(subscriptionId);
            }
        });
    }
}