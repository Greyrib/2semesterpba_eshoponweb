using System.Text.Json;
using InventoryManagementMicroservice.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.AMQP.Client;
using RabbitMQ.AMQP.Client.Impl;

namespace InventoryManagementMicroservice.RabbitMQ;

/// <summary>
/// Receiver side. One fire-and-forget command queue (DecrementStock) and one request/reply
/// queries queue (GetStock, dispatched on Subject) - same split rationale as
/// BasketMessageWorker, just with only one command type so there's no exchange here.
/// </summary>
public class InventoryMessageWorker : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly IServiceScopeFactory _scopes;
    private readonly InventoryBrokerOptions _opt;

    public InventoryMessageWorker(IServiceScopeFactory scopes, IOptions<InventoryBrokerOptions> opt)
    {
        _scopes = scopes;
        _opt = opt.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = ConnectionSettingsBuilder.Create()
            .Host(_opt.Host).Port(_opt.Port)
            .User(_opt.User).Password(_opt.Password)
            .ContainerId(InventoryMessagingConstants.ContainerId)
            .Build();

        var environment = AmqpEnvironment.Create(settings);
        var connection = await InventoryBrokerRetry.ConnectAsync(environment);
        var management = connection.Management();

        await management.Queue(InventoryMessagingConstants.DecrementStockQueue).Type(QueueType.QUORUM).DeclareAsync();
        await management.Queue(InventoryMessagingConstants.QueriesQueue).Type(QueueType.QUORUM).DeclareAsync();

        var decrementConsumer = await connection.ConsumerBuilder()
            .Queue(InventoryMessagingConstants.DecrementStockQueue)
            .InitialCredits(1)
            .MessageHandler(HandleDecrementStockAsync)
            .BuildAndStartAsync();

        var responder = await connection.ResponderBuilder()
            .RequestQueue(InventoryMessagingConstants.QueriesQueue)
            .Handler(async (ctx, request) =>
            {
                var (status, result) = await RunQueryAsync(request);
                return ctx.Message(JsonSerializer.SerializeToUtf8Bytes(result)).Subject(status);
            })
            .BuildAsync();

        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { }

        await decrementConsumer.CloseAsync();
        await responder.CloseAsync();
        await connection.CloseAsync();
        await environment.CloseAsync();
    }

    private async Task HandleDecrementStockAsync(IContext ctx, IMessage msg)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
            var command = JsonSerializer.Deserialize<DecrementStockCommand>((byte[])msg.Body(), Json)!;

            var item = await repo.GetByCatalogItemIdAsync(command.CatalogItemId);
            if (item is not null)
            {
                item.Decrement(command.Quantity);
                await repo.SaveChangesAsync();
            }
            ctx.Accept();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"{ex}, Failed handling DecrementStock");
            ctx.Discard();
        }
    }

    private async Task<(string Status, object? Result)> RunQueryAsync(IMessage request)
    {
        try
        {
            var body = (byte[])request.Body();
            using var scope = _scopes.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();

            switch (request.Subject())
            {
                case "GetStock":
                    var query = JsonSerializer.Deserialize<GetStockQuery>(body, Json)!;
                    var items = await repo.GetByCatalogItemIdsAsync(query.CatalogItemIds);
                    var byId = items.ToDictionary(i => i.CatalogItemId, i => i.Quantity);
                    var result = query.CatalogItemIds.Select(id => new StockDto(id, byId.GetValueOrDefault(id))).ToList();
                    return ("ok", result);

                default:
                    return ("error", $"Unknown query {request.Subject()}");
            }
        }
        catch (Exception ex)
        {
            return ("error", ex.Message);
        }
    }
}
