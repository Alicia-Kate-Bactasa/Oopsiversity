/*
 * FILE: TimeFreezeAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Lily's Time Freeze: every guard stops moving and rotating for 7 seconds.
 *
 * TODO CHECKLIST:
 * - [ ] On Activate, set IsFrozen = true on every node in group "guards".
 * - [ ] Pause guard AnimatedSprite2D playback and tint the screen while active.
 * - [ ] On EndEffect, unfreeze every guard (including any spawned during the freeze).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard.IsFrozen, VisionCone (stops rotating), group "guards", HudController (cooldown).
 */
using Godot;

namespace OOPsiversity.Entities.Abilities;

public partial class TimeFreezeAbility : Node, ICharacterAbility
{
    // TODO: [Member 1] Emit when the ability starts and ends (HudController cooldown icon).
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 7f;

    // TODO: [Member 1] Balance cooldown with the team.
    [Export] public float Cooldown { get; set; } = 25f;

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Player _owner;

    public string DisplayName => "Time Freeze";
    public bool IsActive => _activeTimeLeft > 0;
    public float CooldownRemaining => (float)_cooldownLeft;

    public bool CanActivate(Player player) => !IsActive && _cooldownLeft <= 0;

    public void Activate(Player player)
    {
        // TODO: [Member 1] Freeze all guards in group "guards", start timers, emit Activated.
    }

    public override void _Process(double delta)
    {
        // TODO: [Member 1] Count down _activeTimeLeft then _cooldownLeft; call EndEffect() when active time hits 0.
    }

    private void EndEffect()
    {
        // TODO: [Member 1] Unfreeze all guards, start cooldown, emit Ended.
    }
}
