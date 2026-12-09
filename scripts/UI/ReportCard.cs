/*
 * FILE: ReportCard.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: End-of-run screen showing the 1.0-5.0 grade, the rank title, the pull-up breakdown, and the saved best grade.
 *
 * TODO CHECKLIST:
 * - [x] Read GameManager.LastFinalGrade, PullUpLog and GetRank().
 * - [x] Show "NEW BEST!" (GameManager.LastRunWasNewBest) or the saved best for this difficulty + timer.
 * - [x] Retry (same picks) and Home (title screen) buttons.
 * - [x] Paper report card look: ink-coloured grade, rank stamp, ledger-style breakdown, pop-in animation (node names kept).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager, SaveManager, GameEnums.GradeRank, Screens.cs, scenes/ui/report_card.tscn.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;

namespace OOPsiversity.UI;

public partial class ReportCard : Control
{
    private static readonly Color Ink = new(0.231f, 0.184f, 0.29f);
    private static readonly Color Gain = new(0.18f, 0.49f, 0.31f);

    public override void _EnterTree() => UiKit.EnterSharp(this);

    public override void _ExitTree() => UiKit.ExitSharp(this);

    public override void _Ready()
    {
        var gameManager = GetNode<GameManager>("/root/GameManager");
        var saves = GetNode<SaveManager>("/root/SaveManager");

        float grade = gameManager.LastFinalGrade;
        GradeRank rank = gameManager.GetRank(grade);
        Color tone = RankColor(rank);

        var gradeLabel = GetNode<Label>("%GradeLabel");
        gradeLabel.Text = $"{grade:0.0}";
        gradeLabel.AddThemeColorOverride("font_color", tone);

        var rankLabel = GetNode<Label>("%RankLabel");
        rankLabel.Text = RankTitle(rank).ToUpperInvariant();
        rankLabel.AddThemeColorOverride("font_color", tone);

        var stamp = GetNode<Panel>("%Stamp");
        if (stamp.GetThemeStylebox("panel") is StyleBoxFlat stampStyle)
        {
            var tinted = (StyleBoxFlat)stampStyle.Duplicate();
            tinted.BorderColor = tone;
            stamp.AddThemeStyleboxOverride("panel", tinted);
        }

        GetNode<Label>("%DetailsLabel").Text = $"{gameManager.CurrentDifficulty} - {GameManager.FormatTime((double)gameManager.SelectedTimer)}";

        var list = GetNode<VBoxContainer>("%PullUpList");
        AddRow(list, "Starting grade", $"{GameManager.StartingGrade:0.0}", Ink, Ink);
        foreach (var (reason, amount) in gameManager.PullUpLog)
            AddRow(list, reason, $"-{amount:0.00}", Ink, Gain);
        AddRow(list, "Final grade", $"{grade:0.0}", tone, tone);

        var best = GetNode<Label>("%BestLabel");
        if (gameManager.LastRunWasNewBest)
        {
            best.Text = "NEW BEST!";
            best.AddThemeColorOverride("font_color", new Color(0.85f, 0.55f, 0.05f));
        }
        else if (saves.HasBest(gameManager.CurrentDifficulty, gameManager.SelectedTimer))
        {
            best.Text = $"Best: {saves.GetBestGrade(gameManager.CurrentDifficulty, gameManager.SelectedTimer):0.0}";
        }

        var retry = GetNode<Button>("%RetryButton");
        retry.Pressed += gameManager.RestartRun;
        retry.GrabFocus();
        GetNode<Button>("%HomeButton").Pressed += () => Screens.Go(this, Screens.Title);

        PlayIntro(gradeLabel, stamp);
    }

    // Paper slides up, the grade pops in, then the rank stamp slams down.
    private void PlayIntro(Label gradeLabel, Panel stamp)
    {
        var paper = GetNode<Control>("%Paper");
        Vector2 paperRest = paper.Position;
        paper.Position = paperRest + new Vector2(0, 190);
        gradeLabel.PivotOffset = gradeLabel.Size / 2;
        gradeLabel.Scale = new Vector2(2f, 2f);
        gradeLabel.Modulate = new Color(1, 1, 1, 0);
        stamp.Scale = new Vector2(2.5f, 2.5f);
        stamp.Modulate = new Color(1, 1, 1, 0);

        var tween = CreateTween().SetParallel();
        tween.TweenProperty(paper, "position", paperRest, 0.5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(gradeLabel, "scale", Vector2.One, 0.3f).SetDelay(0.5f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(gradeLabel, "modulate:a", 1f, 0.2f).SetDelay(0.5f);
        tween.TweenProperty(stamp, "scale", Vector2.One, 0.2f).SetDelay(0.95f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(stamp, "modulate:a", 1f, 0.1f).SetDelay(0.95f);
    }

    // One ledger row: the reason on the left, the amount on the right.
    private static void AddRow(VBoxContainer list, string reason, string amount, Color reasonColor, Color amountColor)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        row.AddChild(MakeLabel(reason, reasonColor, HorizontalAlignment.Left, expand: true));
        row.AddChild(MakeLabel(amount, amountColor, HorizontalAlignment.Right, expand: false));
        list.AddChild(row);
    }

    private static Label MakeLabel(string text, Color color, HorizontalAlignment align, bool expand)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = align,
            AutowrapMode = expand ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
            SizeFlagsHorizontal = expand ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkEnd,
        };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("outline_size", 0);
        return label;
    }

    private static Color RankColor(GradeRank rank) => rank switch
    {
        GradeRank.Excellent or GradeRank.VeryGood => Gain,
        GradeRank.Good or GradeRank.Satisfactory => new Color(0.17f, 0.42f, 0.69f),
        _ => new Color(0.753f, 0.224f, 0.169f),
    };

    private static string RankTitle(GradeRank rank) => rank switch
    {
        GradeRank.Excellent => "Excellent!",
        GradeRank.VeryGood => "Very Good",
        GradeRank.Good => "Good",
        GradeRank.Satisfactory => "Passed",
        GradeRank.Failed => "Conditional",
        _ => "INC",
    };
}
