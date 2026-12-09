/*
 * FILE: TitleScreen.cs
 * OWNER: Member 3 (redesigned by Member 1 for the landing page)
 * OOP PILLAR: Supporting
 * PURPOSE: The landing page (scenes/ui/title_screen.tscn): autumn campus art with the OOPSIVERSITY logo, START / OPTIONS /
 *          EXIT, falling leaves and a glowing street lamp. The screen draws at full window resolution (canvas_items
 *          scaling) so the 1920x1080 art and the text stay sharp; the game itself goes back to the 320x180 pixel viewport.
 *
 * TODO CHECKLIST:
 * - [x] START -> character selection (fade out); OPTIONS -> OptionsMenu (controls + settings); EXIT -> quit.
 * - [x] Sharp rendering: Window.ContentScaleMode = CanvasItems here, restored on exit.
 * - [x] Keyboard, mouse and focus share one highlight (hover grabs focus); buttons grow a little when selected.
 * - [x] Falling leaves, lamp glow, fade-in and buttons sliding in.
 * - [x] GameSettings loaded on startup (fullscreen, V-Sync, volume).
 * - [ ] Report Card of best grades (SaveManager) if the design adds a button for it.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Screens.cs, OptionsMenu.cs, GameSettings.cs, scenes/ui/title_screen.tscn (Menu/START, Menu/OPTIONS, Menu/EXIT, Effects).
 */
using Godot;

namespace OOPsiversity.UI;

public partial class TitleScreen : Control
{
    private static readonly Vector2 LampPosition = new(16, 22); // the street lamp in assets/extras/1.png, in 320x180 units

    private Window.ContentScaleModeEnum _previousScaleMode;
    private BaseButton _start;
    private BaseButton _options;
    private BaseButton _exit;
    private ColorRect _fade;
    private bool _leaving;

    public override void _Ready()
    {
        GameSettings.EnsureLoaded();

        // Draw this screen at the window's real resolution instead of the 320x180 pixel viewport (no blurry art or text).
        Window window = GetWindow();
        _previousScaleMode = window.ContentScaleMode;
        window.ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;

        _start = GetNodeOrNull<BaseButton>("Menu/START");
        _options = GetNodeOrNull<BaseButton>("Menu/OPTIONS");
        _exit = GetNodeOrNull<BaseButton>("Menu/EXIT");

        SetUp(_start, () => Leave(Screens.Character));
        SetUp(_options, OpenOptions);
        SetUp(_exit, () => GetTree().Quit());
        LinkFocus(_start, _options, _exit);

        BuildEffects();
        PlayIntro();
        _start?.GrabFocus();
    }

    /// <summary>W / S move between the buttons too (the arrows already do through ui_up / ui_down).</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_leaving || GetViewport().GuiGetFocusOwner() is not Control focused)
            return;

        string neighbor = @event.IsActionPressed("move_up") ? "focus_neighbor_top"
            : @event.IsActionPressed("move_down") ? "focus_neighbor_bottom" : null;
        if (neighbor == null)
            return;

