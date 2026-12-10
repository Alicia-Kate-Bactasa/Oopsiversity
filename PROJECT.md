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

### Game flow

Title screen → run setup (difficulty, character, ability, time limit) → violation roulette and mission briefing → campus street, Bunzel 1F and 2F → report card if you escape, pink slip if you are caught.

## How we used OOP

Code blocks below are taken from `scripts/`, trimmed to the relevant lines.

| Pillar | Short meaning | Main example |
| :--- | :--- | :--- |
| Abstraction | Say *what* something does, hide *how* | `CampusEntity`, `IInteractable` |
| Encapsulation | Keep data private and control how it changes | `GameManager` |
| Inheritance | Reuse and extend a parent class | `Player`, `Guard`, `ExitGate` |
| Polymorphism | One call, different behavior depending on the object | abilities, interactables, violations |

### Class map

```text
CharacterBody2D (Godot)
└── CampusEntity (abstract)
    ├── Player
    └── Guard

Area2D (Godot)
├── SceneTransition : IInteractable
│   └── ExitGate
└── Door, TaskSpot, ItemPickup, BackpackSpot, TurnstileGate,
    FavorNpc, HintPaper, Distraction : IInteractable

ICharacterAbility ← InvisibilityAbility, TimeFreezeAbility, SpeedBoostAbility, DecoyAbility
IViolation        ← UniformViolation, AppearanceViolation, IdViolation
```

### 1. Abstraction

**Concept.** Abstraction means exposing only what other code needs to know and leaving the details to whoever implements it.

**Abstract class.** The player and the guards both move around campus, but in completely different ways: one reads the keyboard, the other patrols and chases. `CampusEntity` captures the shared idea ("a body that moves") without deciding how.

```csharp
// scripts/Core/CampusEntity.cs
public abstract partial class CampusEntity : CharacterBody2D
{
    public override void _PhysicsProcess(double delta)
    {
        // The only place Move() is called, so subclasses stay simple.
        Move(delta);
    }

    /// <summary>Subclasses compute Velocity and call MoveAndSlide().</summary>
    public abstract void Move(double delta);
}
```

**How it works.**

- `abstract class` means you can never create a plain `CampusEntity`. It only exists to be extended.
- `abstract void Move` has no body, so the compiler forces every subclass to write one.
- The base class decides *when* to move (every physics frame). The subclass decides *how*. This is the Template Method pattern.

**Interface.** `IInteractable` describes anything the player can use with **E**.

```csharp
// scripts/Core/IInteractable.cs
public interface IInteractable
{
    string GetPrompt();               // text shown on the HUD
    bool CanInteract(Player player);  // is it usable right now?
    void Interact(Player player);     // do the thing
}
```

The player does not need to know whether it is standing next to a door, a vendor or a backpack. These three members are all it ever sees.

**Hiding calculations.** `GuardWatch` answers "is this guard watching me?" in one method, so the violation classes do not repeat the vector math.

```csharp
// scripts/Violations/GuardWatch.cs
public static bool IsNotWatching(Guard guard, float watchRange = DefaultWatchRange)
{
    var player = FindPlayer(guard);
    if (player == null || guard.State == AlertState.Chasing)
        return false;

    return IsNeutralized(guard, player) || IsFacingAway(guard, player) || IsAway(guard, player, watchRange);
}
```

### 2. Encapsulation

**Concept.** An object owns its data. Others can look at it, but can only change it through methods that enforce the rules.

**Private fields, read-only properties.**

```csharp
// scripts/Autoload/GameManager.cs
private float _totalScore = FailingGrade;
private bool _isRunActive;
private readonly List<(string Reason, float Amount)> _pullUpLog = new();

public float TotalScore => _totalScore;                                   // get only
public bool IsRunActive => _isRunActive;
public IReadOnlyList<(string Reason, float Amount)> PullUpLog => _pullUpLog; // cannot Add or Remove
```

**One controlled way to change the grade.**

```csharp
// scripts/Autoload/GameManager.cs
public void ApplyPullUp(float amount, string reason)
{
    if (amount <= 0 || !_isRunActive)
        return;                                      // reject bad or late changes

    _totalScore -= amount;                           // lower is better (1.0 is best)
    _totalScore = Mathf.Max(_totalScore, BestGrade); // never better than 1.0

    _pullUpLog.Add((reason, amount));                // always recorded for the report card

    EmitSignal(SignalName.GradeChanged, _totalScore);
}
```

Because `_totalScore` is private, no other script can write `TotalScore = 1.0f`. Every pull-up is validated, clamped, logged and announced.

**Signals instead of reaching in.** Objects announce changes and others subscribe. The sender does not know who is listening.

```csharp
// scripts/Autoload/ViolationManager.cs (sender)
[Signal] public delegate void ViolationCuredEventHandler();

private bool MarkCured()
{
    if (_isCured)
        return false;      // can only be cured once

    _isCured = true;
    EmitSignal(SignalName.ViolationCured);
    return true;
}

// scripts/Entities/Player.cs (listener)
violations.ViolationCured += OnViolationCured;
private void OnViolationCured() => SetLook(_normalFrames);
```

### 3. Inheritance

**Concept.** A child class gets everything its parent has, then adds or changes what it needs.

**`Player` and `Guard` inherit `CampusEntity`.** Both get `MoveSpeed`, `Facing`, `GetLocation()` and the `PlayDirectional()` animation helper without writing them twice.

