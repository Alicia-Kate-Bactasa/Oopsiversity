/*
 * FILE: GameManager.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Autoload that owns run state: selected character and ability, difficulty, countdown timer, private score, next spawn point, and the 1.0-5.0 grade calculation.
 *
 * TODO CHECKLIST:
 * - [x] StartRun(): store selections, roll the scenario, open the roulette/briefing. BeginScenario() (briefing's Start) starts the timer at the scenario's start portal.
 * - [x] CompleteTask(id): marks a "do" task done (TaskSpot). Collect tasks follow the inventory (RefreshCollectTasks).
 * - [x] Task points (Points / 100 each) are added as pull-ups when the run is completed, for tasks done at that moment.
 * - [x] Inventory (RunInventory) owned here so it survives map changes; 2 random backpack hiding spots per run.
 * - [x] Checkpoints (VisitCheckpoint / RemainingCheckpoints) and CanExtract for the scenario's exit portal (ExitGate).
 * - [x] Tick the timer in _Process, emit TimerTicked, and on 0:00 emit TimeExpired and load game_over.tscn (5.0 INC).
 * - [x] Remember LastFailReason for the Game Over screen; RestartRun() for its Retry button.
 * - [x] Implement ApplyPullUp()/CalculateFinalGrade()/GetRank() and log every pull-up for the Report Card breakdown.
 * - [x] Run tasks (RegisterRunTasks / HasCompletedMainTask) for the ExitGate objective check.
 * - [x] CompleteRun(): time-left and cured-violation pull-ups, final grade rounded to 0.1, SaveManager best, report_card.tscn.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: HudController (TimerTicked, GradeChanged), MapController (NextSpawnName), SceneTransition (ChangeMap), ExitGate & ReportCard (CalculateFinalGrade), SaveManager (high scores), ViolationManager (difficulty).
 */
using System.Collections.Generic;
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Inventory;
using OOPsiversity.Violations;

namespace OOPsiversity.Autoload;

/// <summary>Autoload name: GameManager (see project.godot).</summary>
public partial class GameManager : Node
{
    public const float BestGrade = 1.0f;
    public const float FailingGrade = 5.0f;
    public const float StartingGrade = 3.0f;
    public const float MaxTimeBonus = 0.5f;   // finishing with the whole timer left
    public const float CureBonus = 0.25f;     // fixing your violation before leaving
    public const string ReportCardScene = "res://scenes/ui/report_card.tscn";
    public const string ScenarioRevealScene = "res://scenes/ui/scenario_reveal.tscn";
    public const string StreetScene = "res://scenes/maps/outside_street.tscn";
    public static readonly string[] MapScenes = { StreetScene, "res://scenes/maps/bunzel_1f.tscn", "res://scenes/maps/bunzel_2f.tscn" };
    public const string BackpackSpotScene = "res://scenes/interactables/backpack_spot.tscn";
    public const int BackpacksPerRun = 2;

    /// <summary>Escaping needs at least one scenario task done (TaskSpots in the maps).</summary>
    public const bool RequireTaskToExtract = true;

    // TODO: [Member 3] Emit every frame (or once per second) while a run is active.
    [Signal] public delegate void TimerTickedEventHandler(double secondsRemaining);

    // TODO: [Member 3] Emit once when the timer reaches 0:00, then show game_over.tscn.
    [Signal] public delegate void TimeExpiredEventHandler();

    // TODO: [Member 3] Emit whenever ApplyPullUp() changes the running grade.
    [Signal] public delegate void GradeChangedEventHandler(float currentGrade);

    // TODO: [Member 3] Emit when the player is caught (Guard calls ReportCaught()).
    [Signal] public delegate void RunFailedEventHandler(string reason);

    /// <summary>Emitted when the player reaches a checkpoint of the scenario's route for the first time.</summary>
    [Signal] public delegate void CheckpointVisitedEventHandler(Checkpoint checkpoint);

    /// <summary>Emitted when a scenario task is completed (HUD checklist, objective line).</summary>
    [Signal] public delegate void TaskCompletedEventHandler(string taskId);

