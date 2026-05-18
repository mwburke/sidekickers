# Sidekickers — Development Plan

Living document. Update at the end of every session. Source of truth for cross-session continuity.

**Last updated:** 2026-05-17
**Current focus:** Phase 1 (core systems) — about to start pause/save/timer bundle

---

## How to use this file

- **Claude:** Read this at the start of every session before doing anything else. Update the relevant sections at the end of each session (move items between Done / In Progress / Todo, add notes to "Decisions" when you make architectural choices, add to "Open Questions" when you hit ambiguity).
- **Mike:** Skim "Current State" and "Next Up" to know where things stand. Edit freely.

---

## Current State

**Working in-game:**
- Player controller (Ground / Air / Jumping state machine) with coyote time, variable jump height, air control
- Tilemap level (118 ground + 8 spike tiles) recreated from Godot TestScene
- Spikes auto-rotate based on adjacent ground (floor/ceiling/wall facing)
- Item placement system: click to place, R/right-click to rotate, escape to cancel, adjacency + distance validation
- Inventory UI with global placement counter
- Boost item (horizontal directional kick)
- Spring item
- Block item (placeable, lands on Ground layer for player ground-check)
- Kill plane + death event
- End area + completion event (event emitted but nothing listens yet)

**Known issues / rough edges:**
- Pause (Esc in PlayerController) zeroes velocity instead of freezing physics — needs proper Time.timeScale pause
- No level timer
- No save/load
- No menus (game launches straight into the single test level)
- No audio
- Item sprites still need polish pass
- No restart-after-death flow

---

## Plan — Phased

### Phase 1: Core systems (foundation)

- [ ] **Proper pause** — replace `PlayerController.TogglePause` with `Time.timeScale = 0` pause owned by a `GameManager` / `PauseController`. Pause menu UI overlay with Resume / Restart / Main Menu buttons.
- [ ] **Save system** — `SaveData` class with `Dictionary<string, LevelRecord>`, JSON to `Application.persistentDataPath/save.json`. `SaveManager` static API: `Load()`, `Save()`, `Reset()`, `SetBestTime(id, time)`. Auto-save on level complete + settings change.
- [ ] **Level timer** — `LevelTimer` MonoBehaviour. Starts on first horizontal input OR leaving StartArea. Stops on EndArea trigger. `MM:SS.fff` display top-center. Respects pause via `Time.deltaTime`.
- [ ] **GameManager** — singleton owning level lifecycle (Start / Playing / Paused / Dead / Complete states), wires timer + save + pause together.

### Phase 2: Content & progression

- [ ] **Star tiers** — add `threeStarTime`, `twoStarTime`, `oneStarTime` to `LevelData` SO. Compute stars on complete, write to save only if improved.
- [ ] **Level unlocking** — `LevelData.unlockRequirements: string[]` (IDs that must be complete). `LevelManager.IsUnlocked(id)`.
- [ ] **Main menu scene** — Play / Settings / Quit buttons.
- [ ] **Level select scene** — grid populated from `LevelDatabase` SO. Each button: name, best time, stars (★★☆), locked state.
- [ ] **Settings menu** — Master/SFX/Music volume sliders (AudioMixer), Fullscreen toggle, Resolution dropdown, Vsync toggle, Reset Save button (with confirm).

### Phase 3: Audio

- [ ] **AudioManager** — singleton, AudioSource pool (~8) + dedicated music source. Enum-based API: `AudioManager.PlaySfx(SfxId.Jump)`.
- [ ] **AudioMixer** — Master / SFX / Music groups, wired to settings sliders.
- [ ] **Source SFX pack** — Kenney.nl platformer + UI pack (CC0). Optionally jsfxr for custom retro generation.
- [ ] **Wire events** — PlayerJumped, PlayerLanded, PlayerBoosted, PlayerSpringed, PlayerDied, LevelCompleted, ItemPlaced, UIClick.
- [ ] **Music** — at least one looping track per scene type (menu / gameplay).

### Phase 4: Polish

- [ ] **Pixel Perfect Camera** — install package, configure with reference resolution + PPU 16.
- [ ] **TextMeshPro** — replace all `UnityEngine.UI.Text` with TMP. Pick pixel font (Press Start 2P from Google Fonts).
- [ ] **Item placement UX** — show valid-cell overlay when item selected, shake/flash on invalid click, cursor change per item.
- [ ] **Juice** — screen shake on death, hit-stop on spike contact, particle burst on item place, button press tweens.
- [ ] **Scene transitions** — CanvasGroup fade in/out between scenes.
- [ ] **Death / restart flow** — death overlay → Restart / Quit to Menu buttons → reload scene.
- [ ] **Sprite import audit** — all sprites: PPU 16, Point filter, no compression. Already partially done (`Sidekickers → Fix Sprite Imports`).

---

## Done

### Pre-existing port work (before this plan file existed)
- Godot → Unity port of player controller, items, event bus, placement system, inventory UI
- Physics tuning (acceleration, friction, ground check)
- Editor scripts: `SceneSetup`, `LevelSetup`, `WireSceneReferences`, `FixSpriteImports`
- Flag sprite procedural generation
- EventSystem + UI input fixes
- Boost strength + extra-velocity bypass
- Placed-block ground-layer assignment
- Spike tile correction (index 51 → 55) + per-cell auto-rotation
- Git repo initialized + pushed to `git@github.com:mwburke/sidekickers.git`
- `.claude/settings.json` with tool permissions

---

## Decisions

Record architectural choices here so we don't re-litigate them.

- **Coordinate conversion:** Godot pixel ÷ 16 = Unity world unit (PPU = 16). Godot cell (cx, cy) → Unity cell (cx, -cy - 1). Y-axis flipped because Godot Y is down, Unity Y is up.
- **External impulse system:** `PlayerController._extraVelocity` lives alongside `_velocity` and isn't clamped by `CalcHorizontalVelocity`'s max-speed clamp. Decays via air friction. Used by boost + spring so impulses feel punchy.
- **Placed solid items go on Ground layer** so the player's `OverlapCircle` ground check picks them up as standable surfaces.
- **Spike auto-rotation** is computed at level-setup time from adjacent ground tiles (not at runtime). Priority: below > above > left > right.
- **Event-driven communication:** `GameEventBus` static class with C# events. Used for player ↔ item ↔ UI communication, avoids tight coupling.

---

## Open Questions

Things to ask Mike when we hit them.

- *(none currently)*

---

## Session log

Append a short note per session. Keeps continuity tight.

### 2026-05-17
- Created this plan file
- Fixed spike sprite (was using tile 51 = ground tile; switched to tile 55 with per-cell rotation based on adjacent ground)
- Set up git repo + GitHub remote
- Configured `.claude/settings.json` with tool allowlist
- Next: start Phase 1 pause/save/timer/GameManager bundle
