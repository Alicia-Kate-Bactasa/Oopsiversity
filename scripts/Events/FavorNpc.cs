/*
 * FILE: FavorNpc.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Reusable NPC for dialogue and side favors: Siomai ni Ki vendor, Sir Edwin (paper delivery -0.25), Benjiro (feed the dog -0.25), Lost ID (-0.25), and Meebo.
 *
 * TODO CHECKLIST:
 * - [ ] Set NpcKind, DialogueLines and RequiredItem per instance in each map scene.
 * - [x] Interact() opens the DialogueBox with DialogueLines.
 * - [x] Siomai ni Ki: the player rants about their violation (IViolation.Rant), he tells a story (VendorStory), then gives the tip (Description). Later talks give a short reminder;
 *       once the route is done he skips the tips, takes the loan back and sends the player to the exit. Remembered across
 *       map changes (GameManager.HasMetVendor).
 * - [x] He also tells when the start portal's guard takes a break (Guard.BreakTip, school clock), until that break is over.
 * - [x] Loans: if the violation has a VendorLoanItemId (no ID -> borrowed_id) he lends it, and takes it back once the route is done.
 * - [ ] Favors (step 6): if the player has RequiredItem, complete the favor and ApplyPullUp(PullUpReward).
 * - [ ] Prevent completing the same favor twice per run.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard.cs (BreakTip, group "guards"), DialogueBox.cs, InventorySystem.HasItem(), GameManager.ApplyPullUp(), ProctorEvent (Meebo), scenes/entities/npc.tscn.
 */
using System.Collections.Generic;
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.Inventory;
using OOPsiversity.Autoload;
using OOPsiversity.UI;
using OOPsiversity.Violations;

namespace OOPsiversity.Events;

public enum NpcKind
{
    SiomaiNiKi,  // Vendor outside campus
    SirEdwin,    // Paper delivery favor (-0.25)
    Benjiro,     // Feed the dog favor (-0.25)
    LostId,      // Return a lost ID (-0.25)
    Meebo,       // Emergency Proctor event giver
}

public partial class FavorNpc : Area2D, IInteractable
{
    // TODO: [Member 3] Emit when a favor is completed.
    [Signal] public delegate void FavorCompletedEventHandler(string npcName, float pullUp);

    [Export] public NpcKind Kind { get; set; } = NpcKind.SiomaiNiKi;
    [Export] public string NpcName { get; set; } = "Siomai ni Ki";
    [Export] public string[] DialogueLines { get; set; } = System.Array.Empty<string>();

    // TODO: [Member 3] Leave null for dialogue-only NPCs (e.g. Siomai ni Ki).
    [Export] public Item RequiredItem { get; set; }
    [Export] public float PullUpReward { get; set; } = 0.25f;

    private bool _favorDone;

    public string GetPrompt() => $"E: Talk to {NpcName}";

    public bool CanInteract(Player player) => true;

    public void Interact(Player player)
    {
        var box = DialogueBox.Get(this);
        if (Kind == NpcKind.SiomaiNiKi)
        {
            TalkAsVendor(box, player);
            return;
        }

        // TODO: [Member 3] Step 6: if RequiredItem in inventory and !_favorDone -> complete favor.
        box.ShowLines(NpcName, DialogueLines);
    }

    private static readonly string[] RepeatGreetings =
    {
        "Back again? The siomai's still hot.",
        "Oh, it's you. Forgot something?",
        "Siomai, siomai! ...Ah, my favorite troublemaker.",
    };

