# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

OOPsiversity is an 8-bit top-down campus stealth game for a university OOP course, built with **Godot 4.7 .NET (C#, net8.0)**. The repo root is the Godot project root (`res://`). Main scene: `scenes/main.tscn`. The codebase is currently a **scaffold**: most method bodies are `// TODO: [Member N]` stubs, so expect to implement rather than modify behavior.

## Commands

- **Compile C#:** `dotnet build` from the repo root (expect `0 Error(s)`; unused-field warnings from stubs are normal). This only checks compilation. Running the game requires the Godot .NET editor (Build/hammer icon, then Play). No `godot` CLI is on PATH.
- There are no tests and no linter configured.

## Architecture

- **Namespaces mirror folders:** `scripts/<Folder>/X.cs` → `namespace OOPsiversity.<Folder>` (file-scoped). Every Godot-attached class is `public partial class`.
- **Autoloads** (registered in `project.godot`, fetched via `GetNode<T>("/root/<Name>")`):
  - `GameManager`: owns run state (character, difficulty, timer, grade, pull-up log) and **scene changes**: all map switches go through `GameManager.ChangeMap(scenePath, spawnName)`, which stores `NextSpawnName`.
  - `ViolationManager`: rolls the run's `IViolation` per difficulty and tracks whether it's cured.
  - `SaveManager`: high scores.
- **Encapsulation convention:** autoload state lives in private `_fields` exposed through read-only properties; other systems change it only through methods (`ApplyPullUp`, `ReportCaught`, `CureViolation`, ...) and listen via `[Signal]`s.
- **OOP hierarchy (graded course requirement, keep it intact):**
  - `Core/CampusEntity` (abstract `CharacterBody2D`): `_PhysicsProcess` is the *only* caller of the abstract `Move(delta)`. `Player` and `Guard` subclass it.
  - `Core/IInteractable` (`GetPrompt`/`CanInteract`/`Interact(Player)`): implemented by Area2D roots on physics layer 5 `interactables`; the Player's `InteractArea` detects them and casts to the interface.
  - `Violations/IViolation`: each violation implements its own `CheckEntryLoophole(Guard)`. Add new violations as new classes, never as switch statements elsewhere.
  - `Entities/Abilities/ICharacterAbility`: one implementation per ability (Invisibility, TimeFreeze, SpeedBoost, Decoy). The player picks the ability separately from the character (Mochi or Dango, which only changes the look) in the run setup menu; `Player` keeps the one matching `GameManager.SelectedAbility`.
- **Shared enums** live only in `Core/GameEnums.cs` (Difficulty, RunTimer in seconds, CharacterId, AlertState, GradeRank, ...). Don't redefine enums elsewhere; this file is shared across team members.
- **Grades** run 1.0 (best) to 5.0 (fail/INC). "Pull-ups" *lower* the grade: pass positive amounts to `ApplyPullUp`.
- `Inventory/Item` and `Inventory/Task` are `[GlobalClass]` Resources (`.tres` in `resources/`). Resources are shared between scenes, so reset run state (`Task.ResetProgress()`) or `Duplicate()` before mutating. Note `Task` shadows `System.Threading.Tasks.Task`.

## Map scene contract

All three maps (`scenes/maps/outside_street`, `bunzel_1f`, `bunzel_2f`) must follow the node tree in `scenes/README.md`. Scripts look nodes up by name (`YSort/Player`, `SpawnPoints/Default`, `TileLayers/Walls`, ...). A `SceneTransition.TargetSpawnName` must match a `Marker2D` under `SpawnPoints/` in the target map. Guards go in group `"guards"`.

## Conventions

- Every `.cs` file starts with a header block (FILE, OWNER, OOP PILLAR, PURPOSE, TODO CHECKLIST, DEPENDENCIES/HANDOFFS). Keep it updated when changing a file. Work is assigned via `TODO: [Member N]` (ownership map in `README.md`).
- Naming: scenes/assets/resources are `snake_case`; C# files and scene node names are `PascalCase`. Resource filenames match their `Id` field.
- Pixel art: 320×180 viewport (window 1280×720), Nearest filter project-wide (don't override per sprite), 16×16 tiles, 32×32 characters/props with a 12×6 foot hitbox at the feet (sprite `offset = (0, -13)`), moving/walk-behind nodes under a `y_sort_enabled` parent.
- Physics layers: 1 world, 2 player, 3 guards, 4 npcs, 5 interactables. `resources/tilesets/campus_tileset.tres` is shared by every map (Physics Layer 0 = wall collision); edit it only in the TileSet editor.
- Raw media goes in `assets/`, `.tres` data in `resources/`, working art files (`.aseprite`, `.resprite`) in `art_sources/` (Godot-ignored). Move or rename assets through the Godot FileSystem dock so scene references update. `assets/tiles/` is a legacy folder pending reorganization.
- Don't hand-edit `.tscn`/`.tres`/`project.godot` unless the change is simple and well understood. Prefer describing editor steps for complex scene edits.
