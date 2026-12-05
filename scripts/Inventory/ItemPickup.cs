using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Inventory;

/*
- FILE: ItemPickup.cs
- OWNER: Member 3
- OOP PILLAR: Encapsulation
- PURPOSE: World pickup Area2D implementing IInteractable for items and the backpack unlock.
 */
public partial class ItemPickup : Area2D, IInteractable
{
    [Export] public Item Item { get; set; }
    [Export] public bool IsBackpack { get; set; }

    public string GetPrompt()
    {
        if (IsBackpack)
            return "[E] Pick up Backpack";

        string itemName = string.IsNullOrWhiteSpace(Item?.DisplayName) ? "Item" : Item.DisplayName;
        return $"[E] Pick up {itemName}";
    }

    public bool CanInteract(Player player)
    {
        return player != null && (IsBackpack || Item != null);
    }

    public void Interact(Player player)
    {
        if (!CanInteract(player))
            return;

        InventorySystem inventory = FindInventory(player);
        if (inventory == null)
            return;

        bool added = IsBackpack
            ? AddBackpack(inventory)
            : inventory.TryAdd(Item);

        if (added)
            QueueFree();
    }

    private bool AddBackpack(InventorySystem inventory)
    {
        if (inventory.HasBag)
            return false;

        inventory.UnlockBag();
        return Item == null || inventory.TryAdd(Item);
    }

    private InventorySystem FindInventory(Player player)
    {
        InventorySystem childInv = player.GetNodeOrNull<InventorySystem>("InventorySystem");
        if (childInv != null)
            return childInv;

        foreach (Node child in player.GetChildren())
        {
            if (child is InventorySystem inv)
                return inv;
        }

        return null;
    }
}