/*
 * FILE: RunSetupMenu.cs
 * OWNER: Member 3 (wired by Member 1 for the game loop)
 * OOP PILLAR: Encapsulation
 * PURPOSE: Drives the four pre-run screens (character, ability, difficulty, timer). Each screen's root uses this script with its Step set; picks are kept until the last screen calls GameManager.StartRun.
 *
 * TODO CHECKLIST:
 * - [x] Character: TextureButton = Mochi, TextureButton2 = Dango (character_selection.tscn).
 * - [x] Ability: Invisibility, Timefreeze, SpeedBoost, Decoy buttons (choose_power.tscn).
 * - [x] Difficulty: TextureButton = Easy, TextureButton2 = Medium, TextureButton3 = Hard (difficulty_pick.tscn).
 * - [x] Timer: 5 / 3 / 2 / 1 minute buttons built in code (timer_pick.tscn), then StartRun.
 * - [x] Esc goes back one screen.
 * - [ ] Replace the Decoy text button and the timer screen with Alicia/June art when it exists.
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

    public override void _Ready()
    {
        switch (Step)
        {
            case SetupStep.Character:
                Bind("TextureButton", () => { _character = CharacterId.Mochi; Screens.Go(this, Screens.Ability); });
                Bind("TextureButton2", () => { _character = CharacterId.Dango; Screens.Go(this, Screens.Ability); });
                break;
            case SetupStep.Ability:
                Bind("Invisibility", () => PickAbility(AbilityId.Invisibility));
                Bind("Timefreeze", () => PickAbility(AbilityId.TimeFreeze));
                Bind("SpeedBoost", () => PickAbility(AbilityId.SpeedBoost));
                Bind("Decoy", () => PickAbility(AbilityId.Decoy));
                break;
            case SetupStep.Difficulty:
                Bind("TextureButton", () => PickDifficulty(Difficulty.Easy));
                Bind("TextureButton2", () => PickDifficulty(Difficulty.Medium));
                Bind("TextureButton3", () => PickDifficulty(Difficulty.Hard));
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

    // ── Timer screen: no art yet, so it is drawn here in the same style (sky, pixel font, orange buttons). ──

    private const string FontPath = "res://assets/fonts/Minecraftia-Regular.ttf";
    private const string ButtonPath = "res://assets/extras/OOPSIVERSITY (2).png";

    private void BuildTimerScreen()
    {
        var font = GD.Load<FontFile>(FontPath);
        var buttonTexture = GD.Load<Texture2D>(ButtonPath);

        AddChild(new ColorRect { Color = new Color("3aa9f0"), Size = new Vector2(320, 180) });

        var title = new Label
        {
            Text = "TIME LIMIT",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(0, 14),
            Size = new Vector2(320, 24),
        };
        title.AddThemeFontOverride("font", font);
        title.AddThemeFontSizeOverride("font_size", 16);
        title.AddThemeColorOverride("font_color", new Color("4a3f5c"));
        AddChild(title);

        (string Text, RunTimer Timer)[] options =
        {
            ("5 MINUTES", RunTimer.FiveMinutes),
            ("3 MINUTES", RunTimer.ThreeMinutes),
            ("2 MINUTES", RunTimer.TwoMinutes),
            ("1 MINUTE", RunTimer.OneMinute),
        };

        for (int i = 0; i < options.Length; i++)
        {
            var option = options[i];
            var button = new TextureButton
            {
                TextureNormal = buttonTexture,
                IgnoreTextureSize = true,
                StretchMode = TextureButton.StretchModeEnum.Scale,
                Position = new Vector2(110, 46 + i * 30),
                Size = new Vector2(100, 26),
            };

            var label = new Label
            {
                Text = option.Text,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Size = button.Size,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", 8);
            label.AddThemeColorOverride("font_color", Colors.White);
            button.AddChild(label);

            button.MouseEntered += () => button.Modulate = new Color(1.15f, 1.15f, 1.15f);
            button.MouseExited += () => button.Modulate = Colors.White;
            button.Pressed += () => StartRun(option.Timer);
            AddChild(button);
        }

        var hint = new Label
        {
            Text = "Esc: back",
            Position = new Vector2(4, 166),
            Size = new Vector2(80, 12),
        };
        hint.AddThemeFontOverride("font", font);
        hint.AddThemeFontSizeOverride("font_size", 8);
        hint.AddThemeColorOverride("font_color", new Color("4a3f5c"));
        AddChild(hint);
    }
}
