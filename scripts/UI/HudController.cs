/*
 * FILE: HudController.cs
 * OWNER: Member 3 (core HUD wired by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: 320x180 HUD overlay: timer, stamina bar, guard alert, active violation, ability cooldown, interact prompt, task checklist, and inventory slots.
 *
 * TODO CHECKLIST:
 * - [x] GameManager.TimerTicked -> m:ss timer, red under 30 s, and the school clock under it (9:00 AM - 3:00 PM, 5-minute steps).
 * - [x] Player.StaminaChanged -> stamina bar; Player.InteractPromptChanged -> prompt label.
 * - [x] ViolationManager.ActiveViolation name (and "fixed" once cured).
 * - [x] Highest AlertState among guards (Guard.AlertStateChanged) as text.
 * - [x] Ability name and cooldown from Player.Ability every frame.
 * - [x] Objective line: next route checkpoints, then the exit portal (GameManager.CheckpointVisited); a borrowed ID goes back to Siomai ni Ki first.
 * - [x] Task checklist under the objective ([ ] / [x] with points), refreshed on GameManager.TaskCompleted.
 * - [x] Inventory bar (bottom center): 3 slots, 6 with the backpack, selected slot and its item name (InventorySystem.InventoryChanged).
 * - [ ] Swap the alert text for the suspicion eye art.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager, ViolationManager, Player, InventorySystem, Guard, ICharacterAbility, Task.cs, scenes/ui/hud.tscn.
 */
using System.Collections.Generic;
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.Inventory;

namespace OOPsiversity.UI;

public partial class HudController : CanvasLayer
{
    private Label _timerLabel;
    private Label _clockLabel;
    private ProgressBar _staminaBar;
    private Label _alertLabel;
    private Label _violationLabel;
    private Label _promptLabel;
    private Label _abilityLabel;
    private Label _objectiveLabel;
    private VBoxContainer _checklist;
    private HBoxContainer _inventoryBar;
    private Label _itemNameLabel;

    private GameManager _gameManager;
    private ViolationManager _violations;
    private Player _player;
    private readonly Dictionary<Guard, AlertState> _guardStates = new();

    public override void _Ready()
    {
        _timerLabel = GetNodeOrNull<Label>("%TimerLabel");
        _clockLabel = GetNodeOrNull<Label>("%ClockLabel");
        _staminaBar = GetNodeOrNull<ProgressBar>("%StaminaBar");
        _alertLabel = GetNodeOrNull<Label>("%AlertLabel");
        _violationLabel = GetNodeOrNull<Label>("%ViolationLabel");
        _promptLabel = GetNodeOrNull<Label>("%PromptLabel");
        _abilityLabel = GetNodeOrNull<Label>("%AbilityLabel");
        _objectiveLabel = GetNodeOrNull<Label>("%ObjectiveLabel");
        _checklist = GetNodeOrNull<VBoxContainer>("%Checklist");
        _inventoryBar = GetNodeOrNull<HBoxContainer>("%InventorySlots");
        _itemNameLabel = CreateItemNameLabel();

        _gameManager = GetNode<GameManager>("/root/GameManager");
        _violations = GetNode<ViolationManager>("/root/ViolationManager");
        _gameManager.TimerTicked += UpdateTimer;
        _violations.ViolationCured += UpdateViolation;
        _gameManager.CheckpointVisited += OnCheckpointVisited;
        _gameManager.TaskCompleted += OnTaskCompleted;
        _gameManager.TasksChanged += OnTasksChanged;

        UpdateTimer(_gameManager.IsRunActive ? _gameManager.TimeRemaining : (double)_gameManager.SelectedTimer);
        UpdateViolation();
        UpdateObjective();
        UpdateChecklist();
        UpdatePrompt("");

        // The player and guards are siblings in the map; wait one frame so they are all ready.
        CallDeferred(MethodName.ConnectToMap);
    }

    public override void _ExitTree()
    {
        // GameManager and ViolationManager are autoloads and outlive the HUD.
        _gameManager.TimerTicked -= UpdateTimer;
        _violations.ViolationCured -= UpdateViolation;
        _gameManager.CheckpointVisited -= OnCheckpointVisited;
        _gameManager.TaskCompleted -= OnTaskCompleted;
        _gameManager.TasksChanged -= OnTasksChanged;
    }

    private void ConnectToMap()
    {
        _player = GetTree().GetFirstNodeInGroup("player") as Player;
        if (_player != null)
        {
            _player.StaminaChanged += UpdateStamina;
            _player.InteractPromptChanged += UpdatePrompt;
            UpdateStamina(_player.Stamina, _player.MaxStamina);
            if (_player.Inventory != null)
                _player.Inventory.InventoryChanged += UpdateInventory;
            UpdateInventory();
        }

        foreach (var node in GetTree().GetNodesInGroup("guards"))
        {
            if (node is not Guard guard)
                continue;
            _guardStates[guard] = guard.State;
            guard.AlertStateChanged += state => UpdateSuspicion(guard, state);
        }
        RefreshAlert();
    }

    public override void _Process(double delta)
    {
        if (_abilityLabel == null || _player?.Ability == null)
            return;

        var ability = _player.Ability;
        _abilityLabel.Text = ability.IsActive ? $"F: {ability.DisplayName} ON"
            : ability.CooldownRemaining > 0 ? $"F: {ability.DisplayName} {Mathf.CeilToInt(ability.CooldownRemaining)}s"
            : $"F: {ability.DisplayName} ready";
    }

