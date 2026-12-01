/*
 * FILE: VisionCone.cs
 * OWNER: Member 2
 * OOP PILLAR: Encapsulation
 * PURPOSE: Guard child that detects the Player inside a cone Area2D and confirms wall-occluded line of sight with a RayCast2D.
 *
 * TODO CHECKLIST:
 * - [ ] Track the Player on BodyEntered/BodyExited of this Area2D.
 * - [ ] Each physics frame, aim the RayCast2D at the player's GetLocation() and only report if it hits the player, not a wall (Physics Layer 0).
 * - [ ] Ignore the player while Player.IsInvisible (June) and stop rotating while the parent Guard IsFrozen (Lily).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard.cs (parent, listens to PlayerSpotted/PlayerLost), Player.cs (IsInvisible), AppearanceViolation (detection range multiplier).
 */
using Godot;

namespace OOPsiversity.Entities;

/// <summary>Attach to an Area2D (cone CollisionPolygon2D) with a RayCast2D child named "SightRay".</summary>
public partial class VisionCone : Area2D
{
    // TODO: [Member 2] Emit every frame the player is visible (Guard raises alert while it fires).
    [Signal] public delegate void PlayerSpottedEventHandler(Player player);

    // TODO: [Member 2] Emit once when line of sight is broken.
    [Signal] public delegate void PlayerLostEventHandler();

    // TODO: [Member 2] Match the cone polygon length; AppearanceViolation may scale this.
    [Export] public float ViewDistance { get; set; } = 80f;
    [Export] public float ViewAngleDegrees { get; set; } = 60f;

    private Player _playerInCone;
    private RayCast2D _sightRay;
    private bool _canSeePlayer;

    public bool CanSeePlayer => _canSeePlayer;

    public override void _Ready()
    {
        _sightRay = GetNodeOrNull<RayCast2D>("SightRay");
        // TODO: [Member 2] Connect BodyEntered / BodyExited and filter for Player.
    }

    public override void _PhysicsProcess(double delta)
    {
        // TODO: [Member 2] If _playerInCone != null && !_playerInCone.IsInvisible:
        //       _sightRay.TargetPosition = ToLocal(_playerInCone.GetLocation());
        //       _sightRay.ForceRaycastUpdate(); check GetCollider() == _playerInCone.
    }
}
