/*
 * FILE: Scenario.cs
 * OWNER: Member 1 (step 4: roulette + storyline)
 * OOP PILLAR: Encapsulation
 * PURPOSE: One storyline: the violation it comes with, where you start and escape (Portal 1/2), the checkpoints on the way,
 *          the tasks with points, and the story shown in the briefing. ScenarioLibrary.cs holds all of them.
 *
 * TODO CHECKLIST:
 * - [x] Violation factory (fresh IViolation per run), portals, checkpoints, tasks, optional cure hint, story.
 * - [x] CreateTasks(): fresh Task objects every run, so no progress leaks between runs. Collect tasks get their Item as RequiredItem.
 * - [x] RouteText for the briefing ("Portal 1 > Bunzel 2F > Canteen > Portal 2").
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: ScenarioLibrary (data), ViolationManager (rolls one), GameManager (tasks, checkpoints, portals), ScenarioReveal (briefing), HudController (objective).
 */
using System;
using System.Linq;
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Inventory;

namespace OOPsiversity.Violations;

public sealed class Scenario
{
    public Difficulty Difficulty { get; init; }
    public Func<IViolation> CreateViolation { get; init; }
    public PortalId StartPortal { get; init; }
    public PortalId ExitPortal { get; init; }
    public Checkpoint[] Checkpoints { get; init; } = Array.Empty<Checkpoint>();
    public (string Id, string Description, string Location, int Points)[] Tasks { get; init; } = Array.Empty<(string, string, string, int)>();

    /// <summary>Optional extra, e.g. "Find black socks" (cures the violation). Empty if the violation has no cure.</summary>
    public string CureHint { get; init; } = "";
    public string Story { get; init; } = "";

    /// <summary>Fresh Task objects. A task with an item file (resources/items/{id}.tres) is a collect task: done while that item is held.</summary>
    public Task[] CreateTasks() => Tasks
        .Select(task => new Task
        {
            Id = task.Id,
            Description = task.Description,
            LocationHint = task.Location,
            Points = task.Points,
            RequiredItem = ResourceLoader.Exists(ItemPath(task.Id)) ? GD.Load<Item>(ItemPath(task.Id)) : null,
        })
        .ToArray();

    public static string ItemPath(string id) => $"res://resources/items/{id}.tres";

    public string RouteText =>
        string.Join(" > ", new[] { PortalName(StartPortal) }
            .Concat(Checkpoints.Select(CheckpointName))
            .Append(PortalName(ExitPortal)));

    public static string PortalName(PortalId portal) => $"Portal {(int)portal}";

    public static string CheckpointName(Checkpoint checkpoint) => checkpoint switch
    {
        Checkpoint.Bunzel1F => "Bunzel 1F",
        Checkpoint.Bunzel2F => "Bunzel 2F",
        Checkpoint.Canteen => "Canteen",
        _ => "",
    };
}
