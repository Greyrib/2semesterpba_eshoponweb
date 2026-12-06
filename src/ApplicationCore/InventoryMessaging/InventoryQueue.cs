using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.AMQP.Client;
using RabbitMQ.AMQP.Client.Impl;

namespace Microsoft.eShopWeb.ApplicationCore.InventoryMessaging;

/// <summary>
/// Sender side of InventoryManagementMicroservice's fire-and-forget DecrementStock command.
/// Used by OrderService when FeatureToggleOptions.UseInventoryMicroservice is on.
/// Reuses Messaging.MessagingOptions ("Messaging:Host" etc.), same broker as the generic
/// Messaging library and BasketQueue/BasketRpcClient - already pointed at "rabbitmq" in Docker.
///
/// Connects lazily on first SendAsync, same as BasketQueue/Messaging.RabbitMqConnection -
/// not eagerly at app startup, so booting the app never attempts a RabbitMQ connection
/// unless the toggle is actually on and a decrement is actually sent.
/// </summary>
public class InventoryQueue : IAsyncDisposable
{
    private readonly MessagingOptions _opt;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IEnvironment? _environment;
    private IConnection? _connection;
    private IPublisher? _publisher;

    public InventoryQueue(IOptions<MessagingOptions> opt) => _opt = opt.Value;

    private async Task<IPublisher> GetPublisherAsync()
    {
        if (_publisher != null) return _publisher;
        await _lock.WaitAsync();
        try
        {
            if (_publisher != null) return _publisher;

            var settings = ConnectionSettingsBuilder.Create()
                .Host(_opt.Host).Port(_opt.Port)
                .User(_opt.User).Password(_opt.Password)
                .ContainerId(InventoryMessagingConstants.ContainerId)
                .Build();

            _environment = AmqpEnvironment.Create(settings);
            _connection = await InventoryBrokerRetry.ConnectAsync(_environment);

            await _connection.Management()
                .Queue(InventoryMessagingConstants.DecrementStockQueue)
                .Type(QueueType.QUORUM)
                .DeclareAsync();

            _publisher = await _connection.PublisherBuilder()
                .Queue(InventoryMessagingConstants.DecrementStockQueue)
                .BuildAsync();
            return _publisher;
        }
        finally { _lock.Release(); }
    }

    public async Task DecrementStockAsync(int catalogItemId, int quantity)
    {
        var publisher = await GetPublisherAsync();

        var body = JsonSerializer.SerializeToUtf8Bytes(new DecrementStockCommand(catalogItemId, quantity));
        var message = new AmqpMessage(body).Subject("DecrementStock");

        var result = await publisher.PublishAsync(message);
        switch (result.Outcome.State)
        {
            case OutcomeState.Accepted:
                break;
            case OutcomeState.Released:
                Console.Error.WriteLine($"Released message: {result.Message.BodyAsString()}");
                break;
            case OutcomeState.Rejected:
                Console.Error.WriteLine($"Message rejected with error: {result.Outcome.Error}");
                break;
            default:
                Console.Error.WriteLine($"Unexpected publish outcome: {result.Outcome.State}");
                break;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_publisher is not null) await _publisher.CloseAsync();
        if (_connection is not null) await _connection.CloseAsync();
        if (_environment is not null) await _environment.CloseAsync();
    }
}
