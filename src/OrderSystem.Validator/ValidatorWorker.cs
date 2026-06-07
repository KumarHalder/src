using System.Text.Json;
using System.Transactions;
using Azure.Messaging.ServiceBus;
using OrderSystem.Contracts;

namespace OrderSystem.Validator;

public class ValidatorWorker : BackgroundService
{
    private readonly ILogger<ValidatorWorker> _log;
    private readonly ServiceBusClient _client;
    private ServiceBusProcessor? _processor;
    private ServiceBusSender? _paymentsSender;

    public ValidatorWorker(ILogger<ValidatorWorker> log, ServiceBusClient client)
    {
        _log = log;
        _client = client;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _paymentsSender = _client.CreateSender(Topology.PaymentsTopic);

        _processor = _client.CreateProcessor(Topology.OrdersQueue, new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 4,
            AutoCompleteMessages = false,
        });

        _processor.ProcessMessageAsync += OnMessageAsync;
        _processor.ProcessErrorAsync += args =>
        {
            _log.LogError(args.Exception, "Service Bus error in {Source}", args.ErrorSource);
            return Task.CompletedTask;
        };

        await _processor.StartProcessingAsync(stoppingToken);
        _log.LogInformation("Validator started. Waiting for orders...");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task OnMessageAsync(ProcessMessageEventArgs args)
    {
        var order = JsonSerializer.Deserialize<OrderPlaced>(args.Message.Body)!;
        _log.LogInformation("Validating order {OrderId} (customer {Customer}, ${Amount})",
            order.OrderId, order.CustomerId, order.Amount);

        // Simple validation rule
        if (order.Quantity <= 0 || order.Amount <= 0)
        {
            await args.DeadLetterMessageAsync(args.Message,
                deadLetterReason: "InvalidOrder",
                deadLetterErrorDescription: "Quantity or amount must be positive");
            return;
        }

        var validated = new OrderValidated(order.OrderId, order.CustomerId, order.Amount);
        var outgoing = new ServiceBusMessage(JsonSerializer.SerializeToUtf8Bytes(validated))
        {
            ContentType = "application/json",
            Subject = nameof(OrderValidated),
            MessageId = order.OrderId.ToString(),
            ApplicationProperties = { ["Amount"] = (double)order.Amount }
        };

        // Atomic: complete incoming + publish derived event in one transaction
        using var tx = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        await _paymentsSender!.SendMessageAsync(outgoing);
        await args.CompleteMessageAsync(args.Message);
        tx.Complete();

        _log.LogInformation("Order {OrderId} validated and published to payments topic", order.OrderId);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null) await _processor.StopProcessingAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
