/*
 * FILE: Screens.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: One place for the menu screen paths, so screens link to each other by name instead of repeating file paths.
 *
 * TODO CHECKLIST:
 * - [x] Title -> character -> ability -> difficulty -> timer -> run (GameManager.StartRun).
 * - [x] Roulette + briefing (scenario_reveal.tscn) between timer and the run; GameManager.StartRun opens it.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: TitleScreen.cs, RunSetupMenu.cs, GameOver.cs, scenes/ui/*.tscn.
 */
using Godot;

namespace OOPsiversity.UI;

public static class Screens
{
    public const string Title = "res://scenes/ui/title_screen.tscn";
    public const string Character = "res://scenes/ui/character_selection.tscn";
    public const string Ability = "res://scenes/ui/choose_power.tscn";
    public const string Difficulty = "res://scenes/ui/difficulty_pick.tscn";
    public const string Timer = "res://scenes/ui/timer_pick.tscn";
    public const string ScenarioReveal = "res://scenes/ui/scenario_reveal.tscn";

    /// <summary>Switches to a menu screen. Map changes still go through GameManager.ChangeMap.</summary>
    public static void Go(Node from, string path)
    {
        from.GetTree().ChangeSceneToFile(path);
    }
}
