/*
 * FILE: ItemPickup.cs
 * OWNER: Member 3 (cure pickups added by Member 1 in step 5)
 * OOP PILLAR: Encapsulation
 * PURPOSE: World pickup Area2D implementing IInteractable for items and the backpack unlock.
 *
 * TODO CHECKLIST:
 * - [x] Pick up into InventorySystem; backpack unlocks the bag.
 * - [x] Cure items (black socks, shoes) only appear when they fix the active violation, and are worn right away (Item.Use).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Item.cs, InventorySystem, ViolationManager (CureItemId, IsCured), DialogueBox, scenes/interactables/task_item.tscn.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.UI;

namespace OOPsiversity.Inventory;

public partial class ItemPickup : Area2D, IInteractable
{
    [Export] public Item Item { get; set; }
    [Export] public bool IsBackpack { get; set; }

    public override void _Ready()
    {
        // Cure items only show up in runs where they fix the violation (black socks for socks, shoes for slippers).
        if (Item?.Type == ItemType.Cure)
        {
            var violations = GetNode<ViolationManager>("/root/ViolationManager");
            if (violations.IsCured || violations.ActiveViolation?.CureItemId != Item.Id)
                QueueFree();
        }
    }

    public string GetPrompt()
    {
        if (IsBackpack)
            return "E: Pick up Backpack";

        string itemName = string.IsNullOrWhiteSpace(Item?.DisplayName) ? "Item" : Item.DisplayName;
        return Item?.Type == ItemType.Cure ? $"E: Put on {itemName}" : $"E: Pick up {itemName}";
    }

    public bool CanInteract(Player player)
    {
        return player != null && (IsBackpack || Item != null);
    }

    public void Interact(Player player)
    {
        if (!CanInteract(player))
            return;

        if (Item?.Type == ItemType.Cure)
        {
            Item.Use(player); // cures the violation; the player switches back to the normal look
            string who = GetNode<GameManager>("/root/GameManager").SelectedCharacter.ToString();
            DialogueBox.Get(this).ShowLines(who, new[] { $"{Item.DisplayName}! Now I look like I belong here." });
            QueueFree();
            return;
        }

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
