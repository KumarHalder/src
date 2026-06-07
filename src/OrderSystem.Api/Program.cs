using Azure.Messaging.ServiceBus;
using OrderSystem.Contracts;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("ServiceBus")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:ServiceBus");

builder.Services.AddSingleton(_ => new ServiceBusClient(connectionString));
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<ServiceBusClient>().CreateSender(Topology.OrdersQueue));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapPost("/orders", async (PlaceOrderRequest req, ServiceBusSender sender) =>
{
    var order = new OrderPlaced(
        OrderId: Guid.NewGuid(),
        CustomerId: req.CustomerId,
        ProductSku: req.ProductSku,
        Quantity: req.Quantity,
        Amount: req.Amount,
        PlacedAt: DateTimeOffset.UtcNow);

    var msg = new ServiceBusMessage(JsonSerializer.SerializeToUtf8Bytes(order))
    {
        ContentType = "application/json",
        Subject = nameof(OrderPlaced),
        MessageId = order.OrderId.ToString(),       // for duplicate detection
        SessionId = order.CustomerId,               // for FIFO per customer
    };

    await sender.SendMessageAsync(msg);
    return Results.Accepted($"/orders/{order.OrderId}", order);
})
.WithName("PlaceOrder")
.WithOpenApi();

app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();

record PlaceOrderRequest(string CustomerId, string ProductSku, int Quantity, decimal Amount);
