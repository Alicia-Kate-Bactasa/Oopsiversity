/*
 * FILE: CampusEntity.cs
 * OWNER: Member 1
 * OOP PILLAR: Abstraction
 * PURPOSE: Abstract base class for everything that moves around campus (Player, Guard). Defines the Move()/GetLocation() contract subclasses must fulfill.
 *
 * TODO CHECKLIST:
 * - [x] Decide shared movement fields (MoveSpeed, facing direction). Facing is readable by anyone (violation loopholes check where a guard looks) but only subclasses set it.
 * - [x] Call Move(delta) from _PhysicsProcess so subclasses only implement movement rules.
 * - [x] Add shared PlayDirectional(action) helper (idle/walk x down/up/side) for Player and Guard.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs and Guard.cs (inherit). Abilities read GetLocation(); Guard vision uses GetLocation() of the Player; GuardWatch reads a guard's Facing.
 */
using Godot;

namespace OOPsiversity.Core;

public abstract partial class CampusEntity : CharacterBody2D
{
    // Base speed in pixels/second for the 320x180 viewport (guards). Player overrides it to 75.
    [Export] public float MoveSpeed { get; set; } = 60f;

    /// <summary>Last non-zero movement direction, used for animation facing and vision cones.</summary>
    public Vector2 Facing { get; protected set; } = Vector2.Down;

    public override void _PhysicsProcess(double delta)
    {
        // The only place Move() is called, so subclasses stay simple.
        Move(delta);
    }

    /// <summary>Subclasses compute Velocity and call MoveAndSlide().</summary>
    public abstract void Move(double delta);

    /// <summary>
    /// Plays "{action}_down", "{action}_up" or "{action}_side" (e.g. action = "walk" or "idle") based on Facing,
    /// and flips the AnimatedSprite2D when facing left. Does nothing if the entity has no AnimatedSprite2D
    /// or the animation doesn't exist yet.
    /// </summary>
    protected void PlayDirectional(string action)
    {
        var sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
        if (sprite?.SpriteFrames == null)
            return;

        string direction;
        if (Mathf.Abs(Facing.X) > Mathf.Abs(Facing.Y))
        {
            direction = "side";
            sprite.FlipH = Facing.X < 0f;
        }
        else
        {
            direction = Facing.Y < 0f ? "up" : "down";
            sprite.FlipH = false;
        }

        string animation = $"{action}_{direction}";
        if (sprite.SpriteFrames.HasAnimation(animation) && sprite.Animation != animation)
            sprite.Play(animation);
        else if (!sprite.IsPlaying())
            sprite.Play();
    }

    /// <summary>World position at foot level (hitboxes sit at the feet of 32x32 sprites).</summary>
    public virtual Vector2 GetLocation()
    {
        // Sprites use offset (0, -13), so the node origin is already at the feet.
        return GlobalPosition;
    }
}
