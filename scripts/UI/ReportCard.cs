/*
 * FILE: ReportCard.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: End-of-run screen showing the 1.0-5.0 grade, the pull-up breakdown, the rank title, and the saved high score.
 *
 * TODO CHECKLIST:
 * - [ ] Read GameManager.CalculateFinalGrade(), PullUpLog and GetRank().
 * - [ ] Submit to SaveManager.TrySubmitScore() and show "NEW BEST" when it returns true.
 * - [ ] Add Retry (run_setup_menu.tscn) and Home (title_screen.tscn) buttons.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager, SaveManager, GameEnums.GradeRank, scenes/ui/report_card.tscn.
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.UI;

public partial class ReportCard : Control
{
    public override void _Ready()
    {
        // TODO: [Member 3] Populate labels from GameManager and SaveManager.
    }

    private static string RankTitle(GradeRank rank) => rank switch
    {
        // TODO: [Member 3] Final rank titles.
        GradeRank.Excellent => "Excellent",
        GradeRank.Incomplete => "5.0 INC",
        _ => rank.ToString(),
    };

    private void OnRetryPressed()
    {
        GetTree().ChangeSceneToFile("res://scenes/ui/run_setup_menu.tscn");
    }

    private void OnHomePressed()
    {
        GetTree().ChangeSceneToFile("res://scenes/ui/title_screen.tscn");
    }
}
