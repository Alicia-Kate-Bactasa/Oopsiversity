/*
 * FILE: Guard.cs
 * OWNER: Member 2
 * OOP PILLAR: Inheritance
 * PURPOSE: Base guard that inherits CampusEntity. Portal guards stand still and run the loophole check; Roving guards patrol. Alert level is private and moves through Patrolling/Suspicious/Chasing.
 *
 * TODO CHECKLIST:
 * - [x] Implement Portal vision sweep, Roving patrols, and alert-state movement.
 * - [x] Implement private alert meter transitions, decay, and alert icon updates.
 * - [ ] Implement catching the Player while Chasing in a later milestone.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: CampusEntity (base), VisionCone (PlayerSpotted), NoiseEmitter/Distraction (HearNoise), ViolationManager.ActiveViolation.CheckEntryLoophole(this), TimeFreezeAbility (IsFrozen), DecoyAbility (lure target), HudController (suspicion eye).
 */
using Godot;
using OOPsiversity.Core;
using System.Collections.Generic;

namespace OOPsiversity.Entities;

public partial class Guard : CampusEntity
{
	[Signal] public delegate void AlertStateChangedEventHandler(AlertState newState);

	[Export] public GuardType Type { get; set; } = GuardType.Roving;

	[Export] public NodePath PatrolPath { get; set; }

	[Export] public float ChaseSpeedMultiplier { get; set; } = 1.4f;
	[Export] public float SuspiciousThreshold { get; set; } = 40f;
	[Export] public float ChasingThreshold { get; set; } = 100f;

	// Encapsulated alert meter (0-100); only RaiseAlert/LowerAlert may change it.
	private float _alertLevel;
	private AlertState _state = AlertState.Patrolling;
	private Vector2? _investigateTarget;
	private readonly List<Vector2> _patrolPoints = new();
	private AnimatedSprite2D _sprite;
	private Node2D _visionCone;
	private Sprite2D _alertIcon;
	private int _patrolPointIndex;
	private float _patrolWaitRemaining;
	private bool _isWaitingAtPatrolPoint;
	private float _portalRotationTime;
	private float _startingVisionRotation;

	public AlertState State => _state;
	public float AlertLevel => _alertLevel;

	/// <summary>Set by TimeFreezeAbility (Lily). Frozen guards don't move or rotate.</summary>
	public bool IsFrozen { get; set; }

	public override void _Ready()
	{
		_sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		_visionCone = GetNodeOrNull<Node2D>("VisionCone");
		_alertIcon = GetNodeOrNull<Sprite2D>("AlertIcon");

		if (_visionCone != null)
			_startingVisionRotation = _visionCone.Rotation;

		if (PatrolPath != null && !PatrolPath.IsEmpty)
		{
			var patrolRoot = GetNodeOrNull<Node2D>(PatrolPath);
			if (patrolRoot != null)
			{
				foreach (Node child in patrolRoot.GetChildren())
				{
					if (child is Marker2D marker)
						_patrolPoints.Add(marker.GlobalPosition);
				}
			}
		}

		_patrolPointIndex = 0;
		UpdateAlertIcon(_state);
	}

	public override void Move(double delta)
	{
		if (IsFrozen)
		{
			Velocity = Vector2.Zero;
			_sprite?.Pause();
			return;
		}

		if (_state != AlertState.Chasing)
			LowerAlert(10f * (float)delta);

		if (Type == GuardType.Portal)
		{
			Velocity = Vector2.Zero;
			PlayDirectional("idle");
			if (_visionCone != null)
			{
				_portalRotationTime = (_portalRotationTime + (float)delta) % 2f;
				_visionCone.Rotation = _startingVisionRotation
					+ Mathf.Sin(_portalRotationTime * Mathf.Pi) * (Mathf.Pi / 4f);
			}
			return;
		}

		if (_state == AlertState.Chasing)
		{
			Player player = FindPlayer();
			if (player != null)
				MoveTowardTarget(player.GlobalPosition, MoveSpeed * ChaseSpeedMultiplier, delta);
			else
				StopAndIdle();
			return;
		}

		if (_state == AlertState.Suspicious)
		{
			if (_investigateTarget.HasValue)
				MoveTowardTarget(_investigateTarget.Value, MoveSpeed, delta);
			else
				StopAndIdle();
			return;
		}

		if (_patrolPoints.Count == 0)
		{
			StopAndIdle();
			return;
		}

		if (_isWaitingAtPatrolPoint)
		{
			Velocity = Vector2.Zero;
			PlayDirectional("idle");
			_patrolWaitRemaining -= (float)delta;
			if (_patrolWaitRemaining <= 0f)
			{
				_isWaitingAtPatrolPoint = false;
				_patrolPointIndex = (_patrolPointIndex + 1) % _patrolPoints.Count;
			}
			return;
		}

		MoveTowardPatrolPoint(delta);
	}

