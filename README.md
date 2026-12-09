<div align="center">

<img src="docs/img/banner.png" alt="OOPsiversity: sneak, dodge, graduate" width="100%">

# 🎓 OOPsiversity

**An 8-bit campus stealth game. Sneak past the guards, finish your tasks, and don't get the pink slip.**

[![Godot](https://img.shields.io/badge/Godot-4.7_.NET-478CBF?style=for-the-badge&logo=godotengine&logoColor=white)](https://godotengine.org/)
[![C#](https://img.shields.io/badge/C%23-.NET_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Pixel Art](https://img.shields.io/badge/Style-8--bit_pixel_art-ff9d57?style=for-the-badge)](#-the-look)
[![Platforms](https://img.shields.io/badge/Platforms-Windows_·_macOS_·_Linux-2b2140?style=for-the-badge)](#-download)

[**⬇️ Download**](https://oopsiversity.dcism.org) · [**🎮 How to play**](#-how-to-play) · [**🧱 Architecture**](#-core-oop-architecture) · [**👥 Team**](#-team)

</div>

---

## 📖 About

You are a student with a **uniform violation**: the wrong socks, neon hair, or no school ID. Sneak onto campus, read scattered hints to find entry loopholes, evade stationary and roving guards, complete your tasks, cure your violation if you can, and extract through a portal **before the timer runs out**.

Every run rolls a different violation and mission, so every run plays differently. Get caught and you are handed a pink slip. Finish and you get a report card.

> Built for our university **Object-Oriented Programming** course. The game is also a showcase of the four OOP pillars (see [Core OOP Architecture](#-core-oop-architecture)).

## ⬇️ Download

Godot 4 cannot export C# projects to the web, so the game is a desktop download rather than a browser game.

| Platform | How to run |
| :--- | :--- |
| 🪟 **Windows** | Unzip, then run `Oopsiversity.exe`. If SmartScreen warns, choose *More info → Run anyway*. |
| 🍎 **macOS** | Unzip, then right-click the app and choose *Open* (the build is not signed). |
| 🐧 **Linux** | Unzip, then `chmod +x Oopsiversity.x86_64 && ./Oopsiversity.x86_64`. |

**Get the builds at [oopsiversity.dcism.org](https://oopsiversity.dcism.org).** Keep the executable and its `data_…` folder together.

## 🎮 How to play

1. **Choose your setup:** difficulty, character (Mochi or Dango), one of four abilities, and a time limit.
2. **Read the mission briefing:** your violation, your route and your task list.
3. **Sneak and complete tasks.** Guards have vision cones and hear noise. Hide, time your moves, and use your ability.
4. **Cure your violation** when you can (for example by finding black socks), then **leave through your exit portal.**
5. Get caught or run out of time and you see the **pink slip.** Make it out and you get your **report card** (1.0 is best, 5.0 is fail).

### Violations by difficulty

| Difficulty | Violations | What changes |
| :---: | :--- | :--- |
| 🟢 **Easy** | Wrong socks · slippers · short skirt · wrong shoes | Relaxed guards |
| 🟠 **Medium** | PE shirt · org shirt · wrong bottoms · alterations | Faster guards with a wider view |
| 🔴 **Hard** | Dyed hair · no school ID | Fastest guards; no ID means caught on sight |

### Abilities

| Ability | Effect |
| :--- | :--- |
| 👻 **Invisibility Cloak** | Guards cannot see you for 7 seconds |
| ⏱️ **Time Freeze** | Freezes the guards for 7 seconds |
| ⚡ **Speed Boost** | Run faster for 5 seconds |
| 🦆 **Decoy** | Drops a decoy that draws guards away |

### Controls

| Key | Action |
| :---: | :--- |
| `W` `A` `S` `D` | Move |
| `Shift` | Sprint (uses stamina) |
| `E` / `Space` | Interact, tap your ID, pick up |
| `F` | Use your ability |
| `1` – `6` | Select an inventory slot |
| `Q` | Drop the selected item |
| Hold `E` | Throw the selected item to make noise |
| `Esc` | Pause (resume, options, quit to title) |

### Characters & NPCs

- **Playable:** Mochi or Dango. The choice only changes the look. The ability is picked separately.
- **Quest NPCs:** Siomai ni Ki (vendor), Meebo (10 s Emergency Proctor), Sir Edwin (paper delivery) and Benjiro (feed the dog).
- **Campus life:** the campus and Bunzel building are filled with decorative idle students who stand around in groups. They are scenery only and never affect stealth, tasks or violations.

<div align="center">
<img src="docs/img/cast.png" alt="Mochi, Dango, the guard and twelve campus students" width="720">
<br><sub>Mochi, Dango, a guard, and the campus crowd</sub>
</div>

## 🎨 The look

- **320×180 pixel viewport**, scaled up with the Nearest filter for crisp pixels
- **16×16 tiles** and **32×32 characters** with a small foot hitbox
- Pixel HUD with a mission panel, timer plaque, hotbar and ability slot
- Menus drawn with 9-patch pixel boxes in an orange and cream palette
- A mission briefing styled as a to-do notepad, and a pink violation slip when you get caught

<div align="center">
<img src="docs/img/pink_slip.png" alt="The pink violation slip" width="200">
</div>

## 🧱 Core OOP Architecture

| Pillar | Where it shows up |
| :--- | :--- |
| **Abstraction** | `CampusEntity` is an abstract `CharacterBody2D`. Its `_PhysicsProcess` is the only caller of the abstract `Move(delta)`. |
| **Inheritance** | `Player` and `Guard` both extend `CampusEntity`. |
| **Polymorphism** | `IViolation` (each violation implements its own `CheckEntryLoophole`), `IInteractable` (doors, gates, items, NPCs) and `ICharacterAbility` (one class per ability). |
| **Encapsulation** | Autoload state lives in private fields exposed as read-only properties. Other systems change it only through methods (`ApplyPullUp`, `ReportCaught`, `CureViolation`, …) and listen via Godot signals. |

- **Autoloads:** `GameManager` (run state, timer, grade, scene changes), `ViolationManager` (rolls the run's violation) and `SaveManager` (high scores).
- **Grades** run from 1.0 (best) to 5.0 (fail). "Pull-ups" *lower* the grade.
- **Shared enums** live only in `Core/GameEnums.cs`.

## 🗂️ Project structure

The repo root is the Godot project root (`res://`).

```text
Oopsiversity/
├── project.godot       # 320x180 viewport, Nearest filter, autoloads, input map, physics layers
├── art_sources/        # Working art files and generator scripts (Godot ignores this folder)
├── assets/             # Sprites, tiles, UI art, fonts
├── docs/img/           # README images
├── resources/          # .tres data: items, tasks, tileset, themes
├── scenes/             # main, maps/, entities/, interactables/, ui/
├── scripts/            # C# source, namespace OOPsiversity.<Folder>
│   ├── Autoload/       # GameManager, ViolationManager, SaveManager
│   ├── Core/           # CampusEntity, IInteractable, GameEnums
│   ├── Entities/       # Player, Guard, VisionCone, NoiseEmitter, Abilities/
│   ├── Violations/     # IViolation, Uniform/Id/Appearance violations, ScenarioLibrary
│   ├── Inventory/      # InventorySystem, Item, Task
│   ├── World/          # MapController, SceneTransition, ExitGate, TurnstileGate, StudentCrowd
│   ├── Events/         # SideEventManager, ProctorEvent, FavorNpc
│   └── UI/             # HudController, PauseMenu, TitleScreen, RunSetupMenu, ReportCard, GameOver
└── site/               # The download page deployed at oopsiversity.dcism.org
```

Every `.cs` file starts with a header block (owner, OOP pillar, purpose, TODO checklist, handoffs).

## 🛠️ Run it from source

1. Install a **Godot .NET** build (`4.7.2`) and the **.NET SDK** (check with `dotnet --version`).
2. Clone the repository and open the folder containing `project.godot` in Godot.
3. Wait for the first import to finish, then click the **Build (hammer)** icon until it reports `0 Error(s)`.
4. Press **Play**. The main scene is `scenes/main.tscn`.

You can also check that the C# compiles from a terminal with `dotnet build`. This does not run the game.

## 📦 Export & deploy

1. In Godot, install the export templates (*Editor → Manage Export Templates*) and enable **Import ETC2 ASTC** under *Project Settings → Rendering → Textures → VRAM Compression*.
2. Add **macOS**, **Windows Desktop** and **Linux** presets under *Project → Export* and click **Export Project** for each, with *Export With Debug* off.
3. Zip each build and upload the zips to the server's `downloads/` folder:

   ```bash
   rsync -avz -e "ssh -p<PORT>" build/mac/Oopsiversity-mac.zip build/Oopsiversity-win.zip build/Oopsiversity-linux.zip \
     <USER>@<HOST>:~/oopsiversity.dcism.org/downloads/
   rsync -avz -e "ssh -p<PORT>" site/ <USER>@<HOST>:~/oopsiversity.dcism.org/
   ```

Web export is not available for Godot 4 C# projects, which is why the site hosts downloads.

## 👥 Team

- **Alicia Kate Bactasa**
- **Josh Kenzho Suarez**
- **Margarette Christel Balbuena**
- **June Jayson Culanag**

### Ownership map

Work is split by area. Search for `TODO: [Member N]` in the code to find yours.

| Member | Area | Files |
| :--- | :--- | :--- |
| **Member 1** | Player, abilities and violations (Abstraction, Inheritance, Polymorphism) | `Core/CampusEntity.cs`, `Core/IInteractable.cs`, `Entities/Player.cs`, `Entities/Abilities/*`, `Violations/*` |
| **Member 2** | Guards and stealth | `Entities/Guard.cs`, `Entities/VisionCone.cs`, `Entities/NoiseEmitter.cs`, `World/Distraction.cs`, `World/HintPaper.cs` |
| **Member 3** | Game state, inventory, events and UI (Encapsulation) | `Autoload/*`, `Inventory/*`, `World/ExitGate.cs`, `Events/*`, `UI/*` |
| **Member 4** | Maps and scene flow | `World/MapController.cs`, `World/SceneTransition.cs`, `scenes/maps/*` |
| **Shared** | Enums | `Core/GameEnums.cs` (announce changes before editing) |

## 🙏 Credits

- Engine: [Godot](https://godotengine.org/)
- Sprites and audio from [Kenney](https://kenney.nl/) and [OpenGameArt](https://opengameart.org/), plus original pixel art by the team
- Font: Minecraftia
- README badges by [Shields.io](https://shields.io/)

<div align="center">
<sub>Made with ☕ and a lot of pull-ups.</sub>
</div>
