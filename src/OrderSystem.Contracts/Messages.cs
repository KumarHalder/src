namespace OrderSystem.Contracts;

public record OrderPlaced(
    Guid OrderId,
    string CustomerId,
    string ProductSku,
    int Quantity,
    decimal Amount,
    DateTimeOffset PlacedAt);

public record OrderValidated(
    Guid OrderId,
    string CustomerId,
    decimal Amount);

public record PaymentProcessed(
    Guid OrderId,
    string CustomerId,
    decimal Amount,
    bool Success);

public record FulfillmentRequested(
    Guid OrderId,
    string CustomerId,
    string ProductSku,
    int Quantity);

public record EmailNotification(
    Guid OrderId,
    string CustomerId,
    string Subject,
    string Body);

public static class Topology
{
    public const string OrdersQueue = "orders";
    public const string PaymentsTopic = "payments";
    public const string PaymentProcessorSub = "payment-processor";
    public const string FraudCheckerSub = "fraud-checker";
    public const string AnalyticsSub = "analytics";
    public const string FulfillmentQueue = "fulfillment";
    public const string NotificationsQueue = "notifications";
}
