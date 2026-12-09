/*
 * FILE: Door.cs
 * OWNER: Member 4 (added by Member 1 with the map collision fixes)
 * OOP PILLAR: Polymorphism
 * PURPOSE: A door inside one map. Pressing E inside its box moves the player to a Marker2D in the same map, without reloading the scene.
 *
 * TODO CHECKLIST:
 * - [x] Implement IInteractable: prompt, CanInteract (target set), Interact (teleport + camera snap).
 * - [x] Floor brackets and an arrow show where to stand (DoorIndicator).
 * - [ ] Add a short fade when moving through the door (optional polish).
 * - [ ] Add a locked state (e.g. classroom locked until a task is done) if the design needs it.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: IInteractable (contract), Player (InteractArea finds it, Interact moves it), SpawnPoints Marker2Ds in each map (targets), scenes/interactables/door.tscn.
 * - Use SceneTransition instead when the destination is a different map.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class Door : Area2D, IInteractable
{
    /// <summary>The Marker2D the player appears at, e.g. SpawnPoints/InsideLB286. Pick it in the Inspector.</summary>
    [Export] public NodePath Target { get; set; }

    [Export] public string PromptText { get; set; } = "E: Enter";

    public override void _Ready()
    {
        if (GetTargetNode() == null)
            GD.PushWarning($"{Name}: Target is not set to a Node2D; this door does nothing. Set it in the Inspector.");
        AreaIndicator.Attach<DoorIndicator>(this, () => GetTargetNode() != null);
    }

    public string GetPrompt() => PromptText;

    public bool CanInteract(Player player) => GetTargetNode() != null;

    public void Interact(Player player)
    {
        var target = GetTargetNode();
        if (target == null)
            return;

        SoundManager.Play(SoundManager.Sfx.Door);
        player.GlobalPosition = target.GlobalPosition;

        // Snap the camera instead of sliding across the map.
        player.GetNodeOrNull<Camera2D>("Camera2D")?.ResetSmoothing();
    }

    private Node2D GetTargetNode() =>
        Target == null || Target.IsEmpty ? null : GetNodeOrNull<Node2D>(Target);
}
