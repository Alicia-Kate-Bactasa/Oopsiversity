/*
 * FILE: TaskSpot.cs
 * OWNER: Member 1 (step 5: tasks and items)
 * OOP PILLAR: Encapsulation
 * PURPOSE: A place where a scenario task is done (submit the assignment, buy coffee, grab the USB...). It only appears when the
 *          active scenario has a task with this TaskId; pressing E completes it (GameManager.CompleteTask) and it disappears.
 *
 * TODO CHECKLIST:
 * - [x] Hidden and not interactable unless the run has an unfinished task with TaskId.
 * - [x] Prompt from the task's Description ("E: Submit IS3106 assignment").
 * - [x] Interact -> GameManager.CompleteTask(TaskId) (pull-up = Points / 100), then hide.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (RunTasks, CompleteTask), Task.cs, ScenarioLibrary (task ids), scenes/interactables/task_spot.tscn.
 * - Placed in: outside_street (Canteen), bunzel_1f, bunzel_2f under Interactables/Tasks.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Inventory;

public partial class TaskSpot : Area2D, IInteractable
{
    /// <summary>Must match a task id in ScenarioLibrary.cs, e.g. "submit_assignment".</summary>
    [Export] public string TaskId { get; set; } = "";

    private GameManager _gameManager;
    private Task _task;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        foreach (var task in _gameManager.RunTasks)
            if (task.Id == TaskId)
                _task = task;

        if (_task == null || _task.IsCompleted)
            Disable();
    }

    public string GetPrompt() => $"E: {_task?.Description ?? TaskId}";

    public bool CanInteract(Player player) => _task != null && !_task.IsCompleted && _gameManager.IsRunActive;

    public void Interact(Player player)
    {
        if (!CanInteract(player))
            return;

        _gameManager.CompleteTask(TaskId);
        Disable();
    }

    private void Disable()
    {
        Hide();
        SetDeferred(Area2D.PropertyName.Monitorable, false);
        SetDeferred(Area2D.PropertyName.Monitoring, false);
    }
}
