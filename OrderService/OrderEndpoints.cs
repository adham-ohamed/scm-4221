using Grpc.Core;
using OrderService.Clients;
using OrderService.Models;

namespace OrderService;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        app.MapPost("/orders", async (
            OrderRequest request,
            OrderStore store,
            InventoryClient inventory,
            OrderEventHub hub) =>
        {
            if (string.IsNullOrWhiteSpace(request.ResourceId)
                || request.Quantity <= 0)
                return Results.BadRequest("Invalid order.");

            await store.SyncRoot.WaitAsync();

            try
            {
                var order = new Order
                {
                    Id = Guid.NewGuid().ToString(),
                    ResourceId = request.ResourceId,
                    Quantity = request.Quantity
                };

                var result = await inventory.ReserveAsync(
                    order.ResourceId, order.Quantity, order.Id);

                store.Orders.Add(order.Id, order);

                hub.Publish(new OrderEvent(
                    order.Id,
                    order.ResourceId,
                    "created",
                    result.Available));

                return Results.Created($"/orders/{order.Id}", order);
            }
            catch (RpcException ex)
            {
                Console.WriteLine(
                    $"Inventory error: {ex.StatusCode} - {ex.Status.Detail}");

                return Results.Problem(
                    statusCode: ex.StatusCode == StatusCode.NotFound
                        ? 404
                        : ex.StatusCode == StatusCode.FailedPrecondition
                            ? 409 : 503);
            }
            finally
            {
                store.SyncRoot.Release();
            }
        });

        app.MapGet("/orders/{id}", async (
            string id, OrderStore store) =>
        {
            await store.SyncRoot.WaitAsync();

            try
            {
                return store.Orders.TryGetValue(id, out var order)
                    ? Results.Ok(order)
                    : Results.NotFound();
            }
            finally
            {
                store.SyncRoot.Release();
            }
        });

        app.MapPut("/orders/{id}", async (
            string id,
            OrderRequest request,
            OrderStore store,
            InventoryClient inventory,
            OrderEventHub hub) =>
        {
            if (request.Quantity <= 0)
                return Results.BadRequest("Quantity must be positive.");

            await store.SyncRoot.WaitAsync();

            try
            {
                if (!store.Orders.TryGetValue(id, out var order))
                    return Results.NotFound();

                if (request.ResourceId != order.ResourceId)
                    return Results.BadRequest(
                        "Resource ID must match the original order.");

                var result = await inventory.AdjustAsync(
                    order.ResourceId, request.Quantity, order.Id);

                order.Quantity = request.Quantity;

                hub.Publish(new OrderEvent(
                    order.Id,
                    order.ResourceId,
                    "updated",
                    result.Available));

                return Results.Ok(order);
            }
            catch (RpcException ex)
            {
                Console.WriteLine(
                    $"Inventory error: {ex.StatusCode} - {ex.Status.Detail}");

                return Results.Problem(
                    statusCode: ex.StatusCode == StatusCode.NotFound
                        ? 404
                        : ex.StatusCode == StatusCode.FailedPrecondition
                            ? 409 : 503);
            }
            finally
            {
                store.SyncRoot.Release();
            }
        });

        app.MapDelete("/orders/{id}", async (
            string id,
            OrderStore store,
            InventoryClient inventory,
            OrderEventHub hub) =>
        {
            await store.SyncRoot.WaitAsync();

            try
            {
                if (!store.Orders.TryGetValue(id, out var order))
                    return Results.NotFound();

                var result = await inventory.ReleaseAsync(
                    order.ResourceId, order.Id);

                store.Orders.Remove(id);

                hub.Publish(new OrderEvent(
                    order.Id,
                    order.ResourceId,
                    "cancelled",
                    result.Available));

                return Results.NoContent();
            }
            catch (RpcException ex)
            {
                Console.WriteLine(
                    $"Inventory error: {ex.StatusCode} - {ex.Status.Detail}");

                return Results.Problem(
                    statusCode: ex.StatusCode == StatusCode.NotFound
                        ? 404 : 503);
            }
            finally
            {
                store.SyncRoot.Release();
            }
        });
    }
}