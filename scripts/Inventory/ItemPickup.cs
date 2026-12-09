/*
 * FILE: ItemPickup.cs
 * OWNER: Member 3 (cure, task and floor items added by Member 1)
 * OOP PILLAR: Encapsulation
 * PURPOSE: An item lying in the world. E picks it up into the inventory. Three kinds of pickups use this scene:
 *          placed in a map (stays gone once taken), dropped/thrown by the player (remembered per map), and cure items.
 *
 * TODO CHECKLIST:
 * - [x] Pick up into InventorySystem; "Inventory full" when there is no free slot.
 * - [x] Cure items (black socks, shoes) only appear when they fix the active violation, and are worn right away (Item.Use).
 * - [x] Task items (USB drive, notebook...) only appear in runs that have that collect task.
 * - [x] Bonus collectibles (extra credit, gold stars...) take an inventory slot and pull the grade up at escape for every
 *       one still held (GameManager.CompleteRun); gold marker.
 * - [x] Placed pickups stay taken for the run (RunInventory.MarkTaken); floor items remove their DroppedItem entry.
 * - [x] Shows the item's Icon (backpack art for backpack spots); items without art keep the diamond marker.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Item.cs, InventorySystem, RunInventory, GameManager, ViolationManager, DialogueBox, scenes/interactables/task_item.tscn.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.UI;
using OOPsiversity.World;

namespace OOPsiversity.Inventory;

public partial class ItemPickup : Area2D, IInteractable
{
    public const string ScenePath = "res://scenes/interactables/task_item.tscn";

    [Export] public Item Item { get; set; }
    [Export] public bool IsBackpack { get; set; }

    /// <summary>Set for items the player dropped or threw; null for pickups placed in the map.</summary>
    public DroppedItem Entry { get; private set; }

    private const string BackpackIconPath = "res://assets/tiles/Items_Collectible/Backpack.png";
    private static readonly Color BonusMarkerColor = new(1f, 0.8f, 0.2f);

    private GameManager _gameManager;
    private string _placedKey;
    private bool _isFlying;

    /// <summary>Creates a floor item (dropped or thrown) at a position.</summary>
    public static ItemPickup Spawn(Node parent, Item item, Vector2 position, DroppedItem entry)
    {
        var pickup = GD.Load<PackedScene>(ScenePath).Instantiate<ItemPickup>();
        pickup.Item = item;
        pickup.Entry = entry;
        parent.AddChild(pickup);
        pickup.GlobalPosition = position;
        return pickup;
    }

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        if (GetNodeOrNull<PickupMarker>("Marker") is { } marker)
        {
            if (Item?.Type == ItemType.Bonus)
            {
                marker.Color = BonusMarkerColor;
                marker.Twinkle = true;
            }
            marker.Icon = IsBackpack ? GD.Load<Texture2D>(BackpackIconPath) : Item?.Icon;
        }
        if (Entry != null)
            return; // floor items always show

        _placedKey = RunInventory.KeyFor(this);
        if (_placedKey != null && _gameManager.Inventory.IsTaken(_placedKey))
        {
            QueueFree();
            return;
        }

        // Cure items only show up in runs where they fix the violation (black socks for socks, shoes for slippers).
        if (Item?.Type == ItemType.Cure)
        {
            var violations = GetNode<ViolationManager>("/root/ViolationManager");
            if (violations.IsCured || violations.ActiveViolation?.CureItemId != Item.Id)
                QueueFree();
        }
        // Task items only show up in runs that have that collect task.
        else if (Item?.Type == ItemType.Task && !RunHasTask(Item.Id))
        {
            QueueFree();
        }
    }

    /// <summary>While a thrown item is in the air it can't be picked up.</summary>
    public void SetFlying(bool flying)
    {
        _isFlying = flying;
        SetDeferred(Area2D.PropertyName.Monitorable, !flying);
    }

    public string GetPrompt()
    {
        if (IsBackpack)
            return "E: Pick up Backpack";

        string itemName = string.IsNullOrWhiteSpace(Item?.DisplayName) ? "Item" : Item.DisplayName;
        if (Item?.Type == ItemType.Cure)
            return $"E: Put on {itemName}";
        if (Item?.Type == ItemType.Bonus && !_gameManager.Inventory.IsFull)
            return $"E: Pick up {itemName} (-{BonusAmount:0.00} grade at escape)";
        return _gameManager.Inventory.IsFull ? $"Inventory full ({itemName})" : $"E: Pick up {itemName}";
    }

    public bool CanInteract(Player player)
    {
        return player != null && !_isFlying && (IsBackpack || Item != null);
    }

    public void Interact(Player player)
    {
        if (!CanInteract(player))
            return;

        if (Item?.Type == ItemType.Cure)
        {
            SoundManager.Play(SoundManager.Sfx.Equip);
            Item.Use(player); // cures the violation; the player switches back to the normal look
            DialogueBox.Get(this).ShowLines(_gameManager.SelectedCharacter.ToString(), new[] { $"{Item.DisplayName}! Now I look like I belong here." });
            Taken();
            return;
        }

        InventorySystem inventory = player.Inventory;
        if (inventory == null)
            return;

        bool added = IsBackpack ? AddBackpack(inventory) : inventory.TryAdd(Item);
        if (added)
        {
            SoundManager.Play(IsBackpack ? SoundManager.Sfx.BackpackFound : Item?.Type == ItemType.Bonus ? SoundManager.Sfx.PickupBonus : SoundManager.Sfx.Pickup);
            Taken();
        }
        else
        {
            SoundManager.Play(SoundManager.Sfx.Denied); // inventory full
        }
    }

    private float BonusAmount => GameManager.BonusPullUp(Item);

    private void Taken()
    {
        if (Entry != null)
            _gameManager.Inventory.RemoveDropped(Entry);
        else if (_placedKey != null)
            _gameManager.Inventory.MarkTaken(_placedKey);
        QueueFree();
    }

    private bool RunHasTask(string taskId)
    {
        foreach (var task in _gameManager.RunTasks)
            if (task.Id == taskId)
                return true;
        return false;
    }

    private bool AddBackpack(InventorySystem inventory)
    {
        if (inventory.HasBag)
            return false;

        inventory.UnlockBag();
        return Item == null || inventory.TryAdd(Item);
    }
}
