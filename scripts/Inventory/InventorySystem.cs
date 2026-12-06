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

    private const string PickupScenePath = "res://scenes/interactables/task_item.tscn";

    private readonly Item[] _hand = new Item[HandSlots];
    private readonly Item[] _pockets = new Item[PocketSlots];
    private readonly Item[] _bag = new Item[BagSlots];
    private bool _hasBag;
    private int _selectedIndex;

    public bool HasBag => _hasBag;
    public int SelectedIndex => _selectedIndex;

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("slot_1"))
        {
            Select(0);
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("slot_2"))
        {
            Select(1);
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("slot_3"))
        {
            Select(2);
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("drop_item"))
        {
            DropSelected();
            GetViewport().SetInputAsHandled();
        }
    }

    public bool TryAdd(Item item)
    {
        if (item == null)
            return false;

        if (TryAddToArray(_hand, item) || TryAddToArray(_pockets, item) || (_hasBag && TryAddToArray(_bag, item)))
        {
            EmitSignal(SignalName.InventoryChanged);
            return true;
        }

        return false;
    }

    public bool HasItem(Item item)
    {
        if (item == null)
            return false;

        return ContainsItem(_hand, item) || ContainsItem(_pockets, item) || (_hasBag && ContainsItem(_bag, item));
    }

    public Item GetSlot(SlotType type, int index)
    {
        Item[] target = GetArrayForType(type);
        if (target == null || index < 0 || index >= target.Length)
            return null;

        return target[index];
    }

    public void Select(int index)
    {
        _selectedIndex = Mathf.Clamp(index, 0, 2);
        EmitSignal(SignalName.InventoryChanged);
    }

    public void DropSelected()
    {
        Item dropped = RemoveSelectedItem();
        if (dropped == null)
            return;

        EmitSignal(SignalName.InventoryChanged);

        PackedScene pickupScene = ResourceLoader.Load<PackedScene>(PickupScenePath);
        if (pickupScene == null)
            return;

        Node pickupNode = pickupScene.Instantiate();
        Node2D player = GetParent() as Node2D ?? GetTree().GetFirstNodeInGroup("player") as Node2D;
        Node parent = player?.GetParent() ?? GetTree().CurrentScene ?? GetTree().Root;
        parent.AddChild(pickupNode);

        if (pickupNode is Node2D pickup2D && player != null)
            pickup2D.GlobalPosition = player.GlobalPosition;

        pickupNode.Set("Item", dropped);
    }

    public void UnlockBag()
    {
        if (_hasBag)
            return;

        _hasBag = true;
        EmitSignal(SignalName.BagUnlocked);
        EmitSignal(SignalName.InventoryChanged);
    }

    private static bool TryAddToArray(Item[] array, Item item)
    {
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] == null)
            {
                array[i] = item;
                return true;
            }
        }
        return false;
    }

    private static bool ContainsItem(Item[] array, Item item)
    {
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] == item)
                return true;
        }
        return false;
    }

    private Item[] GetArrayForType(SlotType type)
    {
        return type switch
        {
            SlotType.Hand => _hand,
            SlotType.Pocket => _pockets,
            SlotType.Bag => _bag,
            _ => null
        };
    }

    private Item RemoveSelectedItem()
    {
        // Slot 0 maps to Hand (1 slot); Slots 1-2 map to Pockets (2 slots)
        if (_selectedIndex == 0)
        {
            Item item = _hand[0];
            _hand[0] = null;
            return item;
        }

        int pocketIndex = _selectedIndex - HandSlots;
        if (pocketIndex >= 0 && pocketIndex < _pockets.Length)
        {
            Item item = _pockets[pocketIndex];
            _pockets[pocketIndex] = null;
            return item;
        }

        return null;
    }
}