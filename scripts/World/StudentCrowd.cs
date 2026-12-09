/*
 * FILE: scripts/World/StudentCrowd.cs
 * OWNER: UI / polish
 * OOP PILLAR: Encapsulation (the placement rules are private helpers; the map only sets Count/Seed)
 * PURPOSE: Fills a map with purely decorative idle students so the campus feels alive. They have no collision, no
 *          interaction and are not in the "npcs" or "guards" groups, so they cannot change stealth, tasks, violations,
 *          vision cones or movement in any difficulty or violation mode.
 *
 * TODO CHECKLIST:
 * - [x] Spawn Count idle students at valid floor spots (not on walls, props, doors, gates, task spots, spawn points).
 * - [x] Same layout every run of a map (seeded by the map name), so every violation mode looks the same.
 * - [x] Random start frame and speed so they don't animate in sync.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Place ONE node with this script under the map's YSort. Students are added as siblings so they y-sort with the Player.
 * - Needs assets/sprites/students/s1..s12_idle.png (96x32, 3 frames). Open the project in the Godot editor once so they import.
 * - Reads TileLayers/Floor, TileLayers/Walls and SpawnPoints of the map; queries the physics space for anything solid.
 */
using System.Collections.Generic;
using Godot;

namespace OOPsiversity.World;

public partial class StudentCrowd : Node2D
{
    private const string SheetFolder = "res://assets/sprites/students";
    private const int VariantCount = 12;
    private const int FrameSize = 32;

    /// <summary>Total students to place (groups count toward it).</summary>
    [Export] public int Count { get; set; } = 20;
    /// <summary>Chance that a spot becomes a small group (2-4 students facing each other) instead of a loner.</summary>
    [Export] public float GroupChance { get; set; } = 0.6f;
    /// <summary>Minimum distance between two students (pairs chatting are placed closer on purpose).</summary>
    [Export] public float Spacing { get; set; } = 44f;
    /// <summary>Clear space needed around a student (bigger than the 12x6 foot box, keeps them out of tight corridors and lanes).</summary>
    [Export] public Vector2 Clearance { get; set; } = new Vector2(28, 20);
    [Export] public float KeepAwayFromPlayer { get; set; } = 72f;
    [Export] public float KeepAwayFromMarkers { get; set; } = 48f;

    private Node2D _player;
    private readonly List<Vector2> _placed = new();
    private readonly List<SpriteFrames> _looks = new();

    public override void _Ready()
    {
        CallDeferred(MethodName.SpawnAsync);
    }

    private async void SpawnAsync()
    {
        // Wait until the map's bodies are registered in the physics space.
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        if (!IsInsideTree())
            return;

        for (int i = 1; i <= VariantCount; i++)
        {
            var frames = BuildFrames($"{SheetFolder}/s{i}_idle.png");
            if (frames != null)
                _looks.Add(frames);
        }
        if (_looks.Count == 0)
        {
            GD.PushWarning("StudentCrowd: no student sheets found, skipping.");
            return;
        }

        Node map = GetParent()?.GetParent();
        var floor = map?.GetNodeOrNull<TileMapLayer>("TileLayers/Floor");
        if (floor == null || floor.TileSet == null)
            return;
        _player = map.GetNodeOrNull<Node2D>("YSort/Player");
        var walls = map.GetNodeOrNull<TileMapLayer>("TileLayers/Walls");
        var decor = map.GetNodeOrNull<TileMapLayer>("TileLayers/Decor");

        var rng = new RandomNumberGenerator { Seed = (ulong)(map.Name.ToString().Hash()) };
        var avoid = CollectAvoidPoints(map);
        Rect2I used = floor.GetUsedRect();
        if (used.Size.X == 0 || used.Size.Y == 0)
            return;

        int placed = 0;
        int attempts = 0;
        while (placed < Count && attempts < 1500)
        {
            attempts++;
            var cell = new Vector2I(rng.RandiRange(used.Position.X, used.End.X - 1), rng.RandiRange(used.Position.Y, used.End.Y - 1));
            Vector2 pos = floor.ToGlobal(floor.MapToLocal(cell)) + new Vector2(rng.RandiRange(-4, 4), rng.RandiRange(-4, 4));
            // The first part of the attempts also avoid decoration tiles; if the map is crowded with decor, that rule is relaxed.
            bool strict = attempts < 750;
            if (!IsGoodSpot(pos, floor, walls, decor, avoid, strict))
                continue;

            Spawn(pos, rng, flip: false);
            placed++;

            // Often a small group stands together: 1-3 more students around the first, turned toward the middle.
            if (rng.Randf() < GroupChance)
            {
                int extra = rng.RandiRange(1, 3);
                for (int k = 0; k < extra && placed < Count; k++)
                {
                    for (int tries = 0; tries < 10; tries++)
                    {
                        float angle = rng.RandfRange(0f, Mathf.Tau);
                        Vector2 buddy = pos + new Vector2(Mathf.Cos(angle) * rng.RandfRange(17f, 24f), Mathf.Sin(angle) * rng.RandfRange(10f, 16f));
                        if (IsGoodSpot(buddy, floor, walls, decor, avoid, strict, spacing: 15f))
                        {
                            Spawn(buddy, rng, flip: buddy.X > pos.X);
                            placed++;
                            break;
                        }
                    }
                }
            }
        }
    }

