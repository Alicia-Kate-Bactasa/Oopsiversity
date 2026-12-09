/*
 * FILE: UiKit.cs
 * OWNER: Member 3 (shared look for the screens that are built in code)
 * OOP PILLAR: Supporting
 * PURPOSE: One place for the menu look (campus backdrop, white cards with orange borders, orange buttons, outlined white headings), so the time-limit, roulette and briefing screens match choose_power.tscn.
 *
 * TODO CHECKLIST:
 * - [x] Backdrop (campus_bg.png, falls back to sky blue until the image is imported), Card/Button styles, Heading/Text label factories.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: RunSetupMenu.cs (time-limit screen), ScenarioReveal.cs (roulette + briefing).
 */
using Godot;

namespace OOPsiversity.UI;

public static class UiKit
{
    public static readonly Color Ink = new(0.29f, 0.247f, 0.361f);
    public static readonly Color Orange = new(0.957f, 0.529f, 0.247f);
    public static readonly Color DarkOrange = new(0.753f, 0.376f, 0.165f);
    public static readonly Color Paper = new(0.961f, 0.925f, 0.851f);
    public static readonly Color Gold = new(1f, 0.85f, 0.3f);
    public static readonly Color Green = new(0.18f, 0.49f, 0.31f);
    public static readonly Color Muted = new(0.478f, 0.416f, 0.345f);

    private const string BackdropPath = "res://assets/ui/campus_bg.png";

    /// <summary>Full-screen campus picture (or plain sky if it is not imported yet).</summary>
    public static Control Backdrop()
    {
        if (ResourceLoader.Exists(BackdropPath))
        {
            var picture = new TextureRect
            {
                Texture = GD.Load<Texture2D>(BackdropPath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Size = new Vector2(320, 180),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            return picture;
        }
        return new ColorRect { Color = new Color("3aa9f0"), Size = new Vector2(320, 180), MouseFilter = Control.MouseFilterEnum.Ignore };
    }

    public static StyleBoxFlat Box(Color fill, Color border, int radius = 4, int borderWidth = 2, bool shadow = true)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = border, AntiAliasing = false };
        style.SetBorderWidthAll(borderWidth);
        style.SetCornerRadiusAll(radius);
        if (shadow)
        {
            style.ShadowColor = new Color(0.1f, 0.12f, 0.3f, 0.4f);
            style.ShadowOffset = new Vector2(0, 2);
        }
        return style;
    }

    private const string PixelDir = "res://assets/ui/px/";

    /// <summary>Pixel-art box (notched corners, hard edges) from assets/ui/px/{name}.png, as a 9-patch. Falls back to a flat box until the PNG is imported.</summary>
    public static StyleBox Pixel(string name, Color fallbackFill, Color fallbackBorder)
    {
        string path = $"{PixelDir}{name}.png";
        if (!ResourceLoader.Exists(path))
            return Box(fallbackFill, fallbackBorder, 3, 2, false);

        var style = new StyleBoxTexture { Texture = GD.Load<Texture2D>(path) };
        style.SetTextureMarginAll(5);
        style.ContentMarginLeft = 2;
        style.ContentMarginRight = 2;
        style.ContentMarginTop = 1;
        style.ContentMarginBottom = 1;
        return style;
    }

    /// <summary>Orange pill button with white outlined text. The caption is a child label (not Button.Text) so the button keeps exactly the size given.</summary>
    public static Button OrangeButton(string text, Vector2 size)
    {
        var button = new Button { CustomMinimumSize = size, Size = size };
        var hover = Pixel("btn_orange_hover", new Color(1f, 0.62f, 0.35f), DarkOrange);
        button.AddThemeStyleboxOverride("normal", Pixel("btn_orange", Orange, DarkOrange));
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("focus", hover);
        button.AddThemeStyleboxOverride("pressed", Pixel("btn_orange_pressed", new Color(0.82f, 0.42f, 0.18f), new Color(0.6f, 0.28f, 0.1f)));

        var caption = FillCentered(Text(text, 8, Colors.White));
        caption.AddThemeColorOverride("font_outline_color", Colors.Black);
        caption.AddThemeConstantOverride("outline_size", 2);
        button.AddChild(caption);

        AttachPop(button, 1.06f);
        return button;
    }

