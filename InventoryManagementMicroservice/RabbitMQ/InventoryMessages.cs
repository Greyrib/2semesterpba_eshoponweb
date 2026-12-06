namespace InventoryManagementMicroservice.RabbitMQ;

// Command (fire-and-forget, sent to InventoryMessagingConstants.DecrementStockQueue)
public record DecrementStockCommand(int CatalogItemId, int Quantity);

// Query (request/reply, sent to InventoryMessagingConstants.QueriesQueue)
public record GetStockQuery(List<int> CatalogItemIds);

// Shared reply shape
public record StockDto(int CatalogItemId, int Quantity);
