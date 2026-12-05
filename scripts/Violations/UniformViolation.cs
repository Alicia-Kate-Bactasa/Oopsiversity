/*
 * FILE: UniformViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Uniform-related violations: wrong socks, slippers, skirt length, shoes, PE or org shirt, wrong bottoms, alterations, or an incomplete uniform.
 *
 * TODO CHECKLIST:
 * - [x] Issue is chosen by ViolationManager: new UniformViolation(UniformIssue.Socks), or set Issue.
 * - [x] CheckEntryLoophole(): cured with the issue's Cure item (Socks, Slippers), or the guard is not watching (GuardWatch).
 * - [x] Per-issue DisplayName/Description strings for the HUD and hint papers.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager (creates, IsCured), GuardWatch, Guard.cs, ExitGate.cs, Item.cs (Cure items: black_socks, shoes).
 * - Difficulty pools (for ViolationManager): Easy = Socks, Slippers, Skirt, Shoes. Medium = PeShirt, OrgShirt, Bottoms, Alterations. Hard = IncompleteUniform.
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
    public UniformViolation() { }

    public UniformViolation(UniformIssue issue)
    {
        Issue = issue;
    }

    public UniformIssue Issue { get; set; } = UniformIssue.Socks;

    public ViolationTier Tier => ViolationTier.Uniform;
    public bool IsInstantFailOnSight => false;
    public float DetectionMultiplier => 1.0f;

    public string DisplayName => Issue switch
    {
        UniformIssue.Socks => "Incorrect sock color",
        UniformIssue.Slippers => "Wearing slippers",
        UniformIssue.Skirt => "Skirt above prescribed length",
        UniformIssue.Shoes => "Wearing the wrong shoes",
        UniformIssue.PeShirt => "PE uniform on a regular day",
        UniformIssue.OrgShirt => "Unauthorized org shirt",
        UniformIssue.Bottoms => "Incorrect uniform bottoms",
        UniformIssue.Alterations => "Unauthorized uniform alterations",
        UniformIssue.IncompleteUniform => "Incomplete uniform",
        _ => Issue.ToString(),
    };

    public string Description => Issue switch
    {
        UniformIssue.Socks => "Black socks would fix this. Until then, read the hint outside to find the guard's blind spot.",
        UniformIssue.Slippers => "Find a pair of shoes. Or wait for the Portal 2 guard to check a vehicle, then slip inside.",
        UniformIssue.Skirt => "Keep low behind the Canteen kiosks and move when the roving guard loops away.",
        UniformIssue.Shoes => "Bright sneakers stand out. Make a distraction outside Portal 2 and sprint past.",
        UniformIssue.PeShirt => "Wrong day for PE. Use the Canteen tables as cover and wait for the guard to look away.",
        UniformIssue.OrgShirt => "Dodge the lobby guards. They step out for snacks now and then.",
        UniformIssue.Bottoms => "The gate guards are strict. Toss something to turn their heads, then slip past.",
        UniformIssue.Alterations => "The guard at the gate stays put. Time your move for when they turn away.",
        UniformIssue.IncompleteUniform => "No polo. Skip the main entrance and wait for the guard's restroom break.",
        _ => "",
    };

    /// <summary>Id of the Item that cures this issue, or null if it can only be snuck past.</summary>
    public string CureItemId => Issue switch
    {
        UniformIssue.Socks => "black_socks",
        UniformIssue.Slippers => "shoes",
        _ => null,
    };

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        if (CureItemId != null && GuardWatch.IsCured(currentGuard))
            return true;

        return GuardWatch.IsNotWatching(currentGuard);
    }
}
