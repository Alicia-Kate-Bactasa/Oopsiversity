/*
 * FILE: AppearanceViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Unauthorized hair color violation (Hard). The player is easier to spot, so guard vision reaches farther.
 *
 * TODO CHECKLIST:
 * - [x] DetectionMultiplier = 1.35 (VisionCone multiplies ViewDistance by it).
 * - [x] CheckEntryLoophole(): the guard is not watching, with the watch range also stretched by DetectionMultiplier.
 * - [x] No cure item: the scenario list has no cap or hood, so hair can only be snuck past.
 * - [ ] Balance DetectionMultiplier with Member 2 once vision cones work.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager, GuardWatch, VisionCone.cs (DetectionMultiplier), Guard.cs.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public partial class AppearanceViolation : RefCounted, IViolation
{
    public string DisplayName => "Unauthorized hair color";
    public ViolationTier Tier => ViolationTier.Appearance;
    public string Description => "Neon hair is seen from far away. Give guards a wide berth and only cross when they are turned away.";
    public string[] Rant => new[]
    {
        "I dyed my hair over the weekend. It looked way less neon on the box!",
        "And today is my makeup quiz. Of all days.",
    };

    public string[] VendorStory => new[]
    {
        "Ha! I saw you coming from three stalls away.",
        "A student with green hair once hid behind my stall for a whole hour. Bought twenty siomai. Good customer.",
        "The guards spotted him anyway. That color carries.",
    };

    public bool IsInstantFailOnSight => false;
    public float DetectionMultiplier => 1.35f;
    public string LookKey => "hair_color";
    public string CureItemId => null;
    public bool CanTapGate => true;
    public bool IsConcealed => false;
    public string VendorLoanItemId => null;

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        return GuardWatch.IsNotWatching(currentGuard, GuardWatch.DefaultWatchRange * DetectionMultiplier);
    }
}