	public void RaiseAlert(float amount)
	{
		_alertLevel = Mathf.Clamp(_alertLevel + Mathf.Max(amount, 0f), 0f, 100f);
		UpdateStateFromAlertLevel();
	}

	public void LowerAlert(float amount)
	{
		_alertLevel = Mathf.Clamp(_alertLevel - Mathf.Max(amount, 0f), 0f, 100f);
		UpdateStateFromAlertLevel();
	}

	/// <summary>Called by NoiseEmitter, Distraction, and Ishie's Decoy.</summary>
	public void HearNoise(Vector2 sourcePosition, float loudness)
	{
		_investigateTarget = sourcePosition;
		RaiseAlert(loudness);
	}

	private void MoveTowardPatrolPoint(double delta)
	{
		Vector2 destination = _patrolPoints[_patrolPointIndex];
		Vector2 offset = destination - GlobalPosition;
		float distance = offset.Length();

		if (distance <= 2f)
		{
			BeginPatrolWait();
			return;
		}

		MoveTowardTarget(destination, MoveSpeed, delta);

		if (GlobalPosition.DistanceTo(destination) <= 2f)
			BeginPatrolWait();
	}

	private void MoveTowardTarget(Vector2 target, float speed, double delta)
	{
		Vector2 offset = target - GlobalPosition;
		float distance = offset.Length();
		if (distance <= 2f || delta <= 0.0 || speed <= 0f)
		{
			StopAndIdle();
			return;
		}

		Facing = offset / distance;
		GetNode<Node2D>("VisionCone").Rotation = Facing.Angle();

		// Limit this frame's speed to the remaining distance so the body cannot pass its target.
		float frameSpeed = Mathf.Min(speed, distance / (float)delta);
		Velocity = Facing * frameSpeed;
		MoveAndSlide();
		PlayDirectional(Velocity == Vector2.Zero ? "idle" : "walk");
	}

	private Player FindPlayer()
	{
		foreach (Node node in GetTree().GetNodesInGroup("player"))
		{
			if (node is Player player)
				return player;
		}

		return null;
	}

	private void StopAndIdle()
	{
		Velocity = Vector2.Zero;
		PlayDirectional("idle");
	}

	private void BeginPatrolWait()
	{
		Velocity = Vector2.Zero;
		_isWaitingAtPatrolPoint = true;
		_patrolWaitRemaining = 1f;
		PlayDirectional("idle");
	}

	private void UpdateStateFromAlertLevel()
	{
		AlertState nextState = _alertLevel >= ChasingThreshold
			? AlertState.Chasing
			: _alertLevel >= SuspiciousThreshold
				? AlertState.Suspicious
				: AlertState.Patrolling;

		if (nextState == _state)
			return;

		_state = nextState;
		UpdateAlertIcon(_state);
		EmitSignal(SignalName.AlertStateChanged, (int)_state);
	}

	private void UpdateAlertIcon(AlertState state)
	{
		if (_alertIcon == null)
			return;

		_alertIcon.Frame = state switch
		{
			AlertState.Suspicious => 1,
			AlertState.Chasing => 2,
			_ => 0,
		};
	}
}
