namespace InventoryManagementMicroservice.RabbitMQ;

internal static class InventoryMessagingConstants
{
    // Single source of truth for queue names/container id. Broker host/port/credentials
    // come from InventoryBrokerOptions (config section "Messaging") instead, so this doesn't
    // hardcode "localhost" - same convention as BasketMicroservice.
    public const string ContainerId = "inventoryManagementMicroservice";

    // One command type only (DecrementStock), so it goes straight to its own queue -
    // no exchange/routing-key split needed (that only pays off with multiple command types,
    // see BasketMicroservice's exchange for an example of that).
    public const string DecrementStockQueue = "inventory-decrement-queue";

    // Queries (request/reply): one shared queue, dispatched by Subject.
    public const string QueriesQueue = "inventory-queries";
}
