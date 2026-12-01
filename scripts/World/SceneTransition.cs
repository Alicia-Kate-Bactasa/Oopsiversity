/*
 * FILE: SceneTransition.cs
 * OWNER: Member 4
 * OOP PILLAR: Supporting
 * PURPOSE: Reusable Area2D for Portals 1/2 and the Bunzel 1F/2F stairs. Sends the player to TargetScenePath at TargetSpawnName.
 *
 * TODO CHECKLIST:
 * - [ ] Set TargetScenePath and TargetSpawnName per instance in each map scene.
 * - [ ] Choose RequiresInteract (press E) vs. walk-in trigger via BodyEntered.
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
        // TODO: [Member 4] If !RequiresInteract, connect BodyEntered -> Travel() when body is Player.
    }

    public string GetPrompt() => PromptText;

    public bool CanInteract(Player player) => RequiresInteract;

    public void Interact(Player player) => Travel();

    private void Travel()
    {
        // TODO: [Member 4] Validate TargetScenePath, then:
        //       GetNode<GameManager>("/root/GameManager").ChangeMap(TargetScenePath, TargetSpawnName);
    }
}
