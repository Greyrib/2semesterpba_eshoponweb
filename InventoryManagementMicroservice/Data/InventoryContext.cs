using InventoryManagementMicroservice.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementMicroservice.Data;

public class InventoryContext : DbContext
{
    public InventoryContext(DbContextOptions<InventoryContext> options) : base(options) { }

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<InventoryItem>(i =>
        {
            i.HasIndex(x => x.CatalogItemId).IsUnique();
        });
    }
}
