# OOPsiversity: Project Overview

An 8-bit top-down campus stealth game made for our university Object-Oriented Programming course. You play a student with a uniform violation who has to finish tasks, avoid the guards and get out before time runs out.

Download page: <https://oopsiversity.dcism.org>

## Tech stack

| Layer | What we use |
| :--- | :--- |
| Engine | Godot 4.7 (.NET build, SDK 4.7.2) |
| Language | C# on .NET 8 |
| Data | Godot Resources (`.tres`) for items, tasks, scenarios, themes and the tileset |
| Art | 16×16 tiles and 32×32 sprites, 320×180 viewport, Nearest filter |
| Audio | `.wav` sound effects |
| Website | One static HTML file with plain CSS and JavaScript, no framework or build step |
| Hosting | The school's DCISM server |

## Architecture

The repo root is the Godot project root. Namespaces mirror folders (`scripts/UI` is `OOPsiversity.UI`).

```text
scripts/
├── Autoload/    global managers
├── Core/        CampusEntity, IInteractable, shared enums
├── Entities/    Player, Guard, vision, noise, abilities
├── Violations/  violation types and scenario routes
├── Inventory/   items, tasks, backpack spots
├── World/       maps, doors, gates, indicators, crowds
├── Events/      NPCs and side events
└── UI/          menus, HUD, dialogue, report card
```

### Autoloads

| Autoload | Responsibility |
| :--- | :--- |
| `GameManager` | Run state, timer, grade and all map changes |
| `ViolationManager` | Rolls the run's violation and tracks whether it is cured |
| `SaveManager` | High scores |
| `SoundManager` | Sound effects |

### OOP pillars

| Pillar | Where it is used |
| :--- | :--- |
| Abstraction | `CampusEntity` is an abstract body that declares `Move(delta)` |
| Inheritance | `Player` and `Guard` extend `CampusEntity` |
| Polymorphism | `IViolation`, `IInteractable` and `ICharacterAbility`, each with its own implementations |
| Encapsulation | Manager state is private, read through properties, changed through methods, announced through signals |

### Game flow

Title screen → run setup (difficulty, character, ability, time limit) → violation roulette and mission briefing → campus street, Bunzel 1F and 2F → report card if you escape, pink slip if you are caught.

## What is done

- Movement, sprint stamina, animations and camera
- Two characters (Mochi, Dango) with violation outfits
- Four abilities: Invisibility, Time Freeze, Speed Boost, Decoy
- Guards with patrols, vision cones, noise detection, chasing, schedules and difficulty scaling
- Violations across Easy, Medium and Hard, with cure items and loopholes
- Violation roulette, mission briefing and scenario routes
- Tasks, inventory, backpack spots and item throwing
- Turnstile gates, borrowed ID, doors, portals and the exit gate
- Siomai ni Ki dialogue
- Timer, grading, report card and game over screen
- Title screen, options, pause menu and pixel HUD
- Sound effects and decorative student crowds
- Windows, macOS and Linux builds, and the download website

### Not done yet

- Side events: `SideEventManager` and Meebo's proctor event are still stubs
- NPC favors that reward grade pull-ups
- Environmental distractions (`Distraction.cs`) and hint papers (`HintPaper.cs`)
- Background music

## Team contributions

Based on the Git history as of December 10, 2026.

| Member | Main areas | Commits |
| :--- | :--- | :---: |
| **Josh Kenzho Suarez** | Player movement and abilities, violations and scenarios, game loop, inventory and throwing, gates and guard schedules, maps, item art, title screen, sound effects | 27 |
| **Alicia Kate Bactasa** | Project setup and scaffold, tile and character assets, map design, menu and HUD redesign, report card and pink slip screens, student crowds, README, website and deployment | 15 |
| **June Jayson Culanag** | Game state and timer in `GameManager`, high score saving, inventory, items and pickups, UI art, font and first UI scenes | 6 |
| **Margarette Christel Balbuena** | Guard patrol and alert states, vision cones, noise detection and catching | 3 |

Commit counts exclude merge commits and do not measure effort or size.

### Planned work split

| Role | Area |
| :--- | :--- |
| Member 1 | Player, abilities and violations |
| Member 2 | Guards and stealth |
| Member 3 | Game state, inventory, events and UI |
| Member 4 | Maps and scene flow |

Actual work crossed these lines. The header at the top of each `.cs` file notes when someone else wrote or rewrote it.

## Deployment

Godot 4 cannot export C# projects to the web, so players download a desktop build.

1. In Godot, export the **macOS**, **Windows Desktop** and **Linux** presets into `build/`.
2. Zip the Windows and Linux outputs, each with its `data_…` folder. The macOS export is already a zip.

   ```bash
   (cd build/win && zip -r ../Oopsiversity-win.zip .)
   (cd build/linux && zip -r ../Oopsiversity-linux.zip .)
   ```

3. Upload the builds and the website with `rsync` over SSH:

   ```bash
   rsync -avz -e "ssh -p<PORT>" build/mac/Oopsiversity-mac.zip build/Oopsiversity-win.zip build/Oopsiversity-linux.zip \
     <USER>@<HOST>:~/oopsiversity.dcism.org/downloads/
   rsync -avz -e "ssh -p<PORT>" site/ <USER>@<HOST>:~/oopsiversity.dcism.org/
   ```

`build/` is not committed to Git.

## Tools used

| Tool | Used for |
| :--- | :--- |
| Godot editor | Scenes, maps, tilesets and exports |
| .NET SDK | Compiling C# (`dotnet build`) |
| Git and GitHub | Version control, feature branches and pull requests |
| Claude Code | AI coding assistant |
| Python | Generating the student sprites (`art_sources/make_students.py`) |
| rsync and SSH | Uploading to the school server |
| Kenney and OpenGameArt | Third-party sprites and audio |