    /// <summary>Spawn markers, task spots, guards, NPCs and the player: students never stand near these.</summary>
    private List<Vector2> CollectAvoidPoints(Node map)
    {
        var points = new List<Vector2>();
        var markers = map.GetNodeOrNull("SpawnPoints");
        if (markers != null)
            foreach (Node child in markers.GetChildren())
                if (child is Node2D marker)
                    points.Add(marker.GlobalPosition);
        foreach (Node node in GetTree().GetNodesInGroup("guards"))
            if (node is Node2D guard)
                points.Add(guard.GlobalPosition);
        foreach (Node node in GetTree().GetNodesInGroup("npcs"))
            if (node is Node2D npc)
                points.Add(npc.GlobalPosition);
        return points;
    }

    private bool IsGoodSpot(Vector2 pos, TileMapLayer floor, TileMapLayer walls, TileMapLayer decor, List<Vector2> avoid, bool strict, float? spacing = null)
    {
        // Floor under all four corners of the clearance box, no wall tile there.
        Vector2 half = Clearance / 2f;
        foreach (var corner in new[] { new Vector2(-half.X, -half.Y), new Vector2(half.X, -half.Y), new Vector2(-half.X, half.Y), new Vector2(half.X, half.Y), Vector2.Zero })
        {
            Vector2I cell = floor.LocalToMap(floor.ToLocal(pos + corner));
            if (floor.GetCellSourceId(cell) == -1)
                return false;
            if (walls != null && walls.GetCellSourceId(cell) != -1)
                return false;
        }
        if (strict && decor != null && decor.GetCellSourceId(floor.LocalToMap(floor.ToLocal(pos))) != -1)
            return false;

        foreach (Vector2 other in _placed)
            if (other.DistanceTo(pos) < (spacing ?? Spacing))
                return false;
        foreach (Vector2 point in avoid)
            if (point.DistanceTo(pos) < KeepAwayFromMarkers)
                return false;
        if (_player != null && _player.GlobalPosition.DistanceTo(pos) < KeepAwayFromPlayer)
            return false;

        // Anything solid or interactable (props, walls, doors, gates, task spots, stalls) in the way?
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new RectangleShape2D { Size = Clearance },
            Transform = new Transform2D(0f, pos + new Vector2(0, -3)),
            CollisionMask = uint.MaxValue,
            CollideWithAreas = true,
            CollideWithBodies = true,
        };
        return GetWorld2D().DirectSpaceState.IntersectShape(query, 1).Count == 0;
    }

    private void Spawn(Vector2 pos, RandomNumberGenerator rng, bool flip)
    {
        _placed.Add(pos);
        var sprite = new AnimatedSprite2D
        {
            Name = $"Student{_placed.Count}",
            SpriteFrames = _looks[rng.RandiRange(0, _looks.Count - 1)],
            Animation = "idle",
            Offset = new Vector2(0, -13),
            GlobalPosition = pos,
            FlipH = flip || rng.Randf() < 0.3f,
            SpeedScale = rng.RandfRange(0.75f, 1.25f),
        };
        sprite.AddToGroup("ambient_students");
        GetParent().AddChild(sprite); // sibling of the Player under YSort, so they depth-sort correctly
        sprite.Play("idle");
        sprite.SetFrameAndProgress(rng.RandiRange(0, 2), rng.Randf());
    }

    private static SpriteFrames BuildFrames(string path)
    {
        if (!ResourceLoader.Exists(path))
            return null;
        var sheet = GD.Load<Texture2D>(path);
        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");
        frames.AddAnimation("idle");
        frames.SetAnimationLoop("idle", true);
        frames.SetAnimationSpeed("idle", 3.0);
        for (int i = 0; i < 3; i++)
            frames.AddFrame("idle", new AtlasTexture { Atlas = sheet, Region = new Rect2(i * FrameSize, 0, FrameSize, FrameSize) });
        return frames;
    }
}
