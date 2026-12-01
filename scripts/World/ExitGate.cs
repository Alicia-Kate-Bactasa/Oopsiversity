/*
 * FILE: ExitGate.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Portal extraction trigger. Lets the player win if at least one main task is done and the loophole check passes, then shows the Report Card.
 *
 * TODO CHECKLIST:
 * - [ ] Implement CanInteract(): at least one Task.IsCompleted.
 * - [ ] On Interact, run ViolationManager.ActiveViolation.CheckEntryLoophole(guard) (or IsCured).
 * - [ ] On success, stop the run, call GameManager.CalculateFinalGrade() and load report_card.tscn.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager, ViolationManager, Task.cs, Guard.cs (portal guard), ReportCard.cs, scenes/interactables/exit_gate.tscn.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class ExitGate : Area2D, IInteractable
{
    // TODO: [Member 3] Emit on successful extraction (ReportCard listens or GameManager changes scene).
    [Signal] public delegate void ExtractedEventHandler(float finalGrade);

    // TODO: [Member 3] Point to the Portal guard that checks the loophole at this gate.
    [Export] public NodePath PortalGuardPath { get; set; }

    public string GetPrompt() => "E: Extract";

    public bool CanInteract(Player player)
    {
        // TODO: [Member 3] return true if at least one main task is completed.
        return false;
    }

    public void Interact(Player player)
    {
        // TODO: [Member 3] Loophole check -> GameManager.CalculateFinalGrade() -> emit Extracted -> report_card.tscn.
    }
}
