/*
 * FILE: ThrowAimMarker.cs
 * OWNER: Member 1 (inventory milestone)
 * OOP PILLAR: Supporting
 * PURPOSE: Small ring drawn where a thrown item will land while the player holds E. Player moves it; drawn in code.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Created by: Player.cs (child node, shown only while charging a throw).
 */
using Godot;

namespace OOPsiversity.Entities;

public partial class ThrowAimMarker : Node2D
{
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        float pulse = 4f + Mathf.Sin(Time.GetTicksMsec() / 120f);
        DrawArc(Vector2.Zero, pulse + 1f, 0f, Mathf.Tau, 16, Colors.Black, 1f);
        DrawArc(Vector2.Zero, pulse, 0f, Mathf.Tau, 16, new Color(1f, 0.85f, 0.3f), 1f);
    }
}
