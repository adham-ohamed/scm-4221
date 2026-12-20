using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using OrderService;
using OrderService.Clients;
using OrderService.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<OrderStore>();
builder.Services.AddSingleton<OrderEventHub>();

builder.Services.AddSingleton(new InventoryClient(
    builder.Configuration["InventoryAddress"]
    ?? "http://localhost:5102"));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior,
    UseRequestHeadersForMetadataAddressBehavior>();
builder.Services.AddTransient<AvailabilitySoap>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapOrders();
app.MapOrderSocket();

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<AvailabilitySoap>();

    serviceBuilder.AddServiceEndpoint<
        AvailabilitySoap, IAvailabilitySoap>(
        new BasicHttpBinding(),
        "/Availability.svc");
});

var metadata = app.Services
    .GetRequiredService<ServiceMetadataBehavior>();

metadata.HttpGetEnabled = true;

app.MapGet("/", () => "Order service is running.");

app.Run();