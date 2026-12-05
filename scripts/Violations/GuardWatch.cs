/*
 * FILE: GuardWatch.cs
 * OWNER: Member 1
 * OOP PILLAR: Abstraction
 * PURPOSE: Shared answer to "is this guard watching the player right now?" that each IViolation uses to build its own loophole.
 *
 * TODO CHECKLIST:
 * - [x] A guard is not watching when frozen (Time Freeze), when the player is invisible, when the player is behind it, or when it is away from the player (restroom/snack break, chasing a tossed can).
 * - [x] A chasing guard is always watching.
 * - [ ] Tune DefaultWatchRange with Member 2 once portal guards and their break routine work.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Guard (IsFrozen, State, Facing, GlobalPosition), Player (IsInvisible, group "player"), UniformViolation, IdViolation, AppearanceViolation.
 */
using Godot;
using OOPsiversity.Core;
using OOPsiversity.Entities;

namespace OOPsiversity.Violations;

public static class GuardWatch
{
    /// <summary>Beyond this distance (px) a guard counts as away from its post.</summary>
    public const float DefaultWatchRange = 96f;

    /// <summary>True if the guard is frozen (Time Freeze) or the player is invisible. Never true while the guard is chasing.</summary>
    public static bool IsNeutralized(Guard guard, Player player)
    {
        if (guard.State == AlertState.Chasing)
            return false;

        return guard.IsFrozen || player.IsInvisible;
    }

    /// <summary>True if the player is behind the guard (it faces away, e.g. checking a vehicle or a tossed can).</summary>
    public static bool IsFacingAway(Guard guard, Player player)
    {
        Vector2 toPlayer = player.GlobalPosition - guard.GlobalPosition;
        return toPlayer != Vector2.Zero && guard.Facing.Dot(toPlayer) <= 0f;
    }

    /// <summary>True if the guard is farther than watchRange from the player (left its post).</summary>
    public static bool IsAway(Guard guard, Player player, float watchRange)
    {
        return guard.GlobalPosition.DistanceTo(player.GlobalPosition) > watchRange;
    }

    /// <summary>The usual loophole: the guard is neutralized, facing away, or away from its post.</summary>
    public static bool IsNotWatching(Guard guard, float watchRange = DefaultWatchRange)
    {
        var player = FindPlayer(guard);
        if (player == null || guard.State == AlertState.Chasing)
            return false;

        return IsNeutralized(guard, player) || IsFacingAway(guard, player) || IsAway(guard, player, watchRange);
    }

    public static Player FindPlayer(Node from) => from.GetTree().GetFirstNodeInGroup("player") as Player;

    /// <summary>ViolationManager.IsCured, read through the autoload.</summary>
    public static bool IsCured(Node from) => from.GetNode<Autoload.ViolationManager>("/root/ViolationManager").IsCured;
}
