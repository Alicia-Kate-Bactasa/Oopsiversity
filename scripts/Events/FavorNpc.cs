/*
 * FILE: FavorNpc.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Reusable NPC for dialogue and side favors: Siomai ni Ki vendor, Sir Edwin (paper delivery -0.25), Benjiro (feed the dog -0.25), Lost ID (-0.25), and Meebo.
 *
 * TODO CHECKLIST:
 * - [ ] Set NpcKind, DialogueLines and RequiredItem per instance in each map scene.
 * - [x] Interact() opens the DialogueBox with DialogueLines.
 * - [x] Siomai ni Ki: the player rants about their violation (IViolation.Rant), he tells a story (VendorStory), then gives the tip (Description). Later talks repeat only the tip.
 * - [ ] Favors (step 6): if the player has RequiredItem, complete the favor and ApplyPullUp(PullUpReward).
 * - [ ] Prevent completing the same favor twice per run.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: DialogueBox.cs, InventorySystem.HasItem(), GameManager.ApplyPullUp(), ProctorEvent (Meebo), scenes/entities/npc.tscn.
 */
using System.Collections.Generic;
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.Inventory;
using OOPsiversity.Autoload;
using OOPsiversity.UI;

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
            TalkAsVendor(box);
            return;
        }

        // TODO: [Member 3] Step 6: if RequiredItem in inventory and !_favorDone -> complete favor.
        box.ShowLines(NpcName, DialogueLines);
    }

    private bool _hasToldStory;

    /// <summary>Siomai ni Ki: you rant about your violation, he tells a story, then gives a tip for it.</summary>
    private void TalkAsVendor(DialogueBox box)
    {
        var violation = GetNode<ViolationManager>("/root/ViolationManager").ActiveViolation;
        string player = GetNode<GameManager>("/root/GameManager").SelectedCharacter.ToString();
        string greeting = DialogueLines.Length > 0 ? DialogueLines[0] : "Siomai, siomai! Oh, it's you again.";

        var talk = new List<(string Speaker, string Text)> { (NpcName, greeting) };
        if (violation == null)
        {
            talk.Add((NpcName, "You look fine to me. Go on, you'll be late!"));
        }
        else if (_hasToldStory)
        {
            talk.Add((NpcName, $"Still stuck? Remember: {violation.Description}"));
        }
        else
        {
            foreach (string line in violation.Rant)
                talk.Add((player, line));
            foreach (string line in violation.VendorStory)
                talk.Add((NpcName, line));
            talk.Add((NpcName, $"Here's my tip: {violation.Description}"));
            _hasToldStory = true;
        }

        box.ShowConversation(talk);
    }
}