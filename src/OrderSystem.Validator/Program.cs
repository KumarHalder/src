using Azure.Messaging.ServiceBus;
using OrderSystem.Contracts;
using OrderSystem.Validator;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ServiceBus")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:ServiceBus");

builder.Services.AddSingleton(_ => new ServiceBusClient(
    connectionString,
    new ServiceBusClientOptions { EnableCrossEntityTransactions = true }));

builder.Services.AddHostedService<ValidatorWorker>();

var host = builder.Build();
host.Run();
