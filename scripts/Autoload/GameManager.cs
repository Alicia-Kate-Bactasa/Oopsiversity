/*
 * FILE: GameManager.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Autoload that owns run state: selected character and ability, difficulty, countdown timer, private score, next spawn point, and the 1.0-5.0 grade calculation.
 *
 * TODO CHECKLIST:
 * - [ ] Implement StartRun(): store selections, set _timeRemaining from RunTimer, set base grade, load first map.
 * - [ ] Tick the timer in _Process, emit TimerTicked, and on 0:00 emit TimeExpired and load game_over.tscn (5.0 INC).
 * - [ ] Implement ApplyPullUp()/CalculateFinalGrade()/GetRank() and log every pull-up for the Report Card breakdown.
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
    public IReadOnlyList<(string Reason, float Amount)> PullUpLog => _pullUpLog;

    public override void _Process(double delta)
    {
        if (!_isRunActive)
            return;

        // TODO: [Member 3] Subtract delta, clamp at 0, emit TimerTicked, handle expiry.
    }

    public void StartRun(CharacterId character, AbilityId ability, Difficulty difficulty, RunTimer timer)
    {
        // TODO: [Member 3] Store selections, reset _pullUpLog, set _timeRemaining = (double)timer,
        //       set the base grade (decide per difficulty), ask ViolationManager to roll a violation,
        //       then ChangeMap("res://scenes/maps/outside_street.tscn", "Default").
    }

    /// <summary>Pull-ups improve (lower) the grade. Pass positive amounts, e.g. 0.25f.</summary>
    public void ApplyPullUp(float amount, string reason)
    {
        // TODO: [Member 3] _totalScore -= amount; clamp to BestGrade; log; emit GradeChanged.
    }

    public void ReportCaught(string reason)
    {
        // TODO: [Member 3] Stop the run, set grade to 5.0 INC, emit RunFailed, load game_over.tscn.
    }

    public float CalculateFinalGrade()
    {
        // TODO: [Member 3] Apply task completion / violation-cured rules before clamping.
        return Mathf.Clamp(_totalScore, BestGrade, FailingGrade);
    }

    public GradeRank GetRank(float grade)
    {
        // TODO: [Member 3] Confirm thresholds with the team (see GameEnums.GradeRank comments).
        return GradeRank.Incomplete;
    }

    /// <summary>Used by SceneTransition (portals, stairs) to move between the 3 maps.</summary>
    public void ChangeMap(string scenePath, string spawnName)
    {
        NextSpawnName = spawnName;
        // TODO: [Member 4] Add a fade transition before swapping scenes.
        GetTree().ChangeSceneToFile(scenePath);
    }
}
