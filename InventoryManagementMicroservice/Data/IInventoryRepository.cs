using InventoryManagementMicroservice.Entities;

namespace InventoryManagementMicroservice.Data;

public interface IInventoryRepository
{
    Task<InventoryItem?> GetByCatalogItemIdAsync(int catalogItemId, CancellationToken ct = default);
    Task<List<InventoryItem>> GetByCatalogItemIdsAsync(IEnumerable<int> catalogItemIds, CancellationToken ct = default);
    Task AddAsync(InventoryItem item, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
