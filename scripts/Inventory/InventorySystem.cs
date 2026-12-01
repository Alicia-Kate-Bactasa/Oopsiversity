/*
 * FILE: InventorySystem.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Player child that manages 1 Hand + 2 Pocket slots, +3 Bag slots after the hidden backpack pickup, 1-3 slot cycling, and Q to drop.
 *
 * TODO CHECKLIST:
 * - [ ] Implement TryAdd(): fill Hand, then Pockets, then Bag (if unlocked); return false when full.
 * - [ ] Handle slot_1/slot_2/slot_3 to select the active slot and drop_item (Q) to drop it into the world.
 * - [ ] Implement UnlockBag() for backpack_pickup.tscn and emit InventoryChanged for the HUD.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs (parent), Item.cs, Task.cs (HasItem), backpack_pickup.tscn, HudController (slots).
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.Inventory;

public partial class InventorySystem : Node
{
    // TODO: [Member 3] Emit after any add/remove/select so HudController redraws the slots.
    [Signal] public delegate void InventoryChangedEventHandler();

    // TODO: [Member 3] Emit when the backpack is picked up (HUD shows 3 extra slots).
    [Signal] public delegate void BagUnlockedEventHandler();

    public const int HandSlots = 1;
    public const int PocketSlots = 2;
    public const int BagSlots = 3;

    private readonly Item[] _hand = new Item[HandSlots];
    private readonly Item[] _pockets = new Item[PocketSlots];
    private readonly Item[] _bag = new Item[BagSlots];
    private bool _hasBag;
    private int _selectedIndex;

    public bool HasBag => _hasBag;
    public int SelectedIndex => _selectedIndex;

    public override void _UnhandledInput(InputEvent @event)
    {
        // TODO: [Member 3] "slot_1".."slot_3" -> Select(0..2); "drop_item" -> DropSelected().
    }

    public bool TryAdd(Item item)
    {
        // TODO: [Member 3] Fill order: Hand -> Pockets -> Bag (if _hasBag). Emit InventoryChanged.
        return false;
    }

    public bool HasItem(Item item)
    {
        // TODO: [Member 3] Search all slot arrays.
        return false;
    }

    public Item GetSlot(SlotType type, int index)
    {
        // TODO: [Member 3] Return from the matching array (bounds-checked).
        return null;
    }

    public void Select(int index)
    {
        // TODO: [Member 3] Clamp 0-2, emit InventoryChanged.
    }

    public void DropSelected()
    {
        // TODO: [Member 3] Remove item and spawn a task_item.tscn pickup at the player's feet.
    }

    public void UnlockBag()
    {
        // TODO: [Member 3] _hasBag = true; emit BagUnlocked and InventoryChanged.
    }
}
