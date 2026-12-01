/*
 * FILE: TitleScreen.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Retro home screen with Play, Controls, Report Card (high scores), and Quit buttons.
 *
 * TODO CHECKLIST:
 * - [ ] Connect each button's Pressed signal.
 * - [ ] Play -> run_setup_menu.tscn; Report Card -> show SaveManager best grades; Quit -> GetTree().Quit().
 * - [ ] Add a Controls panel listing WASD, Shift, E/Space, F, 1-3, Q, Esc.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: RunSetupMenu.cs, SaveManager, scenes/ui/title_screen.tscn.
 */
using Godot;

namespace OOPsiversity.UI;

public partial class TitleScreen : Control
{
    public override void _Ready()
    {
        // TODO: [Member 3] GetNode<Button>("%PlayButton").Pressed += OnPlayPressed; (same for others)
    }

    private void OnPlayPressed()
    {
        // TODO: [Member 3] GetTree().ChangeSceneToFile("res://scenes/ui/run_setup_menu.tscn");
    }

    private void OnControlsPressed()
    {
        // TODO: [Member 3] Toggle the controls panel.
    }

    private void OnReportCardPressed()
    {
        // TODO: [Member 3] Show high scores from SaveManager.
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }
}
