/*
 * FILE: MapController.cs
 * OWNER: Member 4
 * OOP PILLAR: Supporting
 * PURPOSE: Root script of every map scene. On _Ready() it moves the Player to SpawnPoints/{GameManager.NextSpawnName}.
 *
 * TODO CHECKLIST:
 * - [x] Look up SpawnPoints/<NextSpawnName> (Marker2D); fall back to SpawnPoints/Default.
 * - [x] Set the Player's GlobalPosition and reset its Camera2D smoothing so it doesn't slide in.
 * - [x] Set Camera2D limits from the Floor TileMapLayer's used rect.
 * - [x] Respawn items the player dropped or threw on this map earlier in the run (GameManager.Inventory).
 * - [x] MapCheckpoint: entering this map counts as reaching that route checkpoint (Bunzel 1F / 2F).
 * - [ ] Show MapDisplayName on the HUD (coordinate with Member 3 / HudController).
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.NextSpawnName, SceneTransition.cs (sets it), Player.cs, map .tscn files (SpawnPoints node).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Core;
using OOPsiversity.Entities;
using OOPsiversity.Inventory;

namespace OOPsiversity.World;

public partial class MapController : Node2D
{
    /// <summary>Readable map name for the HUD, e.g. "Bunzel 1F".</summary>
    [Export] public string MapDisplayName { get; set; } = "";

    /// <summary>Route checkpoint reached by entering this map (None for the street).</summary>
    [Export] public Checkpoint MapCheckpoint { get; set; } = Checkpoint.None;

    [Export] public NodePath PlayerPath { get; set; } = "YSort/Player";

    [Export] public NodePath FloorLayerPath { get; set; } = "TileLayers/Floor";

    public override void _Ready()
    {
        var gameManager = GetNode<GameManager>("/root/GameManager");
        var player = GetNode<Player>(PlayerPath);

        var spawn = GetNodeOrNull<Marker2D>($"SpawnPoints/{gameManager.NextSpawnName}");
        if (spawn == null)
        {
            GD.PushWarning($"{Name}: spawn point '{gameManager.NextSpawnName}' not found, using 'Default'.");
            spawn = GetNode<Marker2D>("SpawnPoints/Default");
        }

        player.GlobalPosition = spawn.GlobalPosition;
        gameManager.VisitCheckpoint(MapCheckpoint);

        // Items left on this map earlier in the run are still where the player left them.
        Node itemParent = player.GetParent();
        foreach (var entry in new System.Collections.Generic.List<DroppedItem>(gameManager.Inventory.DroppedOn(SceneFilePath)))
            ItemPickup.Spawn(itemParent, entry.Item, entry.Position, entry);
        var camera = player.GetNodeOrNull<Camera2D>("Camera2D");
        if (camera != null)
        {
            ApplyCameraLimits(camera);
            camera.ResetSmoothing();
        }
    }

    /// <summary>Clamps the camera to the painted Floor area. Does nothing if no floor tiles are painted yet.</summary>
    private void ApplyCameraLimits(Camera2D camera)
    {
        var floor = GetNodeOrNull<TileMapLayer>(FloorLayerPath);
        if (floor?.TileSet == null)
            return;

        Rect2I usedCells = floor.GetUsedRect();
        if (usedCells.Size == Vector2I.Zero)
            return;

        Vector2I tileSize = floor.TileSet.TileSize;
        Vector2 topLeft = floor.ToGlobal(usedCells.Position * tileSize);
        Vector2 bottomRight = floor.ToGlobal(usedCells.End * tileSize);

        camera.LimitLeft = Mathf.FloorToInt(topLeft.X);
        camera.LimitTop = Mathf.FloorToInt(topLeft.Y);
        camera.LimitRight = Mathf.CeilToInt(bottomRight.X);
        camera.LimitBottom = Mathf.CeilToInt(bottomRight.Y);
    }
}
