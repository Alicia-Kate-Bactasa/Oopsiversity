/*
 * FILE: CheckpointArea.cs
 * OWNER: Member 1 (step 4: scenario routes)
 * OOP PILLAR: Supporting
 * PURPOSE: Area2D that marks a route checkpoint (e.g. the Canteen) as reached when the player walks into it.
 *          Whole maps (Bunzel 1F/2F) use MapController.MapCheckpoint instead.
 *
 * TODO CHECKLIST:
 * - [x] On player BodyEntered -> GameManager.VisitCheckpoint(Checkpoint).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.VisitCheckpoint, GameEnums.Checkpoint, outside_street.tscn Checkpoints/Canteen (mask 2 = player).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class CheckpointArea : Area2D
{
    [Export] public Checkpoint Checkpoint { get; set; } = Checkpoint.Canteen;

    public override void _Ready()
    {
        BodyEntered += body =>
        {
            if (body is Player)
                GetNode<GameManager>("/root/GameManager").VisitCheckpoint(Checkpoint);
        };
    }
}
