/*
 * FILE: Item.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Resource describing one item: task objective, bonus collectible (-0.15), violation cure, or throwable lure. Saved as .tres under resources/items/.
 *
 * TODO CHECKLIST:
 * - [x] resources/items/black_socks.tres and shoes.tres (Cure). Task objectives use TaskSpot instead of items.
 * - [x] Use(Player): Cure -> ViolationManager.CureViolation(Id); Throwable -> spawn Distraction; Bonus -> pull-up.
 * - [ ] Keep item behavior here so InventorySystem never switches on ItemType.
 * - [x] NoiseLoudness / NoiseRadius: any item can be thrown (hold E); only noisy ones (can, stick) make guards look.
 * - [x] LandSound: each item picks its own landing sound (can clanks, stick clacks, the rest thud).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: InventorySystem (stores), Task.cs (RequiredItem), ViolationManager (cure), GameManager.ApplyPullUp (bonus), Distraction.cs (throwables), HudController (Icon).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Inventory;

[GlobalClass]
public partial class Item : Resource
{
    // TODO: [Member 3] Use snake_case ids matching the .tres filename, e.g. "black_socks".
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    [Export] public ItemType Type { get; set; } = ItemType.Task;

    // TODO: [Member 3] 16x16 or 32x32 icon from assets/sprites/items/.
    [Export] public Texture2D Icon { get; set; }

    /// <summary>Pull-up granted when collected (Bonus items: 0.15).</summary>
    [Export] public float PullUpAmount { get; set; }

    /// <summary>Which violation tier this cures (Cure items only).</summary>
    [Export] public ViolationTier CuresTier { get; set; } = ViolationTier.Uniform;

    /// <summary>How hard a guard reacts when this item lands after a throw (0 = silent). Cans and sticks make noise.</summary>
    [Export] public float NoiseLoudness { get; set; }

    /// <summary>Guards within this many pixels of the landing spot hear it.</summary>
    [Export] public float NoiseRadius { get; set; } = 128f;

    /// <summary>Sound when the item hits the floor after a throw or drop (assets/audio/sfx/&lt;name&gt;.wav): "land_can", "land_stick"...</summary>
    [Export] public string LandSound { get; set; } = "land_soft";

    public bool MakesNoise => NoiseLoudness > 0f;

    /// <summary>Scene spawned and thrown when Type is Throwable.</summary>
    [Export] public PackedScene DistractionScene { get; set; }

    public void Use(Player player)
    {
        if (player == null)
            return;

        SceneTree tree = player.GetTree();
        if (tree == null)
            return;

        switch (Type)
        {
            case ItemType.Cure:
                tree.Root.GetNode<ViolationManager>("ViolationManager").CureViolation(Id); // only cures if this is the right item
                break;

            case ItemType.Bonus:
                float amount = PullUpAmount > 0f ? PullUpAmount : 0.15f;
                string label = string.IsNullOrWhiteSpace(DisplayName) ? Id : DisplayName;
                tree.Root.GetNode<GameManager>("GameManager").ApplyPullUp(amount, label);
                break;

            case ItemType.Throwable:
                if (DistractionScene == null)
                    return;

                Node distractionNode = DistractionScene.Instantiate();
                Node parent = player.GetParent() ?? tree.CurrentScene ?? tree.Root;
                parent.AddChild(distractionNode);

                if (distractionNode is Node2D throwable2D)
                {
                    Vector2 fromPos = player.GlobalPosition;
                    Vector2 toPos = fromPos + new Vector2(0f, 24f);
                    throwable2D.GlobalPosition = fromPos;
                    throwable2D.Call("Throw", fromPos, toPos);
                }
                break;

            case ItemType.Task:
            default:
                break;
        }
    }
}