    /// <summary>Makes a button grow a little while hovered or focused.</summary>
    public static void AttachPop(Button button, float scale)
    {
        button.PivotOffset = button.Size / 2;
        void Pop(bool on) => button.CreateTween().TweenProperty(button, "scale", on ? new Vector2(scale, scale) : Vector2.One, 0.1f);
        button.MouseEntered += () => Pop(true);
        button.MouseExited += () => Pop(false);
        button.FocusEntered += () => Pop(true);
        button.FocusExited += () => Pop(false);
    }

    /// <summary>White text with a black outline, for headings drawn over the campus picture.</summary>
    public static Label Heading(string text, int size, Vector2 position, Vector2 labelSize, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        var label = Text(text, size, Colors.White, align, position, labelSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", size >= 16 ? 3 : 2);
        return label;
    }

    private const float TextNudge = 2f;

    private static int _sharpScreens;

    /// <summary>Draw this menu screen at the window's real resolution instead of the 320x180 pixel viewport (sharp art and text, like the editor preview). Call from _EnterTree; pair with ExitSharp in _ExitTree. Gameplay keeps the pixel viewport.</summary>
    public static void EnterSharp(Node screen)
    {
        _sharpScreens++;
        screen.GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
    }

    public static void ExitSharp(Node screen)
    {
        _sharpScreens = Mathf.Max(0, _sharpScreens - 1);
        if (_sharpScreens == 0)
            screen.GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
    }

    public const string ThemePath = "res://resources/menu_theme.tres";

    /// <summary>Menu theme (pixel font with tight line height). Code-built screens whose root is not a Control must hang their content under a Control with this theme.</summary>
    public static Theme MenuTheme() => GD.Load<Theme>(ThemePath);

    /// <summary>Makes a label fill its parent and centre its text both ways.</summary>
    public static Label FillCentered(Label label)
    {
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        label.OffsetTop = TextNudge; // the pixel font draws its glyphs high in the line box, so push them down to look centred
        label.OffsetBottom = TextNudge;
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        return label;
    }

    private static Font _smallFont;

    /// <summary>Pixel font for text under 8 px: same tight lines, but a wider word space (at small sizes the plain space shrinks to nothing and words run together).</summary>
    public static Font SmallFont()
    {
        if (_smallFont != null)
            return _smallFont;

        var font = new FontVariation { BaseFont = GD.Load<Font>("res://assets/fonts/Minecraftia-Regular.ttf") };
        font.Set("spacing_top", -1);
        font.Set("spacing_bottom", -5);
        font.Set("spacing_space", 2);
        _smallFont = font;
        return _smallFont;
    }

    /// <summary>Splits text into lines no wider than maxWidth (greedy, at the given font size).</summary>
    public static System.Collections.Generic.List<string> WrapLines(string text, Font font, int size, float maxWidth)
        => WrapLines(text, font, size, _ => maxWidth);

    /// <summary>Same, but each line can have its own width (widthForLine gets the line index), e.g. to flow around a sticky note.</summary>
    public static System.Collections.Generic.List<string> WrapLines(string text, Font font, int size, System.Func<int, float> widthForLine)
    {
        var lines = new System.Collections.Generic.List<string>();
        string line = "";
        foreach (string word in text.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && font.GetStringSize(candidate, HorizontalAlignment.Left, -1, size).X > widthForLine(lines.Count))
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = candidate;
            }
        }
        if (line.Length > 0)
            lines.Add(line);
        return lines;
    }

    /// <summary>Flat text (no outline) for use on cards and paper.</summary>
    public static Label Text(string text, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left, Vector2? position = null, Vector2? labelSize = null)
    {
        var label = new Label { Text = text, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (position.HasValue)
            label.Position = position.Value;
        if (labelSize.HasValue)
            label.Size = labelSize.Value;
        label.AddThemeFontSizeOverride("font_size", size);
        if (size < 8)
            label.AddThemeFontOverride("font", SmallFont());
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeConstantOverride("outline_size", 0);
        return label;
    }
}
