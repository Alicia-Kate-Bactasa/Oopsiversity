/*
 * FILE: VisionCone.cs
 * OWNER: Member 2
 * OOP PILLAR: Encapsulation
 * PURPOSE: Guard child that detects the Player inside a cone Area2D and confirms wall-occluded line of sight with a RayCast2D.
 *
 * TODO CHECKLIST:
 * - [x] Track Player entry/exit and confirm line-of-sight through the SightRay.
 * - [x] Ignore invisible players and emit sight/lost transitions appropriately.
 * - [x] Ignore the player once their violation is cured (ViolationManager.IsCured), e.g. after putting on black socks,
 *       or while it is concealed (IViolation.IsConcealed), e.g. holding the borrowed ID.
 * - [x] Scale cone distance by the active violation's detection multiplier.
 * - [x] Smaller default cone (56 px, 50 deg) so chases can be escaped; Guard scales it up on Medium/Hard.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard.cs (parent, listens to PlayerSpotted/PlayerLost), Player.cs (IsInvisible), AppearanceViolation (detection range multiplier).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Violations;

namespace OOPsiversity.Entities;

/// <summary>Attach to an Area2D (cone CollisionPolygon2D) with a RayCast2D child named "SightRay".</summary>
public partial class VisionCone : Area2D
{
    [Signal] public delegate void PlayerSpottedEventHandler(Player player);
    [Signal] public delegate void PlayerLostEventHandler();

    [Export] public float ViewDistance { get; set; } = 56f;
    [Export] public float ViewAngleDegrees { get; set; } = 50f;

    private Player _playerInCone;
    private RayCast2D _sightRay;
    private CollisionPolygon2D _coneShape;
    private ViolationManager _violationManager;
    private bool _canSeePlayer;
    private float _appliedDistance = -1f;

    public bool CanSeePlayer => _canSeePlayer;

    public override void _Ready()
    {
        _sightRay = GetNodeOrNull<RayCast2D>("SightRay");
        _coneShape = GetNodeOrNull<CollisionPolygon2D>("ConeShape");
        _violationManager = GetNodeOrNull<ViolationManager>("/root/ViolationManager");

        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;

        if (_sightRay != null)
            _sightRay.Enabled = true;

        UpdateDetectionShape();
    }

    public override void _PhysicsProcess(double delta)
    {
        UpdateDetectionShape();

        bool visible = false;
        if (_sightRay != null && _playerInCone != null && IsInstanceValid(_playerInCone)
            && !_playerInCone.IsInvisible
            && _violationManager?.IsCured != true // a fixed violation means a normal student: nothing to notice
            && _violationManager?.ActiveViolation?.IsConcealed != true) // same while it is hidden (borrowed ID)
        {
            _sightRay.TargetPosition = _sightRay.ToLocal(_playerInCone.GetLocation());
            _sightRay.ForceRaycastUpdate();
            visible = _sightRay.GetCollider() == _playerInCone;
        }

        if (visible)
            EmitSignal(SignalName.PlayerSpotted, _playerInCone);
        else if (_canSeePlayer)
            EmitSignal(SignalName.PlayerLost);

        _canSeePlayer = visible;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is Player player)
            _playerInCone = player;
    }

    private void OnBodyExited(Node2D body)
    {
        if (body == _playerInCone)
            _playerInCone = null;
    }

    private void UpdateDetectionShape()
    {
        IViolation violation = _violationManager?.ActiveViolation;
        float multiplier = violation?.DetectionMultiplier ?? 1f;
        if (!float.IsFinite(multiplier) || multiplier < 0f)
            multiplier = 1f;

        float effectiveDistance = Mathf.Max(0f, ViewDistance) * multiplier;
        if (_coneShape == null || Mathf.IsEqualApprox(effectiveDistance, _appliedDistance))
            return;

        float halfAngle = Mathf.DegToRad(Mathf.Clamp(ViewAngleDegrees, 0f, 179f) * 0.5f);
        float halfWidth = Mathf.Tan(halfAngle) * effectiveDistance;
        _coneShape.Polygon = new Vector2[]
        {
            Vector2.Zero,
            new Vector2(effectiveDistance, -halfWidth),
            new Vector2(effectiveDistance, halfWidth),
        };
        _appliedDistance = effectiveDistance;
    }
}
