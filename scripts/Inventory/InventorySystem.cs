/*
 * FILE: InventorySystem.cs
 * OWNER: Member 3 (rewritten by Member 1 for the inventory milestone)
 * OOP PILLAR: Encapsulation
 * PURPOSE: Player child: the Player-facing side of the run's inventory. 3 slots (6 with the backpack), keys 1-6 or the mouse
 *          wheel to select, Q to drop, and ThrowSelected for hold-E throws. The data lives in GameManager.Inventory
 *          (RunInventory) so it survives map changes; this node handles input, world pickups and signals.
 *
 * TODO CHECKLIST:
 * - [x] TryAdd() fills the selected slot, then the first free one; false when full.
 * - [x] slot_1..slot_6 and the mouse wheel select; drop_item (Q) drops at the player's feet.
 * - [x] ThrowSelected(): the item flies up to the target (stops at walls); noisy items make nearby guards look.
 * - [x] UnlockBag() for backpack spots; InventoryChanged/BagUnlocked for the HUD; RefreshCollectTasks after every change.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (Inventory, RefreshCollectTasks), RunInventory, ItemPickup (spawns dropped/thrown items), Guard.HearNoise, Player (parent, hold-E), HudController.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Entities;

namespace OOPsiversity.Inventory;

public partial class InventorySystem : Node
{
    [Signal] public delegate void InventoryChangedEventHandler();
    [Signal] public delegate void BagUnlockedEventHandler();

    private const float ThrowFlightSeconds = 0.35f;

    private GameManager _gameManager;

    private RunInventory Data => _gameManager.Inventory;

    public bool HasBag => Data.HasBag;
    public int SlotCount => Data.SlotCount;
    public int SelectedIndex => Data.Selected;
    public Item SelectedItem => Data.SelectedItem;
    public bool IsFull => Data.IsFull;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        for (int i = 0; i < RunInventory.MaxSlots; i++)
        {
            if (@event.IsActionPressed($"slot_{i + 1}"))
            {
                Select(i);
                GetViewport().SetInputAsHandled();
                return;
            }
        }

        if (@event is InputEventMouseButton { Pressed: true } wheel
            && (wheel.ButtonIndex == MouseButton.WheelDown || wheel.ButtonIndex == MouseButton.WheelUp))
        {
            Data.SelectNext(wheel.ButtonIndex == MouseButton.WheelDown ? 1 : -1);
            SoundManager.Play(SoundManager.Sfx.Select);
            EmitSignal(SignalName.InventoryChanged);
            GetViewport().SetInputAsHandled();
            return;
        }

        if (@event.IsActionPressed("drop_item"))
        {
            DropSelected();
            GetViewport().SetInputAsHandled();
        }
    }

    public bool TryAdd(Item item)
    {
        if (!Data.TryAdd(item))
            return false;
        Changed();
        return true;
    }

    public bool HasItem(Item item) => item != null && Data.Contains(item.Id);

    public bool HasItem(string itemId) => Data.Contains(itemId);

    /// <summary>Takes an item out of the inventory by id (Siomai ni Ki taking his ID back).</summary>
    public bool TryRemove(string itemId)
    {
        if (!Data.Remove(itemId))
            return false;
        Changed();
        return true;
    }

    public Item GetSlot(int index) => Data.GetSlot(index);

    public void Select(int index)
    {
        if (index >= SlotCount)
            return;
        if (index != Data.Selected)
            SoundManager.Play(SoundManager.Sfx.Select);
        Data.Select(index);
        EmitSignal(SignalName.InventoryChanged);
    }

    /// <summary>Q: puts the selected item on the floor at the player's feet.</summary>
    public void DropSelected()
    {
        if (GetParent() is not Node2D player || SelectedItem == null)
            return;

        Item item = Data.RemoveSelected();
        Changed();
        SpawnOnFloor(item, player.GlobalPosition, player.GlobalPosition);
        SoundManager.Play(item.LandSound, -4f, 0.1f);
    }

    /// <summary>Hold-E throw: the selected item flies toward direction * distance, stopping at walls. Noisy items alert nearby guards.</summary>
    public void ThrowSelected(Vector2 direction, float distance)
    {
        if (GetParent() is not Node2D player || SelectedItem == null || direction == Vector2.Zero)
            return;

        Vector2 from = player.GlobalPosition;
        Vector2 to = from + direction.Normalized() * distance;

        // Stop short of walls and props (physics layer 1 = world).
        var query = PhysicsRayQueryParameters2D.Create(from, to, 1);
        var hit = player.GetWorld2D().DirectSpaceState.IntersectRay(query);
        if (hit.Count > 0)
            to = (Vector2)hit["position"] - direction.Normalized() * 6f;

        SoundManager.Play(SoundManager.Sfx.Throw, 0f, 0.1f);
        Item item = Data.RemoveSelected();
        Changed();
        SpawnOnFloor(item, from, to);
    }

    public void UnlockBag()
    {
        if (!Data.UnlockBag())
            return;
        EmitSignal(SignalName.BagUnlocked);
        EmitSignal(SignalName.InventoryChanged);
    }

    private void Changed()
    {
        EmitSignal(SignalName.InventoryChanged);
        _gameManager.RefreshCollectTasks();
    }

    /// <summary>Creates the floor pickup, slides it from -> to, remembers it for this map, and makes noise on landing if the item is noisy.</summary>
    private void SpawnOnFloor(Item item, Vector2 from, Vector2 to)
    {
        Node parent = (GetParent() as Node)?.GetParent() ?? GetTree().CurrentScene;
        string mapPath = GetTree().CurrentScene?.SceneFilePath ?? "";
        var entry = Data.AddDropped(mapPath, to, item);
        var pickup = ItemPickup.Spawn(parent, item, from, entry);

        if (from.DistanceTo(to) < 1f)
            return;

        pickup.SetFlying(true);
        var tween = pickup.CreateTween();
        tween.TweenProperty(pickup, "global_position", to, ThrowFlightSeconds)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() =>
        {
            pickup.SetFlying(false);
            SoundManager.PlayAt(item.LandSound, pickup, to);
            if (item.MakesNoise)
                AlertGuards(to, item);
        }));
    }

    private void AlertGuards(Vector2 position, Item item)
    {
        foreach (var node in GetTree().GetNodesInGroup("guards"))
            if (node is Guard guard && guard.GlobalPosition.DistanceTo(position) <= item.NoiseRadius)
                guard.HearNoise(position, item.NoiseLoudness);
    }
}
