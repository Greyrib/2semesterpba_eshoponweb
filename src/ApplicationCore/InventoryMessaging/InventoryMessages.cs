using System.Collections.Generic;

namespace Microsoft.eShopWeb.ApplicationCore.InventoryMessaging;

// Command (fire-and-forget, sent to InventoryMessagingConstants.DecrementStockQueue)
internal record DecrementStockCommand(int CatalogItemId, int Quantity);

// Query (request/reply, sent to InventoryMessagingConstants.QueriesQueue). Public (unlike
// BasketMessaging's internal records) because CatalogViewModelService in Web calls
// InventoryRpcClient directly to show stock - same convention as RemoteCatalogItemDto.
public record GetStockQuery(List<int> CatalogItemIds);

// Shared reply shape
public record StockDto(int CatalogItemId, int Quantity);
