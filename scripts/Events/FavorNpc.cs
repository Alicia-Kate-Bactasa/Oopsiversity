/*
 * FILE: FavorNpc.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Reusable NPC for dialogue and side favors: Siomai ni Ki vendor, Sir Edwin (paper delivery -0.25), Benjiro (feed the dog -0.25), Lost ID (-0.25), and Meebo.
 *
 * TODO CHECKLIST:
 * - [ ] Set NpcKind, DialogueLines and RequiredItem per instance in each map scene.
 * - [ ] Implement Interact(): show dialogue; if the player has RequiredItem, complete the favor and ApplyPullUp(PullUpReward).
 * - [ ] Prevent completing the same favor twice per run.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: DialogueBox.cs, InventorySystem.HasItem(), GameManager.ApplyPullUp(), ProctorEvent (Meebo), scenes/entities/npc.tscn.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.Inventory;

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
        // TODO: [Member 3] Show DialogueLines; if RequiredItem in inventory and !_favorDone -> complete favor.
    }
}
