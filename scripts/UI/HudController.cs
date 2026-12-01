/*
 * FILE: HudController.cs
 * OWNER: Member 3
 * OOP PILLAR: Supporting
 * PURPOSE: 320x180 HUD overlay: timer, stamina bar, suspicion eye, active violation, ability cooldown, task checklist, and inventory slots.
 *
 * TODO CHECKLIST:
 * - [ ] Connect GameManager.TimerTicked, Player.StaminaChanged, InventorySystem.InventoryChanged, ViolationManager.ViolationAssigned.
 * - [ ] Show the highest AlertState among guards in the suspicion eye (Guard.AlertStateChanged).
 * - [ ] Draw the ability cooldown from Player.Ability.CooldownRemaining every frame.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager, ViolationManager, Player, InventorySystem, Guard, ICharacterAbility, Task.cs, scenes/ui/hud.tscn.
 */
using Godot;
using OOPsiversity.Core;

namespace OOPsiversity.UI;

public partial class HudController : CanvasLayer
{
    // TODO: [Member 3] Wire node references in hud.tscn (unique names: %TimerLabel, %StaminaBar, ...).
    private Label _timerLabel;
    private ProgressBar _staminaBar;
    private TextureRect _suspicionEye;
    private Label _violationLabel;
    private Label _promptLabel;

    public override void _Ready()
    {
        _timerLabel = GetNodeOrNull<Label>("%TimerLabel");
        _staminaBar = GetNodeOrNull<ProgressBar>("%StaminaBar");
        _suspicionEye = GetNodeOrNull<TextureRect>("%SuspicionEye");
        _violationLabel = GetNodeOrNull<Label>("%ViolationLabel");
        _promptLabel = GetNodeOrNull<Label>("%PromptLabel");
        // TODO: [Member 3] Connect autoload + player signals listed in the header.
    }

    public void UpdateTimer(double secondsRemaining)
    {
        // TODO: [Member 3] Format as m:ss; flash red under 30s.
    }

    public void UpdateStamina(float current, float max)
    {
        // TODO: [Member 3] _staminaBar.Value = current / max * 100.
    }

    public void UpdateSuspicion(AlertState state)
    {
        // TODO: [Member 3] Swap eye texture (closed / half / open red).
    }

    public void UpdatePrompt(string prompt)
    {
        // TODO: [Member 3] Show/hide _promptLabel.
    }
}
