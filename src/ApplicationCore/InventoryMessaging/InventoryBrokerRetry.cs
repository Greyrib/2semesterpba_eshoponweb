using System;
using System.Threading.Tasks;
using RabbitMQ.AMQP.Client;

namespace Microsoft.eShopWeb.ApplicationCore.InventoryMessaging;

/// <summary>
/// Same reasoning as BasketMessaging.BasketBrokerRetry: InventoryQueue/InventoryRpcClient
/// connect eagerly on first use but outside app startup, same retry shape for consistency
/// with the rest of this demo's RabbitMQ.AMQP.Client-based senders.
/// </summary>
internal static class InventoryBrokerRetry
{
    public static async Task<IConnection> ConnectAsync(IEnvironment environment, int maxAttempts = 10, int delayMs = 2000)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await environment.CreateConnectionAsync();
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                Console.Error.WriteLine($"[InventoryMessaging] Connection attempt {attempt}/{maxAttempts} to RabbitMQ failed ({ex.Message}), retrying in {delayMs}ms...");
                await Task.Delay(delayMs);
            }
        }
    }
}
