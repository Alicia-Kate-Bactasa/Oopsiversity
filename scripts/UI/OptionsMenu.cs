/*
 * FILE: OptionsMenu.cs
 * OWNER: Member 1 (landing page)
 * OOP PILLAR: Encapsulation
 * PURPOSE: The Options panel opened from the title screen: a CONTROLS tab (key list read from the InputMap, so it stays
 *          right if the bindings change) and a SETTINGS tab (fullscreen, V-Sync, master volume through GameSettings).
 *          Built in code in the game's palette (cream paper, brown border, orange buttons, Minecraftia font).
 *
 * TODO CHECKLIST:
 * - [x] OptionsMenu.Open(parent) adds the overlay; BACK / Esc closes it and emits Closed.
 * - [x] Controls tab: move, sprint, interact / tap ID, throw, ability, slots, drop, pause.
 * - [x] Settings tab: fullscreen, V-Sync, master volume (saved right away).
 * - [ ] Reuse it from a pause menu when the team adds one (ProcessMode is Always, so it works while paused).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameSettings, InputMap (project.godot actions), assets/fonts/Minecraftia-Regular.ttf.
 * - Used by: TitleScreen (OPTIONS button).
 */
using System.Collections.Generic;
using Godot;

namespace OOPsiversity.UI;

public partial class OptionsMenu : Control
{
    [Signal] public delegate void ClosedEventHandler();

    // The landing page palette (taken from the team's button and heading art).
    public static readonly Color Ink = new("4b3b52");
    public static readonly Color Paper = new("fdebc8");
    public static readonly Color Border = new("79362a");
    public static readonly Color Orange = new("f28a3c");
    public static readonly Color OrangeLight = new("fcbf78");
    public static readonly Color Muted = new("d9b48a");

    private const string FontPath = "res://assets/fonts/Minecraftia-Regular.ttf";

    private Font _font;
    private Control _panel;
    private Control _controlsPage;
    private Control _settingsPage;
    private Button _controlsTab;
    private Button _settingsTab;
    private Button _fullscreen;
    private Button _vsync;
    private Label _volumeValue;
    private readonly List<ColorRect> _volumeCells = new();
    private bool _closing;

    /// <summary>Adds the Options overlay on top of a screen.</summary>
    public static OptionsMenu Open(Node parent)
    {
        var menu = new OptionsMenu();
        parent.AddChild(menu);
        return menu;
    }