```csharp
// scripts/Core/CampusEntity.cs (parent)
[Export] public float MoveSpeed { get; set; } = 60f;
public Vector2 Facing { get; protected set; } = Vector2.Down;  // only subclasses can set it
protected void PlayDirectional(string action) { /* picks walk_up, walk_side, ... */ }

// scripts/Entities/Player.cs (child)
public partial class Player : CampusEntity
{
    public override void Move(double delta)
    {
        Vector2 direction = ReadMoveDirection();       // keyboard
        if (direction != Vector2.Zero)
            Facing = direction.Normalized();
        // ...sprint and stamina...
        Velocity = direction * MoveSpeed * multiplier;
        MoveAndSlide();
        PlayDirectional(moving ? "walk" : "idle");     // inherited helper
    }
}

// scripts/Entities/Guard.cs (child)
public partial class Guard : CampusEntity
{
    public override void Move(double delta)
    {
        if (IsFrozen) { Velocity = Vector2.Zero; return; }   // Time Freeze
        // ...then chase, investigate, take a break or patrol
    }
}
```

**`ExitGate` inherits `SceneTransition`.** An exit gate *is a* map portal that can also end the run. It overrides only what differs and calls `base` for the rest.

```csharp
// scripts/World/SceneTransition.cs (parent)
public virtual string GetPrompt() => PromptText;
public virtual bool CanInteract(Player player) => RequiresInteract;
public virtual void Interact(Player player) => Travel();
protected void Travel() { /* sound + GameManager.ChangeMap(...) */ }

// scripts/World/ExitGate.cs (child)
public partial class ExitGate : SceneTransition
{
    public override string GetPrompt() =>
        CanFinishHere ? $"E: Escape through Portal {(int)Portal}" : base.GetPrompt();

    public override bool CanInteract(Player player) =>
        CanFinishHere || (HasDestination && base.CanInteract(player));

    public override void Interact(Player player)
    {
        if (!CanFinishHere)
        {
            Travel();            // behave like a normal portal
            return;
        }

        float finalGrade = GameManager.CompleteRun();
        EmitSignal(SignalName.Extracted, finalGrade);
    }
}
```

`virtual` lets the child replace a method, `override` does the replacing, and `protected` shares `Travel()` with children while hiding it from everyone else.

### 4. Polymorphism

**Concept.** The caller makes the same call every time, and the actual object decides what happens.

#### Interactables: one key, many results

```csharp
// scripts/Entities/Player.cs
private void OnInteractAreaEntered(Area2D area)
{
    if (area is IInteractable interactable && !_nearby.Contains(interactable))
        _nearby.Add(interactable);
}

private bool TryInteract()
{
    if (_nearestInteractable == null || !_nearestInteractable.CanInteract(this))
        return false;
    _nearestInteractable.Interact(this);   // door? vendor? backpack? the object knows
    return true;
}
```

| Object | What `Interact` does |
| :--- | :--- |
| `Door` | Moves the player to another spot in the same map |
| `SceneTransition` | Loads another map |
| `ExitGate` | Finishes the run, or travels like a portal |
| `TaskSpot` | Completes a task |
| `TurnstileGate` | Checks for an ID and opens the barrier |

A new interactable only has to implement the interface. `Player.cs` does not change.

#### Abilities: the player does not know which one it has

```csharp
// scripts/Entities/Player.cs
private ICharacterAbility _ability;

if (@event.IsActionPressed("use_ability") && _ability != null && _ability.CanActivate(this))
    _ability.Activate(this);
```

```csharp
// SpeedBoostAbility.Activate
_owner.SetSpeedMultiplier(SpeedMultiplier);   // run 1.8x faster for 5 seconds

// InvisibilityAbility.Activate
SetInvisible(true);                           // vision cones ignore you for 7 seconds
```

The ability is chosen once, when the map loads. After that there is no `if` or `switch` on the ability type.

#### Violations: each one brings its own rules

All three classes implement `IViolation`, but answer differently.

| Member | `UniformViolation` | `AppearanceViolation` | `IdViolation` |
| :--- | :--- | :--- | :--- |
| `DetectionMultiplier` | 1.0 | 1.35 (seen from farther) | 1.0 |
| `IsInstantFailOnSight` | No | No | Yes, until you hold an ID |
| `CanTapGate` | Yes | Yes | Only with an ID |

```csharp
// AppearanceViolation: a constant
public float DetectionMultiplier => 1.35f;

// IdViolation: depends on what you are holding
public bool CanTapGate => HasRecoveredId;
```

The rest of the game just asks the active violation:

```csharp
// scripts/Entities/VisionCone.cs
float multiplier = violation?.DetectionMultiplier ?? 1f;

// scripts/Entities/Guard.cs
if (_violationManager?.ActiveViolation?.IsInstantFailOnSight == true)
    ReportCaughtOnce("Spotted without ID");

// scripts/World/TurnstileGate.cs
if (violation != null && !violation.CanTapGate)
{
    // "No ID, no entry."
}
```

Each violation also implements its own `CheckEntryLoophole(Guard)`, the rule for slipping past a guard. For example, `AppearanceViolation` stretches the watch range:

```csharp
public bool CheckEntryLoophole(Guard currentGuard)
{
    return GuardWatch.IsNotWatching(currentGuard, GuardWatch.DefaultWatchRange * DetectionMultiplier);
}
```

This method is written for all three classes but the game does not call it yet.

### Composition

Besides the four pillars, we build objects out of smaller parts:

- `Player` *has an* `ICharacterAbility`, so abilities can be swapped without making a subclass per ability.
- `Guard` *has a* `VisionCone`, which reports what it sees through the `PlayerSpotted` and `PlayerLost` signals.
- `Scenario` *has a* factory, `Func<IViolation> CreateViolation`, so every run gets a fresh violation with no leftover state.

```csharp
// scripts/Autoload/ViolationManager.cs
_activeViolation = _activeScenario.CreateViolation(); // fresh instance, so no run state leaks between runs
```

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
