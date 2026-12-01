# assets/

Raw imported media only (PNG, OGG/WAV, TTF). Godot data files (`.tres`) go in `resources/`, scenes go in `scenes/`.
Working files (`.resprite`, `.aseprite`, `.psd`) go in `art_sources/`, never here.

## Naming
- **snake_case** for every file and folder: `june.png`, `portal_guard.png`, `footstep_walk.ogg`.
- Spritesheets: `<name>.png` with all animations in one sheet; add `_<variant>` for alternates (`roving_guard_alert.png`).
- C# scripts are **PascalCase** and live in `scripts/`, never here.

## Grid & export rules
| What | Size | Notes |
|---|---|---|
| Viewport | 320×180 | Stretch mode `viewport`, window 1280×720 (4×). |
| Floor / wall tiles | 16×16 | `assets/tilesets/`. Walls get a Physics Layer 0 collision in `campus_tileset.tres`. |
| Characters, guards, NPCs | 32×32 per frame | Feet at the bottom-centre of the frame. Collision is a compact **12×6 foot hitbox**, not the whole sprite. |
| Furniture / props | 32×32 (or multiples) | Foot-level hitbox only along the bottom edge so characters can walk "behind" them (Y-sort). |
| UI | Fit inside 320×180 | Icons 16×16; HUD frames drawn at 1× pixel scale. |

- Export PNGs at **1× scale**. No upscaling, no anti-aliasing.
- Texture filter is **Nearest** project-wide (`rendering/textures/canvas_textures/default_texture_filter=0`). Don't override per sprite.
- Audio: `.ogg` for BGM (loop enabled on import), `.wav` for short SFX.

## Folders
```
assets/
├── audio/bgm/            # Looping music
├── audio/sfx/            # footstep_walk, footstep_sprint, guard_alert, car_alarm, paper_rustle
├── fonts/                # Retro 8-bit pixel fonts
├── sprites/characters/   # june.png, lily.png, kensu.png, ishie.png
├── sprites/guards/       # portal_guard.png, roving_guard.png, alert_icons.png
├── sprites/npcs/         # siomai_vendor.png, meebo.png, sir_edwin.png, benjiro.png
├── sprites/items/        # Task items, bonus collectibles, hidden backpack, throwables
├── tilesets/             # 16×16 floor/wall sheets and 32×32 furniture/prop sheets
└── ui/                   # HUD frames, stamina bar, suspicion eye, icons
```

## Legacy folders
`assets/tiles/` and `assets/characters/` hold assets added before this layout existed. Move them into the folders above **with the Godot FileSystem dock** (drag and drop), not Finder, so Godot updates every scene that references them.
