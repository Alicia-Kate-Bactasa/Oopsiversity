/*
 * FILE: NoiseEmitter.cs
 * OWNER: Member 2
 * OOP PILLAR: Encapsulation
 * PURPOSE: Player child that broadcasts footstep noise. Sprinting uses a bigger radius than walking; guards inside the radius are notified.
 *
 * TODO CHECKLIST:
 * - [ ] Pick radius from Player.IsSprinting / velocity (0 when standing still).
 * - [ ] Every EmitInterval seconds, query guards in radius (Area2D overlap or group "guards") and call Guard.HearNoise().
 * - [ ] Play footstep SFX from assets/audio/sfx on each emit.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs (parent), Guard.HearNoise(), assets/audio/sfx/footstep_*.ogg.
 */
using Godot;

namespace OOPsiversity.Entities;

public partial class NoiseEmitter : Node2D
{
    // TODO: [Member 2] Emit each pulse so a debug circle or HUD can show the radius.
    [Signal] public delegate void NoiseEmittedEventHandler(Vector2 position, float radius);

    // TODO: [Member 2] Tune in pixels (16 px = 1 tile).
    [Export] public float WalkRadius { get; set; } = 24f;
    [Export] public float SprintRadius { get; set; } = 64f;
    [Export] public float EmitInterval { get; set; } = 0.35f;

    private double _cooldown;

    public override void _Process(double delta)
    {
        // TODO: [Member 2] Count down _cooldown; when <= 0, Emit(CurrentRadius()) and reset.
    }

    public void Emit(float radius)
    {
        // TODO: [Member 2] foreach guard in GetTree().GetNodesInGroup("guards") within radius -> HearNoise().
    }

    private float CurrentRadius()
    {
        // TODO: [Member 2] Return 0 when idle, WalkRadius when walking, SprintRadius when sprinting.
        return 0f;
    }
}
