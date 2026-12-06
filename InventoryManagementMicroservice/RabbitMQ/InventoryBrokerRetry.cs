using RabbitMQ.AMQP.Client;

namespace InventoryManagementMicroservice.RabbitMQ;

/// <summary>
/// Same reasoning as BasketMicroservice.RabbitMQ.BasketBrokerRetry: this worker connects
/// eagerly at host startup, so it needs its own retry to ride out RabbitMQ's startup window
/// in Docker instead of racing it. Duplicated per project on purpose - this project stays
/// standalone (see InventoryBrokerOptions).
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
                Console.Error.WriteLine($"[InventoryManagementMicroservice] Connection attempt {attempt}/{maxAttempts} to RabbitMQ failed ({ex.Message}), retrying in {delayMs}ms...");
                await Task.Delay(delayMs);
            }
        }
    }
}
