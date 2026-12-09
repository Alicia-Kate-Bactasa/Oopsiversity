/*
 * FILE: SpeedBoostAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Speed Boost ability: increases movement speed for 5 seconds.
 *
 * TODO CHECKLIST:
 * - [x] Cooldown carries over to the next map (AbilityCooldowns.Restore in _Ready, Save in _ExitTree).
 * - [x] Call player.SetSpeedMultiplier(SpeedMultiplier) on Activate.
 * - [x] Reset to 1.0 on EndEffect.
 * - [ ] Add an afterimage/dust particle while active (optional polish).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.SetSpeedMultiplier(), NoiseEmitter (faster steps = more noise?), HudController (cooldown).
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.Entities.Abilities;

public partial class SpeedBoostAbility : Node, ICharacterAbility
{
    // HudController can listen to these for its cooldown icon.
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 5f;

    // Placeholder cooldown until the team balances it.
    [Export] public float Cooldown { get; set; } = 15f;

    [Export] public float SpeedMultiplier { get; set; } = 1.8f;

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Player _owner;

    public string DisplayName => "Speed Boost";
    public bool IsActive => _activeTimeLeft > 0;
    public float CooldownRemaining => (float)_cooldownLeft;

    // The cooldown carries over between maps (each map has a new Player).
    public override void _Ready() => _cooldownLeft = AbilityCooldowns.Restore(this);

    public override void _ExitTree() => AbilityCooldowns.Save(this, IsActive ? Cooldown : _cooldownLeft);

    public bool CanActivate(Player player) => !IsActive && _cooldownLeft <= 0;

    public void Activate(Player player)
    {
        if (!CanActivate(player))
            return;

        _owner = player;
        _owner.SetSpeedMultiplier(SpeedMultiplier);
        _activeTimeLeft = Duration;
        SoundManager.Play("ability_speedboost");
        EmitSignal(SignalName.Activated);
    }

    public override void _Process(double delta)
    {
        if (_activeTimeLeft > 0)
        {
            _activeTimeLeft -= delta;
            if (_activeTimeLeft <= 0)
                EndEffect();
        }
        else if (_cooldownLeft > 0)
        {
            _cooldownLeft = Mathf.Max(_cooldownLeft - delta, 0.0);
        }
    }

    private void EndEffect()
    {
        _owner.SetSpeedMultiplier(1f);
        _activeTimeLeft = 0;
        _cooldownLeft = Cooldown;
        SoundManager.Play(SoundManager.Sfx.AbilityEnd);
        EmitSignal(SignalName.Ended);
    }
}
