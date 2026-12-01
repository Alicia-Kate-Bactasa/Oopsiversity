/*
 * FILE: HintPaper.cs
 * OWNER: Member 2
 * OOP PILLAR: Supporting
 * PURPOSE: Outside-campus clue. Pressing E opens the DialogueBox with a hint about the active violation's loophole.
 *
 * TODO CHECKLIST:
 * - [ ] Set HintText per instance, or pull a hint from ViolationManager.ActiveViolation.Description when UseViolationHint is on.
 * - [ ] On Interact, open DialogueBox and play the paper rustle SFX.
 * - [ ] Mark as read (dim sprite) so players know which papers they've checked.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: DialogueBox.cs, ViolationManager, assets/audio/sfx (paper rustle), scenes/interactables/hint_paper.tscn.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class HintPaper : Area2D, IInteractable
{
    [Export(PropertyHint.MultilineText)] public string HintText { get; set; } = "";

    // TODO: [Member 2] When true, ignore HintText and show the active violation's hint.
    [Export] public bool UseViolationHint { get; set; }

    private bool _hasBeenRead;

    public string GetPrompt() => "E: Read";

    public bool CanInteract(Player player) => true;

    public void Interact(Player player)
    {
        // TODO: [Member 2] Show DialogueBox with the hint, play rustle SFX, set _hasBeenRead.
    }
}