    public void UpdateTimer(double secondsRemaining)
    {
        if (_timerLabel == null)
            return;

        _timerLabel.Text = GameManager.FormatTime(secondsRemaining);
        if (_clockLabel != null)
            _clockLabel.Text = GameManager.FormatClock(_gameManager.ClockHours, 5);
        _timerLabel.Modulate = secondsRemaining <= 30 ? new Color(1f, 0.35f, 0.35f) : Colors.White;
    }

    public void UpdateStamina(float current, float max)
    {
        if (_staminaBar != null && max > 0)
            _staminaBar.Value = current / max * 100f;
    }

    private void UpdateSuspicion(Guard guard, AlertState state)
    {
        _guardStates[guard] = state;
        RefreshAlert();
    }

    /// <summary>Shows the most alert guard: nothing, "?" (suspicious) or "!" (chasing).</summary>
    private void RefreshAlert()
    {
        if (_alertLabel == null)
            return;

        AlertState highest = AlertState.Patrolling;
        foreach (var (guard, state) in _guardStates)
        {
            if (IsInstanceValid(guard) && state > highest)
                highest = state;
        }

        _alertLabel.Text = highest switch
        {
            AlertState.Chasing => "! CHASED",
            AlertState.Suspicious => "? Suspicious",
            _ => "",
        };
        _alertLabel.Modulate = highest == AlertState.Chasing ? new Color(1f, 0.35f, 0.35f) : new Color(1f, 0.85f, 0.3f);
    }

    private void UpdateViolation()
    {
        if (_violationLabel == null)
            return;

        var violation = _violations.ActiveViolation;
        _violationLabel.Text = violation == null ? ""
            : _violations.IsCured ? $"{violation.DisplayName} (fixed)"
            : violation.DisplayName;
    }

    private void OnCheckpointVisited(Checkpoint checkpoint) => UpdateObjective();

    private void OnTasksChanged()
    {
        UpdateObjective();
        UpdateChecklist();
    }

    private Label CreateItemNameLabel()
    {
        var label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(60, 144),
            Size = new Vector2(200, 12),
            Modulate = new Color(1f, 0.85f, 0.3f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        GetNodeOrNull<Control>("Root")?.AddChild(label);
        return label;
    }

    /// <summary>Redraws the slot boxes (3, or 6 with the backpack), centered at the bottom, and the selected item's name.</summary>
    private void UpdateInventory()
    {
        var inventory = _player?.Inventory;
        if (_inventoryBar == null || inventory == null)
            return;

        int count = inventory.SlotCount;
        while (_inventoryBar.GetChildCount() < count)
            _inventoryBar.AddChild(new InventorySlotView());
        while (_inventoryBar.GetChildCount() > count)
        {
            var extra = _inventoryBar.GetChild(_inventoryBar.GetChildCount() - 1);
            _inventoryBar.RemoveChild(extra);
            extra.QueueFree();
        }

        for (int i = 0; i < count; i++)
            _inventoryBar.GetChild<InventorySlotView>(i).Display(inventory.GetSlot(i), i == inventory.SelectedIndex, i + 1);

        const float gap = 2f;
        _inventoryBar.AddThemeConstantOverride("separation", (int)gap);
        float width = count * InventorySlotView.SlotSize + (count - 1) * gap;
        _inventoryBar.Position = new Vector2(160f - width / 2f, 158f);
        _inventoryBar.Size = new Vector2(width, InventorySlotView.SlotSize);

        Item selected = inventory.SelectedItem;
        if (_itemNameLabel != null)
            _itemNameLabel.Text = selected == null ? "" : selected.MakesNoise ? $"{selected.DisplayName} (hold E: throw)" : selected.DisplayName;
    }

    private void OnTaskCompleted(string taskId)    {
        UpdateObjective();
        UpdateChecklist();
    }

    /// <summary>One line per scenario task: "[ ] Buy coffee 15" or "[x] Buy coffee 15" in green.</summary>
    private void UpdateChecklist()
    {
        if (_checklist == null)
            return;

        foreach (var child in _checklist.GetChildren())
            child.QueueFree();

        foreach (var task in _gameManager.RunTasks)
        {
            var line = new Label
            {
                Text = $"{(task.IsCompleted ? "[x]" : "[ ]")} {task.Description}  {task.Points}",
                Modulate = task.IsCompleted ? new Color(0.55f, 0.95f, 0.55f) : new Color(1f, 1f, 1f, 0.9f),
            };
            _checklist.AddChild(line);
        }
    }

    /// <summary>"Go: Bunzel 2F > Canteen" until the route is done, then "Escape: Portal 2".</summary>
    private void UpdateObjective()
    {
        if (_objectiveLabel == null)
            return;

        var scenario = _violations.ActiveScenario;
        if (scenario == null)
        {
            _objectiveLabel.Text = "";
            return;
        }

        var remaining = _gameManager.RemainingCheckpoints;
        string exit = Violations.Scenario.PortalName(scenario.ExitPortal);
        _objectiveLabel.Text = remaining.Count > 0 ? "Go: " + string.Join(" > ", remaining.ConvertAll(Violations.Scenario.CheckpointName))
            : !_gameManager.HasCompletedMainTask ? $"Do a task, then escape: {exit}"
            : _gameManager.HasOutstandingLoan ? "Return the borrowed ID to Siomai ni Ki"
            : $"Escape: {exit}";
    }

    public void UpdatePrompt(string prompt)
    {
        if (_promptLabel == null)
            return;

        _promptLabel.Text = prompt;
        _promptLabel.Visible = !string.IsNullOrEmpty(prompt);
    }
}