    /// <summary>Emitted when any task's done/not-done state changes (collect tasks un-tick when the item leaves the inventory).</summary>
    [Signal] public delegate void TasksChangedEventHandler();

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
    private readonly List<Task> _runTasks = new();
    private readonly HashSet<Checkpoint> _visitedCheckpoints = new();
    private RunInventory _inventory = new();
    private readonly RandomNumberGenerator _rng = new();
    private float _lastFinalGrade = FailingGrade;
    private bool _lastRunWasNewBest;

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
    public IReadOnlyList<Task> RunTasks => _runTasks;

    /// <summary>This run's inventory (slots, backpack, items on the floor). A new one every run.</summary>
    public RunInventory Inventory => _inventory;

    /// <summary>Grade of the last finished run (shown on the Report Card).</summary>
    public float LastFinalGrade => _lastFinalGrade;
    public bool LastRunWasNewBest => _lastRunWasNewBest;

    /// <summary>ExitGate objective: at least one main task done. True while the run has no tasks registered yet.</summary>
    public bool HasCompletedMainTask => _runTasks.Count == 0 || _runTasks.Exists(task => task.IsCompleted);

    private Scenario ActiveScenario => GetNode<ViolationManager>("/root/ViolationManager").ActiveScenario;

    /// <summary>Route checkpoints of the active scenario not reached yet, in route order.</summary>
    public List<Checkpoint> RemainingCheckpoints
    {
        get
        {
            var remaining = new List<Checkpoint>();
            if (ActiveScenario != null)
                foreach (var checkpoint in ActiveScenario.Checkpoints)
                    if (!_visitedCheckpoints.Contains(checkpoint))
                        remaining.Add(checkpoint);
            return remaining;
        }
    }

    /// <summary>ExitGate: the run may end at the scenario's exit portal (route done, and a task done once step 5 turns that on).</summary>
    public bool CanExtract => _isRunActive && RemainingCheckpoints.Count == 0 && (!RequireTaskToExtract || HasCompletedMainTask);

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

    /// <summary>Last setup screen: stores the picks, rolls the scenario and shows the roulette + briefing. The timer starts in BeginScenario().</summary>
    public void StartRun(CharacterId character, AbilityId ability, Difficulty difficulty, RunTimer timer)
    {
        _selectedCharacter = character;
        _selectedAbility = ability;
        _currentDifficulty = difficulty;
        _selectedTimer = timer;
        _isRunActive = false;

        GetNode<ViolationManager>("/root/ViolationManager").RollScenario(difficulty);
        GetTree().ChangeSceneToFile(ScenarioRevealScene);
    }

    /// <summary>Briefing's Start button: resets the run, registers the scenario's tasks and drops the player outside its start portal.</summary>
    public void BeginScenario()
    {
        _pullUpLog.Clear();
        _visitedCheckpoints.Clear();
        _lastRunWasNewBest = false;
        _lastFailReason = "";
        _timeRemaining = (double)_selectedTimer;

        // Every run starts at 3.0; tasks, time left and curing the violation pull it up toward 1.0.
        _totalScore = StartingGrade;

        var scenario = ActiveScenario;
        RegisterRunTasks(scenario != null ? scenario.CreateTasks() : System.Array.Empty<Task>());
        _inventory = new RunInventory();
        _inventory.SetBackpackSpots(PickBackpackSpots());
        _isRunActive = true;

        EmitSignal(SignalName.TimerTicked, _timeRemaining);
        EmitSignal(SignalName.GradeChanged, _totalScore);

        string spawn = scenario != null ? $"Start{scenario.StartPortal}" : "Default";
        ChangeMap(StreetScene, spawn);
    }

    /// <summary>TaskSpot: completes the run's task with this id and pulls the grade up by its Points / 100.</summary>
    public void CompleteTask(string taskId)
    {
        if (!_isRunActive)
            return;

        var task = _runTasks.Find(t => t.Id == taskId);
        if (task == null || task.IsCompleted || !task.TryComplete(null))
            return;

        EmitSignal(SignalName.TaskCompleted, taskId);
        EmitSignal(SignalName.TasksChanged);
    }

    /// <summary>InventorySystem calls this after every change: a collect task is done only while its item is in the inventory.</summary>
    public void RefreshCollectTasks()
    {
        bool changed = false;
        foreach (var task in _runTasks)
        {
            if (task.RequiredItem == null)
                continue;
            bool held = _inventory.Contains(task.RequiredItem.Id);
            if (held != task.IsCompleted)
            {
                task.SetCompleted(held);
                changed = true;
            }
        }
        if (changed)
            EmitSignal(SignalName.TasksChanged);
    }

