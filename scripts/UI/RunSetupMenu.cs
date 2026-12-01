/*
 * FILE: RunSetupMenu.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Pre-run menu to pick the character (June, Lily, Kensu, Ishie), difficulty (Easy/Medium/Hard), and timer (5m/3m/2m/1m).
 *
 * TODO CHECKLIST:
 * - [ ] Populate option buttons from the CharacterId, Difficulty and RunTimer enums.
 * - [ ] Show each character's ability text (June 7s cloak, Lily 7s freeze, Kensu 5s boost, Ishie decoy).
 * - [ ] On Start, call GameManager.StartRun(character, difficulty, timer).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.StartRun(), GameEnums (CharacterId, Difficulty, RunTimer), scenes/ui/run_setup_menu.tscn.
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.UI;

public partial class RunSetupMenu : Control
{
    private CharacterId _character = CharacterId.June;
    private Difficulty _difficulty = Difficulty.Easy;
    private RunTimer _timer = RunTimer.FiveMinutes;

    public override void _Ready()
    {
        // TODO: [Member 3] Connect character/difficulty/timer buttons and %StartButton.
    }

    private static string AbilityBlurb(CharacterId id) => id switch
    {
        CharacterId.June => "Invisibility Cloak (7s)",
        CharacterId.Lily => "Time Freeze (7s)",
        CharacterId.Kensu => "Speed Boost (5s)",
        CharacterId.Ishie => "Decoy",
        _ => "",
    };

    private void OnStartPressed()
    {
        // TODO: [Member 3] GetNode<GameManager>("/root/GameManager").StartRun(_character, _difficulty, _timer);
    }
}
