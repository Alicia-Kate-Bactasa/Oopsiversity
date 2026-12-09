/*
 * FILE: DoorIndicator.cs
 * OWNER: Member 1 (playtest polish)
 * OOP PILLAR: Inheritance (AreaIndicator)
 * PURPOSE: Doors, stairs and map transitions: softly pulsing gold corner brackets on the floor where the player has to stand,
 *          and a bobbing arrow above the spot when the player is close.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Attached by: Door._Ready, SceneTransition.AttachIndicator (and ExitGate for portals that just travel).
 */
using Godot;

namespace OOPsiversity.World;

public partial class DoorIndicator : AreaIndicator
{
    protected override void DrawFloor()
    {
        float pulse = Pulse(3f);
        var color = new Color(Gold, 0.55f + 0.45f * pulse);
        var shadow = new Color(Ink, 0.35f + 0.25f * pulse); // dark under-line so the gold reads on light and dark floors
        DrawRect(Area, new Color(Gold, 0.08f + 0.12f * pulse)); // faint "stand here" tint
        float len = Mathf.Min(4f, Mathf.Min(Area.Size.X, Area.Size.Y) / 3f);
        Vector2 a = Area.Position, b = Area.End;

        // four corner brackets, inset half a pixel so 1px lines land on whole pixels
        a += new Vector2(0.5f, 0.5f);
        b -= new Vector2(0.5f, 0.5f);
        Vector2[][] corners =
        {
            new[] { new Vector2(a.X, a.Y + len), a, new Vector2(a.X + len, a.Y) },
            new[] { new Vector2(b.X - len, a.Y), new Vector2(b.X, a.Y), new Vector2(b.X, a.Y + len) },
            new[] { new Vector2(a.X, b.Y - len), new Vector2(a.X, b.Y), new Vector2(a.X + len, b.Y) },
            new[] { new Vector2(b.X - len, b.Y), b, new Vector2(b.X, b.Y - len) },
        };
        foreach (Vector2[] corner in corners)
        {
            DrawSetTransform(new Vector2(0, 1));
            DrawPolyline(corner, shadow, 1f);
            DrawSetTransform(Vector2.Zero);
            DrawPolyline(corner, color, 1f);
        }
    }

    protected override void DrawOverlay(CanvasItem canvas)
    {
        if (PlayerDistance > NearDistance)
            return;
        DrawArrow(canvas, new Vector2(Area.Size.X / 2f, -2f + Bob()), Vector2.Down, Gold);
    }
}
