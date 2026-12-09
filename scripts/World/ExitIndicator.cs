/*
 * FILE: ExitIndicator.cs
 * OWNER: Member 1 (playtest polish)
 * OOP PILLAR: Inheritance (AreaIndicator)
 * PURPOSE: The scenario's exit portal once the route is done: a glowing green zone to stand in, a bouncing "EXIT" arrow
 *          above it, and an arrow at the screen edge pointing to it while it is off-screen.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Attached by: ExitGate.AttachIndicator (shown while ExitGate can finish the run).
 */
using Godot;

namespace OOPsiversity.World;

public partial class ExitIndicator : AreaIndicator
{
    private static readonly Color Green = new(0.45f, 1f, 0.5f);

    protected override void DrawFloor()
    {
        float pulse = Pulse(4f);
        DrawRect(Area, new Color(Green, 0.12f + 0.14f * pulse));
        DrawRect(Area.Grow(-0.5f), new Color(Green, 0.6f + 0.3f * pulse), false, 1f);
        DrawRect(Area.Grow(-2.5f), new Color(Green, 0.25f * pulse), false, 1f);
    }

    protected override void DrawOverlay(CanvasItem canvas)
    {
        Rect2 view = ViewRect;
        if (view.Intersects(GlobalArea))
        {
            float bob = Bob(6f, 2f);
            float x = Area.Size.X / 2f;
            DrawArrow(canvas, new Vector2(x, -2f + bob), Vector2.Down, Green);
            DrawLabel(canvas, "EXIT", new Vector2(x, -12f + bob), Green);
            return;
        }

        // Off-screen: an arrow on the screen edge pointing towards the exit.
        Vector2 target = GlobalArea.GetCenter();
        Rect2 inner = view.Grow(-12f);
        Vector2 edge = target.Clamp(inner.Position, inner.End);
        Vector2 dir = (target - edge).Normalized();
        Vector2 local = Overlay.ToLocal(edge) + dir * Bob(6f, 1.5f);
        DrawArrow(canvas, local + dir * 4f, dir, Green);
        DrawLabel(canvas, "EXIT", local - dir * 12f + new Vector2(0, 3), Green);
    }
}
