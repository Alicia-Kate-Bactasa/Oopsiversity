/*
 * FILE: Player.cs
 * OWNER: Member 1
 * OOP PILLAR: Inheritance
 * PURPOSE: Playable character. Inherits CampusEntity and adds WASD movement, Shift sprint with stamina, E/Space interaction, and the character's ability hotkey.
 *
 * TODO CHECKLIST:
 * - [x] Implement Move(): 8-way WASD (move_*) and arrow key (ui_*) input, MoveAndSlide().
 * - [ ] Sprint: apply SprintMultiplier while stamina > 0, drain/regen stamina.
 * - [ ] Track nearest IInteractable from InteractArea area_entered/area_exited and call Interact() on the interact action.
 * - [ ] On _Ready(), attach the correct ICharacterAbility child for GameManager.SelectedCharacter; trigger it on the ability action.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: CampusEntity (base), ICharacterAbility children, NoiseEmitter (walk/sprint radius), InventorySystem, HudController (StaminaChanged), Guard/VisionCone (IsInvisible), MapController (spawn).
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities.Abilities;

namespace OOPsiversity.Entities;

public partial class Player : CampusEntity
{
    // TODO: [Member 1] Emit when stamina changes so HudController can update the bar.
    [Signal] public delegate void StaminaChangedEventHandler(float current, float max);

    // TODO: [Member 1] Emit when the nearest interactable changes ("" when none) for the HUD prompt.
    [Signal] public delegate void InteractPromptChangedEventHandler(string prompt);

    // TODO: [Member 1] Tune for feel; sprint should make NoiseEmitter louder.
    [Export] public float SprintMultiplier { get; set; } = 1.6f;
    [Export] public float MaxStamina { get; set; } = 100f;
    [Export] public float StaminaDrainPerSecond { get; set; } = 30f;
    [Export] public float StaminaRegenPerSecond { get; set; } = 20f;

    private float _stamina;
    private float _speedMultiplier = 1f;
    private IInteractable _nearestInteractable;
    private ICharacterAbility _ability;

    public float Stamina => _stamina;
    public bool IsSprinting { get; private set; }

    /// <summary>Set by InvisibilityAbility (June). VisionCone ignores the player while true.</summary>
    public bool IsInvisible { get; set; }

    public ICharacterAbility Ability => _ability;

    public Player()
    {
        // Overrides CampusEntity's 60 px/s default for the player only; guards keep theirs.
        MoveSpeed = 75f;
    }

    public override void _Ready()
    {
        _stamina = MaxStamina;
        // TODO: [Member 1] Connect $InteractArea AreaEntered/AreaExited to track _nearestInteractable.
        // TODO: [Member 1] Pick the ability node for GameManager.SelectedCharacter (June/Lily/Kensu/Ishie).
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // TODO: [Member 1] "interact" -> _nearestInteractable?.Interact(this) if CanInteract(this).
        // TODO: [Member 1] "use_ability" -> _ability?.Activate(this) if CanActivate.
        // TODO: [Member 3] "slot_1".."slot_3" and "drop_item" are handled by InventorySystem.
    }

    public override void Move(double delta)
    {
        Vector2 direction = ReadMoveDirection();
        if (direction != Vector2.Zero)
            Facing = direction.Normalized();

        // TODO: [Member 1] Sprint while "sprint" is held and _stamina > 0 (drain/regen stamina).
        Velocity = direction * MoveSpeed * _speedMultiplier;
        MoveAndSlide();
    }

    /// <summary>8-way input from WASD (move_* actions) or the arrow keys (built-in ui_* actions). Length is at most 1.</summary>
    private static Vector2 ReadMoveDirection()
    {
        Vector2 wasd = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        return wasd != Vector2.Zero ? wasd : Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
    }

    /// <summary>Used by SpeedBoostAbility (Kensu). 1.0 = normal speed.</summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        _speedMultiplier = multiplier;
    }
}
