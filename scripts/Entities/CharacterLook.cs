/*
 * FILE: CharacterLook.cs
 * OWNER: Member 1
 * OOP PILLAR: Abstraction
 * PURPOSE: Builds a character's SpriteFrames at runtime from a folder of sheets, so each violation look (20 sets) needs no hand-made .tres.
 *
 * TODO CHECKLIST:
 * - [x] Same 6 animations, frame counts and speeds as player.tscn / dango_frames.tres (idle 3 frames, walks 4 frames, 32x32).
 * - [x] Return null when a sheet is missing so Player falls back to the normal look.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.ApplyCharacterLook(), IViolation.LookKey, assets/sprites/violations/<character>/<look>/ (idle, walk_down, walk_up, walk_side .png).
 */
using Godot;

namespace OOPsiversity.Entities;

public static class CharacterLook
{
    public const string ViolationRoot = "res://assets/sprites/violations";
    private const int FrameSize = 32;

    /// <summary>Folder for a character's look while a violation is active, e.g. res://assets/sprites/violations/mochi/socks.</summary>
    public static string ViolationFolder(string character, string lookKey) => $"{ViolationRoot}/{character}/{lookKey}";

    /// <summary>Builds idle_/walk_ x down/up/side from folder/idle.png, walk_down.png, walk_up.png, walk_side.png. Null if any is missing.</summary>
    public static SpriteFrames BuildFrames(string folder)
    {
        var idle = LoadSheet(folder, "idle");
        var down = LoadSheet(folder, "walk_down");
        var up = LoadSheet(folder, "walk_up");
        var side = LoadSheet(folder, "walk_side");
        if (idle == null || down == null || up == null || side == null)
            return null;

        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");

        AddAnimation(frames, "idle_down", idle, 3, 0, 3.0);
        AddAnimation(frames, "idle_side", side, 1, 0, 8.0);
        AddAnimation(frames, "idle_up", up, 1, 0, 8.0);
        AddAnimation(frames, "walk_down", down, 4, 0, 3.5);
        AddAnimation(frames, "walk_side", side, 4, 0, 3.5);
        AddAnimation(frames, "walk_up", up, 4, 0, 3.5);
        return frames;
    }

    private static Texture2D LoadSheet(string folder, string name)
    {
        string path = $"{folder}/{name}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private static void AddAnimation(SpriteFrames frames, string name, Texture2D sheet, int count, int first, double fps)
    {
        frames.AddAnimation(name);
        frames.SetAnimationLoopMode(name, SpriteFrames.LoopMode.Linear);
        frames.SetAnimationSpeed(name, fps);

        for (int i = first; i < first + count; i++)
        {
            var frame = new AtlasTexture
            {
                Atlas = sheet,
                Region = new Rect2(i * FrameSize, 0, FrameSize, FrameSize),
            };
            frames.AddFrame(name, frame);
        }
    }
}
