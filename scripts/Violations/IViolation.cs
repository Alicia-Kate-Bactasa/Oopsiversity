/*
 * FILE: IViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Contract for every entry violation. Each violation decides for itself whether the current guard lets the player in (its loophole).
 *
 * TODO CHECKLIST:
 * - [x] Keep CheckEntryLoophole() pure: return a result, let ExitGate/Guard react.
 * - [x] Use DetectionMultiplier for violations that make the player easier to spot.
 * - [x] Add new violation types as new classes, never as switch statements elsewhere.
 * - [x] LookKey names the sprite folder for the player's look while the violation is active (Player falls back to the normal look if the folder is missing).
 * - [x] Rant / VendorStory: each violation brings its own Siomai ni Ki conversation (FavorNpc plays Rant, VendorStory, then Description as the tip).
 * - [x] CanTapGate: whether the player has a card to tap at the portal turnstiles (TurnstileGate).
 * - [x] IsConcealed: the violation can't be seen right now (holding a borrowed ID), so guards treat the player as a normal student.
 * - [x] VendorLoanItemId: an item Siomai ni Ki lends for this violation (the borrowed ID), which must be returned before escaping.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager (holds ActiveViolation), Guard.cs (argument), ExitGate.cs and portal guards (callers), VisionCone (DetectionMultiplier), TurnstileGate (CanTapGate), VisionCone (IsConcealed), FavorNpc (VendorLoanItemId).
 */
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public interface IViolation
{
    string DisplayName { get; }

    ViolationTier Tier { get; }

    /// <summary>Short hint shown on the HUD / hint papers. Siomai ni Ki gives it as his tip.</summary>
    string Description { get; }

    /// <summary>What the player complains about to Siomai ni Ki (spoken by Mochi/Dango).</summary>
    string[] Rant { get; }

    /// <summary>Siomai ni Ki's story before he gives the tip (Description).</summary>
    string[] VendorStory { get; }

    /// <summary>True if spotting the player at all ends the run (e.g. no school ID).</summary>
    bool IsInstantFailOnSight { get; }

    /// <summary>Multiplies guard view distance (1.0 = normal).</summary>
    float DetectionMultiplier { get; }

    /// <summary>Folder name under assets/sprites/violations/<character>/ with the player's look for this violation (e.g. "socks").</summary>
    string LookKey { get; }

    /// <summary>Id of the Item that cures this violation (e.g. "black_socks"), or null if it can only be snuck past.</summary>
    string CureItemId { get; }

    /// <summary>True if the player has an ID card to tap at the portal turnstiles. False only for no ID (until one is borrowed).</summary>
    bool CanTapGate { get; }

    /// <summary>True while the violation can't be seen (e.g. holding a borrowed ID): VisionCone ignores the player, like a cured violation.</summary>
    bool IsConcealed { get; }

    /// <summary>Id of an item Siomai ni Ki lends for this violation (e.g. "borrowed_id"), or null. It must go back to him before escaping.</summary>
    string VendorLoanItemId { get; }

    /// <summary>Returns true if the loophole works against this guard (player may pass).</summary>
    bool CheckEntryLoophole(Guard currentGuard);
}
