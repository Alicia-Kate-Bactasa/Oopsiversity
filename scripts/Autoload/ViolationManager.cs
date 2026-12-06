/*
 * FILE: ViolationManager.cs
 * OWNER: Member 3 (rolling and curing written by Member 1 with Member 3's OK)
 * OOP PILLAR: Polymorphism
 * PURPOSE: Autoload that randomizes the run's active violation for the chosen difficulty and exposes its tasks and loophole rules.
 *
 * TODO CHECKLIST:
 * - [x] Easy/Medium/Hard pools of IViolation instances (BuildPool). Easy: socks, slippers, skirt, shoes. Medium: PE shirt, org shirt, bottoms, alterations. Hard: hair color, no ID.
 * - [x] RollViolation(difficulty): pick one, reset _isCured, emit ViolationAssigned for the HUD.
 * - [x] CureViolation(itemId): cures only when the item matches ActiveViolation.CureItemId. CureViolation() (no id) cures any curable violation.
 * - [ ] Load pools from resources/scenarios/*.tres instead, if the team adds a Scenario resource.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.StartRun (caller), Guard/ExitGate (CheckEntryLoophole via ActiveViolation), HudController (ViolationAssigned), Item.Use / InventorySystem (cure items), Player (ViolationCured -> normal look).
 */
using System.Collections.Generic;
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Violations;

namespace OOPsiversity.Autoload;

/// <summary>Autoload name: ViolationManager (see project.godot).</summary>
public partial class ViolationManager : Node
{
    /// <summary>Emitted after RollViolation() with the display name for the HUD.</summary>
    [Signal] public delegate void ViolationAssignedEventHandler(string violationName);

    /// <summary>Emitted once when the player cures the violation with its Cure item. Player switches back to the normal look.</summary>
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
        var pool = BuildPool(difficulty);
        _activeViolation = pool[_rng.RandiRange(0, pool.Count - 1)];
        _isCured = false;
        EmitSignal(SignalName.ViolationAssigned, _activeViolation.DisplayName);
        return _activeViolation;
    }

    /// <summary>Fresh violation instances for one difficulty (new objects every roll, so no run state leaks between runs).</summary>
    private static List<IViolation> BuildPool(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => new List<IViolation>
        {
            new UniformViolation(UniformIssue.Socks),
            new UniformViolation(UniformIssue.Slippers),
            new UniformViolation(UniformIssue.Skirt),
            new UniformViolation(UniformIssue.Shoes),
        },
        Difficulty.Medium => new List<IViolation>
        {
            new UniformViolation(UniformIssue.PeShirt),
            new UniformViolation(UniformIssue.OrgShirt),
            new UniformViolation(UniformIssue.Bottoms),
            new UniformViolation(UniformIssue.Alterations),
        },
        _ => new List<IViolation>
        {
            new AppearanceViolation(),
            new IdViolation(),
        },
    };

    /// <summary>Cures the violation if itemId is its cure item (e.g. "black_socks" for socks). Returns true if it was cured now.</summary>
    public bool CureViolation(string itemId)
    {
        if (_activeViolation?.CureItemId == null || _activeViolation.CureItemId != itemId)
            return false;

        return MarkCured();
    }

    /// <summary>Cures the violation if it has any cure item. Prefer CureViolation(item.Id), which checks the item matches.</summary>
    public void CureViolation()
    {
        if (_activeViolation?.CureItemId != null)
            MarkCured();
    }

    private bool MarkCured()
    {
        if (_isCured)
            return false;

        _isCured = true;
        EmitSignal(SignalName.ViolationCured);
        return true;
    }
}