    public override void _Ready()
    {
        GameSettings.EnsureLoaded();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ProcessMode = ProcessModeEnum.Always;
        // Minecraftia reserves a tall empty strip under every line; trim it so rows and chips sit tight and centered.
        _font = new FontVariation { BaseFont = GD.Load<Font>(FontPath) };
        _font.Set("spacing_top", 0);
        _font.Set("spacing_bottom", -4);

        var dim = new ColorRect { Color = new Color(0.1f, 0.04f, 0.06f, 0.7f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        // Fixed size, centered on the 320x180 screen, so it does not jump when switching tabs.
        var panelSize = new Vector2(256, 172);
        var panel = new PanelContainer { CustomMinimumSize = panelSize, Size = panelSize, Position = (new Vector2(320, 180) - panelSize) / 2f };
        panel.AddThemeStyleboxOverride("panel", Box(Paper, Border, 2, 4, 8, shadow: true));
        AddChild(panel);
        _panel = panel;

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 3);
        panel.AddChild(column);

        column.AddChild(MakeLabel("OPTIONS", 16, Ink, HorizontalAlignment.Center));

        var tabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        tabs.AddThemeConstantOverride("separation", 4);
        column.AddChild(tabs);
        var group = new ButtonGroup();
        _controlsTab = MakeTab("CONTROLS", group);
        _settingsTab = MakeTab("SETTINGS", group);
        tabs.AddChild(_controlsTab);
        tabs.AddChild(_settingsTab);
        _controlsTab.Pressed += () => ShowPage(controls: true);
        _settingsTab.Pressed += () => ShowPage(controls: false);

        var pages = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        pages.AddThemeConstantOverride("margin_top", 2);
        column.AddChild(pages);
        _controlsPage = BuildControlsPage();
        _settingsPage = BuildSettingsPage();
        pages.AddChild(_controlsPage);
        pages.AddChild(_settingsPage);

        var back = MakeButton("BACK", new Vector2(64, 15));
        back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        back.Pressed += Close;
        column.AddChild(back);

        _controlsTab.ButtonPressed = true;
        ShowPage(controls: true);
        _controlsTab.GrabFocus();

        // Pop in.
        panel.PivotOffset = panel.CustomMinimumSize / 2f;
        panel.Scale = new Vector2(0.92f, 0.92f);
        Modulate = new Color(1, 1, 1, 0);
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "modulate:a", 1f, 0.15f);
        tween.TweenProperty(panel, "scale", Vector2.One, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel") || @event.IsActionPressed("pause"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    public void Close()
    {
        if (_closing)
            return;
        _closing = true;

        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 0f, 0.12f);
        tween.TweenCallback(Callable.From(() =>
        {
            EmitSignal(SignalName.Closed);
            QueueFree();
        }));
    }

    private void ShowPage(bool controls)
    {
        _controlsPage.Visible = controls;
        _settingsPage.Visible = !controls;
    }

    // ── CONTROLS tab ──
    private Control BuildControlsPage()
    {
        string interact = FirstKey("interact");
        var rows = new (string Action, List<string> Keys)[]
        {
            // Left column
            ("Move", new List<string> { string.Join("", Keys("move_up", "move_left", "move_down", "move_right")), "Arrows" }),
            ("Sprint", Keys("sprint")),
            ("Interact", Keys("interact")),
            ("Throw", new List<string> { $"Hold {interact}" }),
            // Right column
            ("Ability", Keys("use_ability")),
            ("Slots", new List<string> { "1-6", "Wheel" }),
            ("Drop", Keys("drop_item")),
            ("Pause", Keys("pause")),
        };

        // Two columns of action + key chips; the grid fills row by row, so pair row i with row i + 4.
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 4);
        int half = rows.Length / 2;
        for (int i = 0; i < half; i++)
        {
            AddControlPair(grid, rows[i].Action, rows[i].Keys);
            AddControlPair(grid, rows[i + half].Action, rows[i + half].Keys, gapBefore: true);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        var center = new CenterContainer();
        center.AddChild(grid);
        column.AddChild(center);
        column.AddChild(MakeLabel($"Hold Tab: task list.   {interact} taps your ID at gates.", 8, Muted.Darkened(0.3f), HorizontalAlignment.Center));
        return column;
    }

    private void AddControlPair(GridContainer grid, string action, List<string> keys, bool gapBefore = false)
    {
        Control label = MakeLabel(action, 8, Ink);
        if (gapBefore)
        {
            var gap = new MarginContainer(); // keeps the two columns apart
            gap.AddThemeConstantOverride("margin_left", 12);
            gap.AddChild(label);
            label = gap;
        }
        grid.AddChild(label);

        var chips = new HBoxContainer();
        chips.AddThemeConstantOverride("separation", 2);
        foreach (string key in keys)
            chips.AddChild(MakeChip(key));
        grid.AddChild(chips);
    }

    private PanelContainer MakeChip(string text)
    {
        var chip = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var style = Box(Ink, Ink, 0, 2, 0);
        style.ContentMarginLeft = 3;
        style.ContentMarginRight = 3;
        chip.AddThemeStyleboxOverride("panel", style);
        chip.AddChild(MakeLabel(text, 8, Paper, HorizontalAlignment.Center));
        return chip;
    }

    /// <summary>Key names for actions, read from the InputMap (physical keys shown as on this keyboard).</summary>
    private static List<string> Keys(params string[] actions)
    {
        var names = new List<string>();
        foreach (string action in actions)
        {
            if (!InputMap.HasAction(action))
                continue;
            foreach (InputEvent e in InputMap.ActionGetEvents(action))
            {
                if (e is not InputEventKey key)
                    continue;
                Key code = key.PhysicalKeycode != Key.None ? DisplayServer.KeyboardGetKeycodeFromPhysical(key.PhysicalKeycode) : key.Keycode;
                string name = code switch
                {
                    Key.Escape => "Esc",
                    Key.Space => "Space",
                    _ => OS.GetKeycodeString(code),
                };
                if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                    names.Add(name);
            }
        }
        return names;
    }

    private static string FirstKey(string action)
    {
        var keys = Keys(action);
        return keys.Count > 0 ? keys[0] : "E";
    }

    // ── SETTINGS tab ──
    private Control BuildSettingsPage()
    {
        var rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride("separation", 5);

        _fullscreen = MakeToggle(GameSettings.Fullscreen, on => GameSettings.SetFullscreen(on));
        rows.AddChild(SettingRow("Fullscreen", _fullscreen));

        _vsync = MakeToggle(GameSettings.VSync, on => GameSettings.SetVSync(on));
        rows.AddChild(SettingRow("V-Sync", _vsync));

        rows.AddChild(SettingRow("Master volume", BuildVolumeControl()));

        var note = MakeLabel("Settings save automatically.", 8, Muted.Darkened(0.25f), HorizontalAlignment.Center);
        note.SizeFlagsVertical = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Bottom;
        rows.AddChild(note);

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 14);
        margin.AddThemeConstantOverride("margin_right", 14);
        margin.AddThemeConstantOverride("margin_top", 6);
        margin.AddChild(rows);
        return margin;
    }

    private Control SettingRow(string name, Control control)
    {
        var row = new HBoxContainer();
        var label = MakeLabel(name, 8, Ink);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(label);
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(control);
        return row;
    }

