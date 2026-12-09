/*
 * FILE: AreaIndicator.cs
 * OWNER: Member 1 (playtest polish)
 * OOP PILLAR: Inheritance / Polymorphism (abstract base; DoorIndicator, ExitIndicator, SearchIndicator draw their own look)
 * PURPOSE: Shows the player where an Area2D is without the debug collision boxes. Attach<T>() reads the area's
 *          RectangleShape2D and places an indicator over it in the map's YSort, so the player walks in front of floor marks.
 *          Two layers: DrawFloor (on the ground) and DrawOverlay (arrows, labels, icons; always on top).
 *
 * TODO CHECKLIST:
 * - [x] Attach<T>(area, showWhen): global rect from the CollisionShape2D (handles scaled transitions), YSort parent.
 * - [x] Shared helpers: Pulse, PlayerDistance, ViewRect, DrawArrow, DrawLabel.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Used by: Door, SceneTransition, ExitGate, BackpackSpot (their _Ready calls Attach).
 * - Reads: Player (group "player"), assets/fonts/Minecraftia-Regular.ttf.
 */
using System;
using Godot;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public abstract partial class AreaIndicator : Node2D
{
    protected const float NearDistance = 56f;
    protected static readonly Color Ink = new("2a1d2e");
    protected static readonly Color Gold = new("fcbf78");

    private static Font _font;
    protected static Font PixelFont => _font ??= GD.Load<Font>("res://assets/fonts/Minecraftia-Regular.ttf");

    /// <summary>The indicator is only visible while this returns true (e.g. exit only once the route is done).</summary>
    public Func<bool> ShowWhen { get; set; } = () => true;

    /// <summary>The area in this node's coordinates (top-left at 0,0).</summary>
    protected Rect2 Area { get; private set; }

    protected Rect2 GlobalArea { get; private set; }
    protected float Time { get; private set; }
    protected Node2D Overlay { get; private set; }
    protected Player Player { get; private set; }

    /// <summary>Puts an indicator of type T over the area's rectangle collision shape. Call from the area's _Ready.</summary>
    public static T Attach<T>(Area2D source, Func<bool> showWhen = null) where T : AreaIndicator, new()
    {
        if (source.GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is not { Shape: RectangleShape2D box } shape)
            return null;

        var indicator = new T();
        if (showWhen != null)
            indicator.ShowWhen = showWhen;
        indicator.GlobalArea = shape.GlobalTransform * new Rect2(-box.Size / 2f, box.Size);
        indicator.Area = new Rect2(Vector2.Zero, indicator.GlobalArea.Size);

        // In the map's YSort the indicator sorts by the area's top edge: a player standing in it is drawn in front.
        Node map = source.Owner ?? source.GetParent();
        Node parent = map?.GetNodeOrNull<Node2D>("YSort") ?? source.GetParent();
        parent.CallDeferred(Node.MethodName.AddChild, indicator);
        source.TreeExiting += () =>
        {
            if (IsInstanceValid(indicator))
                indicator.QueueFree();
        };
        return indicator;
    }

    public override void _Ready()
    {
        GlobalPosition = GlobalArea.Position;
        Overlay = new Node2D { ZIndex = 50 };
        AddChild(Overlay);
        Overlay.Draw += () => DrawOverlay(Overlay);
        Setup();
    }

    public override void _Process(double delta)
    {
        Time += (float)delta;
        Player ??= GetTree().GetFirstNodeInGroup("player") as Player;
        Visible = ShowWhen();
        if (!Visible)
            return;
        QueueRedraw();
        Overlay.QueueRedraw();
    }

    public override void _Draw() => DrawFloor();

    /// <summary>One-time setup after the node is in the tree (textures, filters).</summary>
    protected virtual void Setup() { }

    /// <summary>Marks on the ground, under anyone standing in the area.</summary>
    protected virtual void DrawFloor() { }

    /// <summary>Arrows, labels and icons, drawn on top of everything in the map.</summary>
    protected virtual void DrawOverlay(CanvasItem canvas) { }

    /// <summary>0..1 sine wave.</summary>
    protected float Pulse(float speed) => (Mathf.Sin(Time * speed) + 1f) / 2f;

    /// <summary>Whole-pixel bob for arrows and icons.</summary>
    protected float Bob(float speed = 5f, float height = 1.5f) => Mathf.Round(Mathf.Sin(Time * speed) * height);

    protected float PlayerDistance
    {
        get
        {
            if (Player == null)
                return float.MaxValue;
            Vector2 closest = Player.GlobalPosition.Clamp(GlobalArea.Position, GlobalArea.End);
            return closest.DistanceTo(Player.GlobalPosition);
        }
    }

    /// <summary>The part of the map the camera shows, in global coordinates.</summary>
    protected Rect2 ViewRect => GetViewport().GetCanvasTransform().AffineInverse() * GetViewportRect();

    /// <summary>A small outlined arrow whose point is at tip, pointing along dir.</summary>
    protected static void DrawArrow(CanvasItem canvas, Vector2 tip, Vector2 dir, Color fill)
    {
        dir = dir.Normalized();
        Vector2 side = dir.Orthogonal();
        tip = tip.Round();
        Vector2[] points =
        {
            tip,
            tip - dir * 4f + side * 3f,
            tip - dir * 4f + side,
            tip - dir * 7f + side,
            tip - dir * 7f - side,
            tip - dir * 4f - side,
            tip - dir * 4f - side * 3f,
        };
        canvas.DrawColoredPolygon(points, fill);
        var outline = new Vector2[points.Length + 1];
        points.CopyTo(outline, 0);
        outline[^1] = points[0];
        canvas.DrawPolyline(outline, Ink, 1f);
    }

    /// <summary>Outlined pixel-font text centred on x, with its baseline at y.</summary>
    protected static void DrawLabel(CanvasItem canvas, string text, Vector2 centre, Color color)
    {
        const int size = 8;
        float width = PixelFont.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var at = new Vector2(Mathf.Round(centre.X - width / 2f), Mathf.Round(centre.Y));
        canvas.DrawStringOutline(PixelFont, at, text, HorizontalAlignment.Left, -1, size, 3, Ink);
        canvas.DrawString(PixelFont, at, text, HorizontalAlignment.Left, -1, size, color);
    }
}
