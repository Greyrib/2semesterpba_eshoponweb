using InventoryManagementMicroservice.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementMicroservice.Data;

public class EfInventoryRepository : IInventoryRepository
{
    private readonly InventoryContext _db;

    public EfInventoryRepository(InventoryContext db) => _db = db;

    public Task<InventoryItem?> GetByCatalogItemIdAsync(int catalogItemId, CancellationToken ct = default) =>
        _db.InventoryItems.FirstOrDefaultAsync(i => i.CatalogItemId == catalogItemId, ct);

    public async Task<List<InventoryItem>> GetByCatalogItemIdsAsync(IEnumerable<int> catalogItemIds, CancellationToken ct = default) =>
        await _db.InventoryItems.Where(i => catalogItemIds.Contains(i.CatalogItemId)).ToListAsync(ct);

    public async Task AddAsync(InventoryItem item, CancellationToken ct = default) =>
        await _db.InventoryItems.AddAsync(item, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
