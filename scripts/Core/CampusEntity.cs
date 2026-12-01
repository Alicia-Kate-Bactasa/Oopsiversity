/*
 * FILE: CampusEntity.cs
 * OWNER: Member 1
 * OOP PILLAR: Abstraction
 * PURPOSE: Abstract base class for everything that moves around campus (Player, Guard). Defines the Move()/GetLocation() contract subclasses must fulfill.
 *
 * TODO CHECKLIST:
 * - [ ] Decide shared movement fields (MoveSpeed, facing direction) and keep them protected.
 * - [ ] Call Move(delta) from _PhysicsProcess so subclasses only implement movement rules.
 * - [ ] Add shared helpers (e.g. FaceDirection, PlayWalkAnimation) once both Player and Guard need them.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs and Guard.cs (inherit). Abilities read GetLocation(); Guard vision uses GetLocation() of the Player.
 */
using Godot;

namespace OOPsiversity.Core;

public abstract partial class CampusEntity : CharacterBody2D
{
    // TODO: [Member 1] Tune base speed in pixels/second for a 320x180 viewport.
    [Export] public float MoveSpeed { get; set; } = 60f;

    /// <summary>Last non-zero movement direction, used for animation facing and vision cones.</summary>
    protected Vector2 Facing { get; set; } = Vector2.Down;

    public override void _PhysicsProcess(double delta)
    {
        // TODO: [Member 1] Keep this the only place Move() is called so subclasses stay simple.
        Move(delta);
    }

    /// <summary>Subclasses compute Velocity and call MoveAndSlide().</summary>
    public abstract void Move(double delta);

    /// <summary>World position at foot level (hitboxes sit at the feet of 32x32 sprites).</summary>
    public virtual Vector2 GetLocation()
    {
        // TODO: [Member 1] Offset to foot level if the sprite origin is not at the feet.
        return GlobalPosition;
    }
}
