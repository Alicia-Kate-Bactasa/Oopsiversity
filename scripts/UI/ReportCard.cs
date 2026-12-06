/*
 * FILE: ReportCard.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: End-of-run screen showing the 1.0-5.0 grade, the pull-up breakdown, the rank title, and the saved high score.
 *
 * TODO CHECKLIST:
 * - [ ] Read GameManager.CalculateFinalGrade(), PullUpLog and GetRank().
 * - [ ] Submit to SaveManager.TrySubmitScore() and show "NEW BEST" when it returns true.
 * - [ ] Add Retry (character selection) and Home (title screen) buttons.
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
        Screens.Go(this, Screens.Character);
    }

    private void OnHomePressed()
    {
        Screens.Go(this, Screens.Title);
    }
}
