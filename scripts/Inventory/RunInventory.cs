/*
 * FILE: RunInventory.cs
 * OWNER: Member 1 (inventory milestone)
 * OOP PILLAR: Encapsulation
 * PURPOSE: The run's inventory data, owned by GameManager so it survives map changes (each map has its own Player).
 *          Slots (3, or 6 with the backpack), the selected slot, items dropped/thrown on each map, placed pickups already
 *          taken, the 2 hiding spots that hold a backpack this run, the locker that may hide the violation's cure,
 *          and an item lent by Siomai ni Ki (the borrowed ID) that must go back before the run can finish.
 *
 * TODO CHECKLIST:
 * - [x] 6 slots, first 3 open; the backpack opens slots 4-6.
 * - [x] Dropped/thrown items remembered per map (MapController respawns them).
 * - [x] Taken placed pickups and backpack spots, keyed "scene path|node path".
 * - [x] Remove(itemId), the cure stash spot (HasCureAt) and the vendor loan (StartLoan/EndLoan/LoanedItemId).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Owned by: GameManager.Inventory (new one every run). Used by: InventorySystem, ItemPickup, BackpackSpot, MapController.
 */
using System.Collections.Generic;
using Godot;

namespace OOPsiversity.Inventory;

/// <summary>An item lying on the floor of a map (dropped with Q or thrown).</summary>
public sealed class DroppedItem
{
    public string MapPath { get; init; } = "";
    public Vector2 Position { get; set; }
    public Item Item { get; init; }
}

public sealed class RunInventory
{
    public const int BaseSlots = 3;
    public const int BagSlots = 3;
    public const int MaxSlots = BaseSlots + BagSlots;

    private readonly Item[] _slots = new Item[MaxSlots];
    private readonly List<DroppedItem> _dropped = new();
    private readonly HashSet<string> _takenPickups = new();
    private readonly HashSet<string> _backpackSpots = new();
    private string _cureSpot;
    private string _loanedItemId;
    private bool _hasBag;
    private int _selected;

    public bool HasBag => _hasBag;
    public int SlotCount => _hasBag ? MaxSlots : BaseSlots;
    public int Selected => _selected;
    public Item SelectedItem => _slots[_selected];

    public Item GetSlot(int index) => index >= 0 && index < SlotCount ? _slots[index] : null;

    public bool IsFull
    {
        get
        {
            for (int i = 0; i < SlotCount; i++)
                if (_slots[i] == null)
                    return false;
            return true;
        }
    }

    public bool TryAdd(Item item)
    {
        if (item == null)
            return false;
        // Prefer the selected slot if it is empty, so picking up feels predictable.
        if (_slots[_selected] == null)
        {
            _slots[_selected] = item;
            return true;
        }
        for (int i = 0; i < SlotCount; i++)
        {
            if (_slots[i] == null)
            {
                _slots[i] = item;
                return true;
            }
        }
        return false;
    }

    public bool Contains(string itemId)
    {
        for (int i = 0; i < SlotCount; i++)
            if (_slots[i] != null && _slots[i].Id == itemId)
                return true;
        return false;
    }

    /// <summary>Takes the first item with this id out of the slots. Returns false if it isn't held.</summary>
    public bool Remove(string itemId)
    {
        for (int i = 0; i < SlotCount; i++)
        {
            if (_slots[i] != null && _slots[i].Id == itemId)
            {
                _slots[i] = null;
                return true;
            }
        }
        return false;
    }

    public Item RemoveSelected()
    {
        Item item = _slots[_selected];
        _slots[_selected] = null;
        return item;
    }

    public void Select(int index)
    {
        if (index >= 0 && index < SlotCount)
            _selected = index;
    }

    public void SelectNext(int step) => _selected = ((_selected + step) % SlotCount + SlotCount) % SlotCount;

    public bool UnlockBag()
    {
        if (_hasBag)
            return false;
        _hasBag = true;
        return true;
    }

    // ── Items on the floor ──
    public DroppedItem AddDropped(string mapPath, Vector2 position, Item item)
    {
        var entry = new DroppedItem { MapPath = mapPath, Position = position, Item = item };
        _dropped.Add(entry);
        return entry;
    }

    public void RemoveDropped(DroppedItem entry) => _dropped.Remove(entry);

    public IEnumerable<DroppedItem> DroppedOn(string mapPath)
    {
        foreach (var entry in _dropped)
            if (entry.MapPath == mapPath)
                yield return entry;
    }

    // ── Placed pickups and backpack spots ("scene path|node path") ──
    public bool IsTaken(string pickupKey) => _takenPickups.Contains(pickupKey);
    public void MarkTaken(string pickupKey) => _takenPickups.Add(pickupKey);

    public void SetBackpackSpots(IEnumerable<string> spotKeys)
    {
        _backpackSpots.Clear();
        foreach (var key in spotKeys)
            _backpackSpots.Add(key);
    }

    public bool HasBackpackAt(string spotKey) => _backpackSpots.Contains(spotKey);

    /// <summary>The search spot hiding the violation's cure this run, or null (not every run has one).</summary>
    public void SetCureSpot(string spotKey) => _cureSpot = spotKey;
    public bool HasCureAt(string spotKey) => spotKey != null && spotKey == _cureSpot;

    // ── Vendor loan (Siomai ni Ki's borrowed ID) ──
    /// <summary>Id of the item lent to the player that still has to be returned, or null.</summary>
    public string LoanedItemId => _loanedItemId;
    public void StartLoan(string itemId) => _loanedItemId = itemId;
    public bool LoanReturned { get; private set; }

    public void EndLoan()
    {
        _loanedItemId = null;
        LoanReturned = true;
    }

    /// <summary>Key that identifies a node placed in a map scene, e.g. "res://scenes/maps/bunzel_1f.tscn|Interactables/BackpackSpots/Locker".</summary>
    public static string KeyFor(Node node)
    {
        Node owner = node.Owner;
        if (owner == null || string.IsNullOrEmpty(owner.SceneFilePath))
            return null;
        return MakeKey(owner.SceneFilePath, owner.GetPathTo(node).ToString());
    }

    public static string MakeKey(string scenePath, string nodePath) => $"{scenePath}|{nodePath.TrimStart('.', '/')}";
}
