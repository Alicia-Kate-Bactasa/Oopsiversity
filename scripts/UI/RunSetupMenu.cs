/*
 * FILE: RunSetupMenu.cs
 * OWNER: Member 3 (wired by Member 1 for the game loop)
 * OOP PILLAR: Encapsulation
 * PURPOSE: Drives the four pre-run screens (character, ability, difficulty, timer). Each screen's root uses this script with its Step set; picks are kept until the last screen calls GameManager.StartRun.
 *
 * TODO CHECKLIST:
 * - [x] Character: TextureButton = Mochi, TextureButton2 = Dango (character_selection.tscn).
 * - [x] Ability: Invisibility, Timefreeze, SpeedBoost, Decoy buttons (choose_power.tscn).
 * - [x] Difficulty: three cards built in code (BuildDifficultyScreen): Easy / Medium / Hard with threat pips and what changes.
 * - [x] Timer: 5 / 3 / 2 / 1 minute buttons built in code (timer_pick.tscn), then StartRun.
 * - [x] Character cards: idle animation plays; hover/focus makes the character hop, grow and animate faster.
 * - [x] Esc goes back one screen.
 * - [x] Timer screen cards built with UiKit (same look as choose_power.tscn).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.StartRun(), GameEnums (CharacterId, AbilityId, Difficulty, RunTimer), Screens.cs.
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;

namespace OOPsiversity.UI;

public enum SetupStep
{
    Character,
    Ability,
    Difficulty,
    Timer,
}

// Inherits Node so it works on June's Node2D-based screens.
public partial class RunSetupMenu : Node
{
    [Export] public SetupStep Step { get; set; } = SetupStep.Character;

    // Picks survive scene changes until the run starts; only this class writes them.
    private static CharacterId _character = CharacterId.Mochi;
    private static AbilityId _ability = AbilityId.Invisibility;
    private static Difficulty _difficulty = Difficulty.Easy;

    public override void _EnterTree() => UiKit.EnterSharp(this);

    public override void _ExitTree() => UiKit.ExitSharp(this);

    public override void _Ready()
    {
        switch (Step)
        {
            case SetupStep.Character:
                Bind("TextureButton", () => { _character = CharacterId.Mochi; Screens.Go(this, Screens.Ability); });
                Bind("TextureButton2", () => { _character = CharacterId.Dango; Screens.Go(this, Screens.Ability); });
                AnimateCharacter("TextureButton");
                AnimateCharacter("TextureButton2");
                break;
            case SetupStep.Ability:
                Bind("Invisibility", () => PickAbility(AbilityId.Invisibility));
                Bind("Timefreeze", () => PickAbility(AbilityId.TimeFreeze));
                Bind("SpeedBoost", () => PickAbility(AbilityId.SpeedBoost));
                Bind("Decoy", () => PickAbility(AbilityId.Decoy));
                GetNodeOrNull<Button>("Invisibility")?.GrabFocus();
                break;
            case SetupStep.Difficulty:
                BuildDifficultyScreen();
                break;
            case SetupStep.Timer:
                BuildTimerScreen();
                break;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
            return;

        GetViewport().SetInputAsHandled();
        Screens.Go(this, Step switch
        {
            SetupStep.Ability => Screens.Character,
            SetupStep.Difficulty => Screens.Ability,
            SetupStep.Timer => Screens.Difficulty,
            _ => Screens.Title,
        });
    }

    private void Bind(string buttonName, System.Action onPressed)
    {
        var button = GetNodeOrNull<BaseButton>(buttonName);
        if (button == null)
        {
            GD.PushWarning($"{Name}: button '{buttonName}' not found.");
            return;
        }
        button.Pressed += onPressed;
    }

    // Character cards: the idle animation always plays; hovering (or focusing) a card makes its character hop, grow a little and animate faster.
    private void AnimateCharacter(string buttonName)
    {
        var button = GetNodeOrNull<BaseButton>(buttonName);
        var sprite = button?.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D") ?? button?.GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D2");
        if (sprite == null)
            return;

        sprite.Play();
        Vector2 restPosition = sprite.Position;
        Vector2 restScale = sprite.Scale;
        Tween tween = null;

        void SetHover(bool hovered)
        {
            tween?.Kill();
            tween = CreateTween().SetParallel();
            tween.TweenProperty(sprite, "position", restPosition + (hovered ? new Vector2(0, -50) : Vector2.Zero), 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "scale", hovered ? restScale * 1.12f : restScale, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(sprite, "modulate", hovered ? new Color(1.12f, 1.12f, 1.12f) : Colors.White, 0.12f);
            sprite.SpeedScale = hovered ? 1.8f : 1f;
        }

        button.MouseEntered += () => SetHover(true);
        button.MouseExited += () => SetHover(false);
        button.FocusEntered += () => SetHover(true);
        button.FocusExited += () => SetHover(false);
    }

    private void PickAbility(AbilityId ability)
    {
        _ability = ability;
        Screens.Go(this, Screens.Difficulty);
    }

    private void PickDifficulty(Difficulty difficulty)
    {
        _difficulty = difficulty;
        Screens.Go(this, Screens.Timer);
    }

    private void StartRun(RunTimer timer)
    {
        GetNode<GameManager>("/root/GameManager").StartRun(_character, _ability, _difficulty, timer);
    }

    public static string AbilityBlurb(AbilityId id) => id switch
    {
        AbilityId.Invisibility => "Invisibility Cloak (7s)",
        AbilityId.TimeFreeze => "Time Freeze (7s)",
        AbilityId.SpeedBoost => "Speed Boost (5s)",
        AbilityId.Decoy => "Decoy",
        _ => "",
    };

    // ── Difficulty screen: three cards (name band, threat pips, what changes), built with the shared UiKit look. ──

    private void BuildDifficultyScreen()
    {
        var screen = new Control { Size = new Vector2(320, 180), Theme = UiKit.MenuTheme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(screen);
        screen.AddChild(UiKit.Backdrop());
        screen.AddChild(UiKit.Heading("DIFFICULTY", 16, new Vector2(0, 10), new Vector2(320, 20)));
        screen.AddChild(UiKit.Heading("How strict is the campus today?", 8, new Vector2(0, 29), new Vector2(320, 12)));

        (Difficulty Level, string Name, Color Accent, int Threat, string Blurb)[] options =
        {
            (Difficulty.Easy, "EASY", new Color("4caf7a"), 1, "Uniform slip-ups like socks, shoes or a short skirt. Relaxed guards."),
            (Difficulty.Medium, "MEDIUM", new Color("e9a13b"), 2, "Wrong shirts, bottoms or alterations. Faster guards with a wider view."),
            (Difficulty.Hard, "HARD", new Color("e0577a"), 3, "Dyed hair or no school ID. The fastest guards. No ID means caught on sight."),
        };

        Font small = UiKit.SmallFont();
        for (int i = 0; i < options.Length; i++)
        {
            var option = options[i];
            var card = new Button { Position = new Vector2(12 + i * 100, 50), Size = new Vector2(96, 98) };
            var hover = UiKit.Pixel("card_hover", new Color(1f, 0.91f, 0.82f), UiKit.DarkOrange);
            card.AddThemeStyleboxOverride("normal", UiKit.Pixel("card", Colors.White, UiKit.Orange));
            card.AddThemeStyleboxOverride("hover", hover);
            card.AddThemeStyleboxOverride("focus", hover);
            card.AddThemeStyleboxOverride("pressed", UiKit.Pixel("card_pressed", new Color(1f, 0.83f, 0.68f), UiKit.DarkOrange));

            // Colored name band across the top.
            card.AddChild(new ColorRect { Color = option.Accent, Position = new Vector2(4, 4), Size = new Vector2(88, 16), MouseFilter = Control.MouseFilterEnum.Ignore });
            var name = UiKit.Heading(option.Name, 8, Vector2.Zero, Vector2.Zero);
            name.MouseFilter = Control.MouseFilterEnum.Ignore;
            name.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
            name.OffsetTop = 7;
            name.OffsetBottom = 17;
            card.AddChild(name);

            // Threat pips: filled up to this difficulty's level.
            for (int pip = 0; pip < 3; pip++)
                card.AddChild(new ColorRect
                {
                    Color = pip < option.Threat ? option.Accent : new Color(0.85f, 0.82f, 0.88f),
                    Position = new Vector2(36 + pip * 10, 26),
                    Size = new Vector2(6, 6),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                });

            // What changes, small and centered, wrapped by hand.
            var lines = UiKit.WrapLines(option.Blurb, small, 6, 82f);
            for (int line = 0; line < lines.Count && line < 7; line++)
            {
                float width = small.GetStringSize(lines[line], HorizontalAlignment.Left, -1, 6).X;
                card.AddChild(UiKit.Text(lines[line], 6, UiKit.Ink, HorizontalAlignment.Left, new Vector2(Mathf.Round((96 - width) / 2f), 38 + line * 8), new Vector2(96, 9)));
            }

            var level = option.Level;
            card.Pressed += () => PickDifficulty(level);
            UiKit.AttachPop(card, 1.04f);
            screen.AddChild(card);
            if (i == 0)
                card.GrabFocus();
        }

        screen.AddChild(UiKit.Heading("Esc: back", 8, new Vector2(4, 166), new Vector2(80, 12), HorizontalAlignment.Left));
    }

    // ── Timer screen: no scene art, so it is built here with the shared UiKit look (same cards as choose_power.tscn). ──

    private void BuildTimerScreen()
    {
        // This node is not a Control, so the content hangs under one that carries the menu theme (pixel font).
        var screen = new Control { Size = new Vector2(320, 180), Theme = UiKit.MenuTheme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(screen);
        screen.AddChild(UiKit.Backdrop());
        screen.AddChild(UiKit.Heading("TIME LIMIT", 16, new Vector2(0, 10), new Vector2(320, 20)));
        screen.AddChild(UiKit.Heading("How long can you stay out of trouble?", 8, new Vector2(0, 29), new Vector2(320, 12)));

        (string Title, string Blurb, RunTimer Timer, Color Accent)[] options =
        {
            ("5 MINUTES", "Take your time.", RunTimer.FiveMinutes, new Color("4caf7a")),
            ("3 MINUTES", "Balanced pace.", RunTimer.ThreeMinutes, new Color("2fa4d8")),
            ("2 MINUTES", "Getting tense.", RunTimer.TwoMinutes, new Color("e9a13b")),
            ("1 MINUTE", "Mad dash!", RunTimer.OneMinute, new Color("e0577a")),
        };
        Vector2[] positions = { new(15, 50), new(165, 50), new(15, 102), new(165, 102) };

        for (int i = 0; i < options.Length; i++)
        {
            var option = options[i];
            var card = new Button { Position = positions[i], Size = new Vector2(140, 44) };
            var hoverStyle = UiKit.Pixel("card_hover", new Color(1f, 0.91f, 0.82f), UiKit.DarkOrange);
            card.AddThemeStyleboxOverride("normal", UiKit.Pixel("card", Colors.White, UiKit.Orange));
            card.AddThemeStyleboxOverride("hover", hoverStyle);
            card.AddThemeStyleboxOverride("focus", hoverStyle);
            card.AddThemeStyleboxOverride("pressed", UiKit.Pixel("card_pressed", new Color(1f, 0.83f, 0.68f), UiKit.DarkOrange));
            card.AddChild(new ColorRect { Color = option.Accent, Position = new Vector2(6, 6), Size = new Vector2(4, 32), MouseFilter = Control.MouseFilterEnum.Ignore });
            card.AddChild(UiKit.Text(option.Title, 8, new Color(0.82f, 0.4f, 0.13f), HorizontalAlignment.Left, new Vector2(17, 7), new Vector2(117, 12)));
            card.AddChild(UiKit.Text(option.Blurb, 8, UiKit.Ink, HorizontalAlignment.Left, new Vector2(17, 22), new Vector2(117, 12)));
            card.Pressed += () => StartRun(option.Timer);
            screen.AddChild(card);
            if (i == 0)
                card.GrabFocus();
        }

        screen.AddChild(UiKit.Heading("Esc: back", 8, new Vector2(4, 166), new Vector2(80, 12), HorizontalAlignment.Left));
    }
}
