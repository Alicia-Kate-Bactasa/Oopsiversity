/*
 * FILE: Task.cs
 * OWNER: Member 3
 * OOP PILLAR: Encapsulation
 * PURPOSE: Resource for one main task objective (e.g. submit the scantron at LB286) and its completion state for the current run.
 *
 * TODO CHECKLIST:
 * - [x] Exports: Id, Description, LocationHint, RequiredItem, Points (scenario points; Points / 100 = pull-up).
 * - [x] TryComplete() for "do" tasks; SetCompleted() for collect tasks (RequiredItem held in the inventory).
 * - [ ] Emit Completed so HudController ticks the checklist and ExitGate unlocks.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ViolationManager / scenarios .tres (task lists), InventorySystem (RequiredItem), HudController (checklist), ExitGate.cs (>= 1 task done).
 */
using Godot;

namespace OOPsiversity.Inventory;

[GlobalClass]
public partial class Task : Resource
{
    // TODO: [Member 3] Emit when the task is completed for the HUD checklist and ExitGate.
    [Signal] public delegate void CompletedEventHandler(Task task);

    [Export] public string Id { get; set; } = "";
    [Export] public string Description { get; set; } = "";

    // TODO: [Member 3] e.g. "2F Classroom LB286".
    [Export] public string LocationHint { get; set; } = "";
    [Export] public Item RequiredItem { get; set; }

    /// <summary>Scenario points (e.g. 50). Completing the task lowers the grade by Points / 100.</summary>
    [Export] public int Points { get; set; }

    private bool _isCompleted;

    public bool IsCompleted => _isCompleted;

    public bool TryComplete(InventorySystem inventory)
    {
        if (_isCompleted)
            return true;

        bool hasRequirement = RequiredItem == null || (inventory != null && inventory.HasItem(RequiredItem));
        if (!hasRequirement)
            return false;

        _isCompleted = true;
        EmitSignal(SignalName.Completed, this);
        return true;
    }

    /// <summary>Collect tasks: done while the item is in the inventory, undone when it is dropped or thrown.</summary>
    public void SetCompleted(bool completed)
    {
        if (completed == _isCompleted)
            return;
        _isCompleted = completed;
        if (completed)
            EmitSignal(SignalName.Completed, this);
    }

    /// <summary>Call at the start of each run because Resources are shared between scenes.</summary>
    public void ResetProgress()
    {
        _isCompleted = false;
    }
}
