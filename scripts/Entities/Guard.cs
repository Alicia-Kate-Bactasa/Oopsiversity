/*
 * FILE: Guard.cs
 * OWNER: Member 2
 * OOP PILLAR: Inheritance
 * PURPOSE: Base guard that inherits CampusEntity. Portal guards stand still and run the loophole check; Roving guards patrol. Alert level is private and moves through Patrolling/Suspicious/Chasing.
 *
 * TODO CHECKLIST:
 * - [x] Implement Portal vision sweep, Roving patrols, and alert-state movement.
 * - [x] Implement private alert meter transitions, decay, and alert icon updates.
 * - [x] Connect vision alerts, noise investigation, instant-fail violations, and chasing catches.
 * - [x] Portal guards turn to look at a noise (thrown can/stick) for NoiseLookSeconds, then go back to sweeping (added by Member 1).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: CampusEntity (base), VisionCone, NoiseEmitter/Distraction (HearNoise), GameManager.ReportCaught(), ViolationManager.ActiveViolation, TimeFreezeAbility (IsFrozen), DecoyAbility (lure target), HudController (suspicion eye).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Violations;
using System.Collections.Generic;

namespace OOPsiversity.Entities;

public partial class Guard : CampusEntity
{
	[Signal] public delegate void AlertStateChangedEventHandler(AlertState newState);

	[Export] public GuardType Type { get; set; } = GuardType.Roving;
	[Export] public NodePath PatrolPath { get; set; }
	[Export] public float ChaseSpeedMultiplier { get; set; } = 1.4f;

	/// <summary>Portal guards: how long they stare at a noise before sweeping again.</summary>
	[Export] public float NoiseLookSeconds { get; set; } = 4f;
	[Export] public float SuspiciousThreshold { get; set; } = 40f;
	[Export] public float ChasingThreshold { get; set; } = 100f;

	private float _alertLevel;
	private AlertState _state = AlertState.Patrolling;
	private Vector2? _investigateTarget;
	private readonly List<Vector2> _patrolPoints = new();
	private AnimatedSprite2D _sprite;
	private Node2D _visionCone;
	private VisionCone _visionConeNode;
	private Sprite2D _alertIcon;
	private GameManager _gameManager;
	private ViolationManager _violationManager;
	private Player _visiblePlayer;
	private int _patrolPointIndex;
	private float _patrolWaitRemaining;
	private bool _isWaitingAtPatrolPoint;
	private float _portalRotationTime;
	private float _startingVisionRotation;
	private Vector2? _noiseLookTarget;
	private float _noiseLookRemaining;
	private Vector2 _postFacing;
	private float _investigationLookTimeRemaining;
	private bool _isLookingAround;
	private bool _hasReportedCatch;

	public AlertState State => _state;
	public float AlertLevel => _alertLevel;
	public bool IsFrozen { get; set; }

	public override void _Ready()
	{
		_sprite = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		_visionCone = GetNodeOrNull<Node2D>("VisionCone");
		_visionConeNode = GetNodeOrNull<VisionCone>("VisionCone");
		_alertIcon = GetNodeOrNull<Sprite2D>("AlertIcon");
		_gameManager = GetNodeOrNull<GameManager>("/root/GameManager");
		_violationManager = GetNodeOrNull<ViolationManager>("/root/ViolationManager");

		if (_visionCone != null)
			_startingVisionRotation = _visionCone.Rotation;
		if (_visionConeNode != null)
		{
			_visionConeNode.PlayerSpotted += OnPlayerSpotted;
			_visionConeNode.PlayerLost += OnPlayerLost;
		}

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

		if (_visionConeNode?.CanSeePlayer == true && _visiblePlayer != null && IsInstanceValid(_visiblePlayer))
			RaiseAlert(60f * (float)delta);

		if (_state != AlertState.Chasing)
			LowerAlert(10f * (float)delta);

		if (Type == GuardType.Portal)
		{
			Velocity = Vector2.Zero;
			PlayDirectional("idle");
			if (_noiseLookRemaining > 0f && _noiseLookTarget.HasValue)
			{
				LookAtNoise(delta);
			}
			else if (_visionCone != null)
			{
				_portalRotationTime = (_portalRotationTime + (float)delta) % 2f;
				_visionCone.Rotation = _startingVisionRotation
					+ Mathf.Sin(_portalRotationTime * Mathf.Pi) * (Mathf.Pi / 4f);
			}
			if (_state == AlertState.Chasing)
				CheckCatchDistance(_visiblePlayer);
			return;
		}

		if (_state == AlertState.Chasing)
		{
			Player player = IsPlayerValid(_visiblePlayer) ? _visiblePlayer : FindPlayer();
			if (IsPlayerValid(player))
			{
				CheckCatchDistance(player);
				if (!_hasReportedCatch)
					MoveTowardTarget(player.GlobalPosition, MoveSpeed * ChaseSpeedMultiplier, delta);
			}
			else
			{
				StopAndIdle();
			}
			return;
		}

		if (_investigateTarget.HasValue)
		{
			ProcessInvestigation(delta);
			return;
		}

		if (_state == AlertState.Suspicious)
		{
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

	/// <summary>Portal guard: turn the vision cone toward the noise until the look time runs out.</summary>
	private void LookAtNoise(double delta)
	{
		_noiseLookRemaining -= (float)delta;
		Vector2 toNoise = _noiseLookTarget.Value - GlobalPosition;
		if (toNoise.LengthSquared() > 1f)
		{
			Facing = toNoise.Normalized();
			if (_visionCone != null)
				_visionCone.Rotation = toNoise.Angle();
		}
		if (_noiseLookRemaining <= 0f)
		{
			_noiseLookTarget = null;
			Facing = _postFacing;
		}
	}

	public void HearNoise(Vector2 sourcePosition, float loudness)
	{
		if (Type == GuardType.Portal)
		{
			if (_noiseLookRemaining <= 0f)
				_postFacing = Facing;
			_noiseLookTarget = sourcePosition;
			_noiseLookRemaining = NoiseLookSeconds;
		}
		_investigateTarget = sourcePosition;
		_isLookingAround = false;
		_investigationLookTimeRemaining = 0f;
		RaiseAlert(loudness);
	}

	private void OnPlayerSpotted(Player player)
	{
		_visiblePlayer = player;
		if (IsFrozen || _hasReportedCatch)
			return;

		if (_violationManager?.ActiveViolation?.IsInstantFailOnSight == true)
			ReportCaughtOnce("Spotted without ID");
	}

	private void OnPlayerLost()
	{
		_visiblePlayer = null;
	}

	private void ProcessInvestigation(double delta)
	{
		Vector2 target = _investigateTarget.Value;
		if (!_isLookingAround && GlobalPosition.DistanceTo(target) > 2f)
		{
			MoveTowardTarget(target, MoveSpeed, delta);
			return;
		}

		if (!_isLookingAround)
		{
			_isLookingAround = true;
			_investigationLookTimeRemaining = 2f;
		}

		Velocity = Vector2.Zero;
		PlayDirectional("idle");
		_investigationLookTimeRemaining -= (float)delta;
		if (_visionCone != null)
			_visionCone.Rotation += Mathf.Pi * (float)delta;

		if (_investigationLookTimeRemaining <= 0f)
		{
			_investigateTarget = null;
			_isLookingAround = false;
			if (_state == AlertState.Suspicious)
				LowerAlert(_alertLevel);
		}
	}

	private void CheckCatchDistance(Player player)
	{
		if (IsPlayerValid(player) && GlobalPosition.DistanceTo(player.GlobalPosition) <= 10f)
			ReportCaughtOnce("Caught by a guard");
	}

	private void ReportCaughtOnce(string reason)
	{
		if (_hasReportedCatch)
			return;

		_hasReportedCatch = true;
		_gameManager?.ReportCaught(reason);
	}

	private void MoveTowardPatrolPoint(double delta)
	{
		Vector2 destination = _patrolPoints[_patrolPointIndex];
		if (GlobalPosition.DistanceTo(destination) <= 2f)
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
		if (_visionCone != null)
			_visionCone.Rotation = Facing.Angle();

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

	private static bool IsPlayerValid(Player player)
	{
		return player != null && GodotObject.IsInstanceValid(player);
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
