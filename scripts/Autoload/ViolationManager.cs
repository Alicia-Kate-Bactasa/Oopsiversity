/*
 * FILE: ViolationManager.cs
 * OWNER: Member 3
 * OOP PILLAR: Polymorphism
 * PURPOSE: Autoload that randomizes the run's active violation for the chosen difficulty and exposes its tasks and loophole rules.
 *
 * TODO CHECKLIST:
 * - [ ] Build Easy/Medium/Hard pools of IViolation instances (or load them from resources/scenarios/*.tres).
 * - [ ] Implement RollViolation(difficulty) and emit ViolationAssigned for the HUD.
 * - [ ] Implement CureViolation() when the player uses the matching Cure item.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.StartRun (caller), Guard/ExitGate (CheckEntryLoophole via ActiveViolation), HudController (ViolationAssigned), InventorySystem (cure items).
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Violations;

namespace OOPsiversity.Autoload;

/// <summary>Autoload name: ViolationManager (see project.godot).</summary>
public partial class ViolationManager : Node
{
    // TODO: [Member 3] Emit after RollViolation() with the display name for the HUD.
    [Signal] public delegate void ViolationAssignedEventHandler(string violationName);

    // TODO: [Member 3] Emit when the player cures the violation with a Cure item.
    [Signal] public delegate void ViolationCuredEventHandler();

    private readonly RandomNumberGenerator _rng = new();
    private IViolation _activeViolation;
    private bool _isCured;

    public IViolation ActiveViolation => _activeViolation;
    public bool IsCured => _isCured;

    public override void _Ready()
    {
        _rng.Randomize();
    }

    public IViolation RollViolation(Difficulty difficulty)
    {
        // TODO: [Member 3] Pick from a per-difficulty pool, e.g.
        //       Easy   -> UniformViolation (socks, slippers, PE shirt...)
        //       Medium -> UniformViolation (alterations, incomplete uniform) / AppearanceViolation
        //       Hard   -> IdViolation (instant fail if spotted)
        //       Assign _activeViolation, reset _isCured, emit ViolationAssigned.
        return _activeViolation;
    }

    public void CureViolation()
    {
        // TODO: [Member 3] Set _isCured = true, emit ViolationCured.
    }
}
