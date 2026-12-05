# OOPsiversity

> **Sneak onto campus, exploit entry loopholes, dodge patrolling guards, and beat the clock.**

An 8-bit, quest-centered campus stealth web game built with **Godot (.NET)** and **C#**[cite: 4, 5]. Players begin outside campus with a difficulty-based violation, read scattered hints to find entry loopholes, evade stationary and roving guards, complete campus tasks, cure their violations, and extract through a portal before the timer runs out.

---

## Team Members

- **Alicia Kate Bactasa**
- **Josh Kenzho Suarez**
- **Margarette Christel Balbuena**
- **June Jayson Culanag**

---

## Tech Stack & Environment

| Layer | Configuration & Notes |
| :--- | :--- |
| **Game Engine** | Godot Engine (.NET / Mono build, `4.7.2.stable.mono` in current workspace)[cite: 4, 5] |
| **Language & Runtime** | C# with .NET SDK (`Oopsiversity.csproj`, `Oopsiversity.sln`) |
| **Code Editor** | Visual Studio Code (set in **Editor Settings > Dotnet > Editor > External Editor**)[cite: 3, 5] |
| **Viewport & Scaling** | `320x180` base viewport, `viewport` stretch mode, `keep` aspect ratio, `Resizable` enabled[cite: 1, 2] |
| **8-Bit Rendering** | `Default Texture Filter` set to `Nearest` for crisp pixel art |
| **Assets & Deployment** | Sprites/audio from Kenney & OpenGameArt; planned web deployment on Itch.io / DCISM |

---

## Project Structure

The repo root is the Godot project root (`res://`).

```text
Oopsiversity/
├── project.godot      # 320x180 viewport, Nearest filter, 3 Autoloads, input map, physics layer names
├── art_sources/       # Raw .resprite/.aseprite files (.gdignore keeps Godot out)
├── assets/            # Raw imported media (see assets/README.md)
├── resources/         # .tres data, campus_tileset.tres, ui_theme.tres (see resources/README.md)
├── scenes/            # main, maps/, entities/, interactables/, ui/ (see scenes/README.md)
└── scripts/           # C# source, namespace OOPsiversity.<Folder>
    ├── Autoload/      # GameManager, ViolationManager, SaveManager
    ├── Core/          # CampusEntity, IInteractable, GameEnums
    ├── Entities/      # Player, Guard, VisionCone, NoiseEmitter, Abilities/
    ├── Violations/    # IViolation, UniformViolation, IdViolation, AppearanceViolation
    ├── Inventory/     # InventorySystem, Item, Task
    ├── World/         # MapController, SceneTransition, ExitGate, Distraction, HintPaper
    ├── Events/        # SideEventManager, ProctorEvent, FavorNpc
    └── UI/            # HudController, TitleScreen, RunSetupMenu, DialogueBox, ReportCard
```

Every `.cs` file starts with a header block (owner, OOP pillar, purpose, TODO checklist, handoffs). Search for `TODO: [Member N]` to find your work.

---

## Team Ownership Map

| Member | Area | Files |
| :--- | :--- | :--- |
| **Member 1** | Player, abilities, violations (Abstraction, Inheritance, Polymorphism) | `Core/CampusEntity.cs`, `Core/IInteractable.cs`, `Entities/Player.cs`, `Entities/Abilities/*`, `Violations/*` |
| **Member 2** | Guards & stealth | `Entities/Guard.cs`, `Entities/VisionCone.cs`, `Entities/NoiseEmitter.cs`, `World/Distraction.cs`, `World/HintPaper.cs` |
| **Member 3** | Game state, inventory, events, UI (Encapsulation) | `Autoload/*`, `Inventory/*`, `World/ExitGate.cs`, `Events/*`, `UI/*` |
| **Member 4** | Maps & scene flow | `World/MapController.cs`, `World/SceneTransition.cs`, `scenes/maps/*` |
| **Shared** | Enums | `Core/GameEnums.cs` (announce changes before editing) |

### Characters & NPCs
- **Playable:** Mochi (girl) or Dango (boy). Before the run, alongside the difficulty, the player picks one of four abilities: Invisibility Cloak (7s), Time Freeze (7s), Speed Boost (5s) or Decoy.
- **NPCs:** Siomai ni Ki (vendor), Meebo (10s Emergency Proctor: -0.35, +-0.15 for catching the cheater), Sir Edwin (-0.25 paper delivery), Benjiro (-0.25 feed the dog).

### Controls
WASD move · Shift sprint · E / Space interact · F ability · 1-3 select slot · Q drop · Esc pause

---

## Getting Started

1. **Install prerequisites:** Install a **Godot .NET** build and the **.NET SDK** (verify in terminal with `dotnet --version`).
2. **Clone and open:** Clone the repository, open Godot, and select the project folder containing `project.godot`.
3. **Configure VS Code:** In Godot, open **Editor Settings**, search `dotnet`, go to **Dotnet > Editor**, and set **External Editor** to **Visual Studio Code**[cite: 3, 5].
4. **Build and run:** Click the **Build (hammer)** icon in the top-right corner of Godot so C# compiles with `0 Error(s)`, then press Play (main scene: `scenes/main.tscn`)[cite: 4, 5].

---

## Core OOP Architecture

- **`CampusEntity` (Abstract Base Class):** Defines shared spatial behaviors such as movement and position queries across map entities.
- **`Player` & `Guard` (Subclasses):** Inherit from `CampusEntity` to implement player movement/stealth and guard patrol/detection states.
- **`IViolation` (Interface):** Declares loophole/violation checks overridden by concrete violation types (e.g., uniform or vehicle violations).
- **`GameManager` & `ViolationManager`:** Coordinate game state, scoring, difficulty, and violation assignment.
- **`Item`, `Task`, & `ExitGate`:** Handle collectible items, campus objectives, and score/extraction checks.
