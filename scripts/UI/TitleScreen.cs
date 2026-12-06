/*
 * FILE: TitleScreen.cs
 * OWNER: Member 3 (wired by Member 1 for the game loop)
 * OOP PILLAR: Supporting
 * PURPOSE: Home screen (June's design in scenes/ui/title_screen.tscn): START begins run setup, EXIT quits.
 *
 * TODO CHECKLIST:
 * - [x] START -> character selection; EXIT -> GetTree().Quit().
 * - [ ] Report Card (SaveManager best grades) and a Controls panel (WASD, Shift, E/Space, F, 1-3, Q, Esc) if the design adds buttons for them.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Screens.cs, RunSetupMenu.cs, scenes/ui/title_screen.tscn (START and EXIT TextureButtons).
 */
using Godot;

namespace OOPsiversity.UI;

// Inherits Node so it works on June's Node2D-based screen.
public partial class TitleScreen : Node
{
    public override void _Ready()
    {
        var start = GetNodeOrNull<BaseButton>("START");
        var exit = GetNodeOrNull<BaseButton>("EXIT");

        if (start != null)
        {
            start.Pressed += () => Screens.Go(this, Screens.Character);
            start.GrabFocus();
        }

        if (exit != null)
            exit.Pressed += () => GetTree().Quit();
    }
}
