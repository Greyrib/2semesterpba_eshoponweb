using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.AMQP.Client;
using RabbitMQ.AMQP.Client.Impl;

namespace Microsoft.eShopWeb.ApplicationCore.InventoryMessaging;

/// <summary>
/// Sender side of InventoryManagementMicroservice's GetStock request/reply query.
/// Used by CatalogViewModelService when FeatureToggleOptions.UseInventoryMicroservice is on.
/// Same lazy-connect/retry shape as BasketRpcClient - see its class comment for why.
/// </summary>
public class InventoryRpcClient : IAsyncDisposable
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly MessagingOptions _opt;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IEnvironment? _environment;
    private IConnection? _connection;
    private IRequester? _requester;

    public InventoryRpcClient(IOptions<MessagingOptions> opt) => _opt = opt.Value;

    private async Task<IRequester> GetRequesterAsync()
    {
        if (_requester != null) return _requester;
        await _lock.WaitAsync();
        try
        {
            if (_requester != null) return _requester;

            var settings = ConnectionSettingsBuilder.Create()
                .Host(_opt.Host).Port(_opt.Port)
                .User(_opt.User).Password(_opt.Password)
                .ContainerId(InventoryMessagingConstants.ContainerId)
                .Build();

            _environment = AmqpEnvironment.Create(settings);
            _connection = await InventoryBrokerRetry.ConnectAsync(_environment);

            await _connection.Management()
                .Queue(InventoryMessagingConstants.QueriesQueue)
                .Type(QueueType.QUORUM)
                .DeclareAsync();

            _requester = await _connection.RequesterBuilder()
                .RequestAddress()
                .Queue(InventoryMessagingConstants.QueriesQueue)
                .Requester()
                .BuildAsync();
            return _requester;
        }
        finally { _lock.Release(); }
    }

    public async Task<List<StockDto>> GetStockAsync(List<int> catalogItemIds, TimeSpan? timeout = null)
    {
        var requester = await GetRequesterAsync();

        var request = new AmqpMessage(JsonSerializer.SerializeToUtf8Bytes(new GetStockQuery(catalogItemIds))).Subject("GetStock");

        using var cts = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(5));
        IMessage reply;
        try
        {
            reply = await requester.PublishAsync(request, cts.Token);
        }
        catch
        {
            throw new TimeoutException("No reply for 'GetStock'. Is the Inventory microservice running?");
        }

        var body = (byte[])reply.Body();

        if (reply.Subject() == "error")
            throw new Exception($"Inventory microservice error: {JsonSerializer.Deserialize<string>(body, Json)}");

        return JsonSerializer.Deserialize<List<StockDto>>(body, Json) ?? new();
    }

    public async ValueTask DisposeAsync()
    {
        if (_requester is not null) await _requester.CloseAsync();
        if (_connection is not null) await _connection.CloseAsync();
        if (_environment is not null) await _environment.CloseAsync();
    }
}