        var path = (NodePath)focused.Get(neighbor);
        if (!path.IsEmpty && focused.GetNodeOrNull<Control>(path) is { } next)
        {
            next.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree()
    {
        GetWindow().ContentScaleMode = _previousScaleMode;
    }

    private void SetUp(BaseButton button, System.Action pressed)
    {
        if (button == null)
            return;

        button.Pressed += () =>
        {
            if (!_leaving)
                pressed();
        };
        button.PivotOffset = button.Size / 2f;
        button.MouseEntered += button.GrabFocus; // mouse and keyboard share one highlight
        button.FocusEntered += () => Pop(button, 1.07f);
        button.FocusExited += () => Pop(button, 1f);
        button.ButtonDown += () => Pop(button, 0.97f);
        button.ButtonUp += () => Pop(button, button.HasFocus() ? 1.07f : 1f);
    }

    private void Pop(Control button, float scale)
    {
        button.CreateTween().TweenProperty(button, "scale", new Vector2(scale, scale), 0.1f)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    private static void LinkFocus(params BaseButton[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null)
                continue;
            BaseButton previous = buttons[(i + buttons.Length - 1) % buttons.Length];
            BaseButton next = buttons[(i + 1) % buttons.Length];
            if (previous != null)
            {
                buttons[i].FocusNeighborTop = buttons[i].GetPathTo(previous);
                buttons[i].FocusPrevious = buttons[i].GetPathTo(previous);
            }
            if (next != null)
            {
                buttons[i].FocusNeighborBottom = buttons[i].GetPathTo(next);
                buttons[i].FocusNext = buttons[i].GetPathTo(next);
            }
        }
    }

    // ── Options ──
    private void OpenOptions()
    {
        var menu = OptionsMenu.Open(this);
        menu.Closed += () => _options?.GrabFocus();
    }

    // ── Leaving ──
    private void Leave(string scenePath)
    {
        _leaving = true;
        var tween = CreateTween();
        tween.TweenProperty(_fade, "color:a", 1f, 0.35f);
        tween.TweenCallback(Callable.From(() => Screens.Go(this, scenePath)));
    }

    // ── Atmosphere ──
    private void BuildEffects()
    {
        Node effects = GetNodeOrNull("Effects") ?? this;

        // Warm glow around the street lamp, breathing slowly.
        var glowGradient = new Gradient();
        glowGradient.SetColor(0, new Color(1f, 0.85f, 0.45f, 0.55f));
        glowGradient.SetColor(1, new Color(1f, 0.6f, 0.2f, 0f));
        var glow = new TextureRect
        {
            Texture = new GradientTexture2D
            {
                Gradient = glowGradient,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(0.5f, 0f),
                Width = 128,
                Height = 128,
            },
            Size = new Vector2(70, 70),
            Position = LampPosition - new Vector2(35, 35),
            MouseFilter = MouseFilterEnum.Ignore,
            TextureFilter = TextureFilterEnum.Linear,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
        };
        effects.AddChild(glow);
        var breathe = glow.CreateTween().SetLoops();
        breathe.TweenProperty(glow, "modulate:a", 0.55f, 1.8f).SetTrans(Tween.TransitionType.Sine);
        breathe.TweenProperty(glow, "modulate:a", 1f, 1.8f).SetTrans(Tween.TransitionType.Sine);

        // Autumn leaves drifting down across the campus.
        var leafColors = new Gradient();
        leafColors.SetColor(0, new Color("c4321f"));
        leafColors.SetColor(1, new Color("f7b733"));
        leafColors.AddPoint(0.5f, new Color("ee6b2d"));
        var leaves = new CpuParticles2D
        {
            Texture = MakeLeafTexture(),
            Amount = 42,
            Lifetime = 11,
            Preprocess = 11,
            Position = new Vector2(190, -8),
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(200, 4),
            Direction = new Vector2(-0.45f, 1f),
            Spread = 20,
            Gravity = new Vector2(0, 2.5f),
            InitialVelocityMin = 9,
            InitialVelocityMax = 16,
            AngularVelocityMin = -140,
            AngularVelocityMax = 140,
            AngleMin = 0,
            AngleMax = 360,
            ScaleAmountMin = 0.8f,
            ScaleAmountMax = 1.4f,
            ColorInitialRamp = leafColors,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        effects.AddChild(leaves);

        _fade = new ColorRect { Color = new Color(0.05f, 0.02f, 0.03f, 1f), MouseFilter = MouseFilterEnum.Ignore };
        _fade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_fade);
    }

    /// <summary>A tiny 6x5 pixel leaf (white, tinted per particle).</summary>
    private static ImageTexture MakeLeafTexture()
    {
        string[] rows =
        {
            "..XX..",
            ".XXXX.",
            "XXXXXX",
            ".XXXX.",
            "..X...",
        };
        var image = Image.CreateEmpty(6, rows.Length, false, Image.Format.Rgba8);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 6; x++)
                image.SetPixel(x, y, rows[y][x] == 'X' ? Colors.White : new Color(1, 1, 1, 0));
        return ImageTexture.CreateFromImage(image);
    }

    private void PlayIntro()
    {
        var tween = CreateTween().SetParallel();
        tween.TweenProperty(_fade, "color:a", 0f, 0.6f).SetTrans(Tween.TransitionType.Sine);

        // START and OPTIONS cover the blank buttons painted into the background, so they stay put and only their text
        // slides in; the other items slide in whole.
        float delay = 0.2f;
        foreach (Control item in new Control[]
        {
            _start?.GetNodeOrNull<Control>("Label"), _options?.GetNodeOrNull<Control>("Label"), _exit,
            GetNodeOrNull<Control>("Menu/Tagline"), GetNodeOrNull<Control>("Menu/Hint"),
        })
        {
            if (item == null)
                continue;
            Vector2 target = item.Position;
            item.Position = target + new Vector2(0, 10);
            item.Modulate = new Color(1, 1, 1, 0);
            tween.TweenProperty(item, "position", target, 0.35f).SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(item, "modulate:a", 1f, 0.25f).SetDelay(delay);
            delay += 0.08f;
        }
    }
}
