/*
 * FILE: GameManager.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Autoload that owns run state: selected character and ability, difficulty, countdown timer, private score, next spawn point, and the 1.0-5.0 grade calculation.
 *
 * TODO CHECKLIST:
 * - [x] Implement StartRun(): store selections, set _timeRemaining from RunTimer, set base grade (temporary 3.0 for all difficulties), load first map.
 * - [x] Tick the timer in _Process, emit TimerTicked, and on 0:00 emit TimeExpired and load game_over.tscn (5.0 INC).
 * - [x] Remember LastFailReason for the Game Over screen; RestartRun() for its Retry button.
 * - [x] Implement ApplyPullUp()/CalculateFinalGrade()/GetRank() and log every pull-up for the Report Card breakdown.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: HudController (TimerTicked, GradeChanged), MapController (NextSpawnName), SceneTransition (ChangeMap), ExitGate & ReportCard (CalculateFinalGrade), SaveManager (high scores), ViolationManager (difficulty).
 */
using System.Collections.Generic;
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.Autoload;

/// <summary>Autoload name: GameManager (see project.godot).</summary>
public partial class GameManager : Node
{
    public const float BestGrade = 1.0f;
    public const float FailingGrade = 5.0f;

    // TODO: [Member 3] Emit every frame (or once per second) while a run is active.
    [Signal] public delegate void TimerTickedEventHandler(double secondsRemaining);

    // TODO: [Member 3] Emit once when the timer reaches 0:00, then show game_over.tscn.
    [Signal] public delegate void TimeExpiredEventHandler();

    // TODO: [Member 3] Emit whenever ApplyPullUp() changes the running grade.
    [Signal] public delegate void GradeChangedEventHandler(float currentGrade);

    // TODO: [Member 3] Emit when the player is caught (Guard calls ReportCaught()).
    [Signal] public delegate void RunFailedEventHandler(string reason);

    // ── Encapsulated state: other scripts read through properties, never write directly ──
    private float _totalScore = FailingGrade;
    private Difficulty _currentDifficulty = Difficulty.Easy;
    private CharacterId _selectedCharacter = CharacterId.Mochi;
    private AbilityId _selectedAbility = AbilityId.Invisibility;
    private RunTimer _selectedTimer = RunTimer.FiveMinutes;
    private double _timeRemaining;
    private bool _isRunActive;
    private string _lastFailReason = "";
    private readonly List<(string Reason, float Amount)> _pullUpLog = new();

    /// <summary>Marker2D name under SpawnPoints/ that MapController snaps the Player to.</summary>
    public string NextSpawnName { get; set; } = "Default";

    public Difficulty CurrentDifficulty => _currentDifficulty;
    public CharacterId SelectedCharacter => _selectedCharacter;
    public AbilityId SelectedAbility => _selectedAbility;
    public RunTimer SelectedTimer => _selectedTimer;
    public double TimeRemaining => _timeRemaining;
    public float TotalScore => _totalScore;
    public bool IsRunActive => _isRunActive;

    /// <summary>Why the last run failed ("Caught by a guard", "Time's up!"); shown on the Game Over screen.</summary>
    public string LastFailReason => _lastFailReason;
    public IReadOnlyList<(string Reason, float Amount)> PullUpLog => _pullUpLog;

    public override void _Process(double delta)
{
    if (!_isRunActive)
        return;

    _timeRemaining -= delta;
    _timeRemaining = System.Math.Max(0.0, _timeRemaining);

    EmitSignal(SignalName.TimerTicked, _timeRemaining);

    if (_timeRemaining <= 0.0)
    {
        _isRunActive = false;
        _lastFailReason = "Time's up!";
        EmitSignal(SignalName.TimeExpired);
        ChangeMap("res://scenes/ui/game_over.tscn", "Default");
    }
}

   public void StartRun(CharacterId character, AbilityId ability, Difficulty difficulty, RunTimer timer)
{
    _selectedCharacter = character;
    _selectedAbility = ability;
    _currentDifficulty = difficulty;
    _selectedTimer = timer;

    _pullUpLog.Clear();

    _timeRemaining = (double)timer;

    // Temporary starting grade for all difficulties
    _totalScore = 3.0f;

    _isRunActive = true;

    EmitSignal(SignalName.TimerTicked, _timeRemaining);
    EmitSignal(SignalName.GradeChanged, _totalScore);

    GetNode<ViolationManager>("/root/ViolationManager")
        .RollViolation(difficulty);

    ChangeMap(
        "res://scenes/maps/outside_street.tscn",
        "Default"
    );
}

    /// <summary>Retry button: starts a new run with the same character, ability, difficulty and timer.</summary>
    public void RestartRun() => StartRun(_selectedCharacter, _selectedAbility, _currentDifficulty, _selectedTimer);

    /// <summary>Pull-ups improve (lower) the grade. Pass positive amounts, e.g. 0.25f.</summary>
   public void ApplyPullUp(float amount, string reason)
{
    if (amount <= 0 || !_isRunActive)
        return;

    _totalScore -= amount;

    _totalScore = Mathf.Max(_totalScore, BestGrade);

    _pullUpLog.Add((reason, amount));

    EmitSignal(SignalName.GradeChanged, _totalScore);
}

   public void ReportCaught(string reason)
{
    if (!_isRunActive)
        return;

    _isRunActive = false;
    _totalScore = FailingGrade;
    _lastFailReason = reason;

    EmitSignal(SignalName.RunFailed, reason);

    ChangeMap("res://scenes/ui/game_over.tscn", "Default");
}

   public float CalculateFinalGrade()
{
    return Mathf.Clamp(_totalScore, BestGrade, FailingGrade);
}

   public GradeRank GetRank(float grade)
{
    if (grade >= 5.0f)
        return GradeRank.Incomplete;
    if (grade <= 1.50f)
        return GradeRank.Excellent;
    if (grade <= 2.00f)
        return GradeRank.VeryGood;
    if (grade <= 2.50f)
        return GradeRank.Good;
    if (grade <= 3.00f)
        return GradeRank.Satisfactory;

    return GradeRank.Failed;
}

    /// <summary>Used by SceneTransition (portals, stairs) to move between the 3 maps.</summary>
    public void ChangeMap(string scenePath, string spawnName)
    {
        NextSpawnName = spawnName;
        // TODO: [Member 4] Add a fade transition before swapping scenes.
        GetTree().ChangeSceneToFile(scenePath);
    }
}
