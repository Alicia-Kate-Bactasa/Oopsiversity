/*
 * FILE: SpeedBoostAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Kensu's Speed Boost: increases movement speed for 5 seconds.
 *
 * TODO CHECKLIST:
 * - [ ] Call player.SetSpeedMultiplier(SpeedMultiplier) on Activate.
 * - [ ] Reset to 1.0 on EndEffect.
 * - [ ] Add an afterimage/dust particle while active (optional polish).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.SetSpeedMultiplier(), NoiseEmitter (faster steps = more noise?), HudController (cooldown).
 */
using Godot;

namespace OOPsiversity.Entities.Abilities;

public partial class SpeedBoostAbility : Node, ICharacterAbility
{
    // TODO: [Member 1] Emit when the ability starts and ends (HudController cooldown icon).
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 5f;

    // TODO: [Member 1] Balance cooldown with the team.
    [Export] public float Cooldown { get; set; } = 15f;

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Player _owner;

    public string DisplayName => "Speed Boost";
    public bool IsActive => _activeTimeLeft > 0;
    public float CooldownRemaining => (float)_cooldownLeft;

    public bool CanActivate(Player player) => !IsActive && _cooldownLeft <= 0;

    public void Activate(Player player)
    {
        // TODO: [Member 1] Store _owner, SetSpeedMultiplier(1.8f) (add an [Export] if needed), start timers, emit Activated.
    }

    public override void _Process(double delta)
    {
        // TODO: [Member 1] Count down _activeTimeLeft then _cooldownLeft; call EndEffect() when active time hits 0.
    }

    private void EndEffect()
    {
        // TODO: [Member 1] _owner.SetSpeedMultiplier(1f), start cooldown, emit Ended.
    }
}
