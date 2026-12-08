/*
 * FILE: PickupMarker.cs
 * OWNER: Member 1 (step 5: tasks and items)
 * OOP PILLAR: Supporting
 * PURPOSE: Placeholder art for task spots and item pickups: a small bobbing diamond drawn in code until there are item sprites.
 *
 * TODO CHECKLIST:
 * - [x] Bobbing diamond with an outline; Color export (yellow = task, cyan = item).
 * - [ ] Replace with item icons from assets/sprites/items/ when Alicia draws them.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Used by: scenes/interactables/task_spot.tscn, scenes/interactables/task_item.tscn.
 */
using Godot;

namespace OOPsiversity.World;

public partial class PickupMarker : Node2D
{
    [Export] public Color Color { get; set; } = new(1f, 0.85f, 0.3f);

    private float _time;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float bob = Mathf.Round(Mathf.Sin(_time * 4f) * 2f) - 10f;
        Vector2[] diamond = { new(0, bob - 4), new(4, bob), new(0, bob + 4), new(-4, bob) };
        DrawColoredPolygon(diamond, Color);
        DrawPolyline(new[] { diamond[0], diamond[1], diamond[2], diamond[3], diamond[0] }, Colors.Black, 1f);
        DrawCircle(Vector2.Zero, 3f, new Color(0, 0, 0, 0.35f)); // shadow
    }
}
