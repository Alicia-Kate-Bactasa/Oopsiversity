/*
 * FILE: UniformViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Uniform-related violations: wrong socks, slippers, skirt length, shoes, PE or org shirt, wrong bottoms, alterations, or an incomplete uniform.
 *
 * TODO CHECKLIST:
 * - [ ] Pick a random UniformIssue in the constructor or via an [Export] for scenario .tres files.
 * - [ ] Implement CheckEntryLoophole() per issue (e.g. cured with black socks, or a distracted Portal guard).
 * - [ ] Provide per-issue DisplayName/Description strings for the HUD and hint papers.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager (creates), Guard.cs, ExitGate.cs, Item.cs (Cure items such as black_socks.tres).
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public enum UniformIssue
{
    Socks,
    Slippers,
    Skirt,
    Shoes,
    PeShirt,
    OrgShirt,
    Bottoms,
    Alterations,
    IncompleteUniform,
}

public partial class UniformViolation : RefCounted, IViolation
{
    public UniformIssue Issue { get; set; } = UniformIssue.Socks;

    public string DisplayName => Issue.ToString(); // TODO: [Member 1] Friendly names per issue.
    public ViolationTier Tier => ViolationTier.Uniform;
    public string Description => ""; // TODO: [Member 1] Per-issue hint text.
    public bool IsInstantFailOnSight => false;
    public float DetectionMultiplier => 1.0f;

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        // TODO: [Member 1] e.g. return ViolationManager.IsCured || currentGuard.State == AlertState.Patrolling && guard distracted.
        return false;
    }
}
