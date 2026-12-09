/*
 * FILE: Player.cs
 * OWNER: Member 1
 * OOP PILLAR: Inheritance
 * PURPOSE: Playable character. Inherits CampusEntity and adds WASD movement, Shift sprint with stamina, E/Space interaction, and the character's ability hotkey.
 *
 * TODO CHECKLIST:
 * - [x] Implement Move(): 8-way WASD (move_*) and arrow key (ui_*) input, MoveAndSlide().
 * - [x] Sprint: apply SprintMultiplier while stamina > 0, drain/regen stamina, emit StaminaChanged, play idle/walk animations.
 * - [x] Track nearest IInteractable from InteractArea area_entered/area_exited and call Interact() on the interact action.
 * - [x] On _Ready(), attach the correct ICharacterAbility child for GameManager.SelectedAbility; trigger it on the ability action.
 * - [x] On _Ready(), show the chosen character: Mochi keeps the AnimatedSprite2D frames in player.tscn (Ishie art), Dango swaps in DangoFrames.
 * - [x] Footstep sounds (walk/run) every stride moved; "denied" when F is pressed during the cooldown.
 * - [x] Tap E interacts; hold E with an item selected to charge a throw, release to throw it the way you face (InventorySystem.ThrowSelected).
 * - [x] While a violation is active, wear its look (assets/sprites/violations/<character>/<LookKey>/); back to normal on ViolationManager.ViolationCured.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: CampusEntity (base), ICharacterAbility children, NoiseEmitter (walk/sprint radius), InventorySystem, HudController (StaminaChanged), Guard/VisionCone (IsInvisible), MapController (spawn), ViolationManager (ActiveViolation.LookKey, ViolationCured), CharacterLook.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities.Abilities;
using OOPsiversity.Inventory;

namespace OOPsiversity.Entities;

public partial class Player : CampusEntity
{
    // Emitted from Move() whenever stamina changes so HudController can update the bar.
    [Signal] public delegate void StaminaChangedEventHandler(float current, float max);

    // Emitted when the nearest usable interactable changes ("" when none); HudController shows it as the prompt.
    [Signal] public delegate void InteractPromptChangedEventHandler(string prompt);

    // TODO: [Member 1] Tune for feel; sprint should make NoiseEmitter louder.
    [Export] public float SprintMultiplier { get; set; } = 1.6f;
    [Export] public float MaxStamina { get; set; } = 100f;
    [Export] public float StaminaDrainPerSecond { get; set; } = 30f;
    [Export] public float StaminaRegenPerSecond { get; set; } = 20f;

    private float _stamina;
    private float _speedMultiplier = 1f;
    private IInteractable _nearestInteractable;
    private string _lastPrompt = "";
    private readonly System.Collections.Generic.List<IInteractable> _nearby = new();
    private ICharacterAbility _ability;
    private SpriteFrames _normalFrames;

    // Dango's animations (resources/characters/dango_frames.tres). Mochi uses the frames already on the AnimatedSprite2D.
    [Export] public SpriteFrames DangoFrames { get; set; }

    public float Stamina => _stamina;
    public bool IsSprinting { get; private set; }

    /// <summary>Set by InvisibilityAbility. VisionCone ignores the player while true.</summary>
    public bool IsInvisible { get; set; }

    public ICharacterAbility Ability => _ability;

    /// <summary>The run's inventory (its data survives map changes).</summary>
    public InventorySystem Inventory => GetNodeOrNull<InventorySystem>("InventorySystem");

    // â”€â”€ Hold-E throwing â”€â”€
    [Export] public float ThrowHoldThreshold { get; set; } = 0.25f; // shorter = a normal E press
    [Export] public float MinThrowDistance { get; set; } = 24f;
    [Export] public float MaxThrowDistance { get; set; } = 128f;
    [Export] public float ThrowChargeSeconds { get; set; } = 1f;    // hold this long for the full distance

    private bool _interactHeld;
    private float _interactHoldTime;
    private ThrowAimMarker _aimMarker;

    private bool IsChargingThrow => _interactHeld && _interactHoldTime >= ThrowHoldThreshold;

    private float ThrowDistance =>
        Mathf.Lerp(MinThrowDistance, MaxThrowDistance, Mathf.Clamp((_interactHoldTime - ThrowHoldThreshold) / ThrowChargeSeconds, 0f, 1f));

    public Player()
    {
        // Overrides CampusEntity's 60 px/s default for the player only; guards keep theirs.
        MoveSpeed = 75f;
    }

    public override void _Ready()
    {
        _stamina = MaxStamina;

        var interactArea = GetNode<Area2D>("InteractArea");
        interactArea.AreaEntered += OnInteractAreaEntered;
        interactArea.AreaExited += OnInteractAreaExited;

        ApplyCharacterLook();
        SelectAbility();
    }

    /// <summary>Shows the chosen character, dressed for the active violation until it is cured.</summary>
    private void ApplyCharacterLook()
    {
        var sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        var character = GetNode<GameManager>("/root/GameManager").SelectedCharacter;

        // Normal look: Mochi keeps the frames from player.tscn, Dango uses DangoFrames.
        _normalFrames = character == CharacterId.Dango && DangoFrames != null ? DangoFrames : sprite.SpriteFrames;

        var violations = GetNode<ViolationManager>("/root/ViolationManager");
        violations.ViolationCured += OnViolationCured;

        SpriteFrames look = null;
        string lookKey = violations.ActiveViolation?.LookKey;
        if (!violations.IsCured && !string.IsNullOrEmpty(lookKey))
            look = CharacterLook.BuildFrames(CharacterLook.ViolationFolder(character.ToString().ToLower(), lookKey));

        SetLook(look ?? _normalFrames);
    }

    /// <summary>Cured (e.g. found black socks): back to the normal look.</summary>
    private void OnViolationCured() => SetLook(_normalFrames);

    private void SetLook(SpriteFrames frames)
    {
        var sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        if (frames == null || sprite.SpriteFrames == frames)
            return;

        sprite.SpriteFrames = frames;
        sprite.Play("idle_down");
    }

    public override void _ExitTree()
    {
        // ViolationManager is an autoload and outlives this node; don't leave it calling a freed player.
        var violations = GetNodeOrNull<ViolationManager>("/root/ViolationManager");
        if (violations != null)
            violations.ViolationCured -= OnViolationCured;
    }

    /// <summary>Keeps the Abilities child that matches the ability picked in the run setup menu and frees the other three.</summary>
    private void SelectAbility()
    {
        string keep = GetNode<GameManager>("/root/GameManager").SelectedAbility switch
        {
            AbilityId.TimeFreeze => "TimeFreezeAbility",
            AbilityId.SpeedBoost => "SpeedBoostAbility",
            AbilityId.Decoy => "DecoyAbility",
            _ => "InvisibilityAbility",
        };

        foreach (Node child in GetNode("Abilities").GetChildren())
        {
            if (child.Name == keep)
                _ability = child as ICharacterAbility;
            else
                child.QueueFree();
        }
    }

    public override void _Process(double delta)
    {
        RefreshNearestInteractable();

        if (_interactHeld)
            _interactHoldTime += (float)delta;

        _aimMarker ??= CreateAimMarker();
        _aimMarker.Visible = IsChargingThrow;
        if (IsChargingThrow)
            _aimMarker.Position = Facing.Normalized() * ThrowDistance;
    }

    private ThrowAimMarker CreateAimMarker()
    {
        var marker = new ThrowAimMarker { Visible = false, ZIndex = 5 };
        AddChild(marker);
        return marker;
    }

    private void OnInteractAreaEntered(Area2D area)
    {
        if (area is IInteractable interactable && !_nearby.Contains(interactable))
            _nearby.Add(interactable);
    }

    private void OnInteractAreaExited(Area2D area)
    {
        if (area is IInteractable interactable)
            _nearby.Remove(interactable);
    }

    /// <summary>Picks the closest usable interactable in reach and tells the HUD when it changes.</summary>
    private void RefreshNearestInteractable()
    {
        IInteractable best = null;
        float bestDistance = float.MaxValue;

        // Iterate backwards so freed nodes (e.g. after a scene change) can be dropped safely.
        for (int i = _nearby.Count - 1; i >= 0; i--)
        {
            if (_nearby[i] is not Area2D node || !IsInstanceValid(node))
            {
                _nearby.RemoveAt(i);
                continue;
            }

            if (!_nearby[i].CanInteract(this))
                continue;

            float distance = GlobalPosition.DistanceSquaredTo(node.GlobalPosition);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = _nearby[i];
            }
        }

        // Re-send the prompt when the target changes or its text changes (e.g. "Inventory full" -> "E: Pick up").
        string prompt = best?.GetPrompt() ?? "";
        if (best == _nearestInteractable && prompt == _lastPrompt)
            return;

        _nearestInteractable = best;
        _lastPrompt = prompt;
        EmitSignal(SignalName.InteractPromptChanged, prompt);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("interact") && !@event.IsEcho())
        {
            // Holding an item: wait for the release to tell a tap (interact) from a hold (throw).
            if (Inventory?.SelectedItem != null)
            {
                GetViewport().SetInputAsHandled();
                _interactHeld = true;
                _interactHoldTime = 0f;
                return;
            }
            if (TryInteract())
            {
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        if (@event.IsActionReleased("interact") && _interactHeld)
        {
            GetViewport().SetInputAsHandled();
            bool throwIt = IsChargingThrow;
            float distance = ThrowDistance;
            _interactHeld = false;

            if (throwIt)
                Inventory?.ThrowSelected(Facing, distance);
            else
                TryInteract();
            return;
        }
        if (@event.IsActionPressed("use_ability") && _ability != null && _ability.CanActivate(this))
        {
            GetViewport().SetInputAsHandled();
            _ability.Activate(this);
            return;
        }
        if (@event.IsActionPressed("use_ability") && _ability != null && !_ability.IsActive)
        {
            SoundManager.Play(SoundManager.Sfx.Denied); // still cooling down
            GetViewport().SetInputAsHandled();
            return;
        }
        // TODO: [Member 3] "slot_1".."slot_3" and "drop_item" are handled by InventorySystem.
    }

    private bool TryInteract()
    {
        if (_nearestInteractable == null || !_nearestInteractable.CanInteract(this))
            return false;
        _nearestInteractable.Interact(this);
        return true;
    }

    public override void Move(double delta)
    {
        Vector2 direction = ReadMoveDirection();
        if (direction != Vector2.Zero)
            Facing = direction.Normalized();

        bool moving = direction != Vector2.Zero;
        float previousStamina = _stamina;
        float multiplier = _speedMultiplier;

        if (moving && Input.IsActionPressed("sprint") && _stamina > 0f)
        {
            IsSprinting = true;
            multiplier *= SprintMultiplier;
            _stamina -= StaminaDrainPerSecond * (float)delta;
        }
        else
        {
            IsSprinting = false;
            _stamina += StaminaRegenPerSecond * (float)delta;
        }

        _stamina = Mathf.Clamp(_stamina, 0f, MaxStamina);
        if (!Mathf.IsEqualApprox(_stamina, previousStamina))
            EmitSignal(SignalName.StaminaChanged, _stamina, MaxStamina);

        Velocity = direction * MoveSpeed * multiplier;
        MoveAndSlide();
        UpdateFootsteps(moving);

        PlayDirectional(moving ? "walk" : "idle");
    }

    // Footsteps: one step sound every stride of distance actually moved (none when walking into a wall).
    private const float WalkStride = 18f;
    private const float RunStride = 24f;
    private float _stepDistance;

    private void UpdateFootsteps(bool moving)
    {
        float stride = IsSprinting ? RunStride : WalkStride;
        if (!moving)
        {
            _stepDistance = stride * 0.7f; // the first step sounds soon after starting to move
            return;
        }

        _stepDistance += GetPositionDelta().Length();
        if (_stepDistance < stride)
            return;
        _stepDistance = 0f;
        SoundManager.Play(IsSprinting ? SoundManager.Sfx.StepRun : SoundManager.Sfx.StepWalk, IsSprinting ? -6f : -9f, 0.12f);
    }

    /// <summary>8-way input from WASD (move_* actions) or the arrow keys (built-in ui_* actions). Length is at most 1.</summary>
    private static Vector2 ReadMoveDirection()
    {
        Vector2 wasd = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        return wasd != Vector2.Zero ? wasd : Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
    }

    /// <summary>Used by SpeedBoostAbility. 1.0 = normal speed.</summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        _speedMultiplier = multiplier;
    }
}
