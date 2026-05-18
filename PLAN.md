# Sidekickers — Development Plan

Living document. Update at the end of every session. Source of truth for cross-session continuity.

**Last updated:** 2026-05-17
**Current focus:** Phase 1 — starting with 1.1 LevelData + 1.2 TextMeshPro + 1.3 GameManager bundle (foundation before anything else)
**Next chunk:** 1.1 → 1.2 → 1.3 (small, self-contained, unblocks the rest of Phase 1)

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

Ordering reflects actual build dependencies — each step assumes the previous step exists.

### Phase 1: Core loop (foundation)

The goal of this phase is a complete single-level loop: start → play → die-or-finish → restart, with timing and persistence. After Phase 1, the game is "real" — just missing menus, audio, and polish.

- [ ] **1.1 LevelData ScriptableObject** — minimal: `string id`, `string displayName`, `string sceneName`, `float threeStarTime`, `float twoStarTime`, `float oneStarTime`, `string[] unlockRequirements`. Create asset for the existing test level. Used by everything downstream.
- [ ] **1.2 TextMeshPro install + setup** — import TMP Essentials. Place a `Press Start 2P` font in `Assets/Fonts/`. Migrate existing `UnityEngine.UI.Text` (placement counter) to TMP. Do this now to avoid migration cost later.
- [ ] **1.3 GameManager singleton + state machine** — states: `Intro / Playing / Paused / Dead / Complete`. DontDestroyOnLoad. Owns current `LevelData`. Fires events: `LevelStarted`, `LevelPaused`, `LevelResumed`, `LevelEnded(result)`. Subscribes to `PlayerDied` + `LevelCompleted` from event bus.
- [ ] **1.4 Death + restart flow** — death overlay UI (full-screen dim + "You died" + Restart / Menu buttons). Reload current scene on restart. Wire to `GameManager.Dead` state.
- [ ] **1.5 Level complete overlay** — overlay shown on `Complete` state. Shows finish time + star count (placeholder until 1.7). Buttons: Restart / Next (disabled until level select exists) / Menu.
- [ ] **1.6 Pause menu** — `Time.timeScale = 0` driven. ESC opens overlay with Resume / Restart / Settings (disabled) / Menu (disabled). Remove the pause code currently in `PlayerController`. Verify physics + animations + timer all halt cleanly.
- [ ] **1.7 Level timer** — `LevelTimer` component owned by GameManager. Starts on `LevelStarted` event (fires on first horizontal input OR exit of StartArea). Stops on `LevelEnded`. `MM:SS.fff` TMP display top-center. Respects pause via `Time.deltaTime`.
- [ ] **1.8 Save system** — `SaveData { Dictionary<string, LevelRecord> }`, `LevelRecord { float bestTime, int stars, bool completed }`. JSON via `JsonUtility` (note: needs a wrapper since `JsonUtility` doesn't serialize dictionaries directly — use `[Serializable] List<KVPair>`). Path: `Application.persistentDataPath/save.json`. Static `SaveManager` API. Auto-save on `LevelEnded`. Editor `Sidekickers → Reset Save` menu item for debugging.
- [ ] **1.9 Star computation** — on `LevelEnded(Complete)`, compute stars from time vs thresholds. Update save only if improved. Wire result into the complete overlay (1.5).

### Phase 2: Menus & progression

Needs Phase 1 done. This is where the game gets a proper front end.

- [ ] **2.1 MainMenu scene** — Play / Settings / Quit buttons. Auto-loaded on game start (change build settings scene order).
- [ ] **2.2 LevelDatabase ScriptableObject** — list of `LevelData`. Single source of truth for which levels exist + their order.
- [ ] **2.3 LevelSelect scene** — grid populated from `LevelDatabase`. Each button shows name, best time, ★★☆, locked icon. Clicking loads the level scene.
- [ ] **2.4 Level unlocking** — `LevelManager.IsUnlocked(id)` checks save against `LevelData.unlockRequirements`. Level select greys out locked entries.
- [ ] **2.5 Settings menu** — Master / SFX / Music volume sliders (placeholder until audio exists, but wire to PlayerPrefs now). Fullscreen toggle, Resolution dropdown, Vsync toggle, Reset Save button (with confirm). Accessible from MainMenu and pause menu.
- [ ] **2.6 Scene flow** — Main → LevelSelect → Level → (Complete overlay → Next button → next level OR back to LevelSelect).

### Phase 3: Audio

- [ ] **3.1 AudioMixer asset** — Master / SFX / Music groups with exposed volume params. Wire to Settings sliders.
- [ ] **3.2 AudioManager singleton** — AudioSource pool (~8) + dedicated music source. Enum-based API: `AudioManager.PlaySfx(SfxId.Jump)`. DontDestroyOnLoad.
- [ ] **3.3 Source SFX** — Kenney.nl platformer + UI packs (CC0). Place in `Assets/Audio/SFX/`. Catalog in an `AudioCatalog` ScriptableObject mapping `SfxId` enum → AudioClip.
- [ ] **3.4 Wire SFX to events** — Jump, Land, Boost, Spring, Death, LevelComplete, ItemPlace, ItemPickup, UIClick, UIHover.
- [ ] **3.5 Music** — one menu loop + one gameplay loop. Crossfade on scene transition.

### Phase 4: Polish

- [ ] **4.1 Pixel Perfect Camera** — install `com.unity.2d.pixel-perfect` package, configure reference resolution + PPU 16. Verify no sub-pixel jitter.
- [ ] **4.2 Item placement UX** — green/red tint overlay on valid/invalid cells when an item is selected. Shake/flash on invalid click. Cursor changes per item type.
- [ ] **4.3 Juice** — screen shake on death + spring, hit-stop on spike contact, particle burst on item place, button press tweens (DOTween or hand-rolled).
- [ ] **4.4 Scene transitions** — CanvasGroup fade in/out between scenes. Owned by GameManager.
- [ ] **4.5 Sprite import audit** — every sprite: PPU 16, Point filter, no compression. Extend `FixSpriteImports` to cover all asset folders.
- [ ] **4.6 Art pass** — flag sprite improvements, item sprites polish, particle effects, background/parallax.
- [ ] **4.7 Build + first playable** — WebGL or standalone build, test full menu→play→complete flow end-to-end.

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
