/*
 * FILE: InvisibilityAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Invisibility Cloak ability: the player cannot be seen by vision cones for 7 seconds.
 *
 * TODO CHECKLIST:
 * - [x] Cooldown carries over to the next map (AbilityCooldowns.Restore in _Ready, Save in _ExitTree).
 * - [x] Set player.IsInvisible = true on Activate and false on EndEffect.
 * - [x] Fade the player's AnimatedSprite2D (modulate alpha ~0.4) while active.
 * - [ ] Decide with Member 2 whether noise still alerts guards while invisible.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.IsInvisible, VisionCone.cs (skips invisible player), HudController (cooldown).
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.Entities.Abilities;

public partial class InvisibilityAbility : Node, ICharacterAbility
{
    private const float FadedAlpha = 0.4f;

    // HudController can listen to these for its cooldown icon.
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 7f;

    // Placeholder cooldown until the team balances it.
    [Export] public float Cooldown { get; set; } = 20f;

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Player _owner;

    public string DisplayName => "Invisibility Cloak";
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
        SetInvisible(true);
        _activeTimeLeft = Duration;
        SoundManager.Play("ability_invisibility");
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
        SetInvisible(false);
        _activeTimeLeft = 0;
        _cooldownLeft = Cooldown;
        SoundManager.Play(SoundManager.Sfx.AbilityEnd);
        EmitSignal(SignalName.Ended);
    }

    private void SetInvisible(bool invisible)
    {
        _owner.IsInvisible = invisible;

        var sprite = _owner.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        if (sprite != null)
            sprite.Modulate = new Color(1f, 1f, 1f, invisible ? FadedAlpha : 1f);
    }
}