    /// <summary>"res://scenes/maps/bunzel_1f.tscn|Interactables/BackpackSpots/library" -> "bunzel_1f/library" for the debug print.</summary>
    private static string ShortSpotName(string key)
    {
        string[] parts = key.Split('|');
        string map = parts[0].GetFile().GetBaseName();
        string node = parts.Length > 1 ? parts[1].GetFile() : key;
        return $"{map}/{node}";
    }

    /// <summary>Finds every backpack_spot.tscn placed in the 3 maps (without loading them into the tree) and picks 2 at random.</summary>
    private List<string> PickBackpackSpots()
    {
        var spots = new List<string>();
        foreach (string map in MapScenes)
        {
            var state = GD.Load<PackedScene>(map)?.GetState();
            if (state == null)
                continue;
            for (int i = 0; i < state.GetNodeCount(); i++)
                if (state.GetNodeInstance(i)?.ResourcePath == BackpackSpotScene)
                    spots.Add(RunInventory.MakeKey(map, state.GetNodePath(i).ToString()));
        }

        _rng.Randomize();
        var picked = new List<string>();
        while (picked.Count < BackpacksPerRun && spots.Count > 0)
        {
            int index = _rng.RandiRange(0, spots.Count - 1);
            picked.Add(spots[index]);
            spots.RemoveAt(index);
        }
        // Shows in Godot's Output panel, handy for testing where the backpacks are this run.
        GD.Print($"[Backpack] {picked.Count} of {picked.Count + spots.Count} spots hold a backpack this run: {string.Join(", ", picked.ConvertAll(ShortSpotName))}");
        return picked;
    }

    /// <summary>MapController (Bunzel floors) and CheckpointArea (Canteen) report the places the player reaches.</summary>
    public void VisitCheckpoint(Checkpoint checkpoint)
    {
        if (!_isRunActive || checkpoint == Checkpoint.None || !_visitedCheckpoints.Add(checkpoint))
            return;
        EmitSignal(SignalName.CheckpointVisited, (int)checkpoint);
    }
    /// <summary>Retry button: same character, ability, difficulty and timer; the roulette spins a new scenario.</summary>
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

    /// <summary>Called when the scenario starts (step 4/5): the run's main tasks, reset so shared Resources start fresh.</summary>
    public void RegisterRunTasks(IEnumerable<Task> tasks)
    {
        _runTasks.Clear();
        foreach (var task in tasks)
        {
            task.ResetProgress();
            _runTasks.Add(task);
        }
    }

    /// <summary>ExitGate: the player got out with the objective done. Adds the end-of-run pull-ups, saves the best grade and opens the Report Card.</summary>
    public float CompleteRun()
    {
        if (!_isRunActive)
            return _lastFinalGrade;

        foreach (var task in _runTasks)
            if (task.IsCompleted)
                ApplyPullUp(task.Points / 100f, task.Description);

        float timeLeft = (float)(_timeRemaining / (double)_selectedTimer);
        float timeBonus = Mathf.Snapped(MaxTimeBonus * timeLeft, 0.01f);
        if (timeBonus > 0)
            ApplyPullUp(timeBonus, $"Time left ({FormatTime(_timeRemaining)})");

        if (GetNode<ViolationManager>("/root/ViolationManager").IsCured)
            ApplyPullUp(CureBonus, "Fixed your violation");

        _isRunActive = false;
        _lastFinalGrade = CalculateFinalGrade();
        _lastRunWasNewBest = GetNode<SaveManager>("/root/SaveManager").TrySubmitScore(_currentDifficulty, _selectedTimer, _lastFinalGrade);

        ChangeMap(ReportCardScene, "Default");
        return _lastFinalGrade;
    }

    public static string FormatTime(double seconds)
    {
        int total = Mathf.CeilToInt(seconds);
        return $"{total / 60}:{total % 60:00}";
    }

   public float CalculateFinalGrade()
{
    // Grades are shown to one decimal (1.0, 1.1 ... 5.0).
    return Mathf.Clamp(Mathf.Snapped(_totalScore, 0.1f), BestGrade, FailingGrade);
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
