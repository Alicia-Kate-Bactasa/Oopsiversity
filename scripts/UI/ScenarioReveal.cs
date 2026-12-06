/*
 * FILE: ScenarioReveal.cs
 * OWNER: Member 1 (step 4: roulette + storyline)
 * OOP PILLAR: Supporting
 * PURPOSE: Shown after the time-limit pick. A roulette spins through the difficulty's violations and lands on the rolled one,
 *          then the mission briefing shows the story, route, tasks with points and the optional cure. Start begins the run.
 *
 * TODO CHECKLIST:
 * - [x] Roulette: names tick faster -> slower, land on ViolationManager.ActiveViolation. E/Space skips.
 * - [x] Briefing from ViolationManager.ActiveScenario: story, RouteText, tasks (points), cure hint.
 * - [x] Start (button, E or Space) -> GameManager.BeginScenario(). Esc -> back to the time-limit screen.
 * - [ ] Roulette/briefing art from Alicia/June (built in code until then, like the time-limit screen).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (StartRun opens this, BeginScenario), ViolationManager (ActiveScenario, ActiveViolation), ScenarioLibrary, Screens.cs, scenes/ui/scenario_reveal.tscn.
 */
using System.Collections.Generic;
using System.Linq;
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Violations;

namespace OOPsiversity.UI;

public partial class ScenarioReveal : Control
{
    private static readonly Color Ink = new("4a3f5c");
    private static readonly Color Orange = new(0.96f, 0.62f, 0.25f);
    private static readonly Color Gold = new(1f, 0.85f, 0.3f);

    private GameManager _gameManager;
    private Scenario _scenario;
    private string _rolledName = "";
    private List<string> _names = new();

    private Label _spinLabel;
    private Control _spinPhase;
    private Control _briefingPhase;
    private Button _startButton;

    private int _nameIndex;
    private double _tickTimer;
    private double _tickInterval = 0.05;
    private double _landedTimer = -1;
    private bool _briefingShown;
    private bool _started;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        var violations = GetNode<ViolationManager>("/root/ViolationManager");
        _scenario = violations.ActiveScenario;
        _rolledName = violations.ActiveViolation?.DisplayName ?? "";

        if (_scenario != null)
            _names = ScenarioLibrary.ForDifficulty(_scenario.Difficulty).Select(s => s.CreateViolation().DisplayName).ToList();
        if (_names.Count == 0)
            _names.Add(_rolledName);

        AddChild(new ColorRect { Color = new Color("3aa9f0"), Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore });
        BuildSpinPhase();
        BuildBriefingPhase();
        _briefingPhase.Hide();
    }

    public override void _Process(double delta)
    {
        if (_briefingShown)
            return;

        if (_landedTimer >= 0)
        {
            _landedTimer += delta;
            _spinLabel.Modulate = ((int)(_landedTimer * 8) % 2 == 0) ? Gold : Colors.White; // landing flash
            if (_landedTimer > 1.2)
                ShowBriefing();
            return;
        }

        _tickTimer += delta;
        if (_tickTimer < _tickInterval)
            return;

        _tickTimer = 0;
        _tickInterval *= 1.13;
        if (_tickInterval > 0.38)
        {
            Land();
            return;
        }
        _nameIndex = (_nameIndex + 1) % _names.Count;
        _spinLabel.Text = _names[_nameIndex];
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Screens.Go(this, Screens.Timer);
            return;
        }
        if (!@event.IsActionPressed("interact") && !@event.IsActionPressed("ui_accept"))
            return;

        GetViewport().SetInputAsHandled();
        if (!_briefingShown)
            ShowBriefing(); // skip the spin
        else
            Begin();
    }

    private void Land()
    {
        _spinLabel.Text = _rolledName;
        _landedTimer = 0;
    }

    private void ShowBriefing()
    {
        _briefingShown = true;
        _spinPhase.Hide();
        _briefingPhase.Show();
        _startButton.GrabFocus();
    }

    private void Begin()
    {
        if (_started)
            return;
        _started = true;
        _gameManager.BeginScenario();
    }

    // ── Layout (320x180, built in code until there is art) ──

    private void BuildSpinPhase()
    {
        _spinPhase = new Control { Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_spinPhase);

        _spinPhase.AddChild(MakeLabel("VIOLATION ROULETTE", 16, Ink, new Vector2(0, 20), new Vector2(320, 24)));
        _spinPhase.AddChild(MakeLabel("Today you came to school with...", 8, Ink, new Vector2(0, 52), new Vector2(320, 12)));

        _spinLabel = MakeLabel(_names[0], 16, Colors.White, new Vector2(10, 74), new Vector2(300, 44));
        _spinLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _spinLabel.VerticalAlignment = VerticalAlignment.Center;
        _spinLabel.AddThemeColorOverride("font_outline_color", Ink);
        _spinLabel.AddThemeConstantOverride("outline_size", 4);
        _spinPhase.AddChild(_spinLabel);

        _spinPhase.AddChild(MakeLabel("E: skip", 8, Ink, new Vector2(0, 162), new Vector2(316, 12), HorizontalAlignment.Right));
    }

    private void BuildBriefingPhase()
    {
        _briefingPhase = new Control { Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_briefingPhase);

        var panel = new ColorRect { Color = new Color(0.1f, 0.08f, 0.14f, 0.85f), Position = new Vector2(4, 4), Size = new Vector2(312, 172), MouseFilter = MouseFilterEnum.Ignore };
        _briefingPhase.AddChild(panel);

        var column = new VBoxContainer { Position = new Vector2(10, 6), Size = new Vector2(300, 168) };
        column.AddThemeConstantOverride("separation", 1);
        _briefingPhase.AddChild(column);

        column.AddChild(MakeLabel("MISSION BRIEFING", 16, Orange));
        column.AddChild(MakeLabel(_rolledName, 8, Gold));

        if (_scenario != null)
        {
            var story = MakeLabel(_scenario.Story, 8, Colors.White, align: HorizontalAlignment.Left);
            story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            column.AddChild(story);

            column.AddChild(MakeLabel($"Route: {_scenario.RouteText}", 8, new Color(0.75f, 0.9f, 1f), align: HorizontalAlignment.Left));
            foreach (var task in _scenario.Tasks)
                column.AddChild(MakeLabel($"- {task.Description} ({task.Location})  {task.Points} pts", 8, new Color(0.55f, 0.95f, 0.55f), align: HorizontalAlignment.Left));
            if (!string.IsNullOrEmpty(_scenario.CureHint))
                column.AddChild(MakeLabel($"- Bonus: {_scenario.CureHint} to fix your violation", 8, Gold, align: HorizontalAlignment.Left));
        }

        column.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _startButton = new Button { Text = "START", CustomMinimumSize = new Vector2(70, 0) };
        _startButton.Pressed += Begin;
        buttons.AddChild(_startButton);
        column.AddChild(buttons);
    }

    private static Label MakeLabel(string text, int size, Color color, Vector2? position = null, Vector2? labelSize = null, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        var label = new Label { Text = text, HorizontalAlignment = align, MouseFilter = MouseFilterEnum.Ignore };
        if (position.HasValue)
            label.Position = position.Value;
        if (labelSize.HasValue)
            label.Size = labelSize.Value;
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }
}
