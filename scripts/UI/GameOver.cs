/*
 * FILE: GameOver.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: Shown when the player is caught or the timer hits 0:00. Shows why, the 5.0 INC grade, and Retry / Home.
 *
 * TODO CHECKLIST:
 * - [x] ReasonLabel from GameManager.LastFailReason; GradeLabel "5.0 INC".
 * - [x] Retry -> GameManager.RestartRun() (same picks); Home -> title screen.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (LastFailReason, RestartRun), Screens.cs, scenes/ui/game_over.tscn.
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.UI;

public partial class GameOver : Control
{
    public override void _Ready()
    {
        var gameManager = GetNode<GameManager>("/root/GameManager");

        string reason = gameManager.LastFailReason;
        GetNode<Label>("%ReasonLabel").Text = string.IsNullOrEmpty(reason) ? "Caught!" : reason;
        GetNode<Label>("%GradeLabel").Text = $"{GameManager.FailingGrade:0.0} INC";

        var retry = GetNode<Button>("%RetryButton");
        retry.Pressed += gameManager.RestartRun;
        retry.GrabFocus();

        GetNode<Button>("%HomeButton").Pressed += () => Screens.Go(this, Screens.Title);
    }
}
