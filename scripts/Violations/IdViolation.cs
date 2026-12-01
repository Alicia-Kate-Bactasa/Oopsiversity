/*
 * FILE: IdViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: No school ID violation (Hard). Being spotted by any guard is an instant fail unless the ID is recovered.
 *
 * TODO CHECKLIST:
 * - [ ] Return IsInstantFailOnSight = true until the Lost ID favor or Lost & Found returns the ID.
 * - [ ] Implement CheckEntryLoophole() (e.g. sneaking past while the Portal guard is distracted).
 * - [ ] Coordinate with Member 2 so Guard calls GameManager.ReportCaught() immediately on sight.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager, Guard.cs/VisionCone (instant fail), FavorNpc (Lost ID favor), ExitGate.cs.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public partial class IdViolation : RefCounted, IViolation
{
    public string DisplayName => "No School ID";
    public ViolationTier Tier => ViolationTier.Id;
    public string Description => ""; // TODO: [Member 1] Hint text, e.g. "Check Lost & Found on 1F."
    public bool IsInstantFailOnSight => true; // TODO: [Member 1] false once the ID is recovered.
    public float DetectionMultiplier => 1.0f;

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        // TODO: [Member 1] Define the ID loophole with the team.
        return false;
    }
}
