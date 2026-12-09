/*
 * FILE: AbilityCooldowns.cs
 * OWNER: Member 1
 * OOP PILLAR: Encapsulation
 * PURPOSE: Keeps the ability cooldown going across map changes. Every map has its own Player (and ability nodes), so each
 *          ability saves its remaining cooldown to GameManager when it leaves the tree and reads it back in _Ready.
 *
 * TODO CHECKLIST:
 * - [x] Restore(): cooldown left from the previous map (0 at the start of a run).
 * - [x] Save(): only the Player's selected ability saves (the other three are freed on _Ready and must not overwrite it).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager (AbilityCooldownLeft / StoreAbilityCooldown), Player.Ability.
 * - Used by: InvisibilityAbility, TimeFreezeAbility, SpeedBoostAbility, DecoyAbility.
 */
using Godot;
using OOPsiversity.Autoload;

namespace OOPsiversity.Entities.Abilities;

public static class AbilityCooldowns
{
    /// <summary>Seconds of cooldown left from the previous map.</summary>
    public static double Restore(Node ability)
    {
        return ability.GetNodeOrNull<GameManager>("/root/GameManager")?.AbilityCooldownLeft ?? 0.0;
    }

    /// <summary>Call from _ExitTree. An effect still running when the map changes ends there, so pass the full Cooldown for it.</summary>
    public static void Save(Node ability, double cooldownLeft)
    {
        if (ability.GetParent() is not Player player || !ReferenceEquals(player.Ability, ability))
            return;

        ability.GetNodeOrNull<GameManager>("/root/GameManager")?.StoreAbilityCooldown(cooldownLeft);
    }
}
