# scenes/

## Naming
- Scenes are **snake_case** `.tscn`: `bunzel_1f.tscn`, `scene_transition.tscn`.
- Node names inside scenes are **PascalCase**: `SpawnPoints`, `FromStairs1F`.
- Scripts are **PascalCase** `.cs` in `scripts/<Folder>/`, namespace `OOPsiversity.<Folder>`.

## Sizes
- Viewport 320×180. Tiles 16×16. Characters and furniture 32×32 with a **12×6 foot hitbox** at the sprite's feet (sprite `offset = (0, -13)`).
- Everything that moves or can be walked behind goes under a `y_sort_enabled` node.

## Required Map Scene Tree
All 3 maps (`maps/outside_street.tscn`, `maps/bunzel_1f.tscn`, `maps/bunzel_2f.tscn`) **must** use this hierarchy. `MapController.cs` and the other scripts look nodes up by these names.

```
<MapRoot> (Node2D)                 MapController.cs  (MapDisplayName export)
├── TileLayers (Node2D)
│   ├── Floor  (TileMapLayer)      campus_tileset.tres
│   ├── Walls  (TileMapLayer)      campus_tileset.tres, Physics Layer 0 collision
│   └── Decor  (TileMapLayer)      campus_tileset.tres, no collision
├── YSort (Node2D, y_sort_enabled)
│   ├── Player   (player.tscn instance)   <- MapController.PlayerPath = "YSort/Player"
│   ├── Guards   (Node2D, y_sort)  guard.tscn instances (group "guards"), plus each roving guard's route (Node2D with Marker2D points, walked in order and looped) and break-exit Marker2Ds (a wall/door the guard walks into and vanishes at its BreakHour)
│   ├── Npcs     (Node2D, y_sort)  npc.tscn instances
│   └── Props    (Node2D, y_sort)  32×32 furniture with foot hitboxes; on the street also Portal1Turnstile/Portal2Turnstile (turnstile_gate.tscn)
├── Interactables (Node2D)         task_item (items), Bonus/ (task_item with a Bonus item: instant grade pull-up), Tasks/ (task_spot), BackpackSpots/ (backpack_spot), hint_paper, distraction
├── Transitions   (Node2D)         scene_transition.tscn instances (portals, stairs)
├── SpawnPoints   (Node2D)         Marker2D children; "Default" is required
├── Checkpoints   (Node2D)         optional: CheckpointArea (Area2D) route checkpoints, e.g. the Canteen on the street
├── Events (Node)                  SideEventManager.cs (2F also has ProctorEvent child)
└── Hud (hud.tscn instance)
```

### Spawn point names
A `SceneTransition`'s `TargetSpawnName` must match a Marker2D under `SpawnPoints/` in its target map.

| Map | Spawn points |
|---|---|
| outside_street | `Default`, `FromPortal1`, `FromPortal2`, `StartPortal1`, `StartPortal2` (street side of each gate, where scenarios start) |
| bunzel_1f | `Default`, `FromPortal1`, `FromPortal2`, `FromStairs2F` |
| bunzel_2f | `Default`, `FromStairs1F` |

### Map contents
- **outside_street**: safe street, Siomai ni Ki, Outdoor Canteen, Portals 1 & 2 (Portal guards).
- **bunzel_1f**: Lobby, Lockers, Library, Org Booth, Lost & Found, Stairs.
- **bunzel_2f**: Classrooms (LB286), DCISM Faculty, Stairs.

## Other scenes
| Scene | Root | Script |
|---|---|---|
| `main.tscn` | Node | none (instances title_screen; set as main scene) |
| `entities/player.tscn` | CharacterBody2D | Player.cs (+ NoiseEmitter, InventorySystem, Abilities/*) |
| `entities/guard.tscn` | CharacterBody2D | Guard.cs (+ VisionCone with SightRay) |
| `entities/decoy.tscn` | Node2D | **none yet** (spawned by DecoyAbility) |
| `entities/npc.tscn` | Area2D | FavorNpc.cs |
| `interactables/scene_transition.tscn` | Area2D | SceneTransition.cs |
| `interactables/task_item.tscn` | Area2D | ItemPickup.cs (item pickups; cure items like black socks only appear when they fix the violation) |
| `interactables/task_spot.tscn` | Area2D | TaskSpot.cs (a scenario task spot; set TaskId to an id from ScenarioLibrary.cs, shows only in runs with that task) |
| `interactables/exit_gate.tscn` | Area2D | ExitGate.cs (inherits SceneTransition; street side of Portal 1/2, set Portal) |
| `interactables/backpack_spot.tscn` | Area2D | BackpackSpot.cs (hiding spot: "E: Search <SpotName>"; 2 random spots per run hold the backpack; tick CanHoldCure on lockers/cabinets that may hide the violation's cure in some runs. Put them under Interactables/BackpackSpots) |
| `interactables/turnstile_gate.tscn` | Area2D | TurnstileGate.cs (4-lane ID turnstile at Portal 1/2: E taps the ID and opens the nearest lane; the Barrier blocks the player, guards pass. Scale the Sprite2D to resize, the barrier follows) |
| `interactables/backpack_pickup.tscn` | Area2D | unused (replaced by backpack_spot.tscn) |
| `interactables/hint_paper.tscn` | Area2D | HintPaper.cs |
| `interactables/distraction.tscn` | Area2D | Distraction.cs |
| `ui/*.tscn` | Control / CanvasLayer | TitleScreen, RunSetupMenu, HudController, DialogueBox, ReportCard (pause_menu & game_over have none yet) |

Interactable scenes are Area2D roots on layer 5 (`interactables`) so the Player's `InteractArea` can find them and cast them to `IInteractable`.
