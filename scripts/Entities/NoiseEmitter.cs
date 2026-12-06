/*
 * FILE: NoiseEmitter.cs
 * OWNER: Member 2
 * OOP PILLAR: Encapsulation
 * PURPOSE: Player child that broadcasts footstep noise. Sprinting uses a bigger radius than walking; guards inside the radius are notified.
 *
 * TODO CHECKLIST:
 * - [x] Pick walk/sprint radius from player movement and remain silent while idle.
 * - [x] Notify guards in range on each noise pulse.
 * - [x] Play configured footstep streams when the Footsteps node and audio assets are supplied.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs (parent), Guard.HearNoise(), Footsteps node, footstep_walk.wav, footstep_sprint.wav.
 */
using Godot;

namespace OOPsiversity.Entities;

public partial class NoiseEmitter : Node2D
{
    [Signal] public delegate void NoiseEmittedEventHandler(Vector2 position, float radius);

    [Export] public float WalkRadius { get; set; } = 24f;
    [Export] public float SprintRadius { get; set; } = 64f;
    [Export] public float EmitInterval { get; set; } = 0.35f;
    [Export] public float WalkLoudness { get; set; } = 15f;
    [Export] public float SprintLoudness { get; set; } = 30f;
    [Export] public AudioStream WalkFootstepStream { get; set; }
    [Export] public AudioStream SprintFootstepStream { get; set; }

    private Player _player;
    private AudioStreamPlayer2D _footsteps;
    private double _cooldown;

    public override void _Ready()
    {
        _player = GetParentOrNull<Player>();
        _footsteps = GetNodeOrNull<AudioStreamPlayer2D>("Footsteps");
    }

    public override void _Process(double delta)
    {
        float radius = CurrentRadius();
        if (radius <= 0f)
        {
            // Don't carry a partial timer while idle; the next step can emit immediately.
            _cooldown = 0;
            return;
        }

        _cooldown -= delta;
        if (_cooldown > 0)
            return;

        Emit(radius);
        _cooldown = Mathf.Max(0.01f, EmitInterval);
    }

    public void Emit(float radius)
    {
        if (radius <= 0f)
            return;

        Vector2 sourcePosition = _player?.GetLocation() ?? GlobalPosition;
        float effectiveRadius = Mathf.Max(0f, radius);
        EmitSignal(SignalName.NoiseEmitted, sourcePosition, effectiveRadius);

        float loudness = _player?.IsSprinting == true ? SprintLoudness : WalkLoudness;
        foreach (Node node in GetTree().GetNodesInGroup("guards"))
        {
            if (node is Guard guard && GodotObject.IsInstanceValid(guard)
                && guard.GlobalPosition.DistanceSquaredTo(sourcePosition) <= effectiveRadius * effectiveRadius)
            {
                guard.HearNoise(sourcePosition, loudness);
            }
        }

        PlayFootstep(_player?.IsSprinting == true);
    }

    private float CurrentRadius()
    {
        if (_player == null || !GodotObject.IsInstanceValid(_player)
            || _player.Velocity.LengthSquared() <= 0.01f)
            return 0f;

        return _player.IsSprinting ? SprintRadius : WalkRadius;
    }

    private void PlayFootstep(bool sprinting)
    {
        if (_footsteps == null)
            return;

        AudioStream stream = sprinting ? SprintFootstepStream : WalkFootstepStream;
        if (stream == null)
            return;

        _footsteps.Stream = stream;
        _footsteps.Play();
    }
}
