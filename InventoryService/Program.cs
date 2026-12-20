using InventoryService.Models;
using InventoryService.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

bool inContainer = Environment.GetEnvironmentVariable(
    "DOTNET_RUNNING_IN_CONTAINER") == "true";

builder.WebHost.ConfigureKestrel(options =>
{
    if (inContainer)
    {
        options.ListenAnyIP(5102, listen =>
        {
            listen.Protocols = HttpProtocols.Http2;
        });
    }
    else
    {
        options.ListenLocalhost(5102, listen =>
        {
            listen.Protocols = HttpProtocols.Http2;
        });
    }
});

builder.Services.AddGrpc();

var configPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath,
        "..", "assignment-config.json"));

var inventoryStore = new InventoryStore(configPath);
builder.Services.AddSingleton(inventoryStore);

var app = builder.Build();

app.MapGrpcService<InventoryServiceImpl>();

app.Run();