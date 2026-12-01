/*
 * FILE: ProctorEvent.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: Meebo's 10-second Emergency Proctor event in a 2F classroom: staying the full hold gives -0.35, catching the cheater adds -0.15 (-0.50 total).
 *
 * TODO CHECKLIST:
 * - [ ] Start(): show Meebo's prompt via DialogueBox and start the 10s hold timer.
 * - [ ] If the player stays inside the classroom Area2D for 10s, ApplyPullUp(0.35, ...).
 * - [ ] If the player catches the cheater during the hold, ApplyPullUp(0.15, ...).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: SideEventManager (starts it), GameManager.ApplyPullUp(), DialogueBox.cs, FavorNpc (Meebo NPC), bunzel_2f.tscn (classroom area).
 */
using Godot;

namespace OOPsiversity.Events;

public partial class ProctorEvent : Node
{
    // TODO: [Member 3] Emit when the event finishes with the total pull-up earned (0, 0.35, or 0.50).
    [Signal] public delegate void ProctorEventFinishedEventHandler(float totalPullUp);

    [Export] public float HoldDuration { get; set; } = 10f;
    [Export] public float HoldReward { get; set; } = 0.35f;
    [Export] public float CheaterBonus { get; set; } = 0.15f;

    // TODO: [Member 3] Assign the classroom Area2D in bunzel_2f.tscn.
    [Export] public NodePath ClassroomAreaPath { get; set; }

    private double _holdTimeLeft;
    private bool _isActive;
    private bool _cheaterCaught;

    public bool IsActive => _isActive;

    public void Start()
    {
        // TODO: [Member 3] Show Meebo's request, set _holdTimeLeft = HoldDuration, _isActive = true.
    }

    public override void _Process(double delta)
    {
        // TODO: [Member 3] Count down only while the player is inside the classroom; fail if they leave.
    }

    public void CatchCheater()
    {
        // TODO: [Member 3] Only valid while _isActive; set _cheaterCaught.
    }
}
