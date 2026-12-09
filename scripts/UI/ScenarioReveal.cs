/*
 * FILE: ScenarioReveal.cs
 * OWNER: Member 1 (step 4: roulette + storyline)
 * OOP PILLAR: Supporting
 * PURPOSE: Shown after the time-limit pick. A roulette spins through the difficulty's violations and lands on the rolled one,
 *          then the mission briefing shows the story, route, tasks with points and the optional cure. Start begins the run.
 *
 * TODO CHECKLIST:
 * - [x] Roulette: names tick faster -> slower, land on ViolationManager.ActiveViolation. E/Space skips.
 * - [x] Sounds: a wheel clack on every name, a reveal sting when it lands, a paper flick for the briefing.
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
        // Wheel clack; it drops in pitch as the roulette slows down.
        SoundManager.Play(SoundManager.Sfx.RouletteTick, -2f, 0.04f, Mathf.Lerp(1.2f, 0.8f, (float)(_tickInterval / 0.38)));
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
        SoundManager.Play(SoundManager.Sfx.RouletteLand);
        _spinLabel.Text = _rolledName;
        _landedTimer = 0;
    }

    private void ShowBriefing()
    {
        if (_briefingShown)
            return;
        SoundManager.Play(SoundManager.Sfx.Paper);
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

    // The briefing is a little to-do notepad: ruled lines, a red margin, hole punches, spiral rings, a pink sticky note for the violation,
    // and every line of text sits on a ruled line (lines are wrapped by hand so they line up).
    private const float PadX = 24f;
    private const float PadY = 8f;
    private const float PadW = 272f;
    private const float PadH = 164f;
    private const float RuleStart = 44f; // y of the first ruled line, inside the pad
    private const float RulePitch = 10f;
    private static readonly Color RuleBlue = new(0.66f, 0.8f, 0.93f, 0.6f);

    private void BuildBriefingPhase()
    {
        _briefingPhase = new Control { Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_briefingPhase);

        // Darken the campus so the pad stands out.
        _briefingPhase.AddChild(new ColorRect { Color = new Color(0.08f, 0.1f, 0.2f, 0.55f), Size = new Vector2(320, 180), MouseFilter = MouseFilterEnum.Ignore });

        // A second page peeking out underneath, then the pad itself.
        var under = new Panel { Position = new Vector2(PadX + 3, PadY + 3), Size = new Vector2(PadW, PadH), Modulate = new Color(0.82f, 0.76f, 0.66f) };
        under.AddThemeStyleboxOverride("panel", UiKit.Pixel("paper", UiKit.Paper, UiKit.Ink));
        _briefingPhase.AddChild(under);

        var pad = new Panel { Position = new Vector2(PadX, PadY), Size = new Vector2(PadW, PadH) };
        pad.AddThemeStyleboxOverride("panel", UiKit.Pixel("paper", UiKit.Paper, UiKit.Ink));
        _briefingPhase.AddChild(pad);

        for (float y = RuleStart; y <= 140f; y += RulePitch)
            pad.AddChild(new ColorRect { Color = RuleBlue, Position = new Vector2(6, y), Size = new Vector2(PadW - 12, 1), MouseFilter = MouseFilterEnum.Ignore });
        pad.AddChild(new ColorRect { Color = new Color(0.9f, 0.42f, 0.45f, 0.7f), Position = new Vector2(30, 6), Size = new Vector2(1, PadH - 12), MouseFilter = MouseFilterEnum.Ignore });
        foreach (float y in new[] { 57f, 97f, 137f }) // hole punches (round-ish), centred between two rules
        {
            var hole = new Color(0.2f, 0.18f, 0.28f);
            pad.AddChild(new ColorRect { Color = hole, Position = new Vector2(13, y), Size = new Vector2(3, 5), MouseFilter = MouseFilterEnum.Ignore });
            pad.AddChild(new ColorRect { Color = hole, Position = new Vector2(12, y + 1), Size = new Vector2(5, 3), MouseFilter = MouseFilterEnum.Ignore });
        }
        for (int i = 0; i < 14; i++) // spiral rings along the top
        {
            float x = 14 + i * 18;
            pad.AddChild(new ColorRect { Color = UiKit.Ink, Position = new Vector2(x, -3), Size = new Vector2(4, 9), MouseFilter = MouseFilterEnum.Ignore });
            pad.AddChild(new ColorRect { Color = new Color(0.86f, 0.88f, 0.95f), Position = new Vector2(x + 1, -3), Size = new Vector2(2, 3), MouseFilter = MouseFilterEnum.Ignore });
        }

        float stickyBottom;

        // Title with a wavy orange underline.
        pad.AddChild(UiKit.Text("MISSION", 16, UiKit.Ink, HorizontalAlignment.Left, new Vector2(36, 11), new Vector2(110, 18)));
        for (int k = 0; k < 90; k += 6)
            pad.AddChild(new ColorRect { Color = UiKit.Orange, Position = new Vector2(36 + k, 31 + (k / 6) % 2), Size = new Vector2(4, 1), MouseFilter = MouseFilterEnum.Ignore });

        // Pink sticky note with the violation, taped on. The name is wrapped by hand (up to 3 lines) and the note grows to fit.
        const float stickyX = PadW - 100;
        var nameLines = UiKit.WrapLines(_rolledName, UiKit.SmallFont(), 6, 82f);
        if (nameLines.Count > 3)
            nameLines = nameLines.GetRange(0, 3);
        float stickyHeight = 15 + nameLines.Count * 8;
        stickyBottom = 12 + stickyHeight;

        var sticky = new Panel { Position = new Vector2(stickyX, 12), Size = new Vector2(92, stickyHeight) };
        sticky.AddThemeStyleboxOverride("panel", UiKit.Pixel("chip", new Color(1f, 0.53f, 0.7f), new Color(0.75f, 0.14f, 0.25f)));
        pad.AddChild(sticky);
        pad.AddChild(new ColorRect { Color = new Color(1f, 1f, 0.85f, 0.75f), Position = new Vector2(stickyX + 34, 8), Size = new Vector2(24, 6), MouseFilter = MouseFilterEnum.Ignore });
        sticky.AddChild(CenteredOn(92f, "VIOLATION", new Color(0.75f, 0.14f, 0.25f), 4f));
        for (int i = 0; i < nameLines.Count; i++)
            sticky.AddChild(CenteredOn(92f, nameLines[i], new Color(0.42f, 0.06f, 0.19f), 13f + i * 8f));

        if (_scenario != null)
        {
            int row = 0;
            Font small = UiKit.SmallFont();
            Font normal = UiKit.MenuTheme().DefaultFont;

            // Story and route, small, in ink / blue.
            foreach (string line in UiKit.WrapLines(_scenario.Story, small, 6, i => RuleStart + i * RulePitch - 8 < stickyBottom ? 128f : 236f))
                pad.AddChild(WriteOnRule(line, 6, UiKit.Ink, 36, ref row));
            foreach (string line in UiKit.WrapLines($"Route: {_scenario.RouteText}", small, 6, 236f))
                pad.AddChild(WriteOnRule(line, 6, new Color(0.17f, 0.42f, 0.69f), 36, ref row));

            // To-do list: a checkbox, the task, its points on the right.
            foreach (var task in _scenario.Tasks)
                AddTodo(pad, task.Description, $"+{task.Points}", UiKit.Ink, UiKit.Green, false, ref row);
            if (!string.IsNullOrEmpty(_scenario.CureHint))
                AddTodo(pad, _scenario.CureHint, "bonus", new Color(0.7f, 0.45f, 0.05f), new Color(0.7f, 0.45f, 0.05f), true, ref row);
        }

        _startButton = UiKit.OrangeButton("START", new Vector2(72, 17));
        _startButton.Position = new Vector2((PadW - 72) / 2f, PadH - 24);
        _startButton.Pressed += Begin;
        pad.AddChild(_startButton);
    }

    // A small label whose text is centered by measuring it (the label itself is left-aligned, so its width never matters).
    private static Label CenteredOn(float width, string text, Color color, float y)
    {
        float textWidth = UiKit.SmallFont().GetStringSize(text, HorizontalAlignment.Left, -1, 6).X;
        return UiKit.Text(text, 6, color, HorizontalAlignment.Left, new Vector2(Mathf.Round((width - textWidth) / 2f), y), new Vector2(width, 9));
    }

    // A one-line label resting on the next ruled line; advances the row counter.
    private static Label WriteOnRule(string text, int size, Color color, float x, ref int row, float width = 236f, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        float ruleY = RuleStart + row * RulePitch;
        row++;
        return UiKit.Text(text, size, color, align, new Vector2(x, ruleY - 8), new Vector2(width, 11));
    }

    private static void AddTodo(Panel pad, string text, string value, Color textColor, Color valueColor, bool star, ref int row)
    {
        float ruleY = RuleStart + row * RulePitch;
        pad.AddChild(WriteOnRule(text, 6, textColor, 47, ref row, 170f));
        row--; // same row: points go on the same line
        pad.AddChild(WriteOnRule(value, 6, valueColor, 36, ref row, 228f, HorizontalAlignment.Right));

        // Checkbox (a star for the bonus), drawn on the line.
        if (star)
        {
            pad.AddChild(UiKit.Text("*", 6, UiKit.Orange, HorizontalAlignment.Left, new Vector2(38, ruleY - 8), new Vector2(8, 10)));
        }
        else
        {
            var box = new Panel { Position = new Vector2(38, ruleY - 7), Size = new Vector2(6, 6), MouseFilter = MouseFilterEnum.Ignore };
            var style = new StyleBoxFlat { BgColor = new Color(1f, 1f, 1f, 0.6f), BorderColor = UiKit.Ink, AntiAliasing = false };
            style.SetBorderWidthAll(1);
            box.AddThemeStyleboxOverride("panel", style);
            pad.AddChild(box);
        }
    }
}
