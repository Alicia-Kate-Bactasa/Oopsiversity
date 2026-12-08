/*
 * FILE: IdViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: No school ID violation (Hard). There is no card to tap at the portal turnstiles, and being spotted by any guard
 *          is an instant fail. Siomai ni Ki lends a regular's ID (borrowed_id): while it is held the player can tap in and
 *          is no longer an instant fail, but it has to go back to him before escaping.
 *
 * TODO CHECKLIST:
 * - [x] IsInstantFailOnSight is true until an ID is held: the borrowed ID, or HasRecoveredId (Lost ID favor, if the team adds one).
 * - [x] CanTapGate only while an ID is held (TurnstileGate refuses otherwise).
 * - [x] IsConcealed while an ID is held: guards see a normal student (no suspicion, no chase). After the ID goes back to
 *       Siomai ni Ki the player is already outside, so they are no longer an instant fail on the walk to the exit.
 * - [x] VendorLoanItemId = "borrowed_id": FavorNpc lends it after the story and takes it back once the route is done.
 * - [x] CheckEntryLoophole(): stricter than the others. The guard must be frozen, the player invisible, or the guard both turned away and away from its post.
 * - [ ] Coordinate with Member 2 so Guard calls GameManager.ReportCaught() immediately on sight while IsInstantFailOnSight.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager, GuardWatch, Guard.cs/VisionCone (instant fail), FavorNpc (lends borrowed_id), GameManager.Inventory, TurnstileGate, ExitGate.cs.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public partial class IdViolation : RefCounted, IViolation
{
    public const string BorrowedIdItemId = "borrowed_id";

    public string DisplayName => "No school ID";
    public ViolationTier Tier => ViolationTier.Id;
    public string Description => "Tap in at the gate with Benjie's ID. Just bring it back to me before you escape, or he'll have my head.";

    public string[] Rant => new[]
    {
        "I left my ID at home. My final project documentation is due TODAY.",
        "I can't even tap in at the gate without it. And if a guard catches me, it's straight to the discipline office.",
    };

    public string[] VendorStory => new[]
    {
        "No ID? Hah. You're the third one this week.",
        "Benjie, one of my regulars, left his ID on my counter this morning. He went home sick.",
        "Tell you what: borrow it. Tap in with it, do what you need to do.",
        "But you bring it back to me before you leave campus. I promised I'd keep it safe.",
    };

    private bool _recoveredOwnId;

    /// <summary>True while the player holds an ID: the borrowed one, or their own if a Lost ID favor sets this. Then being seen is no longer an instant fail.</summary>
    public bool HasRecoveredId
    {
        get => _recoveredOwnId || HoldsBorrowedId();
        set => _recoveredOwnId = value;
    }

    /// <summary>The borrowed ID went back to Siomai ni Ki: the player is outside with the route done, heading for the exit.</summary>
    private static bool ReturnedLoan()
    {
        var gm = (Engine.GetMainLoop() as SceneTree)?.Root.GetNodeOrNull<GameManager>("GameManager");
        return gm != null && gm.Inventory.LoanReturned;
    }

    public bool IsConcealed => HasRecoveredId;
    public bool IsInstantFailOnSight => !HasRecoveredId && !ReturnedLoan();
    public float DetectionMultiplier => 1.0f;
    public string LookKey => "no_id";
    public string CureItemId => null;
    public bool CanTapGate => HasRecoveredId;
    public string VendorLoanItemId => BorrowedIdItemId;

    private static bool HoldsBorrowedId()
    {
        var gm = (Engine.GetMainLoop() as SceneTree)?.Root.GetNodeOrNull<GameManager>("GameManager");
        return gm != null && gm.Inventory.Contains(BorrowedIdItemId);
    }

    public bool CheckEntryLoophole(Guard currentGuard)
    {
        var player = GuardWatch.FindPlayer(currentGuard);
        if (player == null || currentGuard.State == AlertState.Chasing)
            return false;

        if (HasRecoveredId)
            return true; // tapped in with an ID like everyone else

        if (GuardWatch.IsNeutralized(currentGuard, player))
            return true;

        return GuardWatch.IsFacingAway(currentGuard, player)
            && GuardWatch.IsAway(currentGuard, player, GuardWatch.DefaultWatchRange);
    }
}
