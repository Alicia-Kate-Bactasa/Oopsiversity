/*
 * FILE: HudController.cs
 * OWNER: Member 3 (core HUD wired by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: 320x180 pixel HUD overlay, built in code with the pixel boxes in assets/ui/px/: mission panel (violation, objective, task checklist),
 *          timer plaque, guard alert pill, interact prompt with a key cap, stamina bar, ability slot with cooldown shade, and the hotbar.
 *
 * TODO CHECKLIST:
 * - [x] GameManager.TimerTicked -> m:ss timer plaque (turns red and pulses under 30 s) and the school clock under it (9:00 AM - 3:00 PM, 5-minute steps).
 * - [x] Player.StaminaChanged -> segmented stamina bar (green / gold / red); Player.InteractPromptChanged -> prompt pill ("E: ..." shows an E key cap).
 * - [x] ViolationManager.ActiveViolation name (and "fixed" once cured).
 * - [x] Highest AlertState among guards (Guard.AlertStateChanged) as a pill that pops when it changes.
 * - [x] Ability slot from Player.Ability every frame: READY (gold, pulsing name), ON, or cooldown with a shrinking shade.
 * - [x] Objective line: next route checkpoints, then the exit portal (GameManager.CheckpointVisited); a borrowed ID goes back to Siomai ni Ki first.
 * - [x] Task checklist with checkboxes and points, refreshed on GameManager.TaskCompleted (the panel flashes).
 * - [x] Mission card centered with an X; minimized it is a notepad icon top-left (click it, or hold Tab to peek). Remembered across maps.
 * - [x] Hotbar (bottom center): 3 slots, 6 with the backpack, selected slot rises, item name pill (InventorySystem.InventoryChanged).
 * - [x] Panels slide in when the map loads.
 * - [x] Danger vignette (red edges pulse when chased or under 30 s), "TASK DONE +N" toast, throw charge meter (hold E).
 * - [x] Sounds: task done, checkpoint, guard "?" / "!", last-10-seconds tick, ability ready again (SoundManager).
 * - [x] Adds the pause menu (pause_menu.tscn / PauseMenu.cs) so every map can be paused with Esc.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager, ViolationManager, Player, InventorySystem, Guard, ICharacterAbility, Task.cs, UiKit.cs, scenes/ui/hud.tscn.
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
    private static readonly Color Cream = new(0.96f, 0.93f, 0.85f);
    private static readonly Color Gold = new(1f, 0.85f, 0.3f);
    private static readonly Color Red = new(1f, 0.42f, 0.42f);
    private static readonly Color Green = new(0.55f, 0.95f, 0.65f);
    private static readonly Color Pink = new(1f, 0.6f, 0.75f);
    private static readonly Color Sky = new(0.7f, 0.88f, 1f);

    // Danger vignette: red screen edges that pulse when the timer is low or a guard is chasing.
    private TextureRect _vignette;
    private Tween _vignettePulse;
    private float _danger;

    // "TASK DONE" toast under the timer.
    private Panel _toast;
    private Label _toastLabel;
    private Tween _toastTween;

    // Throw charge meter (hold E with an item selected).
    private Panel _throwMeter;
    private ColorRect _throwFill;
    private float _holdTime;
    private const float MeterWidth = 40f;

    private enum AbilityState { None, Ready, Active, Cooling }

    private Control _root;
    private PanelContainer _missionPanel;
    private Label _violationLabel;
    private Label _objectiveLabel;
    private VBoxContainer _checklist;

    private Panel _timerPlaque;
    private Label _timerLabel;
    private Label _clockLabel;
    private bool _urgent;
    private Tween _urgentPulse;

    private Panel _alertPill;
    private Label _alertLabel;
    private AlertState _shownAlert = AlertState.Patrolling;

    private Panel _promptPill;
    private Panel _promptKey;
    private Label _promptKeyLabel;
    private Label _promptLabel;
    private string _shownPrompt = "";
    private Tween _keyBob;

    private Panel _staminaBack;
    private ColorRect _staminaFill;
    private const float StaminaWidth = 46f;

    private Panel _abilityPanel;
    private Label _abilityName;
    private ColorRect _abilityShade;
    private TextureRect _abilityIcon;
    private AbilityState _abilityState = AbilityState.None;

    private HBoxContainer _inventoryBar;
    private Panel _itemPill;
    private Label _itemNameLabel;
    private Label _itemHintLabel;

    private GameManager _gameManager;
    private ViolationManager _violations;
    private Player _player;
    private readonly Dictionary<Guard, AlertState> _guardStates = new();

    public override void _Ready()
    {
        _root = GetNode<Control>("Root");
        BuildVignette();
        BuildMissionPanel();
        BuildTimer();
        BuildAlertPill();
        BuildPrompt();
        BuildStamina();
        BuildAbilitySlot();
        BuildHotbar();
        BuildToast();
        BuildThrowMeter();
        AddChild(GD.Load<PackedScene>("res://scenes/ui/pause_menu.tscn").Instantiate()); // Esc pauses the run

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

        SlideIn();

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

    // ── Building the layout (320x180) ──

    private Panel AddPanel(Control parent, string style, Vector2 position, Vector2 size, Color fallbackFill, Color fallbackBorder)
    {
        var panel = new Panel { Position = position, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", UiKit.Pixel(style, fallbackFill, fallbackBorder));
        parent.AddChild(panel);
        return panel;
    }

    private void SetPanelStyle(Panel panel, string style, Color fallbackFill, Color fallbackBorder)
        => panel.AddThemeStyleboxOverride("panel", UiKit.Pixel(style, fallbackFill, fallbackBorder));

    private void BuildVignette()
    {
        var gradient = new Gradient
        {
            Colors = new[] { new Color(0.85f, 0.05f, 0.1f, 0f), new Color(0.85f, 0.05f, 0.1f, 0f), new Color(0.85f, 0.05f, 0.1f, 0.75f) },
            Offsets = new[] { 0f, 0.55f, 1f },
        };
        _vignette = new TextureRect
        {
            Texture = new GradientTexture2D { Gradient = gradient, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 64, Height = 36 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            Size = new Vector2(320, 180),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(1, 1, 1, 0),
        };
        _root.AddChild(_vignette); // first child: drawn under every panel
    }

    private void BuildToast()
    {
        _toast = AddPanel(_root, "hud_gold", new Vector2(100, 36), new Vector2(120, 15), new Color(0.32f, 0.26f, 0.06f), Gold);
        _toast.PivotOffset = _toast.Size / 2;
        _toast.Visible = false;
        _toastLabel = UiKit.FillCentered(UiKit.Text("", 8, Gold, HorizontalAlignment.Center));
        _toast.AddChild(_toastLabel);
    }

    private void BuildThrowMeter()
    {
        _throwMeter = AddPanel(_root, "hud_slot", new Vector2(160 - MeterWidth / 2 - 2, 112), new Vector2(MeterWidth + 4, 9), new Color(0.11f, 0.08f, 0.19f, 0.9f), new Color(0.54f, 0.5f, 0.66f));
        _throwMeter.Visible = false;
        _throwFill = new ColorRect { Color = Gold, Position = new Vector2(2, 2), Size = new Vector2(0, 5), MouseFilter = Control.MouseFilterEnum.Ignore };
        _throwMeter.AddChild(_throwFill);
    }

    // ── Mission card: centered with an X; closed, it shrinks to a notepad icon top-left. Click the icon to open it again,
    //    or hold Tab to peek (release to put it away). ──

    private static readonly Vector2 ScreenSize = new(320, 180);
    private const string MissionIconPath = "res://assets/tiles/Items_Collectible/Clipboard.png";

    private Button _missionIcon;
    private bool _missionOpen = true;
    private bool _tabPeek;    // opened by holding Tab: closes again on release
    private bool _tabCloses;  // Tab pressed while the card was already open: release closes it
    private Tween _missionTween;

    private void BuildMissionPanel()
    {
        _missionPanel = new PanelContainer { CustomMinimumSize = new Vector2(118, 0), ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        _missionPanel.AddThemeStyleboxOverride("panel", UiKit.Pixel("hud_panel", new Color(0.08f, 0.06f, 0.12f, 0.9f), new Color(0.8f, 0.75f, 0.62f)));
        _missionPanel.ZIndex = 5; // above the timer and the hotbar
        _missionPanel.Resized += CenterMissionPanel;
        _root.AddChild(_missionPanel);

        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (string side in new[] { "left", "right" })
            margin.AddThemeConstantOverride($"margin_{side}", 5);
        margin.AddThemeConstantOverride("margin_top", 3);
        margin.AddThemeConstantOverride("margin_bottom", 4);
        _missionPanel.AddChild(margin);

        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 1);
        margin.AddChild(column);

        var header = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var title = HudText("MISSION", Gold);
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(title);
        header.AddChild(BuildCloseButton());
        column.AddChild(header);

        _violationLabel = HudText("", Pink);
        _violationLabel.CustomMinimumSize = new Vector2(106, 0);
        _violationLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_violationLabel);

        _objectiveLabel = HudText("", Sky);
        _objectiveLabel.CustomMinimumSize = new Vector2(106, 0);
        _objectiveLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(_objectiveLabel);

        column.AddChild(new ColorRect { Color = new Color(1, 1, 1, 0.2f), CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

        _checklist = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _checklist.AddThemeConstantOverride("separation", 0);
        column.AddChild(_checklist);

        column.AddChild(HudText("X or Tab: hide", new Color(Cream, 0.5f), HorizontalAlignment.Center));

        BuildMissionIcon();
        bool open = !(GetNodeOrNull<GameManager>("/root/GameManager")?.MissionCardMinimized ?? false);
        _missionOpen = open;
        _missionPanel.Visible = open;
        _missionIcon.Visible = !open;
    }

    private Button BuildCloseButton()
    {
        var close = new Button
        {
            CustomMinimumSize = new Vector2(12, 12),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            FocusMode = Control.FocusModeEnum.None, // keep Tab free for the peek
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        close.AddThemeStyleboxOverride("normal", UiKit.Pixel("hud_alarm", new Color(0.36f, 0.06f, 0.12f), Red));
        close.AddThemeStyleboxOverride("hover", UiKit.Pixel("hud_gold", new Color(0.32f, 0.26f, 0.06f), Gold));
        close.AddThemeStyleboxOverride("pressed", UiKit.Pixel("hud_gold", new Color(0.32f, 0.26f, 0.06f), Gold));
        close.AddChild(UiKit.FillCentered(UiKit.Text("x", 8, Colors.White, HorizontalAlignment.Center)));
        close.Pressed += () => SetMissionOpen(false, remember: true);
        return close;
    }

    /// <summary>Top-left notepad button shown while the card is minimized, with a Tab key cap.</summary>
    private void BuildMissionIcon()
    {
        _missionIcon = new Button
        {
            Position = new Vector2(4, 4),
            Size = new Vector2(42, 20),
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        _missionIcon.PivotOffset = _missionIcon.Size / 2;
        _missionIcon.AddThemeStyleboxOverride("normal", UiKit.Pixel("hud_panel", new Color(0.08f, 0.06f, 0.12f, 0.82f), new Color(0.8f, 0.75f, 0.62f)));
        _missionIcon.AddThemeStyleboxOverride("hover", UiKit.Pixel("hud_gold", new Color(0.32f, 0.26f, 0.06f), Gold));
        _missionIcon.AddThemeStyleboxOverride("pressed", UiKit.Pixel("hud_gold", new Color(0.32f, 0.26f, 0.06f), Gold));
        _missionIcon.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(MissionIconPath),
            Position = new Vector2(2, 2),
            Size = new Vector2(16, 16),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear, // halves the 32x32 art cleanly
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        var key = AddPanel(_missionIcon, "hud_key_gold", new Vector2(19, 4), new Vector2(20, 12), Gold, UiKit.Ink);
        key.AddChild(UiKit.FillCentered(UiKit.Text("Tab", 8, new Color(0.1f, 0.07f, 0.15f), HorizontalAlignment.Center)));
        _missionIcon.Pressed += () => SetMissionOpen(true, remember: true);
        _root.AddChild(_missionIcon);
    }

    private void CenterMissionPanel()
    {
        // Centered, but kept below the timer plaque (bottom at y 33) when there is room.
        float x = Mathf.Round((ScreenSize.X - _missionPanel.Size.X) / 2f);
        float y = Mathf.Round((ScreenSize.Y - _missionPanel.Size.Y) / 2f);
        y = Mathf.Max(4f, Mathf.Min(Mathf.Max(y, 36f), ScreenSize.Y - 4f - _missionPanel.Size.Y));
        _missionPanel.Position = new Vector2(x, y);
        _missionPanel.PivotOffset = _missionPanel.Size / 2f;
    }

    /// <summary>Opens or minimizes the card. remember = the player chose it (X / icon / Tab tap), so it carries to the next map.</summary>
    private void SetMissionOpen(bool open, bool remember)
    {
        if (remember)
            _gameManager?.SetMissionCardMinimized(!open);
        if (open == _missionOpen)
            return;
        _missionOpen = open;
        SoundManager.Play(SoundManager.Sfx.Paper);

        _missionTween?.Kill();
        _missionTween = CreateTween().SetParallel();
        if (open)
        {
            _missionIcon.Hide();
            _missionPanel.Show();
            _missionPanel.Scale = new Vector2(0.85f, 0.85f);
            _missionPanel.Modulate = new Color(1, 1, 1, 0);
            _missionTween.TweenProperty(_missionPanel, "scale", Vector2.One, 0.16f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            _missionTween.TweenProperty(_missionPanel, "modulate", Colors.White, 0.1f);
        }
        else
        {
            _missionTween.TweenProperty(_missionPanel, "scale", new Vector2(0.85f, 0.85f), 0.1f);
            _missionTween.TweenProperty(_missionPanel, "modulate", new Color(1, 1, 1, 0), 0.1f);
            _missionTween.Chain().TweenCallback(Callable.From(_missionPanel.Hide));
            _missionIcon.Show();
            _missionIcon.Scale = new Vector2(1.25f, 1.25f);
            _missionTween.TweenProperty(_missionIcon, "scale", Vector2.One, 0.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
    }

    /// <summary>Hold Tab: peek at the card, release to put it away. Tab while it is open (and released): minimize.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey key || key.Echo || (key.PhysicalKeycode != Key.Tab && key.Keycode != Key.Tab))
            return;
        GetViewport().SetInputAsHandled();

        if (key.Pressed)
        {
            if (!_missionOpen)
            {
                _tabPeek = true;
                SetMissionOpen(true, remember: false);
            }
            else
            {
                _tabCloses = true;
            }
            return;
        }

        if (_tabPeek || _tabCloses)
            SetMissionOpen(false, remember: _tabCloses);
        _tabPeek = false;
        _tabCloses = false;
    }

    private static Label HudText(string text, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
        => UiKit.Text(text, 8, color, align);

    private void BuildTimer()
    {
        _timerPlaque = AddPanel(_root, "hud_panel", new Vector2(128, 3), new Vector2(64, 30), new Color(0.08f, 0.06f, 0.12f, 0.82f), new Color(0.8f, 0.75f, 0.62f));
        _timerPlaque.PivotOffset = _timerPlaque.Size / 2;
        _timerLabel = UiKit.Text("5:00", 16, Colors.White, HorizontalAlignment.Center, new Vector2(0, 0), new Vector2(64, 18));
        _clockLabel = UiKit.Text("9:00 AM", 8, Gold, HorizontalAlignment.Center, new Vector2(0, 19), new Vector2(64, 10));
        _timerPlaque.AddChild(_timerLabel);
        _timerPlaque.AddChild(_clockLabel);
    }

    private void BuildAlertPill()
    {
        _alertPill = AddPanel(_root, "hud_alarm", new Vector2(212, 4), new Vector2(104, 15), new Color(0.36f, 0.06f, 0.12f), Red);
        _alertPill.PivotOffset = _alertPill.Size / 2;
        _alertPill.Visible = false;
        _alertLabel = UiKit.FillCentered(UiKit.Text("", 8, Colors.White));
        _alertPill.AddChild(_alertLabel);
    }

    private void BuildPrompt()
    {
        _promptPill = AddPanel(_root, "hud_panel", new Vector2(0, 124), new Vector2(60, 15), new Color(0.08f, 0.06f, 0.12f, 0.9f), new Color(0.8f, 0.75f, 0.62f));
        _promptPill.Visible = false;

        // Gold key cap with a dark E that bobs like it is being pressed.
        _promptKey = AddPanel(_promptPill, "hud_key_gold", new Vector2(2, 1), new Vector2(13, 13), Gold, UiKit.Ink);
        _promptKeyLabel = UiKit.FillCentered(UiKit.Text("E", 8, new Color(0.1f, 0.07f, 0.15f), HorizontalAlignment.Center));
        _promptKey.AddChild(_promptKeyLabel);

        _promptLabel = UiKit.Text("", 8, Colors.White);
        _promptPill.AddChild(_promptLabel);
    }

    private void BuildStamina()
    {
        _root.AddChild(UiKit.Text("RUN", 8, Cream, HorizontalAlignment.Left, new Vector2(5, 167), new Vector2(20, 10)));

        _staminaBack = AddPanel(_root, "hud_slot", new Vector2(24, 164), new Vector2(52, 12), new Color(0.11f, 0.08f, 0.19f, 0.9f), new Color(0.54f, 0.5f, 0.66f));
        _staminaFill = new ColorRect { Color = Green, Position = new Vector2(3, 3), Size = new Vector2(StaminaWidth, 6), MouseFilter = Control.MouseFilterEnum.Ignore };
        _staminaBack.AddChild(_staminaFill);
        for (int i = 1; i < 4; i++) // segment dividers
            _staminaBack.AddChild(new ColorRect { Color = new Color(0.08f, 0.06f, 0.12f), Position = new Vector2(3 + StaminaWidth * i / 4f, 3), Size = new Vector2(1, 6), MouseFilter = Control.MouseFilterEnum.Ignore });
    }

    private void BuildAbilitySlot()
    {
        _abilityPanel = AddPanel(_root, "hud_slot", new Vector2(224, 156), new Vector2(92, 20), new Color(0.11f, 0.08f, 0.19f, 0.9f), new Color(0.54f, 0.5f, 0.66f));
        _abilityPanel.PivotOffset = _abilityPanel.Size / 2;

        _abilityShade = new ColorRect { Color = new Color(0, 0, 0, 0.55f), Position = new Vector2(2, 2), Size = new Vector2(88, 16), MouseFilter = Control.MouseFilterEnum.Ignore };
        _abilityPanel.AddChild(_abilityShade);

        var key = AddPanel(_abilityPanel, "hud_key_gold", new Vector2(2, 3), new Vector2(13, 14), Gold, UiKit.Ink);
        key.AddChild(UiKit.FillCentered(UiKit.Text("F", 8, new Color(0.1f, 0.07f, 0.15f), HorizontalAlignment.Center)));

        _abilityIcon = new TextureRect
        {
            Position = new Vector2(17, 4),
            Size = new Vector2(12, 12),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _abilityPanel.AddChild(_abilityIcon);

        // One small label: the ability name when ready, "ON" while it runs, the seconds left while it cools down.
        _abilityName = UiKit.Text("", 8, Colors.White, HorizontalAlignment.Left, new Vector2(32, 7), new Vector2(58, 10));
        _abilityName.AutowrapMode = TextServer.AutowrapMode.WordSmart; // wraps if a name is ever too long
        _abilityName.ClipText = true; // and never spills out of the slot
        _abilityPanel.AddChild(_abilityName);
        _abilityPanel.Visible = false;
    }

    private void BuildHotbar()
    {
        _inventoryBar = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _inventoryBar.AddThemeConstantOverride("separation", 2);
        _root.AddChild(_inventoryBar);

        _itemPill = AddPanel(_root, "hud_panel", new Vector2(0, 138), new Vector2(60, 14), new Color(0.08f, 0.06f, 0.12f, 0.9f), new Color(0.8f, 0.75f, 0.62f));
        _itemPill.Visible = false;
        _itemNameLabel = UiKit.Text("", 8, Gold, HorizontalAlignment.Center);
        _itemHintLabel = UiKit.Text("", 8, new Color(0.82f, 0.77f, 0.68f), HorizontalAlignment.Center);
        _itemPill.AddChild(_itemNameLabel);
        _itemPill.AddChild(_itemHintLabel);
    }

    /// <summary>Panels slide in from their screen edges when the map loads.</summary>
    private void SlideIn()
    {
        (Control node, Vector2 offset)[] moves =
        {
            (_missionIcon, new Vector2(-60, 0)),
            (_timerPlaque, new Vector2(0, -40)),
            (_abilityPanel, new Vector2(100, 0)),
            (_staminaBack, new Vector2(0, 30)),
        };
        var tween = CreateTween().SetParallel();
        foreach (var (node, offset) in moves)
        {
            Vector2 rest = node.Position;
            node.Position = rest + offset;
            tween.TweenProperty(node, "position", rest, 0.45f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
    }

    // ── Wiring to the map ──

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
        UpdateThrowMeter((float)delta);

        if (_player?.Ability == null)
            return;

        var ability = _player.Ability;
        _abilityPanel.Visible = true;
        if (_abilityIcon.Texture == null)
            _abilityIcon.Texture = AbilityIcon(_gameManager.SelectedAbility);

        AbilityState state = ability.IsActive ? AbilityState.Active : ability.CooldownRemaining > 0 ? AbilityState.Cooling : AbilityState.Ready;
        if (state != _abilityState)
        {
            if (state == AbilityState.Ready && _abilityState == AbilityState.Cooling)
                SoundManager.Play(SoundManager.Sfx.AbilityReady);
            _abilityState = state;
            switch (state)
            {
                case AbilityState.Active:
                    SetPanelStyle(_abilityPanel, "hud_gold", new Color(0.32f, 0.26f, 0.06f), Gold);
                    break;
                case AbilityState.Cooling:
                    SetPanelStyle(_abilityPanel, "hud_slot", new Color(0.11f, 0.08f, 0.19f, 0.9f), new Color(0.54f, 0.5f, 0.66f));
                    break;
                default:
                    SetPanelStyle(_abilityPanel, "hud_slot_sel", new Color(0.18f, 0.14f, 0.27f, 0.95f), Gold);
                    PopPanel(_abilityPanel, 1.15f); // ready again: little pop
                    break;
            }
        }

        switch (state)
        {
            case AbilityState.Active:
                _abilityName.Text = "ON";
                _abilityName.Modulate = Gold;
                _abilityShade.Visible = false;
                break;
            case AbilityState.Cooling:
                _abilityName.Text = $"{Mathf.CeilToInt(ability.CooldownRemaining)}s";
                _abilityName.Modulate = new Color(1, 1, 1, 0.7f);
                _abilityShade.Visible = true;
                _abilityShade.Size = new Vector2(88f * Mathf.Clamp(ability.CooldownRemaining / Mathf.Max(0.01f, ability.Cooldown), 0f, 1f), 16);
                break;
            default:
                _abilityName.Text = AbilityShortName(_gameManager.SelectedAbility);
                _abilityShade.Visible = false;
                float pulse = 0.5f + 0.5f * Mathf.Sin((float)Time.GetTicksMsec() / 250f);
                _abilityName.Modulate = Colors.White.Lerp(Gold, pulse); // ready: the name glows gold
                break;
        }
    }

    /// <summary>Short label for the slot (the full DisplayName, e.g. "Invisibility Cloak", is too long for it).</summary>
    private static string AbilityShortName(AbilityId id) => id switch
    {
        AbilityId.Invisibility => "Cloak",
        AbilityId.TimeFreeze => "Freeze",
        AbilityId.SpeedBoost => "Boost",
        AbilityId.Decoy => "Decoy",
        _ => "",
    };

    private static Texture2D AbilityIcon(AbilityId id)
    {
        string file = id switch
        {
            AbilityId.Invisibility => "invisibility",
            AbilityId.TimeFreeze => "time_freeze",
            AbilityId.SpeedBoost => "speed_boost",
            AbilityId.Decoy => "decoy",
            _ => null,
        };
        string path = $"res://assets/ui/abilities/{file}_small.png";
        return file != null && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    /// <summary>While E is held with an item selected, past the tap threshold, shows how far the throw will go.</summary>
    private void UpdateThrowMeter(float delta)
    {
        bool holding = _player?.Inventory?.SelectedItem != null && Input.IsActionPressed("interact");
        _holdTime = holding ? _holdTime + delta : 0f;

        float threshold = _player?.ThrowHoldThreshold ?? 0.25f;
        float chargeSeconds = Mathf.Max(0.01f, _player?.ThrowChargeSeconds ?? 1f);
        _throwMeter.Visible = holding && _holdTime >= threshold;
        if (!_throwMeter.Visible)
            return;

        float charge = Mathf.Clamp((_holdTime - threshold) / chargeSeconds, 0f, 1f);
        _throwFill.Size = new Vector2(Mathf.Round(MeterWidth * charge), 5);
        _throwFill.Color = charge >= 1f ? new Color(1f, 0.55f, 0.2f) : Gold;
    }

    /// <summary>Slides a short message in under the timer, holds it, then fades it out.</summary>
    private void ShowToast(string text)
    {
        _toastLabel.Text = text;
        float width = _toastLabel.GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, 8).X;
        _toast.Size = new Vector2(Mathf.Ceil(width) + 14, 15);
        _toast.Position = new Vector2(Mathf.Round(160f - _toast.Size.X / 2f), 36);
        _toast.PivotOffset = _toast.Size / 2;
        _toast.Visible = true;
        _toast.Modulate = Colors.White;

        _toastTween?.Kill();
        _toastTween = CreateTween();
        _toast.Position += new Vector2(0, -8);
        _toastTween.TweenProperty(_toast, "position:y", 36f, 0.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _toastTween.TweenInterval(1.6);
        _toastTween.TweenProperty(_toast, "modulate:a", 0f, 0.4f);
        _toastTween.TweenCallback(Callable.From(() => _toast.Visible = false));
    }

    /// <summary>Red edges that pulse: strong while chased, softer when the timer is under 30 s.</summary>
    private void UpdateDanger()
    {
        float danger = _shownAlert == AlertState.Chasing ? 1f : _urgent ? 0.6f : 0f;
        if (Mathf.IsEqualApprox(danger, _danger))
            return;
        _danger = danger;

        _vignettePulse?.Kill();
        if (danger <= 0f)
        {
            CreateTween().TweenProperty(_vignette, "modulate:a", 0f, 0.3f);
            return;
        }

        float period = danger >= 1f ? 0.35f : 0.6f;
        _vignettePulse = CreateTween().SetLoops();
        _vignettePulse.TweenProperty(_vignette, "modulate:a", danger, period).SetTrans(Tween.TransitionType.Sine);
        _vignettePulse.TweenProperty(_vignette, "modulate:a", danger * 0.35f, period).SetTrans(Tween.TransitionType.Sine);
    }

    // ── Updates ──

    // Clock tick for each of the last 10 seconds.
    private int _lastTickSecond = -1;

    private void TickLastSeconds(double secondsRemaining)
    {
        int second = Mathf.CeilToInt(secondsRemaining);
        if (second == _lastTickSecond)
            return;
        bool counting = _lastTickSecond >= 0;
        _lastTickSecond = second;
        if (counting && second <= 10 && second > 0 && _gameManager is { IsRunActive: true })
            SoundManager.Play(SoundManager.Sfx.TimerTick, second <= 5 ? 0f : -4f);
    }

    public void UpdateTimer(double secondsRemaining)
    {
        if (_timerLabel == null)
            return;

        _timerLabel.Text = GameManager.FormatTime(secondsRemaining);
        TickLastSeconds(secondsRemaining);
        if (_clockLabel != null && _gameManager != null)
            _clockLabel.Text = GameManager.FormatClock(_gameManager.ClockHours, 5);

        bool urgent = secondsRemaining <= 30;
        if (urgent == _urgent)
            return;

        _urgent = urgent;
        UpdateDanger();
        _timerLabel.Modulate = urgent ? Red : Colors.White;
        _urgentPulse?.Kill();
        if (urgent)
        {
            SetPanelStyle(_timerPlaque, "hud_alarm", new Color(0.36f, 0.06f, 0.12f), Red);
            _urgentPulse = CreateTween().SetLoops();
            _urgentPulse.TweenProperty(_timerPlaque, "modulate", new Color(1f, 0.7f, 0.7f), 0.4f);
            _urgentPulse.TweenProperty(_timerPlaque, "modulate", Colors.White, 0.4f);
        }
        else
        {
            SetPanelStyle(_timerPlaque, "hud_panel", new Color(0.08f, 0.06f, 0.12f, 0.82f), new Color(0.8f, 0.75f, 0.62f));
            _timerPlaque.Modulate = Colors.White;
        }
    }

    public void UpdateStamina(float current, float max)
    {
        if (_staminaFill == null || max <= 0)
            return;

        float fraction = Mathf.Clamp(current / max, 0f, 1f);
        _staminaFill.Size = new Vector2(Mathf.Round(StaminaWidth * fraction), 6);
        _staminaFill.Color = fraction > 0.5f ? Green : fraction > 0.25f ? Gold : Red;
    }

    private void UpdateSuspicion(Guard guard, AlertState state)
    {
        _guardStates[guard] = state;
        RefreshAlert();
    }

    /// <summary>Shows the most alert guard: nothing, "? SUSPICIOUS" or "! CHASED". The pill pops when the state changes.</summary>
    private void RefreshAlert()
    {
        AlertState highest = AlertState.Patrolling;
        foreach (var (guard, state) in _guardStates)
        {
            if (IsInstanceValid(guard) && state > highest)
                highest = state;
        }

        if (highest == _shownAlert)
            return;
        if (highest > _shownAlert)
            SoundManager.Play(highest == AlertState.Chasing ? SoundManager.Sfx.GuardAlert : SoundManager.Sfx.GuardSuspicious);
        _shownAlert = highest;
        UpdateDanger();

        _alertPill.Visible = highest != AlertState.Patrolling;
        if (highest == AlertState.Chasing)
        {
            _alertLabel.Text = "! CHASED";
            SetPanelStyle(_alertPill, "hud_alarm", new Color(0.36f, 0.06f, 0.12f), Red);
        }
        else if (highest == AlertState.Suspicious)
        {
            _alertLabel.Text = "? SUSPICIOUS";
            SetPanelStyle(_alertPill, "hud_gold", new Color(0.32f, 0.26f, 0.06f), Gold);
        }
        if (_alertPill.Visible)
            PopPanel(_alertPill, 1.3f);
    }

    private void UpdateViolation()
    {
        if (_violationLabel == null || _violations == null)
            return;

        var violation = _violations.ActiveViolation;
        _violationLabel.Text = violation == null ? ""
            : _violations.IsCured ? $"! {violation.DisplayName} (fixed)"
            : $"! {violation.DisplayName}";
        _violationLabel.Visible = violation != null;
        _violationLabel.Modulate = _violations.IsCured ? Green : Colors.White;
    }

    private void OnCheckpointVisited(Checkpoint checkpoint)
    {
        SoundManager.Play(SoundManager.Sfx.Checkpoint);
        UpdateObjective();
    }

    private void OnTasksChanged()
    {
        UpdateObjective();
        UpdateChecklist();
    }

    private void OnTaskCompleted(string taskId)
    {
        SoundManager.Play(SoundManager.Sfx.TaskDone);
        UpdateObjective();
        UpdateChecklist();

        foreach (var task in _gameManager.RunTasks)
            if (task.Id == taskId)
                ShowToast($"TASK DONE  +{task.Points}");

        // A quick gold flash on the mission card, or a bounce of its icon while it is minimized.
        if (!_missionOpen)
        {
            _missionIcon.Modulate = new Color(1.5f, 1.4f, 1f);
            _missionIcon.Scale = new Vector2(1.3f, 1.3f);
            var bounce = CreateTween().SetParallel();
            bounce.TweenProperty(_missionIcon, "modulate", Colors.White, 0.5f);
            bounce.TweenProperty(_missionIcon, "scale", Vector2.One, 0.4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            return;
        }
        _missionPanel.Modulate = new Color(1.5f, 1.4f, 1f);
        CreateTween().TweenProperty(_missionPanel, "modulate", Colors.White, 0.4f);
    }

    /// <summary>Redraws the hotbar slots (3, or 6 with the backpack), centered at the bottom, and the selected item's name.</summary>
    private void UpdateInventory()
    {
        var inventory = _player?.Inventory;
        if (inventory == null)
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
        float width = count * InventorySlotView.SlotSize + (count - 1) * gap;
        float height = InventorySlotView.SlotSize + InventorySlotView.Lift;
        _inventoryBar.Position = new Vector2(Mathf.Round(160f - width / 2f), 176f - height);
        _inventoryBar.Size = new Vector2(width, height);

        // Selected item: its name, and under it how to get rid of it (Q drops at your feet, hold E then release throws).
        Item selected = inventory.SelectedItem;
        _itemNameLabel.Text = selected?.DisplayName ?? "";
        _itemHintLabel.Text = selected == null ? "" : "Q: drop   Hold E: throw";
        _itemPill.Visible = selected != null;
        if (selected != null)
            FitItemPill(_inventoryBar.Position.Y - 28f);
    }

    /// <summary>One row per scenario task: a checkbox, the task, and its points.</summary>
    private void UpdateChecklist()
    {
        if (_checklist == null)
            return;

        foreach (var child in _checklist.GetChildren())
            child.QueueFree();

        foreach (var task in _gameManager.RunTasks)
        {
            var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 3);

            var box = new Panel { CustomMinimumSize = new Vector2(7, 7), SizeFlagsVertical = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore };
            var boxStyle = new StyleBoxFlat { BgColor = task.IsCompleted ? new Color(0.3f, 0.75f, 0.45f) : new Color(0.1f, 0.08f, 0.14f), BorderColor = Cream, AntiAliasing = false };
            boxStyle.SetBorderWidthAll(1);
            box.AddThemeStyleboxOverride("panel", boxStyle);
            row.AddChild(box);

            var text = HudText(task.Description, task.IsCompleted ? Green : new Color(1, 1, 1, 0.9f));
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            text.CustomMinimumSize = new Vector2(60, 0);
            text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            row.AddChild(text);
            row.AddChild(HudText($"+{task.Points}", task.IsCompleted ? Green : Gold, HorizontalAlignment.Right));
            _checklist.AddChild(row);
        }
    }

    /// <summary>"Go: Bunzel 2F > Canteen" until the route is done, then "Escape: Portal 2".</summary>
    private void UpdateObjective()
    {
        if (_objectiveLabel == null || _violations == null)
            return;

        var scenario = _violations.ActiveScenario;
        if (scenario == null)
        {
            _objectiveLabel.Text = "";
            _objectiveLabel.Visible = false;
            return;
        }

        var remaining = _gameManager.RemainingCheckpoints;
        string exit = Violations.Scenario.PortalName(scenario.ExitPortal);
        _objectiveLabel.Visible = true;
        _objectiveLabel.Text = remaining.Count > 0 ? "Go: " + string.Join(" > ", remaining.ConvertAll(Violations.Scenario.CheckpointName))
            : !_gameManager.HasCompletedMainTask ? $"Do a task, then escape: {exit}"
            : _gameManager.HasOutstandingLoan ? "Return the borrowed ID to Siomai ni Ki"
            : $"Escape: {exit}";
    }

    /// <summary>"E: Open door" becomes an E key cap plus "Open door"; other prompts are plain text.</summary>
    public void UpdatePrompt(string prompt)
    {
        if (_promptPill == null)
            return;

        if (prompt == _shownPrompt)
            return;
        _shownPrompt = prompt;

        if (string.IsNullOrEmpty(prompt))
        {
            _promptPill.Visible = false;
            _keyBob?.Kill();
            return;
        }

        bool hasKey = prompt.StartsWith("E: ");
        _promptKey.Visible = hasKey;
        _promptLabel.Text = hasKey ? prompt[3..] : prompt;
        FitPill(_promptPill, _promptLabel, hasKey ? 19f : 5f, 124f);
        _promptPill.Visible = true;
        PopPanel(_promptPill, 1.12f);

        _keyBob?.Kill();
        if (hasKey)
        {
            _promptKey.Position = new Vector2(2, 1);
            _keyBob = CreateTween().SetLoops();
            _keyBob.TweenProperty(_promptKey, "position:y", 2f, 0.45f).SetTrans(Tween.TransitionType.Sine);
            _keyBob.TweenProperty(_promptKey, "position:y", 0f, 0.45f).SetTrans(Tween.TransitionType.Sine);
        }
    }

    // ── Small helpers ──

    /// <summary>Sizes a pill to its text, centers it horizontally and puts it at y.</summary>
    private void FitPill(Panel pill, Label label, float textLeft, float y)
    {
        float textWidth = label.GetThemeDefaultFont().GetStringSize(label.Text, HorizontalAlignment.Left, -1, 8).X;
        label.Position = new Vector2(textLeft, 3);
        label.Size = new Vector2(textWidth + 2, 10);
        pill.Size = new Vector2(Mathf.Ceil(textLeft + textWidth + 6), 15);
        pill.Position = new Vector2(Mathf.Round(160f - pill.Size.X / 2f), y);
        pill.PivotOffset = pill.Size / 2;
    }

    /// <summary>Two-line pill (item name over its drop/throw hint), centered above the hotbar.</summary>
    private void FitItemPill(float y)
    {
        Font font = _itemNameLabel.GetThemeDefaultFont();
        float width = Mathf.Max(font.GetStringSize(_itemNameLabel.Text, HorizontalAlignment.Left, -1, 8).X,
                                font.GetStringSize(_itemHintLabel.Text, HorizontalAlignment.Left, -1, 8).X);
        _itemPill.Size = new Vector2(Mathf.Ceil(width) + 12, 26);
        _itemNameLabel.Position = new Vector2(0, 3);
        _itemNameLabel.Size = new Vector2(_itemPill.Size.X, 10);
        _itemHintLabel.Position = new Vector2(0, 14);
        _itemHintLabel.Size = new Vector2(_itemPill.Size.X, 10);
        _itemPill.Position = new Vector2(Mathf.Round(160f - _itemPill.Size.X / 2f), y);
        _itemPill.PivotOffset = _itemPill.Size / 2;
    }

    private void PopPanel(Control panel, float from)
    {
        panel.Scale = new Vector2(from, from);
        CreateTween().TweenProperty(panel, "scale", Vector2.One, 0.2f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }
}
