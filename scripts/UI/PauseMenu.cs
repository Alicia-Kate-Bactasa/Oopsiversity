/*
 * FILE: PauseMenu.cs
 * OWNER: Member 3 (UI)
 * OOP PILLAR: Supporting
 * PURPOSE: Esc pauses the run: the tree is paused, a dimmed pixel panel shows Resume / Options / Quit to Title. Esc again resumes.
 *
 * TODO CHECKLIST:
 * - [x] "pause" action opens it only during an active run and when nothing else (a dialogue) has paused the game.
 * - [x] Resume unpauses; Options opens OptionsMenu on top; Quit to Title abandons the run (GameManager.AbandonRun) and goes to the title screen.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Added by: HudController (so every map has it). Connects to: GameManager (IsRunActive, AbandonRun), OptionsMenu, Screens.cs, UiKit.cs, scenes/ui/pause_menu.tscn.
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.UI;

public partial class PauseMenu : Control
{
    private GameManager _gameManager;
    private Panel _panel;
    private Button _resume;
    private Button _options;
    private bool _optionsOpen;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        Build();
    }

    public override void _ExitTree()
    {
        if (Visible && GetTree() != null)
            GetTree().Paused = false; // never leave the game frozen behind a scene change
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_optionsOpen || !@event.IsActionPressed("pause"))
            return;

        if (Visible)
            Resume();
        else if (_gameManager.IsRunActive && !GetTree().Paused)
            Open();
        else
            return;

        GetViewport().SetInputAsHandled();
    }

    private void Open()
    {
        SoundManager.Play(SoundManager.Sfx.Pause);
        GetTree().Paused = true;
        Show();
        _panel.PivotOffset = _panel.Size / 2;
        _panel.Scale = new Vector2(0.85f, 0.85f);
        CreateTween().TweenProperty(_panel, "scale", Vector2.One, 0.15f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _resume.GrabFocus();
    }

    private void Resume()
    {
        SoundManager.Play(SoundManager.Sfx.Pause, -3f);
        Hide();
        GetTree().Paused = false;
    }

    private void OpenOptions()
    {
        _optionsOpen = true;
        var menu = OptionsMenu.Open(this);
        menu.Closed += () =>
        {
            _optionsOpen = false;
            _options.GrabFocus();
        };
    }

    private void QuitToTitle()
    {
        GetTree().Paused = false;
        _gameManager.AbandonRun();
        Screens.Go(this, Screens.Title);
    }

    // ── Layout (320x180) ──

    private void Build()
    {
        var dim = new ColorRect { Color = new Color(0.05f, 0.03f, 0.08f, 0.6f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        _panel = new Panel { Position = new Vector2(100, 30), Size = new Vector2(120, 120) };
        _panel.AddThemeStyleboxOverride("panel", UiKit.Pixel("paper", UiKit.Paper, UiKit.Ink));
        AddChild(_panel);

        var band = new Panel { Position = Vector2.Zero, Size = new Vector2(120, 22) };
        band.AddThemeStyleboxOverride("panel", UiKit.Pixel("band", UiKit.Orange, UiKit.Ink));
        _panel.AddChild(band);
        band.AddChild(UiKit.FillCentered(UiKit.Heading("PAUSED", 16, Vector2.Zero, Vector2.Zero)));

        _resume = AddButton("Resume", 32, Resume);
        _options = AddButton("Options", 54, OpenOptions);
        AddButton("Quit to Title", 76, QuitToTitle);

        _panel.AddChild(UiKit.Text("Esc: resume", 8, UiKit.Muted, HorizontalAlignment.Center, new Vector2(0, 102), new Vector2(120, 10)));
    }

    private Button AddButton(string text, float y, System.Action pressed)
    {
        var button = UiKit.OrangeButton(text, new Vector2(88, 18));
        button.Position = new Vector2(16, y);
        button.Pressed += pressed;
        _panel.AddChild(button);
        return button;
    }
}
