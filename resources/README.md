# resources/

Saved Godot data (`.tres`): item definitions, scenarios, the shared TileSet and the UI theme. No raw PNG/audio here (see `assets/`).

## Naming
- **snake_case** filenames that match the resource's `Id` field: `black_socks.tres` → `Id = "black_socks"`.
- The C# class behind a resource is **PascalCase** in `scripts/` (`Item.cs`, `Task.cs`). Both are `[GlobalClass]`, so they show up in **New Resource…**.

## Folders
| Folder | Contents | Script |
|---|---|---|
| `characters/` | `june.tres`, `lily.tres`, `kensu.tres`, `ishie.tres` (portrait, stats, ability blurb) | No `CharacterData.cs` yet. Add one when needed. |
| `items/` | `usb_drive.tres`, `scantron.tres`, `black_socks.tres`, ... | `scripts/Inventory/Item.cs` |
| `scenarios/` | Easy / Medium / Hard violation scenarios (task lists, loophole hints) | `scripts/Inventory/Task.cs` + `ViolationManager` |
| `tilesets/campus_tileset.tres` | Shared **16×16** TileSet. **Physics Layer 0** = wall collision (layer `world`). | n/a |
| `ui_theme.tres` | Green-and-gold retro pixel theme, used by every UI scene | n/a |

## Rules
- Resources are shared between scenes. Reset run state (`Task.ResetProgress()`) at the start of each run, or `Duplicate()` before changing them.
- Only edit `campus_tileset.tres` in the TileSet editor. Tell the team before adding physics/terrain layers, because every map uses it.

## Physics layers (project.godot)
| Layer | Name | Used by |
|---|---|---|
| 1 | world | Walls (TileSet Physics Layer 0), furniture foot hitboxes |
| 2 | player | Player foot hitbox |
| 3 | guards | Guard foot hitbox |
| 4 | npcs | NPC StaticBody2D |
| 5 | interactables | Area2D roots implementing `IInteractable` (Player's InteractArea masks this) |
