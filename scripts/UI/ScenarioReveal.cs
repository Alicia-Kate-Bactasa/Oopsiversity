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
 * - [x] Roulette card and paper briefing built with UiKit (campus backdrop, orange header, pink violation chip, two columns).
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
    private static readonly Color Gold = new(1f, 0.85f, 0.3f);

    private GameManager _gameManager;
    private Scenario _scenario;
    private string _rolledName = "";
    private List<string> _names = new();

    private Label _spinLabel;
    private Panel _spinCard;
    private Control _spinPhase;
    private Control _briefingPhase;
    private Button _startButton;

    private int _nameIndex;
    private double _tickTimer;
    private double _tickInterval = 0.05;
    private double _landedTimer = -1;
    private bool _briefingShown;
    private bool _started;

    public override void _EnterTree() => UiKit.EnterSharp(this);

    public override void _ExitTree() => UiKit.ExitSharp(this);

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

        AddChild(UiKit.Backdrop());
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
            bool lit = (int)(_landedTimer * 8) % 2 == 0; // landing flash
            _spinCard.AddThemeStyleboxOverride("panel", lit ? UiKit.Pixel("card_gold", new Color(1f, 0.95f, 0.75f), Gold) : UiKit.Pixel("card", Colors.White, UiKit.Orange));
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

    // ── Layout (320x180, built in code with the shared UiKit look) ──

    private void BuildSpinPhase()
    {
        _spinPhase = new Control { Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_spinPhase);

        _spinPhase.AddChild(UiKit.Heading("VIOLATION ROULETTE", 16, new Vector2(0, 14), new Vector2(320, 20)));
        _spinPhase.AddChild(UiKit.Heading("Today you came to school with...", 8, new Vector2(0, 38), new Vector2(320, 12)));

        _spinCard = new Panel { Position = new Vector2(30, 72), Size = new Vector2(260, 40) };
        _spinCard.AddThemeStyleboxOverride("panel", UiKit.Pixel("card", Colors.White, UiKit.Orange));
        _spinPhase.AddChild(_spinCard);

        // Pink strip down the left side: the colour of the violation slip.
        _spinCard.AddChild(new ColorRect { Color = new Color(1f, 0.53f, 0.7f), Position = new Vector2(8, 8), Size = new Vector2(5, 24), MouseFilter = MouseFilterEnum.Ignore });

        _spinLabel = UiKit.Text(_names[0], 8, UiKit.Ink, HorizontalAlignment.Center, new Vector2(20, 2), new Vector2(232, 36));
        _spinLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _spinLabel.VerticalAlignment = VerticalAlignment.Center;
        _spinCard.AddChild(_spinLabel);

        _spinPhase.AddChild(UiKit.Heading("E: skip", 8, new Vector2(0, 164), new Vector2(316, 12), HorizontalAlignment.Right));
    }

    private void BuildBriefingPhase()
    {
        _briefingPhase = new Control { Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_briefingPhase);

        // Darken the campus so the paper stands out.
        _briefingPhase.AddChild(new ColorRect { Color = new Color(0.08f, 0.1f, 0.2f, 0.55f), Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore });

        var paper = new Panel { Position = new Vector2(10, 6), Size = new Vector2(300, 168) };
        paper.AddThemeStyleboxOverride("panel", UiKit.Pixel("paper", UiKit.Paper, UiKit.Ink));
        _briefingPhase.AddChild(paper);

        // Orange header band with the title.
        var band = new Panel { Position = new Vector2(0, 0), Size = new Vector2(300, 21) };
        band.AddThemeStyleboxOverride("panel", UiKit.Pixel("band", UiKit.Orange, UiKit.Ink));
        paper.AddChild(band);
        band.AddChild(UiKit.FillCentered(UiKit.Heading("MISSION BRIEFING", 16, Vector2.Zero, Vector2.Zero)));

        // Violation chip in slip pink.
        var chip = new Panel { Position = new Vector2(10, 25), Size = new Vector2(280, 13) };
        chip.AddThemeStyleboxOverride("panel", UiKit.Pixel("chip", new Color(1f, 0.53f, 0.7f), new Color(0.75f, 0.14f, 0.25f)));
        paper.AddChild(chip);
        chip.AddChild(UiKit.FillCentered(UiKit.Text($"Violation: {_rolledName}", 8, new Color(0.42f, 0.06f, 0.19f))));

        if (_scenario != null)
        {
            // Left column: the story and the route.
            var left = new VBoxContainer { Position = new Vector2(10, 42), Size = new Vector2(148, 100), ClipContents = true };
            left.AddThemeConstantOverride("separation", 2);
            paper.AddChild(left);
            var story = UiKit.Text(_scenario.Story, 8, UiKit.Ink);
            story.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            left.AddChild(story);
            var route = UiKit.Text(_scenario.RouteText, 8, new Color(0.17f, 0.42f, 0.69f));
            route.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            left.AddChild(route);

            // Divider.
            paper.AddChild(new ColorRect { Color = new Color(0.788f, 0.725f, 0.608f), Position = new Vector2(163, 42), Size = new Vector2(1, 98), MouseFilter = MouseFilterEnum.Ignore });

            // Right column: route, tasks with points, bonus.
            var right = new VBoxContainer { Position = new Vector2(170, 42), Size = new Vector2(122, 100), ClipContents = true };
            right.AddThemeConstantOverride("separation", 2);
            paper.AddChild(right);
            foreach (var task in _scenario.Tasks)
                right.AddChild(TaskRow(task.Description, $"+{task.Points}", UiKit.Ink, UiKit.Green));
            if (!string.IsNullOrEmpty(_scenario.CureHint))
                right.AddChild(TaskRow(_scenario.CureHint, "bonus", new Color(0.7f, 0.45f, 0.05f), new Color(0.7f, 0.45f, 0.05f)));
        }

        _startButton = UiKit.OrangeButton("START", new Vector2(80, 18));
        _startButton.Position = new Vector2(110, 146);
        _startButton.Pressed += Begin;
        paper.AddChild(_startButton);
    }

    // One list row: text on the left (wraps), the points on the right.
    private static HBoxContainer TaskRow(string text, string value, Color textColor, Color valueColor)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 3);
        var name = UiKit.Text(text, 8, textColor);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        row.AddChild(name);
        row.AddChild(UiKit.Text(value, 8, valueColor, HorizontalAlignment.Right));
        return row;
    }
}
