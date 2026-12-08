/*
 * FILE: GameEnums.cs
 * OWNER: Shared (all members)
 * OOP PILLAR: Supporting
 * PURPOSE: Single source of truth for every enum shared across systems. Add values here instead of redefining enums in other files.
 *
 * TODO CHECKLIST:
 * - [ ] Confirm GradeRank thresholds with Member 3 (GameManager.GetRank).
 * - [ ] Add any new enum values here first, then announce in the team chat so nobody breaks a switch statement.
 * - [ ] Keep RunTimer values in seconds so GameManager can cast them directly.
 * - [x] PortalId and Checkpoint for scenario routes (added by Member 1, step 4).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Every script under scripts/ (GameManager, Guard, InventorySystem, RunSetupMenu, ReportCard, ...).
 */
namespace OOPsiversity.Core;

public enum Difficulty
{
    Easy,
    Medium,
    Hard,
}

/// <summary>Run length. Values are seconds so they can be cast to double directly.</summary>
public enum RunTimer
{
    FiveMinutes = 300,
    ThreeMinutes = 180,
    TwoMinutes = 120,
    OneMinute = 60,
}

/// <summary>Playable look. Only changes the sprite; the ability is chosen separately (AbilityId).</summary>
public enum CharacterId
{
    Mochi,  // Girl
    Dango,  // Boy
}

/// <summary>Ability picked in the run setup menu, independent of the character.</summary>
public enum AbilityId
{
    Invisibility,  // Invisibility Cloak, 7s
    TimeFreeze,    // Time Freeze, 7s
    SpeedBoost,    // Speed Boost, 5s
    Decoy,         // Decoy
}

public enum AlertState
{
    Patrolling,
    Suspicious,
    Chasing,
}

public enum GuardType
{
    Portal,  // Stationary at Portal 1 / Portal 2, runs the entry loophole check
    Roving,  // Walks a patrol path inside Bunzel
}

public enum SlotType
{
    Hand,    // 1 slot
    Pocket,  // 2 slots
    Bag,     // +3 slots after picking up the hidden campus backpack
}

public enum ItemType
{
    Task,       // Main task objective item
    Bonus,      // Collectible pull-up (-0.15)
    Cure,       // Fixes the active violation (e.g. black socks)
    Throwable,  // Sound lure (bottle)
}

public enum ViolationTier
{
    Uniform,
    Id,
    Appearance,
}

public enum GradeRank
{
    // TODO: [Member 3] Finalize thresholds in GameManager.GetRank().
    Excellent,   // 1.00 - 1.50
    VeryGood,    // 1.51 - 2.00
    Good,        // 2.01 - 2.50
    Satisfactory,// 2.51 - 3.00
    Failed,      // 3.01 - 4.99
    Incomplete,  // 5.0 INC (caught or timer hit 0:00)
}

/// <summary>The two campus gates on the street map. A scenario starts outside one and escapes through one.</summary>
public enum PortalId
{
    Portal1 = 1,
    Portal2 = 2,
}

/// <summary>Places a scenario's route passes through (set on MapController or a CheckpointArea).</summary>
public enum Checkpoint
{
    None,
    Bunzel1F,
    Bunzel2F,
    Canteen,
}
