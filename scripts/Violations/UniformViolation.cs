/*
 * FILE: UniformViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Uniform-related violations: wrong socks, slippers, skirt length, shoes, PE or org shirt, or wrong bottoms, or alterations (Easy and Medium).
 *
 * TODO CHECKLIST:
 * - [x] Issue is chosen by ViolationManager: new UniformViolation(UniformIssue.Socks), or set Issue.
 * - [x] CheckEntryLoophole(): cured with the issue's Cure item (Socks, Slippers), or the guard is not watching (GuardWatch).
 * - [x] Per-issue DisplayName/Description strings for the HUD and hint papers. Skirt reads "Pants above prescribed length" when playing Dango.
 * - [x] LookKey per issue for the player sprites.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager (creates, IsCured), GuardWatch, Guard.cs, ExitGate.cs, Item.cs (Cure items: black_socks, shoes).
 * - Difficulty pools (for ViolationManager): Easy = Socks, Slippers, Skirt, Shoes. Medium = PeShirt, OrgShirt, Bottoms, Alterations. (Hard uses AppearanceViolation and IdViolation only.)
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
        UniformIssue.Skirt => IsDango() ? "Pants above prescribed length" : "Skirt above prescribed length",
        UniformIssue.Shoes => "Wearing the wrong shoes",
        UniformIssue.PeShirt => "PE uniform on a regular day",
        UniformIssue.OrgShirt => "Unauthorized org shirt",
        UniformIssue.Bottoms => "Incorrect uniform bottoms",
        UniformIssue.Alterations => "Unauthorized uniform alterations",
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
        _ => "",
    };

    /// <summary>Sprite folder name for the player's look (assets/sprites/violations/<character>/<LookKey>/).</summary>
    public string LookKey => Issue switch
    {
        UniformIssue.Socks => "socks",
        UniformIssue.Slippers => "slippers",
        UniformIssue.Skirt => "skirt",
        UniformIssue.Shoes => "shoes",
        UniformIssue.PeShirt => "pe_shirt",
        UniformIssue.OrgShirt => "org_shirt",
        UniformIssue.Bottoms => "bottoms",
        UniformIssue.Alterations => "alterations",
        _ => "",
    };

    /// <summary>Id of the Item that cures this issue, or null if it can only be snuck past.</summary>
    public string CureItemId => Issue switch
    {
        UniformIssue.Socks => "black_socks",
        UniformIssue.Slippers => "shoes",
        _ => null,
    };

    /// <summary>Dango wears pants, so the Skirt issue reads as pants for him.</summary>
    private static bool IsDango()
    {
        var gm = (Engine.GetMainLoop() as SceneTree)?.Root.GetNodeOrNull<Autoload.GameManager>("GameManager");
        return gm?.SelectedCharacter == CharacterId.Dango;
    }

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        if (CureItemId != null && GuardWatch.IsCured(currentGuard))
            return true;

        return GuardWatch.IsNotWatching(currentGuard);
    }
}
