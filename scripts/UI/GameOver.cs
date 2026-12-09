/*
 * FILE: GameOver.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: Shown when the player is caught or the timer hits 0:00. A centred pink slip is slapped onto the screen (slam, flash, shake), its lines are written one by one and it floats, holding everything: title, the violation, what happened, grade and tasks done. Retry / Home are buttons on the slip, over a red urgent background.
 *
 * TODO CHECKLIST:
 * - [x] Title and context from GameManager.LastFailReason; grade "5.0 INC" on the slip.
 * - [x] Pink slip animation (assets/ui/pink_slip.png) with the active violation's DisplayName.
 * - [x] Context text per fail reason, grade and tasks done, all inside the slip.
 * - [x] Retry -> GameManager.RestartRun() (same picks); Home -> title screen.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (LastFailReason, RunTasks, RestartRun), ViolationManager (ActiveViolation), Screens.cs, scenes/ui/game_over.tscn.
 */
using System.Linq;
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.UI;

public partial class GameOver : Control
{
    private static readonly Vector2 SlipRest = new(72, 2);
    private const float SlipRestRotation = 0f;

    public override void _EnterTree() => UiKit.EnterSharp(this);

    public override void _ExitTree() => UiKit.ExitSharp(this);

    public override void _Ready()
    {
        var gameManager = GetNode<GameManager>("/root/GameManager");
        var violation = GetNode<ViolationManager>("/root/ViolationManager").ActiveViolation;

        string reason = string.IsNullOrEmpty(gameManager.LastFailReason) ? "Caught by a guard" : gameManager.LastFailReason;
        SoundManager.Play(SoundManager.Sfx.Caught); // also plays for time running out

        var title = GetNodeOrNull<Label>("%TitleLabel");
        if (title != null)
            title.Text = reason == "Time's up!" ? "TIME'S UP!" : "CAUGHT!";
        GetNode<Label>("%SlipViolation").Text = violation?.DisplayName ?? "Unspecified violation";
        GetNode<Label>("%ContextLabel").Text = ContextFor(reason);

        int done = 0;
        foreach (var task in gameManager.RunTasks)
            if (task.IsCompleted)
                done++;
        GetNode<Label>("%StatsLabel").Text = $"{GameManager.FailingGrade:0.0} INC | {done}/{gameManager.RunTasks.Count}";

        // The slip text is tiny and tight: 5 px pixel font with a wide word space and almost no line gap.
        foreach (string name in new[] { "%SlipViolation", "%ContextLabel", "%StatsLabel" })
        {
            var label = GetNode<Label>(name);
            label.AddThemeFontOverride("font", UiKit.SmallFont());
            label.AddThemeFontSizeOverride("font_size", 5);
            label.AddThemeConstantOverride("line_spacing", -2);
        }

        var retry = GetNode<Button>("%RetryButton");
        retry.Pressed += gameManager.RestartRun;
        retry.GrabFocus();
        GetNode<Button>("%HomeButton").Pressed += () => Screens.Go(this, Screens.Title);

        PlaySlipAnimation();
    }

    private static string ContextFor(string reason) => reason switch
    {
        "Spotted without ID" => "Spotted, no ID",
        "Time's up!" => "Out of time!",
        _ => "Caught by guard",
    };

    // The slip gets slapped onto the screen (slam, flash, shake). Then the lines are "written" on it one by one and the slip floats gently.
    private void PlaySlipAnimation()
    {
        var slip = GetNode<Control>("%Slip");
        slip.Position = SlipRest;
        slip.Scale = new Vector2(2.6f, 2.6f);
        slip.Rotation = 0.3f;
        slip.Modulate = new Color(1, 1, 1, 0);

        var written = new[] { "%TitleLabel", "%SlipViolation", "%ContextLabel", "%StatsLabel" }
            .Select(name => GetNodeOrNull<Label>(name)).Where(label => label != null).ToArray();
        foreach (var label in written)
            label.VisibleRatio = 0f;
        var buttons = new[] { GetNode<Control>("%RetryButton"), GetNode<Control>("%HomeButton") };
        foreach (var button in buttons)
            button.Modulate = new Color(1, 1, 1, 0);

        var flash = new ColorRect { Color = new Color(1, 1, 1, 0), MouseFilter = MouseFilterEnum.Ignore };
        flash.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(flash);

        var slap = CreateTween();
        slap.TweenInterval(0.35);
        slap.SetParallel();
        slap.TweenProperty(slip, "scale", Vector2.One, 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        slap.TweenProperty(slip, "rotation", SlipRestRotation, 0.1f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        slap.TweenProperty(slip, "modulate:a", 1f, 0.06f);
        slap.Chain().TweenCallback(Callable.From(() =>
        {
            Impact(slip, flash);
            WriteLines(written, buttons);
            Float(slip);
        }));
    }

    // Impact: white flash, a quick shake, and the slip squashes flat then springs back.
    private void Impact(Control slip, ColorRect flash)
    {
        flash.Color = new Color(1, 1, 1, 0.75f);
        CreateTween().TweenProperty(flash, "color:a", 0f, 0.3f);

        var shake = CreateTween();
        foreach (var offset in new[] { new Vector2(5, 3), new Vector2(-4, -3), new Vector2(3, -2), new Vector2(-2, 1), Vector2.Zero })
            shake.TweenProperty(this, "position", offset, 0.04f);

        slip.Scale = new Vector2(1.1f, 0.9f);
        CreateTween().TweenProperty(slip, "scale", Vector2.One, 0.35f).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
    }

    // Typewriter: each line is written in turn, then the buttons fade in.
    private void WriteLines(Label[] lines, Control[] buttons)
    {
        var write = CreateTween();
        write.TweenInterval(0.3);
        foreach (var label in lines)
            write.TweenProperty(label, "visible_ratio", 1f, Mathf.Max(0.15f, label.Text.Length * 0.025f));
        write.SetParallel();
        foreach (var button in buttons)
            write.TweenProperty(button, "modulate:a", 1f, 0.25f);
    }

    // Idle: the slip drifts up and down a couple of pixels, forever.
    private void Float(Control slip)
    {
        var drift = CreateTween().SetLoops();
        drift.TweenProperty(slip, "position:y", SlipRest.Y - 2, 1.2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        drift.TweenProperty(slip, "position:y", SlipRest.Y + 2, 1.2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }
}
