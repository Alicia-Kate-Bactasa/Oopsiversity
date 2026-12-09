/*
 * FILE: Guard.cs
 * OWNER: Member 2 (chase rules, portal chases, breaks and difficulty scaling added by Member 1)
 * OOP PILLAR: Inheritance
 * PURPOSE: Base guard that inherits CampusEntity. Portal guards sweep at their gate; Roving guards patrol a route.
 *          Alert level is private and moves through Patrolling/Suspicious/Chasing. Every guard can take a scheduled
 *          break on the school clock: walk to BreakExit, disappear for BreakMinutes, come back.
 *
 * BEHAVIOR (highest priority first, see Move):
 *   frozen > hidden on break > chasing > checking a spot > walking to break > back to post > sweep / patrol
 *
 * TODO CHECKLIST:
 * - [x] Implement Portal vision sweep, Roving patrols, and alert-state movement.
 * - [x] Implement private alert meter transitions, decay, and alert icon updates.
 * - [x] Connect vision alerts, noise investigation, instant-fail violations, and chasing catches.
 * - [x] Portal guards turn to look at a noise (thrown can/stick) for NoiseLookSeconds, then go back to sweeping.
 * - [x] Chases end after LoseSightSeconds out of sight: check the last-seen spot, then go back to the post/route.
 * - [x] Portal guards leave the gate to chase, then walk back to their post.
 * - [x] Breaks on the school clock (BreakHour, BreakMinutes, BreakExitPath, BreakActivity).
 * - [x] Difficulty: same guards everywhere, but Medium/Hard guards are faster with a longer, wider cone.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: CampusEntity (base), VisionCone, NoiseEmitter/Distraction/thrown items (HearNoise), GameManager (ReportCaught, ClockHours, CurrentDifficulty),
 *   ViolationManager.ActiveViolation, TimeFreezeAbility (IsFrozen), DecoyAbility (lure target), HudController (AlertStateChanged), FavorNpc (BreakTip).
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

	/// <summary>Portal guards: which gate they watch (Siomai ni Ki's break tip uses this).</summary>
	[Export] public PortalId GuardedPortal { get; set; } = PortalId.Portal1;

	/// <summary>Roving guards: a Node2D whose Marker2D children are the patrol points, walked in order and looped.</summary>
	[Export] public NodePath PatrolPath { get; set; }

	[Export] public float ChaseSpeedMultiplier { get; set; } = 1.25f;

	/// <summary>A chase ends when the guard hasn't seen the player for this long.</summary>
	[Export] public float LoseSightSeconds { get; set; } = 3f;

	/// <summary>Portal guards: how long they stare at a noise before sweeping again.</summary>
	[Export] public float NoiseLookSeconds { get; set; } = 4f;
	[Export] public float SuspiciousThreshold { get; set; } = 40f;
	[Export] public float ChasingThreshold { get; set; } = 100f;

	// ── Break on the school clock (9:00 AM - 3:00 PM) ──
	/// <summary>When the break starts, in 24-hour clock hours: 12.5 = 12:30 PM. 0 = no break.</summary>
	[Export(PropertyHint.Range, "0,15,0.25")] public float BreakHour { get; set; }
	[Export] public float BreakMinutes { get; set; } = 30f;

	/// <summary>Marker2D the guard walks to and disappears into (a wall, a door). Put it where the guard can walk straight to it.</summary>
	[Export] public NodePath BreakExitPath { get; set; }

	/// <summary>What Siomai ni Ki says the guard does: "goes to the restroom", "checks a parked vehicle"...</summary>
	[Export] public string BreakActivity { get; set; } = "goes to the restroom";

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

	// Chase memory
	private Vector2 _lastSeenPosition;
	private float _timeSinceSeen;

	// Post (portal guards return here) and break state
	private Vector2 _postPosition;
	private Vector2 _postStartFacing;
	private Vector2? _breakExit;
	private bool _isHidden;
	private bool _breakDone;
	private float _breakWalkSeconds;

	/// <summary>Seconds a guard keeps trying to reach the break spot before vanishing anyway (a table in the way).</summary>
	private const float MaxBreakWalkSeconds = 8f;
	private uint _savedCollisionLayer;

	public AlertState State => _state;
	public float AlertLevel => _alertLevel;
	public bool IsFrozen { get; set; }

	/// <summary>True while the guard is away on break (invisible, can't see or catch anyone).</summary>
	public bool IsOnBreak => _isHidden;

	public bool HasBreak => BreakHour > 0f && BreakMinutes > 0f && _breakExit.HasValue;

	/// <summary>Siomai ni Ki's tip, e.g. "goes to the restroom around 12:00 PM". Empty if this guard has no break.</summary>
	public string BreakTip => HasBreak ? $"{BreakActivity} around {GameManager.FormatClock(BreakHour)}" : "";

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

		if (BreakExitPath != null && !BreakExitPath.IsEmpty && GetNodeOrNull<Node2D>(BreakExitPath) is Node2D exit)
			_breakExit = exit.GlobalPosition;

		// The vision cone starts pointing the way the guard faces in the map.
		if (_visionCone != null)
			Facing = Vector2.Right.Rotated(_startingVisionRotation);
		_postPosition = GlobalPosition;
		_postStartFacing = Facing;

		ApplyDifficulty();
		_patrolPointIndex = 0;
		UpdateAlertIcon(_state);
	}

	/// <summary>Same guards on every difficulty; harder ones move faster and see farther and wider.</summary>
	private void ApplyDifficulty()
	{
		var difficulty = _gameManager?.CurrentDifficulty ?? Difficulty.Easy;
		(float speed, float range, float extraAngle) = difficulty switch
		{
			Difficulty.Hard => (1.2f, 1.3f, 10f),
			Difficulty.Medium => (1.1f, 1.15f, 5f),
			_ => (1f, 1f, 0f),
		};
		MoveSpeed *= speed;
		if (_visionConeNode != null)
		{
			_visionConeNode.ViewDistance *= range;
			_visionConeNode.ViewAngleDegrees += extraAngle;
		}
	}

	public override void Move(double delta)
	{
		if (IsFrozen)
		{
			Velocity = Vector2.Zero;
			_sprite?.Pause();
			return;
		}

		if (_isHidden)
		{
			if (!IsBreakTime)
				ReturnFromBreak();
			return;
		}

		bool canSee = CanSeePlayerNow;
		if (canSee)
		{
			RaiseAlert(60f * (float)delta);
			_lastSeenPosition = _visiblePlayer.GlobalPosition;
			_timeSinceSeen = 0f;
		}
		else
		{
			_timeSinceSeen += (float)delta;
		}

		if (_state != AlertState.Chasing)
			LowerAlert(10f * (float)delta);

		if (_state == AlertState.Chasing)
		{
			ProcessChase(canSee, delta);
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

		if (HasBreak && IsBreakTime && !_breakDone)
		{
			WalkToBreak(delta);
			return;
		}

		if (Type == GuardType.Portal)
		{
			ProcessPortal(delta);
			return;
		}

		ProcessPatrol(delta);
	}

	private bool CanSeePlayerNow => _visionConeNode?.CanSeePlayer == true && IsPlayerValid(_visiblePlayer);

	// ── Chase ──

	private void ProcessChase(bool canSee, double delta)
	{
		if (canSee)
		{
			CheckCatchDistance(_visiblePlayer);
			if (!_hasReportedCatch)
				MoveTowardTarget(_visiblePlayer.GlobalPosition, MoveSpeed * ChaseSpeedMultiplier, delta);
			return;
		}

		if (_timeSinceSeen < LoseSightSeconds)
		{
			// Keep running to where the player was last seen.
			MoveTowardTarget(_lastSeenPosition, MoveSpeed * ChaseSpeedMultiplier, delta);
			return;
		}

		// Lost them: drop to Suspicious and check the last-seen spot, then go back to the post or route.
		_alertLevel = SuspiciousThreshold;
		UpdateStateFromAlertLevel();
		_investigateTarget = _lastSeenPosition;
		_isLookingAround = false;
	}

	// ── Portal guards ──

	private void ProcessPortal(double delta)
	{
		// Away from the gate (after a chase or a break): walk back first.
		if (GlobalPosition.DistanceTo(_postPosition) > 3f)
		{
			MoveTowardTarget(_postPosition, MoveSpeed, delta);
			if (GlobalPosition.DistanceTo(_postPosition) <= 3f)
				Facing = _postStartFacing;
			return;
		}

		Velocity = Vector2.Zero;
		PlayDirectional("idle");

		if (_noiseLookRemaining > 0f && _noiseLookTarget.HasValue)
		{
			LookAtNoise(delta);
			return;
		}

		if (_visionCone != null)
		{
			_portalRotationTime = (_portalRotationTime + (float)delta) % 2f;
			_visionCone.Rotation = _startingVisionRotation
				+ Mathf.Sin(_portalRotationTime * Mathf.Pi) * (Mathf.Pi / 4f);
		}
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

	// ── Roving guards ──

	private void ProcessPatrol(double delta)
	{
		if (_patrolPoints.Count == 0)
		{
			// No route: stand at the post (and walk back to it after a chase or break).
			if (GlobalPosition.DistanceTo(_postPosition) > 3f)
				MoveTowardTarget(_postPosition, MoveSpeed, delta);
			else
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

	// ── Breaks ──

	private bool IsBreakTime
	{
		get
		{
			if (_gameManager == null || !_gameManager.IsRunActive || BreakHour <= 0f)
				return false;
			float now = _gameManager.ClockHours;
			return now >= BreakHour && now < BreakHour + BreakMinutes / 60f;
		}
	}

	private void WalkToBreak(double delta)
	{
		Vector2 exit = _breakExit.Value;
		MoveTowardTarget(exit, MoveSpeed, delta);
		_breakWalkSeconds += (float)delta;

		// The exit is usually inside a wall or door, so walking into that wall close to it counts as arriving.
		float distance = GlobalPosition.DistanceTo(exit);
		bool blockedNearExit = distance <= 24f && GetSlideCollisionCount() > 0;
		if (distance <= 3f || blockedNearExit || _breakWalkSeconds >= MaxBreakWalkSeconds)
			GoOnBreak();
	}

	/// <summary>Disappears into the break spot: invisible, no collision, can't see or catch anyone.</summary>
	private void GoOnBreak()
	{
		_isHidden = true;
		Visible = false;
		Velocity = Vector2.Zero;
		_savedCollisionLayer = CollisionLayer;
		CollisionLayer = 0;
		_visiblePlayer = null;
		_alertLevel = 0f;
		UpdateStateFromAlertLevel();
	}

	private void ReturnFromBreak()
	{
		_isHidden = false;
		_breakDone = true;
		Visible = true;
		CollisionLayer = _savedCollisionLayer;
		// Portal guards walk back to the gate (ProcessPortal); roving guards head for their next patrol point.
	}

	public void HearNoise(Vector2 sourcePosition, float loudness)
	{
		if (_isHidden)
			return;

		if (Type == GuardType.Portal)
		{
			// Portal guards don't leave the gate for a noise; they turn and look at it.
			if (_noiseLookRemaining <= 0f)
				_postFacing = Facing;
			_noiseLookTarget = sourcePosition;
			_noiseLookRemaining = NoiseLookSeconds;
		}
		else
		{
			_investigateTarget = sourcePosition;
			_isLookingAround = false;
			_investigationLookTimeRemaining = 0f;
		}
		RaiseAlert(loudness);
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

	private void OnPlayerSpotted(Player player)
	{
		if (_isHidden)
			return;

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
			Vector2 before = GlobalPosition;
			MoveTowardTarget(target, MoveSpeed, delta);
			// Blocked by a wall: stop here and look around instead of pushing forever.
			if (GlobalPosition.DistanceSquaredTo(before) > 0.01f)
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
