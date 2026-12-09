/*
 * FILE: SceneTransition.cs
 * OWNER: Member 4
 * OOP PILLAR: Supporting
 * PURPOSE: Reusable Area2D for Portals 1/2 and the Bunzel 1F/2F stairs. Sends the player to TargetScenePath at TargetSpawnName.
 *
 * TODO CHECKLIST:
 * - [ ] Set TargetScenePath and TargetSpawnName per instance in each map scene.
 * - [x] Choose RequiresInteract (press E) vs. walk-in trigger via BodyEntered.
 * - [x] Validate TargetScenePath and call GameManager.ChangeMap().
 * - [x] GetPrompt/CanInteract/Interact are virtual so ExitGate (the campus exit portal) can extend this class.
 * - [x] DoorIndicator marks where to stand; AttachIndicator is virtual for ExitGate.
 * - [ ] Block Portal entry unless the violation loophole passes (coordinate with Member 1 & 3).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.ChangeMap(), MapController (spawn lookup), IInteractable, scenes/interactables/scene_transition.tscn.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class SceneTransition : Area2D, IInteractable
{
    // TODO: [Member 4] e.g. "res://scenes/maps/bunzel_1f.tscn"
    [Export(PropertyHint.File, "*.tscn")] public string TargetScenePath { get; set; } = "";

    // TODO: [Member 4] Must match a Marker2D under SpawnPoints/ in the target scene, e.g. "FromStairs1F".
    [Export] public string TargetSpawnName { get; set; } = "Default";

    [Export] public bool RequiresInteract { get; set; } = true;
    [Export] public string PromptText { get; set; } = "E: Enter";

    public override void _Ready()
    {
        if (!RequiresInteract)
            BodyEntered += OnBodyEntered;
        AttachIndicator();
    }

    /// <summary>Shows the player where to stand (no debug boxes needed). ExitGate swaps in the exit look.</summary>
    protected virtual void AttachIndicator() => AreaIndicator.Attach<DoorIndicator>(this);

    public virtual string GetPrompt() => PromptText;

    public virtual bool CanInteract(Player player) => RequiresInteract;

    public virtual void Interact(Player player) => Travel();

    private void OnBodyEntered(Node2D body)
    {
        if (body is Player)
            Travel();
    }

    protected void Travel()
    {
        if (string.IsNullOrEmpty(TargetScenePath) || !ResourceLoader.Exists(TargetScenePath))
        {
            GD.PushWarning($"{Name}: TargetScenePath '{TargetScenePath}' is empty or missing; set it in the Inspector.");
            return;
        }

        SoundManager.Play(RequiresInteract ? SoundManager.Sfx.Door : SoundManager.Sfx.Stairs);
        GetNode<GameManager>("/root/GameManager").ChangeMap(TargetScenePath, TargetSpawnName);
    }
}
