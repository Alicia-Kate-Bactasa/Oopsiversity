/*
 * FILE: SearchIndicator.cs
 * OWNER: Member 1 (playtest polish)
 * OOP PILLAR: Inheritance (AreaIndicator)
 * PURPOSE: Backpack spots that haven't been searched: a sparkle every few seconds so the spot catches the eye, and a
 *          bobbing magnifying glass above it when the player is close ("search here, there might be a backpack").
 *
 * DEPENDENCIES / HANDOFFS:
 * - Attached by: BackpackSpot._Ready (hidden once the spot is searched).
 * - Art: assets/tiles/Items_Collectible/MagnafyingGlass.png (32x32 drawn at 16x16).
 */
using Godot;

namespace OOPsiversity.World;

public partial class SearchIndicator : AreaIndicator
{
    private const float SparkleEvery = 2.6f;
    private const float SparkleLength = 0.5f;

    private Texture2D _icon;
    private float _phase;

    protected override void Setup()
    {
        _icon = GD.Load<Texture2D>("res://assets/tiles/Items_Collectible/MagnafyingGlass.png");
        Overlay.TextureFilter = TextureFilterEnum.Linear; // halves the 32x32 icon cleanly
        _phase = Mathf.PosMod(GlobalArea.Position.X * 0.37f + GlobalArea.Position.Y * 0.11f, SparkleEvery); // spots don't blink in sync
    }

    protected override void DrawOverlay(CanvasItem canvas)
    {
        float distance = PlayerDistance;
        if (distance < NearDistance)
        {
            float alpha = Mathf.Clamp((NearDistance - distance) / 16f, 0f, 1f);
            var rect = new Rect2(Mathf.Round(Area.Size.X / 2f - 8f), -15f + Bob(4f, 1.5f), 16f, 16f);
            canvas.DrawTextureRect(_icon, rect, false, new Color(1f, 1f, 1f, alpha));
            return;
        }

        float t = Mathf.PosMod(Time + _phase, SparkleEvery);
        if (t > SparkleLength)
            return;

        float k = t / SparkleLength;
        float arm = k is > 0.3f and < 0.7f ? 2f : 1f;
        var at = new Vector2(Mathf.Round(Area.Size.X / 2f + 3f), 1f);
        var color = new Color(1f, 0.95f, 0.7f, 1f - Mathf.Abs(k - 0.5f));
        canvas.DrawRect(new Rect2(at.X - arm, at.Y, arm * 2f + 1f, 1f), color);
        canvas.DrawRect(new Rect2(at.X, at.Y - arm, 1f, arm * 2f + 1f), color);
    }
}
