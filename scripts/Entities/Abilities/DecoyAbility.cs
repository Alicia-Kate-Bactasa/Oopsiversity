/*
 * FILE: DecoyAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Decoy ability: spawns a decoy entity at the player's position that lures nearby guards away.
 *
 * TODO CHECKLIST:
 * - [x] Cooldown carries over to the next map (AbilityCooldowns.Restore in _Ready, Save in _ExitTree).
 * - [x] Instantiate scenes/entities/decoy.tscn at player.GetLocation() and add it to the current map's YSort node.
 * - [x] Make the decoy call Guard.HearNoise() on guards in range and free itself after a lifetime (see Decoy.cs).
 * - [x] Only allow one active decoy at a time.
 * - [x] Copy the player's current animations so the decoy looks like Mochi or Dango.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: scenes/entities/decoy.tscn, Guard.HearNoise(), MapController (YSort parent), HudController (cooldown).
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.Entities.Abilities;

public partial class DecoyAbility : Node, ICharacterAbility
{
    // HudController can listen to these for its cooldown icon.
    [Signal] public delegate void ActivatedEventHandler();
    [Signal] public delegate void EndedEventHandler();

    [Export] public float Duration { get; set; } = 0f;

    // Placeholder cooldown until the team balances it.
    [Export] public float Cooldown { get; set; } = 18f;

    // Set to res://scenes/entities/decoy.tscn in player.tscn.
    [Export] public PackedScene DecoyScene { get; set; }

    private double _activeTimeLeft;
    private double _cooldownLeft;
    private Node2D _decoy;

    public string DisplayName => "Decoy";
    public bool IsActive => _activeTimeLeft > 0;
    public float CooldownRemaining => (float)_cooldownLeft;

    // The cooldown carries over between maps (each map has a new Player).
    public override void _Ready() => _cooldownLeft = AbilityCooldowns.Restore(this);

    public override void _ExitTree() => AbilityCooldowns.Save(this, IsActive ? Cooldown : _cooldownLeft);

    public bool CanActivate(Player player) =>
        !IsActive && _cooldownLeft <= 0 && DecoyScene != null && !IsInstanceValid(_decoy);

    public void Activate(Player player)
    {
        if (!CanActivate(player))
            return;

        SpawnDecoy(player);
        _activeTimeLeft = Duration;
        SoundManager.Play("ability_decoy");
        EmitSignal(SignalName.Activated);

        // Instant ability: the cooldown starts right away.
        if (Duration <= 0)
            EndEffect();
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

    /// <summary>Nothing to undo: the decoy removes itself.</summary>
    private void EndEffect()
    {
        _activeTimeLeft = 0;
        _cooldownLeft = Cooldown;
        SoundManager.Play(SoundManager.Sfx.AbilityEnd);
        EmitSignal(SignalName.Ended);
    }

    private void SpawnDecoy(Player player)
    {
        // Maps keep moving things under YSort; fall back to the player's parent in test scenes.
        Node parent = GetTree().CurrentScene?.GetNodeOrNull("YSort") ?? player.GetParent();

        _decoy = DecoyScene.Instantiate<Node2D>();
        parent.AddChild(_decoy);
        _decoy.GlobalPosition = player.GetLocation();

        // The decoy looks like whichever character is playing (Mochi or Dango).
        var playerSprite = player.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        var decoySprite = _decoy.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        if (playerSprite?.SpriteFrames != null && decoySprite != null && playerSprite.SpriteFrames.HasAnimation("idle_down"))
        {
            decoySprite.SpriteFrames = playerSprite.SpriteFrames;
            decoySprite.Play("idle_down");
        }
    }
}
