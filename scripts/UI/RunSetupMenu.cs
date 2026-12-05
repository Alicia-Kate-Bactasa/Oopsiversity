/*
 * FILE: RunSetupMenu.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Pre-run menu to pick the character (Mochi or Dango), ability (Invisibility, Time Freeze, Speed Boost, Decoy), difficulty (Easy/Medium/Hard), and timer (5m/3m/2m/1m).
 *
 * TODO CHECKLIST:
 * - [ ] Populate option buttons from the CharacterId, AbilityId, Difficulty and RunTimer enums.
 * - [ ] Show the selected ability's text (7s cloak, 7s freeze, 5s boost, decoy).
 * - [ ] On Start, call GameManager.StartRun(character, ability, difficulty, timer).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.StartRun(), GameEnums (CharacterId, AbilityId, Difficulty, RunTimer), scenes/ui/run_setup_menu.tscn.
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.UI;

public partial class RunSetupMenu : Control
{
    private CharacterId _character = CharacterId.Mochi;
    private AbilityId _ability = AbilityId.Invisibility;
    private Difficulty _difficulty = Difficulty.Easy;
    private RunTimer _timer = RunTimer.FiveMinutes;

    public override void _Ready()
    {
        // TODO: [Member 3] Connect character/ability/difficulty/timer buttons and %StartButton.
    }

    private static string AbilityBlurb(AbilityId id) => id switch
    {
        AbilityId.Invisibility => "Invisibility Cloak (7s)",
        AbilityId.TimeFreeze => "Time Freeze (7s)",
        AbilityId.SpeedBoost => "Speed Boost (5s)",
        AbilityId.Decoy => "Decoy",
        _ => "",
    };

    private void OnStartPressed()
    {
        // TODO: [Member 3] GetNode<GameManager>("/root/GameManager").StartRun(_character, _ability, _difficulty, _timer);
    }
}
