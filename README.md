# OrderSystem — Service Bus Learning Project

A small .NET 8 solution to learn Azure Service Bus end-to-end using the local emulator.

## Layout
```
OrderSystem.slnx
├── src/
│   ├── OrderSystem.Contracts/        Shared message DTOs + topology constants
│   ├── OrderSystem.Api/              ASP.NET minimal API → drops orders on `orders` queue (Swagger UI)
│   ├── OrderSystem.Validator/        ✅ IMPLEMENTED — receives `orders`, validates, publishes to `payments` topic (with transaction)
│   ├── OrderSystem.PaymentProcessor/ TODO — subscribes to `payments/payment-processor`, sends to `fulfillment` queue
│   ├── OrderSystem.FraudChecker/     TODO — subscribes to `payments/fraud-checker` (filter: Amount > 1000)
│   ├── OrderSystem.Fulfillment/      TODO — receives `fulfillment`, sends `notifications`
│   ├── OrderSystem.Notifications/    TODO — receives `notifications`, "sends" emails (just logs)
│   └── OrderSystem.DlqInspector/     TODO — read DLQ, log, optionally resubmit
├── docker-compose.yml                Service Bus emulator + SQL Edge
└── emulator-config.json              Queues, topics, subscriptions, filters
```

## Topology (created by emulator on startup)
- **Queue** `orders` — duplicate detection ON (10 min window), max delivery 5
- **Topic** `payments` with subscriptions:
  - `payment-processor` — all messages
  - `fraud-checker` — SQL filter `Amount > 1000`
  - `analytics` — all messages
- **Queue** `fulfillment` — max delivery 5
- **Queue** `notifications` — max delivery 5

## Run the emulator
```powershell
cd D:\Learning\ServiceBusOrderSystem
docker compose up -d
```
First start downloads ~1 GB. Wait ~30 s for SQL Edge + emulator to be healthy.

The connection string is already in each `appsettings.json`:
```
Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;
```
(`UseDevelopmentEmulator=true` makes the SDK ignore TLS and use port 5672.)

## Run the apps
Open one terminal per project:
```powershell
dotnet run --project src\OrderSystem.Api
dotnet run --project src\OrderSystem.Validator
```
Browse to https://localhost:7xxx/swagger and POST a sample order:
```json
{ "customerId": "alice", "productSku": "SKU-1", "quantity": 2, "amount": 49.99 }
```
Watch the validator log `Order {Id} validated and published to payments topic`.

## Learning roadmap (build your own)

### Day 1 — Basics ✅ (done by scaffold)
- Send from API, receive in Validator. Try `Abandon` instead of `Complete` and watch redelivery.

### Day 2 — Topics & filters
- Implement `PaymentProcessor` and `FraudChecker`. Send a $50 order and a $5000 order — only the high-value one hits FraudChecker.

### Day 3 — Reliability (transactions)
- Already wired in Validator. Force a crash between `SendMessageAsync` and `tx.Complete()` and confirm no duplicate appears in `payments`.

### Day 4 — Dead-letter handling
- Throw an exception in PaymentProcessor → message redelivered 5× → moves to DLQ.
- Build `DlqInspector` to list and resubmit DLQ messages (use a transaction so resubmit is atomic).

### Day 5 — Sessions, scheduled, dedupe
- Set `RequiresSession=true` on `notifications`. Use `SessionId = customerId` so per-customer ordering is FIFO.
- Schedule a "shipping reminder" 30 s in the future via `ScheduleMessageAsync`.
- Send the same order twice with the same `MessageId` within 10 min — the second is dropped.

## Useful tools
- **VS Code extension**: "Azure Service Bus" — browse queues/topics/DLQ on the emulator
- **Service Bus Explorer**: standalone Windows app
- Increase log verbosity: set `Azure.Messaging.ServiceBus` to `Information` in appsettings
