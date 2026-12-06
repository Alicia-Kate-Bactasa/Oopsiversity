/*
 * FILE: IdViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: No school ID violation (Hard). Being spotted by any guard is an instant fail unless the ID is recovered.
 *
 * TODO CHECKLIST:
 * - [x] IsInstantFailOnSight is true until HasRecoveredId is set (Lost ID favor / Lost & Found, if the team adds one).
 * - [x] CheckEntryLoophole(): stricter than the others. The guard must be frozen, the player invisible, or the guard both turned away and away from its post.
 * - [ ] Coordinate with Member 2 so Guard calls GameManager.ReportCaught() immediately on sight while IsInstantFailOnSight.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager, GuardWatch, Guard.cs/VisionCone (instant fail), FavorNpc (sets HasRecoveredId), ExitGate.cs.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public partial class IdViolation : RefCounted, IViolation
{
    public string DisplayName => "No school ID";
    public ViolationTier Tier => ViolationTier.Id;
    public string Description => "No ID means instant failure if any guard sees you. Take the back routes and only cross when the guard is turned away and far off.";

    public string[] Rant => new[]
    {
        "I left my ID at home. My final project documentation is due TODAY.",
        "If any guard sees me without it, I'm done. Straight to the discipline office.",
    };

    public string[] VendorStory => new[]
    {
        "No ID? That's serious. The last kid who tried it got walked to the office by two guards.",
        "His mistake? He strolled right down the middle of the lobby like he owned the place.",
    };

    /// <summary>Set by June's Lost ID favor. Once true, being seen is no longer an instant fail.</summary>
    public bool HasRecoveredId { get; set; }

    public bool IsInstantFailOnSight => !HasRecoveredId;
    public float DetectionMultiplier => 1.0f;
    public string LookKey => "no_id";
    public string CureItemId => null;

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        var player = GuardWatch.FindPlayer(currentGuard);
        if (player == null || currentGuard.State == AlertState.Chasing)
            return false;

        if (GuardWatch.IsNeutralized(currentGuard, player))
            return true;

        return GuardWatch.IsFacingAway(currentGuard, player)
            && GuardWatch.IsAway(currentGuard, player, GuardWatch.DefaultWatchRange);
    }
}
