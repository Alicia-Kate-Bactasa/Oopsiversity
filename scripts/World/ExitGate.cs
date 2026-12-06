/*
 * FILE: ExitGate.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Inheritance / Polymorphism
 * PURPOSE: The campus exit portal. It IS a SceneTransition (inherits it): before your objective is done it just walks you
 *          back out to the street like any portal; once a main task is done, pressing E finishes the run and shows the Report Card.
 *
 * TODO CHECKLIST:
 * - [x] Inherit SceneTransition and override GetPrompt/Interact.
 * - [x] Objective check: GameManager.HasCompletedMainTask (true while the run has no tasks yet, until step 5 adds them).
 * - [x] On success call GameManager.CompleteRun() (time and cure pull-ups, final grade, save, report_card.tscn).
 * - [ ] Step 4: only the scenario's exit portal (Portal 1 or 2) finishes the run.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: SceneTransition.cs (base class), GameManager (HasCompletedMainTask, CompleteRun), ReportCard.cs.
 * - Used by: bunzel_1f.tscn Transitions/Portal1Exit (script override on the scene_transition instance), scenes/interactables/exit_gate.tscn.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class ExitGate : SceneTransition
{
    [Signal] public delegate void ExtractedEventHandler(float finalGrade);

    [Export] public string ExtractPromptText { get; set; } = "E: Leave campus (finish)";

    private GameManager GameManager => GetNode<GameManager>("/root/GameManager");

    public override string GetPrompt() => GameManager.HasCompletedMainTask ? ExtractPromptText : base.GetPrompt();

    public override bool CanInteract(Player player) => true;

    public override void Interact(Player player)
    {
        if (!GameManager.HasCompletedMainTask)
        {
            Travel();
            return;
        }

        float finalGrade = GameManager.CompleteRun();
        EmitSignal(SignalName.Extracted, finalGrade);
    }
}
