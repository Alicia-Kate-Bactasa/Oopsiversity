/*
 * FILE: ICharacterAbility.cs
 * OWNER: Member 1
 * OOP PILLAR: Polymorphism
 * PURPOSE: Contract every character ability implements so Player can call Activate() without knowing which character is selected.
 *
 * TODO CHECKLIST:
 * - [x] Keep members limited to what Player and HudController need.
 * - [x] Each ability node emits its own Activated/Ended signals for the HUD cooldown icon.
 * - [x] Document duration and cooldown values in the implementing class.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs (caller), InvisibilityAbility, TimeFreezeAbility, SpeedBoostAbility, DecoyAbility (implementers), HudController (cooldown display).
 */
namespace OOPsiversity.Entities.Abilities;

public interface ICharacterAbility
{
    string DisplayName { get; }

    /// <summary>Seconds the effect lasts (0 for instant abilities like Decoy).</summary>
    float Duration { get; }

    /// <summary>Seconds after the effect ends before it can be used again.</summary>
    float Cooldown { get; }

    bool IsActive { get; }

    /// <summary>Remaining cooldown in seconds (0 = ready). Used by the HUD.</summary>
    float CooldownRemaining { get; }

    bool CanActivate(Player player);

    void Activate(Player player);
}
