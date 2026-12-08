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
 * - [ ] Report card art from Alicia/June (keep the node names).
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
    public override void _Ready()
    {
        var gameManager = GetNode<GameManager>("/root/GameManager");
        var saves = GetNode<SaveManager>("/root/SaveManager");

        float grade = gameManager.LastFinalGrade;
        GradeRank rank = gameManager.GetRank(grade);

        GetNode<Label>("%GradeLabel").Text = $"{grade:0.0}";
        GetNode<Label>("%RankLabel").Text = RankTitle(rank);
        GetNode<Label>("%DetailsLabel").Text = $"{gameManager.CurrentDifficulty} - {GameManager.FormatTime((double)gameManager.SelectedTimer)}";

        var list = GetNode<VBoxContainer>("%PullUpList");
        AddLine(list, $"Start  {GameManager.StartingGrade:0.0}", new Color(0.8f, 0.8f, 0.85f));
        foreach (var (reason, amount) in gameManager.PullUpLog)
            AddLine(list, $"{reason}  -{amount:0.00}", new Color(0.55f, 0.95f, 0.55f));

        var best = GetNode<Label>("%BestLabel");
        if (gameManager.LastRunWasNewBest)
        {
            best.Text = "NEW BEST!";
            best.Modulate = new Color(1f, 0.85f, 0.3f);
        }
        else if (saves.HasBest(gameManager.CurrentDifficulty, gameManager.SelectedTimer))
        {
            best.Text = $"Best: {saves.GetBestGrade(gameManager.CurrentDifficulty, gameManager.SelectedTimer):0.0}";
        }

        var retry = GetNode<Button>("%RetryButton");
        retry.Pressed += gameManager.RestartRun;
        retry.GrabFocus();
        GetNode<Button>("%HomeButton").Pressed += () => Screens.Go(this, Screens.Title);
    }

    private static void AddLine(VBoxContainer list, string text, Color color)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Left, Modulate = color, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        list.AddChild(label);
    }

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
