/*
 * FILE: Distraction.cs
 * OWNER: Member 2
 * OOP PILLAR: Supporting
 * PURPOSE: Sound lure: environmental (trash can, car alarm) triggered with E, or a thrown bottle that makes noise where it lands.
 *
 * TODO CHECKLIST:
 * - [ ] Implement Interact() for environmental distractions: play SFX, call Guard.HearNoise() on guards within NoiseRadius.
 * - [ ] Implement Throw(from, to) for throwables: tween to the target, then emit noise on landing.
 * - [ ] Respect OneShot and Cooldown so players can't spam car alarms.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard.HearNoise(), Item.cs (Throwable), Player.cs, assets/audio/sfx (car alarm), scenes/interactables/distraction.tscn.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public enum DistractionKind
{
    TrashCan,
    CarAlarm,
    ThrownBottle,
}

public partial class Distraction : Area2D, IInteractable
{
    // TODO: [Member 2] Emit when noise goes off (debug ring / HUD).
    [Signal] public delegate void NoiseTriggeredEventHandler(Vector2 position, float radius);

    [Export] public DistractionKind Kind { get; set; } = DistractionKind.TrashCan;

    // TODO: [Member 2] Tune in pixels (16 px = 1 tile).
    [Export] public float NoiseRadius { get; set; } = 96f;
    [Export] public float Loudness { get; set; } = 50f;
    [Export] public bool OneShot { get; set; }
    [Export] public float Cooldown { get; set; } = 8f;

    private double _cooldownLeft;
    private bool _used;

    public string GetPrompt() => "E: Make noise";

    public bool CanInteract(Player player) => Kind != DistractionKind.ThrownBottle && !(OneShot && _used) && _cooldownLeft <= 0;

    public void Interact(Player player)
    {
        // TODO: [Member 2] TriggerNoise(); start cooldown.
    }

    public void Throw(Vector2 from, Vector2 to)
    {
        // TODO: [Member 2] Tween GlobalPosition from -> to, then TriggerNoise().
    }

    private void TriggerNoise()
    {
        // TODO: [Member 2] Notify guards in group "guards" within NoiseRadius via HearNoise(GlobalPosition, Loudness).
    }
}
