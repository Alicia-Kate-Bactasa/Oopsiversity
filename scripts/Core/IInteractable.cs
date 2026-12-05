/*
 * FILE: IInteractable.cs
 * OWNER: Member 1
 * OOP PILLAR: Abstraction
 * PURPOSE: Shared contract for anything the player can use with E / Space (NPCs, task items, transitions, hint papers, distractions, exit gate).
 *
 * TODO CHECKLIST:
 * - [x] Keep the interface minimal; put optional behavior in implementing classes.
 * - [x] Player.cs finds the nearest IInteractable inside its InteractArea and calls Interact().
 * - [x] HudController shows GetPrompt() text above the nearest interactable.
 *
 * DEPENDENCIES / HANDOFFS:
 * - Connects to: Player.cs (caller); FavorNpc, SceneTransition, ExitGate, HintPaper, Distraction (implementers); HudController (prompt text).
 */
using OOPsiversity.Entities;

namespace OOPsiversity.Core;

/// <summary>
/// Implemented by Area2D roots on the "interactables" physics layer.
/// Player's InteractArea detects the Area2D and casts it to IInteractable.
/// </summary>
public interface IInteractable
{
    /// <summary>Short HUD prompt, e.g. "E: Buy siomai".</summary>
    string GetPrompt();

    /// <summary>False while locked (e.g. Exit Gate before a main task is done).</summary>
    bool CanInteract(Player player);

    void Interact(Player player);
}
