/*
 * FILE: UniformViolation.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Uniform-related violations: wrong socks, slippers, skirt length, shoes, PE or org shirt, or wrong bottoms, or alterations (Easy and Medium).
 *
 * TODO CHECKLIST:
 * - [x] Issue is chosen by ViolationManager: new UniformViolation(UniformIssue.Socks), or set Issue.
 * - [x] CheckEntryLoophole(): cured with the issue's Cure item (Socks, Slippers, Alterations), or the guard is not watching (GuardWatch).
 * - [x] Alterations can be cured with a proper_uniform, found in a locker in some runs (GameManager.CureStashChance).
 * - [x] Per-issue DisplayName/Description strings for the HUD and hint papers. Skirt reads "Pants above prescribed length" when playing Dango.
 * - [x] LookKey per issue for the player sprites.
 * - [x] Rant / VendorStory per issue for the Siomai ni Ki conversation.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager (creates, IsCured), GuardWatch, Guard.cs, ExitGate.cs, Item.cs (Cure items: black_socks, shoes, proper_uniform).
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
        UniformIssue.Socks => "Black socks would fix this, and lockers sometimes hide a spare pair. Until then, read the hint outside to find the guard's blind spot.",
        UniformIssue.Slippers => "Find a pair of shoes. Or wait for the Portal 2 guard to check a vehicle, then slip inside.",
        UniformIssue.Skirt => "Keep low behind the Canteen kiosks and move when the roving guard loops away.",
        UniformIssue.Shoes => "Bright sneakers stand out. Make a distraction outside Portal 2 and sprint past.",
        UniformIssue.PeShirt => "Wrong day for PE. Use the Canteen tables as cover and wait for the guard to look away.",
        UniformIssue.OrgShirt => "Dodge the lobby guards. They step out for snacks now and then.",
        UniformIssue.Bottoms => "The gate guards are strict. Toss something to turn their heads, then slip past.",
        UniformIssue.Alterations => "The guard at the gate stays put. Time your move for when they turn away. Inside, check the lockers: someone may have left a spare uniform.",
        _ => "",
    };

    public string[] Rant => Issue switch
    {
        UniformIssue.Socks => new[] { "I wore white socks today. WHITE. The guards check ankles like it's their religion.", "And my IS3106 assignment is due today. I can't get in like this!" },
        UniformIssue.Slippers => new[] { "I ran out in my slippers. My shoes are still drying from yesterday's rain!", "I have to return a library book today or I pay the fine." },
        UniformIssue.Skirt => IsDango()
            ? new[] { "My pants shrank in the wash, I swear! They're way above my ankles now.", "I just need a scantron for my exam." }
            : new[] { "My skirt shrank in the wash, I swear! Now it's above the prescribed length.", "I just need a scantron for my exam." },
        UniformIssue.Shoes => new[] { "I grabbed my brightest sneakers by accident. They practically glow.", "I'm late, and I still have to sign the attendance sheet!" },
        UniformIssue.PeShirt => new[] { "I thought today was PE day. It is NOT PE day.", "My groupmate has our project code, and my charger is still at the canteen." },
        UniformIssue.OrgShirt => new[] { "I wore my org shirt to go pay my org fee. Turns out that's not allowed today.", "The irony is killing me." },
        UniformIssue.Bottoms => new[] { "These aren't my uniform bottoms. The real ones are still in the laundry.", "I left my umbrella and water bottle at the canteen yesterday. I need them back!" },
        UniformIssue.Alterations => new[] { "I had my uniform tailored a little. Just a LITTLE! Now it's an 'unauthorized alteration'.", "All I need is to drop off one excuse letter." },
        _ => new[] { "I can't get in looking like this." },
    };

    public string[] VendorStory => Issue switch
    {
        UniformIssue.Socks => new[] { "Hah! Back in my day, a student colored his socks with a black marker.", "Worked fine... until it rained." },
        UniformIssue.Slippers => new[] { "Slippers, huh? Last sem a guy came in barefoot, said his slippers got stolen.", "The guard believed him for two seconds. Two whole seconds." },
        UniformIssue.Skirt => new[] { "Ah, the laundry excuse. I hear that one from this stall every week.", "The guards hear it too, believe me." },
        UniformIssue.Shoes => new[] { "Those shoes! A girl once wore a pair so bright the guard thought it was a traffic light.", "Kidding. She got caught. But she was fast, I'll give her that." },
        UniformIssue.PeShirt => new[] { "Every week someone shows up here in PE clothes on the wrong day.", "Maybe I should sell calendars instead of siomai." },
        UniformIssue.OrgShirt => new[] { "Org kids! They used to buy siomai by the hundred for their meetings.", "One of them told me the lobby guards get hungry around this time." },
        UniformIssue.Bottoms => new[] { "The gate guards today are the strict ones. They once sent the dean's own nephew home.", "But even strict guards turn their heads when something clatters." },
        UniformIssue.Alterations => new[] { "My cousin is a tailor. Half this campus walks around in his 'little' alterations.", "The guard at the gate never moves. But he does look away. Watch him." },
        _ => new[] { "I've seen worse." },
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
        UniformIssue.Alterations => "proper_uniform",
        _ => null,
    };

    public bool CanTapGate => true;
    public bool IsConcealed => false;
    public string VendorLoanItemId => null;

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
