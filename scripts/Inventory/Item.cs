/*
 * FILE: Item.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Resource describing one item: task objective, bonus collectible (-0.15), violation cure, or throwable lure. Saved as .tres under resources/items/.
 *
 * TODO CHECKLIST:
 * - [ ] Fill exports and create resources/items/*.tres (usb_drive, scantron, black_socks, ...).
 * - [ ] Implement Use(Player): Cure -> ViolationManager.CureViolation(); Throwable -> spawn Distraction; Bonus -> pull-up.
 * - [ ] Keep item behavior here so InventorySystem never switches on ItemType.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: InventorySystem (stores), Task.cs (RequiredItem), ViolationManager (cure), GameManager.ApplyPullUp (bonus), Distraction.cs (throwables), HudController (Icon).
 */
using Godot;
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

    public void Use(Player player)
    {
        // TODO: [Member 3] Behavior by Type (see TODO CHECKLIST above).
    }
}
