/*
 * FILE: PickupMarker.cs
 * OWNER: Member 1 (step 5: tasks and items)
 * OOP PILLAR: Supporting
 * PURPOSE: Art for task spots and item pickups: the item's icon bobbing over a shadow, or a bobbing diamond drawn in code
 *          when there is no icon (task spots, items without art yet).
 *
 * TODO CHECKLIST:
 * - [x] Bobbing diamond with an outline; Color export (yellow = task, cyan = item).
 * - [x] Item icons (assets/tiles/Items_Collectible/, 32x32) drawn at 16x16; a twinkle in Color marks bonus items.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Used by: scenes/interactables/task_spot.tscn, scenes/interactables/task_item.tscn (ItemPickup sets Icon).
 */
using Godot;

namespace OOPsiversity.World;

public partial class PickupMarker : Node2D
{
    private const float IconSize = 16f;

    [Export] public Color Color { get; set; } = new(1f, 0.85f, 0.3f);

    /// <summary>Item art to draw instead of the diamond (32x32 drawn at half size).</summary>
    [Export]
    public Texture2D Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            // Halving a 32x32 icon with Linear filtering averages each 2x2 block: a clean 16x16 instead of dropped pixels.
            TextureFilter = value != null ? TextureFilterEnum.Linear : TextureFilterEnum.ParentNode;
            QueueRedraw();
        }
    }

    /// <summary>Draw a small twinkle in Color next to the icon (bonus items).</summary>
    [Export] public bool Twinkle { get; set; }

    private Texture2D _icon;
    private float _time;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float bob = Mathf.Round(Mathf.Sin(_time * 4f) * 2f);

        if (Icon != null)
        {
            DrawSetTransform(new Vector2(0, 1), 0f, new Vector2(1f, 0.5f));
            DrawCircle(Vector2.Zero, 5f, new Color(0, 0, 0, 0.3f)); // flat shadow under the item
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            DrawTextureRect(Icon, new Rect2(-IconSize / 2f, bob - IconSize + 2f, IconSize, IconSize), false);
            if (Twinkle)
                DrawTwinkle(new Vector2(6, bob - 13));
            return;
        }

        bob -= 10f;
        Vector2[] diamond = { new(0, bob - 4), new(4, bob), new(0, bob + 4), new(-4, bob) };
        DrawColoredPolygon(diamond, Color);
        DrawPolyline(new[] { diamond[0], diamond[1], diamond[2], diamond[3], diamond[0] }, Colors.Black, 1f);
        DrawCircle(Vector2.Zero, 3f, new Color(0, 0, 0, 0.35f)); // shadow
    }

    private void DrawTwinkle(Vector2 at)
    {
        float pulse = (Mathf.Sin(_time * 5f) + 1f) / 2f;
        if (pulse < 0.35f)
            return;
        float arm = pulse > 0.8f ? 2f : 1f;
        DrawRect(new Rect2(at.X - arm, at.Y, arm * 2f + 1f, 1f), Color);
        DrawRect(new Rect2(at.X, at.Y - arm, 1f, arm * 2f + 1f), Color);
    }
}
