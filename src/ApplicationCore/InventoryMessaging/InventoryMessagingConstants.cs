namespace Microsoft.eShopWeb.ApplicationCore.InventoryMessaging;

/// <summary>
/// Must match InventoryManagementMicroservice.RabbitMQ.InventoryMessagingConstants exactly -
/// sender (here) and receiver (InventoryManagementMicroservice) are two separate projects
/// that agree on this wire contract by convention, not by a shared assembly.
/// </summary>
internal static class InventoryMessagingConstants
{
    public const string ContainerId = "inventoryManagementMicroservice.client";

    public const string DecrementStockQueue = "inventory-decrement-queue";
    public const string QueriesQueue = "inventory-queries";
}