    /// <summary>
    /// Siomai ni Ki, three stages per run (GameManager.HasMetVendor survives map changes):
    /// first talk = rant, story, tip (and the loan); later talks = a short reminder; route done = no tips, just
    /// take the loan back (if any) and send the player to the exit.
    /// </summary>
    private void TalkAsVendor(DialogueBox box, Player playerNode)
    {
        var gm = _gameManager;
        var violation = GetNode<ViolationManager>("/root/ViolationManager").ActiveViolation;
        string player = gm.SelectedCharacter.ToString();
        string greeting = DialogueLines.Length > 0 ? DialogueLines[0] : "Siomai, siomai! Oh, it's you again.";
        string loanId = violation?.VendorLoanItemId;

        var talk = new List<(string Speaker, string Text)>();
        if (violation == null)
        {
            talk.Add((NpcName, greeting));
            talk.Add((NpcName, "You look fine to me. Go on, you'll be late!"));
        }
        else if (!gm.HasMetVendor)
        {
            talk.Add((NpcName, greeting));
            foreach (string line in violation.Rant)
                talk.Add((player, line));
            foreach (string line in violation.VendorStory)
                talk.Add((NpcName, line));
            talk.Add((NpcName, $"Here's my tip: {violation.Description}"));
            AddLoanLines(talk, loanId, playerNode, player);
            AddBreakTip(talk);
            gm.MarkVendorMet();
        }
        else if (gm.IsRouteDone)
        {
            // Everything inside is done: no more tips, just the ID (if any) and the way out.
            if (gm.Inventory.LoanReturned)
            {
                AddLoanLines(talk, loanId, playerNode, player);
            }
            else
            {
                talk.Add((NpcName, "There you are! Did you get it all done in there?"));
                talk.Add((player, "All done. I can't believe I made it."));
                // Only an ID that was actually lent comes back; don't lend one now and block the exit.
                if (!gm.HasOutstandingLoan || !AddLoanLines(talk, loanId, playerNode, player))
                    talk.Add((NpcName, $"Then what are you doing at my stall? Get out through {ExitName()} before a guard spots you!"));
            }
        }
        else
        {
            talk.Add((NpcName, RepeatGreetings[GD.RandRange(0, RepeatGreetings.Length - 1)]));
            if (!AddLoanLines(talk, loanId, playerNode, player))
                talk.Add((NpcName, $"Still stuck? Remember: {violation.Description}"));
            AddBreakTip(talk);
        }

        box.ShowConversation(talk);
    }

    private void AddBreakTip(List<(string Speaker, string Text)> talk)
    {
        string breakTip = StartPortalBreakTip();
        if (breakTip != null)
            talk.Add((NpcName, breakTip));
    }

    private string ExitName()
    {
        return _gameManager.IsRunActive && GetNode<ViolationManager>("/root/ViolationManager").ActiveScenario is { } scenario
            ? Scenario.PortalName(scenario.ExitPortal) : "the gate";
    }

    private GameManager _gameManager => GetNode<GameManager>("/root/GameManager");

    /// <summary>Lends the violation's loan item (the borrowed ID), or takes it back once the route is done. False if there is nothing to say about a loan.</summary>
    private bool AddLoanLines(List<(string Speaker, string Text)> talk, string loanId, Player playerNode, string playerName)
    {
        if (loanId == null)
            return false;

        var gm = _gameManager;
        var inventory = playerNode?.Inventory;
        var item = ResourceLoader.Exists(Scenario.ItemPath(loanId)) ? GD.Load<Item>(Scenario.ItemPath(loanId)) : null;
        string itemName = item?.DisplayName ?? "the ID";
        string exit = ExitName();

        if (gm.Inventory.LoanReturned)
        {
            talk.Add((NpcName, $"Thanks again for bringing {itemName} back. Now hurry, escape through {exit}!"));
            return true;
        }

        if (gm.HasOutstandingLoan)
        {
            if (inventory != null && inventory.HasItem(loanId))
            {
                if (gm.IsRouteDone)
                {
                    inventory.TryRemove(loanId);
                    gm.EndLoan();
                    talk.Add((playerName, $"Here's {itemName} back. Thank you so much!"));
                    talk.Add((NpcName, $"Good kid. Benjie owes you a siomai. Now go, escape through {exit}!"));
                }
                else
                {
                    talk.Add((NpcName, $"Hold on to {itemName} until you're done in there. Then bring it straight back to me."));
                }
            }
            else
            {
                talk.Add((NpcName, $"Where's {itemName}?! Go find it. You're not leaving until it's back on my counter."));
            }
            return true;
        }

        if (item != null && inventory != null && inventory.TryAdd(item))
        {
            gm.StartLoan(loanId);
            talk.Add((NpcName, $"Here, take {itemName}. Remember: back to me before you leave campus!"));
        }
        else
        {
            talk.Add((NpcName, "Your hands are full! Make some room, then come back for the ID."));
        }
        return true;
    }

    /// <summary>"Oh, and the Portal 1 guard buys snacks around 10:30 AM..." for the gate the player starts at, or null.</summary>
    private string StartPortalBreakTip()
    {
        var scenario = GetNode<ViolationManager>("/root/ViolationManager").ActiveScenario;
        if (scenario == null)
            return null;

        foreach (Node node in GetTree().GetNodesInGroup("guards"))
        {
            if (node is Guard guard && guard.Type == GuardType.Portal && guard.GuardedPortal == scenario.StartPortal && guard.HasBreak
                && _gameManager.ClockHours < guard.BreakHour + guard.BreakMinutes / 60f) // skip it once today's break is over
                return $"Oh, and the Portal {(int)scenario.StartPortal} guard {guard.BreakTip}. Every day, like clockwork.";
        }
        return null;
    }
}