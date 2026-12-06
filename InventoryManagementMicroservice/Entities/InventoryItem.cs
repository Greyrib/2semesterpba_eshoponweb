namespace InventoryManagementMicroservice.Entities;

public class InventoryItem
{
    public int Id { get; private set; }
    public int CatalogItemId { get; private set; }
    public int Quantity { get; private set; }

#pragma warning disable CS8618 // Required by Entity Framework
    private InventoryItem() { }

    public InventoryItem(int catalogItemId, int quantity)
    {
        CatalogItemId = catalogItemId;
        Quantity = quantity;
    }

    public void SetQuantity(int quantity) => Quantity = quantity;

    public void Decrement(int quantity) => Quantity = Math.Max(0, Quantity - quantity);
}
