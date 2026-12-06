using InventoryManagementMicroservice.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryManagementMicroservice.Data;

public static class InventoryContextSeed
{
    // CatalogItemId 1-12 matches CatalogContextSeed's 12 preconfigured catalog items.
    public static async Task SeedAsync(InventoryContext context, ILogger logger, int retry = 0)
    {
        try
        {
            if (context.Database.IsSqlServer())
            {
                await context.Database.MigrateAsync();
            }

            if (!await context.InventoryItems.AnyAsync())
            {
                await context.InventoryItems.AddRangeAsync(
                    Enumerable.Range(1, 12).Select(catalogItemId => new InventoryItem(catalogItemId, quantity: 100)));

                await context.SaveChangesAsync();
            }
        }
        catch (Exception ex) when (retry < 10)
        {
            logger.LogError(ex, "Error seeding InventoryContext, retrying ({Retry}/10)", retry + 1);
            await Task.Delay(2000);
            await SeedAsync(context, logger, retry + 1);
        }
    }
}