    private Button MakeToggle(bool on, System.Action<bool> changed)
    {
        var toggle = MakeButton(on ? "ON" : "OFF", new Vector2(34, 13));
        toggle.ToggleMode = true;
        toggle.ButtonPressed = on;
        StyleToggle(toggle, on);
        toggle.Toggled += pressed =>
        {
            toggle.Text = pressed ? "ON" : "OFF";
            StyleToggle(toggle, pressed);
            changed(pressed);
        };
        return toggle;
    }

    private static void StyleToggle(Button toggle, bool on)
    {
        Color fill = on ? Orange : Muted;
        foreach (string state in new[] { "normal", "pressed", "hover", "hover_pressed" })
            toggle.AddThemeStyleboxOverride(state, Box(state.StartsWith("hover") ? fill.Lightened(0.15f) : fill, Border, 1, 2, 0));
    }

    private Control BuildVolumeControl()
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 3);

        var minus = MakeButton("-", new Vector2(13, 13));
        minus.Pressed += () => ChangeVolume(-1);
        box.AddChild(minus);

        var cells = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        cells.AddThemeConstantOverride("separation", 1);
        for (int i = 0; i < GameSettings.MaxVolume; i++)
        {
            var cell = new ColorRect { CustomMinimumSize = new Vector2(4, 9), MouseFilter = MouseFilterEnum.Ignore };
            _volumeCells.Add(cell);
            cells.AddChild(cell);
        }
        box.AddChild(cells);

        var plus = MakeButton("+", new Vector2(13, 13));
        plus.Pressed += () => ChangeVolume(1);
        box.AddChild(plus);

        _volumeValue = MakeLabel("", 8, Ink, HorizontalAlignment.Right);
        _volumeValue.CustomMinimumSize = new Vector2(24, 0);
        box.AddChild(_volumeValue);

        RefreshVolume();
        return box;
    }

    private void ChangeVolume(int step)
    {
        GameSettings.SetMasterVolume(GameSettings.MasterVolume + step);
        RefreshVolume();
    }

    private void RefreshVolume()
    {
        for (int i = 0; i < _volumeCells.Count; i++)
            _volumeCells[i].Color = i < GameSettings.MasterVolume ? Orange : Muted;
        _volumeValue.Text = $"{GameSettings.MasterVolume * 10}%";
    }

    // ── Building blocks ──
    private Label MakeLabel(string text, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label { Text = text, HorizontalAlignment = align, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontOverride("font", _font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private Button MakeTab(string text, ButtonGroup group)
    {
        var tab = MakeButton(text, new Vector2(70, 15));
        tab.ToggleMode = true;
        tab.ButtonGroup = group;
        tab.AddThemeStyleboxOverride("normal", Box(Muted, Border, 1, 3, 0));
        tab.AddThemeStyleboxOverride("hover", Box(OrangeLight, Border, 1, 3, 0));
        tab.AddThemeStyleboxOverride("pressed", Box(Orange, Border, 1, 3, 0));
        tab.AddThemeStyleboxOverride("hover_pressed", Box(Orange.Lightened(0.1f), Border, 1, 3, 0));
        return tab;
    }

    /// <summary>A pixel-style orange button: brown border, cut corners, white Minecraftia text with a brown outline.</summary>
    private Button MakeButton(string text, Vector2 minSize)
    {
        var button = new Button { Text = text, CustomMinimumSize = minSize, FocusMode = FocusModeEnum.All };
        button.AddThemeFontOverride("font", _font);
        button.AddThemeFontSizeOverride("font_size", 8);
        foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" })
            button.AddThemeColorOverride(state, Colors.White);
        button.AddThemeColorOverride("font_outline_color", Border);
        button.AddThemeConstantOverride("outline_size", 3);
        button.AddThemeStyleboxOverride("normal", Box(Orange, Border, 1, 3, 0));
        button.AddThemeStyleboxOverride("hover", Box(OrangeLight, Border, 1, 3, 0));
        button.AddThemeStyleboxOverride("pressed", Box(Orange.Darkened(0.1f), Border, 1, 3, 0));
        button.AddThemeStyleboxOverride("hover_pressed", Box(Orange.Darkened(0.05f), Border, 1, 3, 0));
        var focus = new StyleBoxFlat { DrawCenter = false, BorderColor = Ink };
        focus.SetBorderWidthAll(1);
        focus.SetCornerRadiusAll(3);
        focus.CornerDetail = 1;
        focus.SetExpandMarginAll(1);
        button.AddThemeStyleboxOverride("focus", focus);
        button.MouseEntered += button.GrabFocus;
        return button;
    }

    /// <summary>Flat box with chamfered (pixel-cut) corners.</summary>
    public static StyleBoxFlat Box(Color fill, Color border, int borderWidth, int corner, int margin, bool shadow = false)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, CornerDetail = 1 };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(corner);
        box.SetContentMarginAll(margin);
        if (shadow)
        {
            box.ShadowColor = new Color(0, 0, 0, 0.35f);
            box.ShadowSize = 1;
            box.ShadowOffset = new Vector2(3, 3);
        }
        return box;
    }
}
