/*
 * FILE: SideEventManager.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Schedules global side events during a run. Long runs (5m/3m) and short runs (2m/1m) use different event pools and timings.
 *
 * TODO CHECKLIST:
 * - [ ] Read GameManager.SelectedTimer and build the event schedule at run start.
 * - [ ] Start events (e.g. ProctorEvent) at the scheduled TimeRemaining and emit SideEventStarted.
 * - [ ] Make sure only one side event runs at a time.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (TimerTicked, SelectedTimer), ProctorEvent.cs, FavorNpc.cs, HudController (event banner).
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.Events;

public partial class SideEventManager : Node
{
    // TODO: [Member 3] Emit when an event begins/ends so HudController can show a banner.
    [Signal] public delegate void SideEventStartedEventHandler(string eventName);
    [Signal] public delegate void SideEventEndedEventHandler(string eventName);

    private bool _eventRunning;

    public override void _Ready()
    {
        // TODO: [Member 3] Connect GameManager.TimerTicked and build the schedule.
    }

    private bool IsLongRun(RunTimer timer) => timer is RunTimer.FiveMinutes or RunTimer.ThreeMinutes;

    private void OnTimerTicked(double secondsRemaining)
    {
        // TODO: [Member 3] Start the next scheduled event when its time is reached.
    }
}
