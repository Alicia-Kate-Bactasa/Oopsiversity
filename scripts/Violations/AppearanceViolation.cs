/*
 * FILE: AppearanceViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Unauthorized hair color violation. The player is easier to spot, so guard vision reaches farther.
 *
 * TODO CHECKLIST:
 * - [ ] Set DetectionMultiplier > 1 (e.g. 1.35) and have VisionCone apply it.
 * - [ ] Implement CheckEntryLoophole() (e.g. wearing a cap/hood item hides the hair).
 * - [ ] Add a cure path (item) with Member 3 if the design calls for it.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager, VisionCone.cs (DetectionMultiplier), Guard.cs, Item.cs (hood/cap cure).
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public partial class AppearanceViolation : RefCounted, IViolation
{
    public string DisplayName => "Unauthorized Hair Color";
    public ViolationTier Tier => ViolationTier.Appearance;
    public string Description => ""; // TODO: [Member 1] Hint text.
    public bool IsInstantFailOnSight => false;

    // TODO: [Member 1] Balance with Member 2.
    public float DetectionMultiplier => 1.35f;

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        // TODO: [Member 1] e.g. true if the player holds a cap/hood Cure item.
        return false;
    }
}
