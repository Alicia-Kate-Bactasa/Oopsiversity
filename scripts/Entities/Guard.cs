/*
 * FILE: Guard.cs
 * OWNER: Member 2
 * OOP PILLAR: Inheritance
 * PURPOSE: Base guard that inherits CampusEntity. Portal guards stand still and run the loophole check; Roving guards patrol. Alert level is private and moves through Patrolling/Suspicious/Chasing.
 *
 * TODO CHECKLIST:
 * - [ ] Implement Move() per GuardType: Portal stays put and rotates vision, Roving walks PatrolPath points.
 * - [ ] Implement RaiseAlert()/LowerAlert() so _alertLevel drives State transitions and emits AlertStateChanged.
 * - [ ] Call GameManager.ReportCaught() on contact while Chasing; respect IsFrozen (Lily's Time Freeze).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: CampusEntity (base), VisionCone (PlayerSpotted), NoiseEmitter/Distraction (HearNoise), ViolationManager.ActiveViolation.CheckEntryLoophole(this), TimeFreezeAbility (IsFrozen), DecoyAbility (lure target), HudController (suspicion eye).
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.Entities;

public partial class Guard : CampusEntity
{
    // TODO: [Member 2] Emit on every state change; HudController uses it for the suspicion eye.
    [Signal] public delegate void AlertStateChangedEventHandler(AlertState newState);

    [Export] public GuardType Type { get; set; } = GuardType.Roving;

    // TODO: [Member 2] Assign a Path2D (or Node2D of Marker2D points) in the map scene for Roving guards.
    [Export] public NodePath PatrolPath { get; set; }

    [Export] public float ChaseSpeedMultiplier { get; set; } = 1.4f;

    // TODO: [Member 2] Tune thresholds: alert >= Suspicious -> Suspicious, >= Chasing -> Chasing.
    [Export] public float SuspiciousThreshold { get; set; } = 40f;
    [Export] public float ChasingThreshold { get; set; } = 100f;

    // ── Encapsulated alert meter (0-100). Only RaiseAlert/LowerAlert may change it. ──
    private float _alertLevel;
    private AlertState _state = AlertState.Patrolling;
    private Vector2? _investigateTarget;

    public AlertState State => _state;
    public float AlertLevel => _alertLevel;

    /// <summary>Set by TimeFreezeAbility (Lily). Frozen guards don't move or rotate.</summary>
    public bool IsFrozen { get; set; }

    public override void _Ready()
    {
        // TODO: [Member 2] Connect child VisionCone.PlayerSpotted / PlayerLost.
    }

    public override void Move(double delta)
    {
        if (IsFrozen)
            return;

        // TODO: [Member 2] switch (_state):
        //       Patrolling -> follow PatrolPath (Roving) or idle-rotate (Portal)
        //       Suspicious -> walk to _investigateTarget
        //       Chasing    -> move toward the Player at MoveSpeed * ChaseSpeedMultiplier
    }

    public void RaiseAlert(float amount)
    {
        // TODO: [Member 2] Clamp 0-100, update _state, emit AlertStateChanged on change.
    }

    public void LowerAlert(float amount)
    {
        // TODO: [Member 2] Decay over time when the player is out of sight.
    }

    /// <summary>Called by NoiseEmitter, Distraction, and Ishie's Decoy.</summary>
    public void HearNoise(Vector2 sourcePosition, float loudness)
    {
        // TODO: [Member 2] Set _investigateTarget = sourcePosition and RaiseAlert(loudness).
    }
}
