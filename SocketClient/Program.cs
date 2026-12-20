using System.Net.WebSockets;
using System.Text;

using var socket = new ClientWebSocket();

await socket.ConnectAsync(
    new Uri("ws://localhost:5101/ws"),
    CancellationToken.None);

var subscription = Encoding.UTF8.GetBytes(
    """{"resourceId":"4221-R1"}""");

await socket.SendAsync(
    new ArraySegment<byte>(subscription),
    WebSocketMessageType.Text,
    true,
    CancellationToken.None);

Console.WriteLine("Subscribed. Waiting for events...");

var buffer = new byte[4096];

while (socket.State == WebSocketState.Open)
{
    var result = await socket.ReceiveAsync(
        new ArraySegment<byte>(buffer),
        CancellationToken.None);

    if (result.MessageType == WebSocketMessageType.Close)
        break;

    Console.WriteLine(
        Encoding.UTF8.GetString(buffer, 0, result.Count));
}
