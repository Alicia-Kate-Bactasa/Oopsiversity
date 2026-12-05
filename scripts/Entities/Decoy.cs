/*
 * FILE: Decoy.cs
 * OWNER: Member 1
 * OOP PILLAR: Encapsulation
 * PURPOSE: The Decoy ability's decoy in the world: makes noise that lures nearby guards, then removes itself.
 *
 * TODO CHECKLIST:
 * - [x] Call Guard.HearNoise() on guards within LureRadius every LureInterval seconds.
 * - [x] QueueFree() when the Lifetime timer ends.
 * - [ ] Balance LureRadius and Loudness with Member 2 once guard alert states work.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: DecoyAbility (spawner), scenes/entities/decoy.tscn (Lifetime timer), Guard.HearNoise(), group "guards".
 */
using Godot;

namespace OOPsiversity.Entities;

public partial class Decoy : Node2D
{
    [Export] public float LureRadius { get; set; } = 96f;
    [Export] public float LureInterval { get; set; } = 1f;
    [Export] public float Loudness { get; set; } = 20f;

    private double _timeToNextLure;

    public override void _Ready()
    {
        GetNode<Timer>("Lifetime").Timeout += QueueFree;
    }

    public override void _PhysicsProcess(double delta)
    {
        _timeToNextLure -= delta;
        if (_timeToNextLure > 0)
            return;

        _timeToNextLure = LureInterval;
        LureGuards();
    }

    private void LureGuards()
    {
        foreach (var node in GetTree().GetNodesInGroup("guards"))
        {
            if (node is Guard guard && guard.GlobalPosition.DistanceTo(GlobalPosition) <= LureRadius)
                guard.HearNoise(GlobalPosition, Loudness);
        }
    }
}
