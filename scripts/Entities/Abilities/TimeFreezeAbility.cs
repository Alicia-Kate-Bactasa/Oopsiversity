/*
 * FILE: TimeFreezeAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Time Freeze ability: every guard stops moving and rotating for 7 seconds.
 *
 * TODO CHECKLIST:
 * - [x] Cooldown carries over to the next map (AbilityCooldowns.Restore in _Ready, Save in _ExitTree).
 * - [x] On Activate, set IsFrozen = true on every node in group "guards".
 * - [x] Pause guard AnimatedSprite2D playback while active.
 * - [ ] Tint the screen while active (optional polish).
 * - [x] On EndEffect, unfreeze every guard (including any spawned during the freeze).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard.IsFrozen, VisionCone (stops rotating), group "guards", HudController (cooldown).
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.Entities.Abilities;

public partial class TimeFreezeAbility : Node, ICharacterAbility
{
    // HudController can listen to these for its cooldown icon.
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 7f;

    // Placeholder cooldown until the team balances it.
    [Export] public float Cooldown { get; set; } = 25f;

    private double _activeTimeLeft;
    private double _cooldownLeft;

    public string DisplayName => "Time Freeze";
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

        SetGuardsFrozen(true);
        _activeTimeLeft = Duration;
        SoundManager.Play("ability_timefreeze");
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
        SetGuardsFrozen(false);
        _activeTimeLeft = 0;
        _cooldownLeft = Cooldown;
        SoundManager.Play(SoundManager.Sfx.AbilityEnd);
        EmitSignal(SignalName.Ended);
    }

    private void SetGuardsFrozen(bool frozen)
    {
        foreach (var node in GetTree().GetNodesInGroup("guards"))
        {
            if (node is not Guard guard)
                continue;

            guard.IsFrozen = frozen;

            var sprite = guard.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
            if (frozen)
                sprite?.Pause();
            else
                sprite?.Play();
        }
    }
}
