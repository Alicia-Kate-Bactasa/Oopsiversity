/*
 * FILE: ExitGate.cs
 * OWNER: Member 3 (written by Member 1 for the game loop)
 * OOP PILLAR: Inheritance / Polymorphism
 * PURPOSE: The street side of a campus gate (Portal 1 or 2). It IS a SceneTransition (inherits it): once the route is done,
 *          the scenario's exit portal offers "E: Escape" and finishes the run (Report Card). Other portals stay quiet,
 *          or travel normally if a TargetScenePath is set.
 *
 * TODO CHECKLIST:
 * - [x] Inherit SceneTransition and override GetPrompt/CanInteract/Interact.
 * - [x] Only the scenario's ExitPortal finishes the run, and only when GameManager.CanExtract (route checkpoints done).
 * - [x] ExitIndicator: glowing zone, EXIT arrow and an off-screen pointer once the route is done.
 * - [x] On success call GameManager.CompleteRun() (time and cure pull-ups, final grade, save, report_card.tscn).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: SceneTransition.cs (base class), GameManager (CanExtract, CompleteRun), ViolationManager.ActiveScenario, ReportCard.cs.
 * - Used by: outside_street.tscn Transitions/Portal1Gate and Portal2Gate (exit_gate.tscn instances).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class ExitGate : SceneTransition
{
    [Signal] public delegate void ExtractedEventHandler(float finalGrade);

    /// <summary>Which campus gate this is; only the scenario's exit portal can finish the run.</summary>
    [Export] public PortalId Portal { get; set; } = PortalId.Portal1;

    private GameManager GameManager => GetNode<GameManager>("/root/GameManager");

    private bool CanFinishHere
    {
        get
        {
            var scenario = GetNode<ViolationManager>("/root/ViolationManager").ActiveScenario;
            return scenario != null && scenario.ExitPortal == Portal && GameManager.CanExtract;
        }
    }

    private bool HasDestination => !string.IsNullOrEmpty(TargetScenePath);

    /// <summary>Green EXIT zone once the run can finish here; plain door marks if this portal only travels.</summary>
    protected override void AttachIndicator()
    {
        AreaIndicator.Attach<ExitIndicator>(this, () => CanFinishHere);
        AreaIndicator.Attach<DoorIndicator>(this, () => HasDestination && !CanFinishHere);
    }

    public override string GetPrompt() => CanFinishHere ? $"E: Escape through Portal {(int)Portal}" : base.GetPrompt();

    public override bool CanInteract(Player player) => CanFinishHere || (HasDestination && base.CanInteract(player));

    public override void Interact(Player player)
    {
        if (!CanFinishHere)
        {
            Travel();
            return;
        }

        SoundManager.Play(SoundManager.Sfx.Escape);
        float finalGrade = GameManager.CompleteRun();
        EmitSignal(SignalName.Extracted, finalGrade);
    }
}
