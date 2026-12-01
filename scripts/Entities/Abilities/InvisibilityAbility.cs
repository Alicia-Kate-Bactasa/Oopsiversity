/*
 * FILE: InvisibilityAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: June's Invisibility Cloak: the player cannot be seen by vision cones for 7 seconds.
 *
 * TODO CHECKLIST:
 * - [ ] Set player.IsInvisible = true on Activate and false on EndEffect.
 * - [ ] Fade the player's AnimatedSprite2D (modulate alpha ~0.4) while active.
 * - [ ] Decide with Member 2 whether noise still alerts guards while invisible.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.IsInvisible, VisionCone.cs (skips invisible player), HudController (cooldown).
 */
using Godot;

namespace OOPsiversity.Entities.Abilities;

public partial class InvisibilityAbility : Node, ICharacterAbility
{
    // TODO: [Member 1] Emit when the ability starts and ends (HudController cooldown icon).
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 7f;

    // TODO: [Member 1] Balance cooldown with the team.
    [Export] public float Cooldown { get; set; } = 20f;

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Player _owner;

    public string DisplayName => "Invisibility Cloak";
    public bool IsActive => _activeTimeLeft > 0;
    public float CooldownRemaining => (float)_cooldownLeft;

    public bool CanActivate(Player player) => !IsActive && _cooldownLeft <= 0;

    public void Activate(Player player)
    {
        // TODO: [Member 1] Store _owner, set IsInvisible = true, fade sprite, start timers, emit Activated.
    }

    public override void _Process(double delta)
    {
        // TODO: [Member 1] Count down _activeTimeLeft then _cooldownLeft; call EndEffect() when active time hits 0.
    }

    private void EndEffect()
    {
        // TODO: [Member 1] Restore IsInvisible = false and sprite alpha, start cooldown, emit Ended.
    }
}
