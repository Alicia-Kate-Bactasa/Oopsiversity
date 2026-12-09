/*
 * FILE: Screens.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: One place for the menu screen paths, so screens link to each other by name instead of repeating file paths.
 *
 * TODO CHECKLIST:
 * - [x] Title -> character -> ability -> difficulty -> timer -> run (GameManager.StartRun).
 * - [x] Roulette + briefing (scenario_reveal.tscn) between timer and the run; GameManager.StartRun opens it.
 * - [x] Go() fades to dark and back around every screen change.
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

    private static bool _transitioning;

    /// <summary>Switches to a menu screen with a quick dark fade out and in. Map changes still go through GameManager.ChangeMap.</summary>
    public static void Go(Node from, string path)
    {
        if (_transitioning)
            return;
        _transitioning = true;

        SceneTree tree = from.GetTree();
        var layer = new CanvasLayer { Layer = 100, ProcessMode = Node.ProcessModeEnum.Always };
        var fade = new ColorRect { Color = new Color(0.04f, 0.03f, 0.07f, 0f), MouseFilter = Control.MouseFilterEnum.Stop };
        fade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(fade);
        tree.Root.AddChild(layer);

        var tween = layer.CreateTween();
        tween.TweenProperty(fade, "color:a", 1f, 0.18f);
        tween.TweenCallback(Callable.From(() => tree.ChangeSceneToFile(path)));
        tween.TweenInterval(0.08);
        tween.TweenProperty(fade, "color:a", 0f, 0.22f);
        tween.TweenCallback(Callable.From(() =>
        {
            _transitioning = false;
            layer.QueueFree();
        }));
    }
}
