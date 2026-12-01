/*
 * FILE: DecoyAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Ishie's Decoy: spawns a decoy entity at the player's position that lures nearby guards away.
 *
 * TODO CHECKLIST:
 * - [ ] Instantiate scenes/entities/decoy.tscn at player.GetLocation() and add it to the current map's YSort node.
 * - [ ] Make the decoy call Guard.HearNoise() on guards in range and free itself after a lifetime.
 * - [ ] Only allow one active decoy at a time.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: scenes/entities/decoy.tscn, Guard.HearNoise(), MapController (YSort parent), HudController (cooldown).
 */
using Godot;

namespace OOPsiversity.Entities.Abilities;

public partial class DecoyAbility : Node, ICharacterAbility
{
    // TODO: [Member 1] Emit when the ability starts and ends (HudController cooldown icon).
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 0f;

    // TODO: [Member 1] Balance cooldown with the team.
    [Export] public float Cooldown { get; set; } = 18f;

    // TODO: [Member 1] Assign res://scenes/entities/decoy.tscn in the inspector.
    [Export] public PackedScene DecoyScene { get; set; }

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Player _owner;

    public string DisplayName => "Decoy";
    public bool IsActive => _activeTimeLeft > 0;
    public float CooldownRemaining => (float)_cooldownLeft;

    public bool CanActivate(Player player) => !IsActive && _cooldownLeft <= 0;

    public void Activate(Player player)
    {
        // TODO: [Member 1] Instance DecoyScene at player.GetLocation(), notify nearby guards, start cooldown, emit Activated.
    }

    public override void _Process(double delta)
    {
        // TODO: [Member 1] Count down _activeTimeLeft then _cooldownLeft; call EndEffect() when active time hits 0.
    }

    private void EndEffect()
    {
        // TODO: [Member 1] Instant ability: nothing to undo; emit Ended right after Activate.
    }
}
