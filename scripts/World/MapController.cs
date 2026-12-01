/*
 * FILE: MapController.cs
 * OWNER: Member 4
 * OOP PILLAR: Supporting
 * PURPOSE: Root script of every map scene. On _Ready() it moves the Player to SpawnPoints/{GameManager.NextSpawnName}.
 *
 * TODO CHECKLIST:
 * - [ ] Look up SpawnPoints/<NextSpawnName> (Marker2D); fall back to SpawnPoints/Default.
 * - [ ] Set the Player's GlobalPosition and reset its Camera2D smoothing so it doesn't slide in.
 * - [ ] Set Camera2D limits from the Floor TileMapLayer's used rect.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: GameManager.NextSpawnName, SceneTransition.cs (sets it), Player.cs, map .tscn files (SpawnPoints node).
 */
using Godot;
using OOPsiversity.Autoload;
using OOPsiversity.Entities;

namespace OOPsiversity.World;

public partial class MapController : Node2D
{
    // TODO: [Member 4] Readable map name for the HUD, e.g. "Bunzel 1F".
    [Export] public string MapDisplayName { get; set; } = "";

    [Export] public NodePath PlayerPath { get; set; } = "YSort/Player";

    public override void _Ready()
    {
        var gameManager = GetNode<GameManager>("/root/GameManager");
        // TODO: [Member 4] var spawn = GetNodeOrNull<Marker2D>($"SpawnPoints/{gameManager.NextSpawnName}")
        //       ?? GetNode<Marker2D>("SpawnPoints/Default");
        //       GetNode<Player>(PlayerPath).GlobalPosition = spawn.GlobalPosition;
    }
}
