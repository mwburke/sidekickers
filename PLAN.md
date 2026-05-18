# Sidekickers — Development Plan

Living document. Update at the end of every session. Source of truth for cross-session continuity.

**Last updated:** 2026-05-18
**Current focus:** Phase 1 second bug-fix pass — post-playtesting regressions
**Next chunk:** Play-test remaining fixes (restart spawn, item sprite aspect, spike visuals), then commit dev and start Phase 2
**Working branch:** `dev` (autonomous work). `main` is Mike's reviewed baseline — never commit there directly. Larger sub-tasks may branch off `dev` as `feat/<name>` and merge back with `--no-ff`.

---

## Vision

### The pitch
**Sidekickers** is a cute, wholesome puzzle-platformer built around a two-phase loop: the **Sidekicker** plants tools to shape the level, then the **Hero** runs through it. The fun comes from anticipating the Hero's run during the planning phase — "if I put a boost here and a spring there, can I shave a second off?" — then executing that plan as the Hero.

Tonally: warm, friendly, low-stakes. Think *Pikuniku*'s palette and silliness with *Celeste*'s tight platforming feel. Death is cheap and instant-retry; the failure state should make you smile, not curse.

### Player fantasy
> "I'm a clever little helper-and-runner duo. I read the level, place my gadgets, then I get to feel like a pro speedrunner thanks to the path I built for myself."

The double role is the hook. Most platformers separate "level design" from "play"; here they're the same player, minutes apart. The Sidekicker phase is the **plan**, the Hero phase is the **execution**, and tightening the loop between them is the meta-game.

### Design pillars
Use these to settle future design arguments. If a feature doesn't serve a pillar, cut it.

1. **The plan should be visible in the play.** Watching the Hero run, you should be able to see every Sidekicker decision pay off (or fail). No invisible mechanics; every item leaves a readable trace on the run.
2. **Failure is cheap, success is sweet.** Death → restart in under a second. Beating a level → satisfying overlay with stars + time. The friction is in the puzzle, never in the loop.
3. **Wholesome and forgiving, not punishing.** No lives, no game-overs, no penalty for retrying. Star tiers exist for mastery, but bronze star is generous — anyone who finishes a level should feel good about it.
4. **Crisp pixel art, snappy controls, no fluff.** Pixel-perfect rendering, sub-100ms responsiveness, no loading screens longer than a fade. The game should *feel* small and tight, even if it's modest in content.

### Scope guardrails (portfolio project)
This is a **portfolio / learning project**, not a commercial release. Implications:

- **Done > perfect.** Ship a complete 10-15 level experience rather than a half-built 50-level one.
- **No feature creep into systems beyond the core loop.** No level editor, no online leaderboards, no procgen, no character unlocks.
- **Reuse free assets liberally.** Kenney.nl SFX, royalty-free music, Press Start 2P font. No custom commissioned art unless you genuinely want to draw it.
- **One platform: WebGL on itch.io.** This is the constraint that prevents scope spiral. No Steam, no mobile, no controller rebinding UI, no Steamworks. WebGL means: keep the build small, no heavy shaders, mind the loading time.
- **"Good enough" art bar.** The existing morning_adventures tileset + Kenney-style sprites are the target. Don't burn weeks on bespoke art.

### What success looks like
- A WebGL build hosted on itch.io with ~10-15 polished levels
- Each level has at least a few items to place and a clearly intended "solution path"
- Star tiers per level (3-tier time challenge)
- Persistent save with level progression
- Settings menu, main menu, pause menu, complete polish loop
- Friendly enough that a casual player can finish; tight enough that a speedrunner can chase three stars
- Total playtime to 100%: 2-4 hours
- Something you'd link in a portfolio without caveats

### Non-goals
Explicitly **not** doing these. If they come up later, push back hard.

- Online multiplayer or co-op
- Procedurally generated levels
- Player-made level editor or level sharing
- Character unlocks, cosmetics, in-game economy
- Story / cutscenes / dialogue (beyond a few flavor lines)
- Boss fights or combat
- Multiple playable Heroes/Sidekickers (one of each, with variation only through items)
- Difficulty modes — the level designs ARE the difficulty curve
- Achievements (other than star tiers, which double as built-in achievements)
- Localization (English-only ship)

### Mechanic vision (room to grow within Phase 2-4)
Things the core loop could blossom into. Not committed; just options to keep open.

- **More items**: gravity inverter, teleporter pair, momentum-preserving wall jump pad, time-slow zone
- **Item budget per level**: forces tradeoffs in the Sidekicker phase
- **Replay ghost**: see your previous run while planning the next, or watch the dev's three-star ghost
- **Themed worlds**: 3-5 tilesets (forest / cavern / sky / industrial / candy) gating mechanic introductions
- **Daily challenge level**: one fixed level with item-budget twist, refreshes daily — gentle replay hook

---

## How to use this file

- **Claude:** Read this at the start of every session before doing anything else. Update the relevant sections at the end of each session (move items between Done / In Progress / Todo, add notes to "Decisions" when you make architectural choices, add to "Open Questions" when you hit ambiguity).
- **Mike:** Skim "Current State" and "Next Up" to know where things stand. Edit freely.

---

## Current State

**Working in-game:**
- Player controller (Ground / Air / Jumping state machine) with coyote time, variable jump height, air control
- Tilemap level recreated from Godot TestScene
- Spikes auto-rotate based on adjacent ground (floor/ceiling/wall facing)
- Item placement system: click to place, R/right-click to rotate, Escape to cancel, adjacency + distance validation
- Inventory UI with per-slot counts and global placement counter
- Boost item (horizontal directional kick)
- Spring item (vertical launch)
- Block item (placeable solid surface)
- Kill plane + death respawn
- End area → phase transition (Sidekicker→Hero)

**Scripts active and wired (Setup Scene + Wire Scene run on 2026-05-18):**
- `GameManager.cs` — singleton, game state, timer, pause (ESC), death flash trigger
- `SaveManager.cs` — JSON persistence, best time, star records
- `LevelTimerUI.cs` — reads HeroTime from GameManager, shows "--:--.---" during sidekicker phase
- `PauseMenuUI.cs` — shown/hidden by GameManager on ESC
- `LevelCompleteUI.cs` — shows time + stars on hero finish
- `DeathFlash.cs` — red flash on death

**Known broken / reported (second pass — post Phase 1 fixes):**
- ~~Spike tile was reverting to tile 51 (ground tile) instead of tile 55~~ — Fixed: SampleScene.unity patched directly (tile asset guid + sprite fileID updated); run `Sidekickers → Setup Level` to repaint with correct per-cell rotations
- ~~Item sprites stretched in inventory UI~~ — Fixed: `InventorySlot.Refresh()` now sets `preserveAspect = true` on the icon Image
- ~~Restart drops player at wrong position~~ — Fixed: `GameManager.Awake()` now calls `Destroy(this)` instead of `Destroy(gameObject)` so the fresh LevelController on reload isn't destroyed
- ~~CS0618 obsolete API in `Tarodev 2D Controller/PlayerStats.cs`~~ — Fixed: `FindObjectsOfType` → `FindObjectsByType(..., FindObjectsSortMode.None)`
- ~~Springs don't auto-orient to surface~~ — Fixed: `ItemData.autoRotateToGround` flag added; `PlacementManager` auto-computes rotation from adjacent ground in `UpdatePreview`; manual R-rotation suppressed when flag is set; `SpringData.asset` has flag enabled
- ~~Right-click can't delete placed items~~ — Fixed: `InventorySlot.ReturnOne()` added; `InventoryUI.FindSlotForItem()` added; `PlacementManager` idle right-click calls `TryDeleteAtMouse()` (finds nearest placed item within 0.5wu, destroys it, refunds slot); `Block.cs` created so blocks implement `IPlaceableItem` and can be refunded; `inventoryUI` wired in SceneSetup
- Level select screen — deferred to Phase 2.3 (LevelDatabase not yet implemented; no levels to select)

---

## Plan — Phased

Ordering reflects actual build dependencies — each step assumes the previous step exists.

### Phase 1: Core loop (foundation)

The goal of this phase is a complete single-level loop: start → play → die-or-finish → restart, with timing and persistence. After Phase 1, the game is "real" — just missing menus, audio, and polish.

- [x] **1.1 LevelData ScriptableObject** — done.
- [x] **1.2 TextMeshPro install + setup** — done.
- [ ] **1.3–1.9 GameManager + Death + Pause + Timer + Save + Stars** — implement all as one pass per spec below.
  - [x] **Step A** — Extend `GameEventBus.cs` with 4 new level events
  - [x] **Step B** — Modify `LevelController.cs` (remove timer, add GameManager calls)
  - [x] **Step C** — Modify `PlayerController.cs` (remove manual pause)
  - [x] **Step D** — Create `Assets/Gameplay/GameManager.cs`
  - [x] **Step E** — Add `Id` getter to `Assets/Gameplay/LevelData.cs`
  - [x] **Step F** — Create `Assets/Gameplay/SaveManager.cs`
  - [x] **Step G** — Create `Assets/UI/DeathFlash.cs`
  - [x] **Step H** — Create `Assets/UI/PauseMenuUI.cs`
  - [x] **Step I** — Create `Assets/UI/LevelCompleteUI.cs`
  - [x] **Step J** — Create `Assets/UI/LevelTimerUI.cs`
  - [x] **Step K** — Add Reset Save menu item to an editor file
  - [x] **Step L** — Modify `Assets/Editor/SceneSetup.cs` (add GameCanvas, wire GameManager)
  - [x] **Step M** — Run Setup Scene + Wire Scene; GameCanvas, GameManager, LevelController all wired; scene saved

---

### Phase 1 Bug Fix Pass (do this before Phase 2)

Each fix is self-contained. Do them in order top to bottom. Check off as completed.

---

#### Fix 1 — Delete corrupt `Assets/Gameplay/Levels.meta`

**Problem:** File was mangled by a trailing-whitespace strip script. Unity cannot parse it and ignores the entire Levels folder (meaning `Level_Test.asset` is invisible to the AssetDatabase).

**Fix:** Delete the file. Unity auto-regenerates a valid one on next import.

```bash
rm Assets/Gameplay/Levels.meta
```

- [ ] **Fix 1** — Delete `Assets/Gameplay/Levels.meta` (Unity will recreate it)

---

#### Fix 2 — Restore commented-out `GameManager` calls in `LevelController.cs`

**Problem:** During a Library-rebuild workaround, both `GameManager.Instance` calls were commented out. This means the hero timer never starts and the level-complete overlay never shows.

**Fix:** Uncomment both lines.

In `SpawnPlayer()`:
```csharp
if (_phase == Phase.Hero)
    GameManager.Instance?.OnHeroPhaseStarted();
```

In `OnPlayerFinished()` else-branch:
```csharp
GameManager.Instance?.OnLevelComplete();
```

Also add a `GameManager.Instance?.OnHeroPhaseStarted()` call inside `SpawnPlayer()` when `_phase == Phase.Hero` so that **dying and respawning during the hero phase** re-triggers the timer UI (timer itself keeps running — death is a time penalty, not a reset; only a full restart via R or RestartLevel clears HeroTime).

- [ ] **Fix 2** — Restore `GameManager` calls in `LevelController.cs`

---

#### Fix 3 — Springs should be reusable

**Problem:** `Powerup.isReusable` defaults to `false`, so every spring self-destructs after one use.

**Fix:** In `Spring.cs`, override the default in `Awake`:
```csharp
protected override void Awake() { base.Awake(); isReusable = true; }
```
Or simply change the `[SerializeField] protected bool isReusable = false` default in `Powerup.cs` to `true` **only for Spring**. The cleanest approach is to set it in the Spring class (or mark `isReusable` as a protected field and override in Spring's Awake so the Inspector can still override it per-prefab).

Actually the cleanest fix: add an `Awake` to `Spring.cs` that forces `isReusable = true`. `Powerup.cs` stays unchanged so other items (Boost) remain single-use.

- [ ] **Fix 3** — Add `Awake` to `Spring.cs` setting `isReusable = true`

---

#### Fix 4 — Spikes should deal damage regardless of contact direction

**Problem:** The spike colliders in the scene may be thin one-sided triggers. `SpikeZone.cs` already calls `TakeDamage()` on any contact, so the script is correct — the issue is the collider geometry. Spike tiles rendered with `SpikesSetup` auto-rotate visually but the trigger collider may only cover one side.

**Fix:** In `SpikeZone.cs`, use a full-tile `BoxCollider2D` (size 1×1) as the trigger so the player is damaged on any approach. This is already the right approach if the collider is full-tile; verify in the Inspector. No script change needed if the collider is correct.

Additionally, spikes should probably **ignore the shield** granted by springs — currently `PlayerHealth.TakeDamage()` checks `_shieldActive` and ignores damage. For spikes, we want the kill to always go through. Add a `bool ignoreShield` parameter to `TakeDamage`.

- [ ] **Fix 4** — Verify spike collider is full BoxCollider2D; add `ignoreShield` to `TakeDamage` for spike hits

---

#### Fix 5 — Cancel upward velocity on ceiling collision

**Problem:** When the player jumps into a ceiling, the Rigidbody2D stops the character physically but `_velocity.y` remains positive (still "jumping"). On the next frame the character floats upward into the ceiling again until physics resolves, creating a "sticky ceiling" or "tunnel" artefact.

**Fix:** Add `OnCollisionEnter2D` to `PlayerController.cs`. When the contact normal points predominantly downward (meaning something is above the player), zero `_velocity.y` and `_extraVelocity.y` and force state to `Air`:

```csharp
private void OnCollisionEnter2D(Collision2D col)
{
    foreach (ContactPoint2D cp in col.contacts)
    {
        // Normal points down → player hit a ceiling from below
        if (cp.normal.y < -0.5f)
        {
            if (_velocity.y > 0f)      _velocity.y      = 0f;
            if (_extraVelocity.y > 0f) _extraVelocity.y = 0f;
            if (_state == State.Jumping) SwitchState(State.Air);
            break;
        }
    }
}
```

- [ ] **Fix 5** — Add ceiling-bump velocity cancel to `PlayerController.cs`

---

#### Fix 6 — Fix placement counter display

**Problem:** The global counter label (`"10/10 placements left"`) never decrements on-screen. Root cause: `PlacementManager.globalCountLabel` is a `[SerializeField]` that Wire Scene tries to set, but the label may not be found because `Levels.meta` is corrupt (blocking the scene re-setup) or the Setup Scene / Wire Scene menu items haven't been re-run after the Phase 1 scripts were added.

Additionally, `PlacementManager.StartPlacement` checks `_placedCount >= maxPlacedItems` as the only global guard, but doesn't check whether the selected slot is out of items. The slot button becomes non-interactable (in `InventorySlot.Refresh`) but a direct click-event can still slip through.

**Fixes:**
1. Delete `Levels.meta` (Fix 1) then re-run `Sidekickers → Setup Scene` + `Sidekickers → Wire Scene`.
2. In `PlacementManager.StartPlacement`, also guard on `slot.Remaining <= 0`.
3. `UpdateCountLabel` should also fire from `Start`/`Awake` so the initial "10/10" shows immediately.

```csharp
public void StartPlacement(InventorySlot slot, ItemData item)
{
    if (!_active || _placedCount >= maxPlacedItems || slot.Remaining <= 0) return;
    // ...
}
```

- [ ] **Fix 6** — Fix placement counter: guard on slot.Remaining, call UpdateCountLabel on Start

---

#### Fix 7 — Pause (ESC) and Main Menu scaffold

**Problem:** The pause system exists in `GameManager.cs` but is never activated because:
a. `GameManager` needs the scene to have a `GameManager` GameObject (created by `Setup Scene`).
b. There is no main menu scene at all.
c. `PauseMenuUI` has no "Exit to Main Menu" button yet.

**Fixes (in order):**
1. Run `Setup Scene` + `Wire Scene` (resolves a+b scaffolding).
2. Add a "Main Menu" button to `PauseMenuUI.cs` that calls a new `GameManager.GoToMainMenu()` method.
3. `GoToMainMenu()` resets `Time.timeScale = 1f` and loads scene index 0 (or by name `"MainMenu"`).
4. Create a minimal `MainMenu` scene (a Canvas with Play / Quit buttons) — this is the Phase 2.1 work but needs a stub scene now so the button doesn't crash.

```csharp
// In GameManager.cs
public void GoToMainMenu()
{
    Time.timeScale = 1f;
    State = GameState.Idle;
    SceneManager.LoadScene("MainMenu");
}
```

```csharp
// In PauseMenuUI.cs — add field + Awake wire:
[SerializeField] private Button mainMenuButton;
mainMenuButton?.onClick.AddListener(() => GameManager.Instance?.GoToMainMenu());
```

- [ ] **Fix 7a** — Add `GoToMainMenu()` to `GameManager.cs`
- [ ] **Fix 7b** — Add `mainMenuButton` to `PauseMenuUI.cs`
- [ ] **Fix 7c** — Create stub `MainMenu` scene with Play + Quit buttons
- [ ] **Fix 7d** — Add `MainMenu` and `SampleScene` to Build Settings (File → Build Settings → Add Open Scenes)

---

#### Phase 1 Bug Fix Pass — summary checklist

- [x] Fix 1 — Delete corrupt `Levels.meta` (Unity regenerated it)
- [x] Fix 2 — Restore GameManager calls in LevelController (timer + level complete active)
- [x] Fix 3 — Springs reusable (Spring.Awake sets isReusable = true)
- [x] Fix 4 — Spikes: TakeDamage(ignoreShield:true) so springs can't block spike deaths
- [x] Fix 5 — Cancel upward velocity on ceiling collision (PlayerController.OnCollisionEnter2D)
- [x] Fix 6 — Placement counter: slot.Remaining guard + UpdateCountLabel on Start
- [x] Fix 7 — GoToMainMenu in GameManager; main menu button in PauseMenuUI; MainMenu scene created; Setup+Wire ran; scenes saved
- [x] Fix 7d — Build scenes configured via `Sidekickers/Configure Build Scenes` menu item (index 0 = MainMenu, index 1 = SampleScene)
- [ ] Fix 4b — Verify spike tile BoxCollider2D is full-tile (1×1) in the Inspector — script is correct, collider geometry needs manual check

**After all fixes pass play-test:** commit to `dev`, then move on to Phase 2.

---

#### Phase 1 implementation spec (Haiku-executable)

Read this section top to bottom. Each sub-section is one file. Do them in order. Do NOT commit until all files are written and Unity reports no compile errors.

---

##### Step A — Extend `Assets/Gameplay/GameEventBus.cs`

Add the following four events and emit helpers inside the `GameEventBus` class, after the existing `PlayerFinished` event declaration:

```csharp
// Level lifecycle
public static event Action               HeroPhaseStarted;
public static event Action               LevelPaused;
public static event Action               LevelResumed;
public static event Action<float, int>   LevelCompleted;   // heroTime, stars

public static void EmitHeroPhaseStarted() { Debug.Log("[GameEventBus] HeroPhaseStarted"); HeroPhaseStarted?.Invoke(); }
public static void EmitLevelPaused()      { Debug.Log("[GameEventBus] LevelPaused");      LevelPaused?.Invoke(); }
public static void EmitLevelResumed()     { Debug.Log("[GameEventBus] LevelResumed");     LevelResumed?.Invoke(); }
public static void EmitLevelCompleted(float t, int s) { Debug.Log($"[GameEventBus] LevelCompleted t={t:0.000} stars={s}"); LevelCompleted?.Invoke(t, s); }
```

Also add to `ClearAll()`:
```csharp
HeroPhaseStarted = null;
LevelPaused      = null;
LevelResumed     = null;
LevelCompleted   = null;
```

---

##### Step B — Modify `Assets/Gameplay/LevelController.cs`

**Remove** these members entirely:
- `[Header("UI")] [SerializeField] private TMP_Text timerLabel;`
- `private float _levelTime;`
- `private bool  _timing;`
- `private void UpdateTimerUI() { ... }` (the whole method)
- Remove `using TMPro;` if timerLabel was the only TMP usage (check — it might still be needed; if not, remove it)

**Remove from `Update()`:**
- `if (_timing) _levelTime += Time.deltaTime;`
- `UpdateTimerUI();`

**Remove from `RestartLevel()`:**
- `_levelTime = 0f;`
- `_timing    = true;`

**In `SpawnPlayer()`**, after `followCamera?.SetTarget(_activePlayer.transform);`, add:
```csharp
if (_phase == Phase.Hero)
    GameManager.Instance?.OnHeroPhaseStarted();
```

**In `OnPlayerFinished()`**, replace the `else` branch body with:
```csharp
else
{
    Debug.Log("[LevelController] Hero finished! Level complete.");
    placementManager?.SetActive(false);
    GameManager.Instance?.OnLevelComplete();
}
```
(Remove `_timing = false;` and the TODO comment that were there.)

---

##### Step C — Modify `Assets/Player/Scripts/PlayerController.cs`

**Delete** these members entirely:
```
private bool    _paused;
private Vector2 _savedVelocity;
private State   _savedState;
```

**Delete** the entire `Update()` method:
```csharp
private void Update()
{
    if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
}
```

**Delete** `if (_paused) return;` from the top of `FixedUpdate()`.

**Delete** the entire `TogglePause()` method and its `// ── Pause ──` comment block.

---

##### Step D — Create `Assets/Gameplay/GameManager.cs`

New file. Exact content:

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Global singleton. Owns game state, hero timer, pause, and overlay coordination.
/// DontDestroyOnLoad — persists across scene reloads.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Idle, Playing, Paused, Dead, Complete }

    public static GameManager Instance { get; private set; }

    [Header("Level")]
    [SerializeField] private LevelData currentLevel;

    public GameState State    { get; private set; } = GameState.Idle;
    public LevelData CurrentLevel => currentLevel;
    public float     HeroTime { get; private set; }
    public int       LastStars { get; private set; }

    // UI — found at runtime via FindFirstObjectByType after each scene load
    private DeathFlash       _deathFlash;
    private PauseMenuUI      _pauseMenu;
    private LevelCompleteUI  _completeUI;
    private LevelTimerUI     _timerUI;

    private bool _timerRunning;

    // ── Lifecycle ──────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameEventBus.PlayerDied  += OnPlayerDied;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameEventBus.PlayerDied  -= OnPlayerDied;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _deathFlash  = Object.FindFirstObjectByType<DeathFlash>(FindObjectsInactive.Include);
        _pauseMenu   = Object.FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
        _completeUI  = Object.FindFirstObjectByType<LevelCompleteUI>(FindObjectsInactive.Include);
        _timerUI     = Object.FindFirstObjectByType<LevelTimerUI>(FindObjectsInactive.Include);

        HeroTime       = 0f;
        _timerRunning  = false;
        State          = GameState.Playing;
        _timerUI?.SetSidekickerPhase();
    }

    private void Update()
    {
        if (_timerRunning)
            HeroTime += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (State == GameState.Playing) PauseLevel();
            else if (State == GameState.Paused) ResumeLevel();
        }
    }

    // ── Called by LevelController ──────────────────────────────────────────────
    /// <summary>Call when the Hero player is spawned (hero phase begins).</summary>
    public void OnHeroPhaseStarted()
    {
        HeroTime      = 0f;
        _timerRunning = true;
        _timerUI?.SetHeroPhase();
        GameEventBus.EmitHeroPhaseStarted();
    }

    /// <summary>Call when the Hero touches the EndArea.</summary>
    public void OnLevelComplete()
    {
        _timerRunning = false;
        State         = GameState.Complete;

        int stars = currentLevel != null ? currentLevel.ComputeStars(HeroTime) : 0;
        LastStars     = stars;

        SaveManager.RecordFinish(currentLevel != null ? currentLevel.Id : "", HeroTime, stars);
        _completeUI?.Show(HeroTime, stars);
        GameEventBus.EmitLevelCompleted(HeroTime, stars);
    }

    // ── Pause ──────────────────────────────────────────────────────────────────
    public void PauseLevel()
    {
        State          = GameState.Paused;
        Time.timeScale = 0f;
        _pauseMenu?.Show();
        GameEventBus.EmitLevelPaused();
    }

    public void ResumeLevel()
    {
        State          = GameState.Playing;
        Time.timeScale = 1f;
        _pauseMenu?.Hide();
        GameEventBus.EmitLevelResumed();
    }

    // ── Restart ────────────────────────────────────────────────────────────────
    public void RestartLevel()
    {
        Time.timeScale = 1f;
        State          = GameState.Idle;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ── Death ──────────────────────────────────────────────────────────────────
    private void OnPlayerDied() => _deathFlash?.Flash();
}
```

**Note:** This requires `LevelData.Id` as a public getter. If `LevelData.cs` only exposes `id` as a private field with no getter, add `public string Id => id;` to that class.

---

##### Step E — Add `Id` getter to `Assets/Gameplay/LevelData.cs`

Check if `public string Id` or `public string id` exists as a public property/field. If not, add inside the class:
```csharp
public string Id => id;
```

---

##### Step F — Create `Assets/Gameplay/SaveManager.cs`

New file. Exact content:

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class LevelRecord
{
    public string id;
    public float  bestTime;
    public int    stars;
    public bool   completed;
}

[Serializable]
public class SaveData
{
    public List<LevelRecord> levels = new List<LevelRecord>();
}

/// <summary>
/// Flat JSON save via JsonUtility. Auto-loaded on first access.
/// </summary>
public static class SaveManager
{
    private static SaveData _data;
    private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    private static SaveData Data { get { if (_data == null) Load(); return _data; } }

    public static void Load()
    {
        if (File.Exists(SavePath))
        {
            try   { _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath)); }
            catch { _data = new SaveData(); }
        }
        else _data = new SaveData();
    }

    public static void Save() =>
        File.WriteAllText(SavePath, JsonUtility.ToJson(Data, prettyPrint: true));

    public static LevelRecord GetRecord(string id) =>
        Data.levels.Find(r => r.id == id);

    /// <summary>Update best time + stars if improved. Always sets completed=true.</summary>
    public static void RecordFinish(string id, float time, int stars)
    {
        if (string.IsNullOrEmpty(id)) return;
        var rec = Data.levels.Find(r => r.id == id);
        if (rec == null) { rec = new LevelRecord { id = id }; Data.levels.Add(rec); }
        rec.completed = true;
        if (rec.bestTime == 0f || time < rec.bestTime) rec.bestTime = time;
        if (stars > rec.stars) rec.stars = stars;
        Save();
    }

    public static void ResetSave()
    {
        _data = new SaveData();
        if (File.Exists(SavePath)) File.Delete(SavePath);
        Debug.Log("[SaveManager] Save reset.");
    }
}
```

---

##### Step G — Create `Assets/UI/DeathFlash.cs`

New file (create `Assets/UI/` folder if it doesn't exist). Exact content:

```csharp
using System.Collections;
using UnityEngine;

/// <summary>Full-screen red flash on player death. Alpha 0 → 0.5 → 0 over duration.</summary>
public class DeathFlash : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float duration = 0.4f;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha           = 0f;
        canvasGroup.blocksRaycasts  = false;
        canvasGroup.interactable    = false;
    }

    public void Flash()
    {
        StopAllCoroutines();
        StartCoroutine(DoFlash());
    }

    private IEnumerator DoFlash()
    {
        float half = duration * 0.5f, t = 0f;
        while (t < half) { canvasGroup.alpha = Mathf.Lerp(0f, 0.5f, t / half); t += Time.unscaledDeltaTime; yield return null; }
        t = 0f;
        while (t < half) { canvasGroup.alpha = Mathf.Lerp(0.5f, 0f,  t / half); t += Time.unscaledDeltaTime; yield return null; }
        canvasGroup.alpha = 0f;
    }
}
```

---

##### Step H — Create `Assets/UI/PauseMenuUI.cs`

```csharp
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pause overlay. Shown/hidden by GameManager. Buttons call back into GameManager.</summary>
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Button      resumeButton;
    [SerializeField] private Button      restartButton;

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        resumeButton?.onClick.AddListener(()  => GameManager.Instance?.ResumeLevel());
        restartButton?.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
        Hide();
    }

    public void Show() { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true;  canvasGroup.interactable = true;  }
    public void Hide() { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
}
```

---

##### Step I — Create `Assets/UI/LevelCompleteUI.cs`

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Level-complete overlay. Shows hero time and star rating.</summary>
public class LevelCompleteUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text    timeLabel;
    [SerializeField] private TMP_Text    starsLabel;
    [SerializeField] private Button      restartButton;
    [SerializeField] private Button      nextButton;     // disabled until Phase 2

    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        restartButton?.onClick.AddListener(() => GameManager.Instance?.RestartLevel());
        if (nextButton != null) nextButton.interactable = false;
        Hide();
    }

    public void Show(float heroTime, int stars)
    {
        if (timeLabel != null)
        {
            int   m = (int)(heroTime / 60f);
            float s = heroTime % 60f;
            timeLabel.text = $"{m}:{s:00.000}";
        }
        if (starsLabel != null)
            starsLabel.text = (stars >= 1 ? "★" : "☆") +
                              (stars >= 2 ? "★" : "☆") +
                              (stars >= 3 ? "★" : "☆");

        canvasGroup.alpha          = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable   = true;
    }

    private void Hide() { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
}
```

---

##### Step J — Create `Assets/UI/LevelTimerUI.cs`

```csharp
using TMPro;
using UnityEngine;

/// <summary>
/// Reads HeroTime from GameManager each frame and formats it.
/// Shows "--:--.---" during sidekicker phase.
/// </summary>
public class LevelTimerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    private bool _heroPhase;

    private void Awake()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        SetSidekickerPhase();
    }

    public void SetSidekickerPhase() { _heroPhase = false; if (label) label.text = "--:--.---"; }
    public void SetHeroPhase()       { _heroPhase = true; }

    private void LateUpdate()
    {
        if (!_heroPhase || label == null || GameManager.Instance == null) return;
        if (GameManager.Instance.State == GameManager.GameState.Complete) return; // frozen at finish
        float t = GameManager.Instance.HeroTime;
        int   m = (int)(t / 60f);
        float s = t % 60f;
        label.text = $"{m}:{s:00.000}";
    }
}
```

---

##### Step K — Add editor Reset Save menu item to `Assets/Editor/LevelDataSetup.cs`

At the bottom of `LevelDataSetup` class (or a new editor file `Assets/Editor/SaveTools.cs` if LevelDataSetup doesn't exist), add:

```csharp
[UnityEditor.MenuItem("Sidekickers/Reset Save")]
public static void ResetSave()
{
    SaveManager.ResetSave();
    UnityEditor.EditorUtility.DisplayDialog("Save Reset", "save.json deleted.", "OK");
}
```

---

##### Step L — Modify `Assets/Editor/SceneSetup.cs`

**In `SetupGameManager()`**, add `GameManager` component alongside `LevelController`:
```csharp
private static void SetupGameManager()
{
    var go = GetOrCreate("GameManager");
    if (!go.TryGetComponent<LevelController>(out _)) go.AddComponent<LevelController>();
    if (!go.TryGetComponent<GameManager>(out _))     go.AddComponent<GameManager>();
    Debug.Log("[SceneSetup] LevelController + GameManager on GameManager.");
}
```

**In `Run()`**, add `Try("GameCanvas", SetupGameCanvas);` after the `Try("InventorySlots", ...)` line.

**Add new method `SetupGameCanvas()`** (before the `// ── Helpers` section):

```csharp
private static void SetupGameCanvas()
{
    // Destroy and recreate for idempotency
    var existing = GameObject.Find("GameCanvas");
    if (existing != null) Object.DestroyImmediate(existing);

    var canvasGO = new GameObject("GameCanvas");
    var canvas   = canvasGO.AddComponent<Canvas>();
    canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
    canvas.sortingOrder = 10;
    canvasGO.AddComponent<CanvasScaler>();
    canvasGO.AddComponent<GraphicRaycaster>();

    // ── DeathFlash panel ──────────────────────────────────────────────────────
    var flashGO   = new GameObject("DeathFlashPanel", typeof(RectTransform));
    flashGO.transform.SetParent(canvasGO.transform, false);
    StretchFull(flashGO);
    var flashImg  = flashGO.AddComponent<UnityEngine.UI.Image>();
    flashImg.color = new Color(1f, 0f, 0f, 1f);
    var flashCG   = flashGO.AddComponent<CanvasGroup>();
    flashCG.alpha = 0f; flashCG.blocksRaycasts = false;
    var flash     = flashGO.AddComponent<DeathFlash>();
    {
        var so = new SerializedObject(flash);
        SetRef(so, "canvasGroup", flashCG);
        so.ApplyModifiedProperties();
    }

    // ── Pause overlay ─────────────────────────────────────────────────────────
    var pauseGO  = new GameObject("PauseMenuPanel", typeof(RectTransform));
    pauseGO.transform.SetParent(canvasGO.transform, false);
    StretchFull(pauseGO);
    var pauseImg = pauseGO.AddComponent<UnityEngine.UI.Image>();
    pauseImg.color = new Color(0f, 0f, 0f, 0.7f);
    var pauseCG  = pauseGO.AddComponent<CanvasGroup>();
    pauseCG.alpha = 0f; pauseCG.blocksRaycasts = false;

    // Title
    var pauseTitle = MakeTMPLabel(pauseGO, "PauseTitle", "PAUSED", 36,
        new Vector2(0f, 80f), new Vector2(300f, 50f));

    // Resume button
    var resumeBtn = MakeButton(pauseGO, "ResumeButton", "RESUME",
        new Vector2(0f, 10f), new Vector2(200f, 50f));

    // Restart button
    var restartBtn1 = MakeButton(pauseGO, "RestartButton", "RESTART",
        new Vector2(0f, -60f), new Vector2(200f, 50f));

    var pauseUI = pauseGO.AddComponent<PauseMenuUI>();
    {
        var so = new SerializedObject(pauseUI);
        SetRef(so, "canvasGroup",   pauseCG);
        SetRef(so, "resumeButton",  resumeBtn);
        SetRef(so, "restartButton", restartBtn1);
        so.ApplyModifiedProperties();
    }

    // ── Complete overlay ──────────────────────────────────────────────────────
    var completeGO  = new GameObject("CompletePanel", typeof(RectTransform));
    completeGO.transform.SetParent(canvasGO.transform, false);
    StretchFull(completeGO);
    var completeBG  = completeGO.AddComponent<UnityEngine.UI.Image>();
    completeBG.color = new Color(0f, 0f, 0f, 0.75f);
    var completeCG  = completeGO.AddComponent<CanvasGroup>();
    completeCG.alpha = 0f; completeCG.blocksRaycasts = false;

    var timeLbl   = MakeTMPLabel(completeGO, "TimeLabel",  "0:00.000", 32, new Vector2(0f,  60f), new Vector2(300f, 50f));
    var starsLbl  = MakeTMPLabel(completeGO, "StarsLabel", "★★★",     48, new Vector2(0f,   0f), new Vector2(300f, 60f));
    var restartBtn2 = MakeButton(completeGO, "RestartButton", "RESTART", new Vector2(-70f, -80f), new Vector2(120f, 44f));
    var nextBtn     = MakeButton(completeGO, "NextButton",    "NEXT",    new Vector2( 70f, -80f), new Vector2(120f, 44f));

    var completeUI = completeGO.AddComponent<LevelCompleteUI>();
    {
        var so = new SerializedObject(completeUI);
        SetRef(so, "canvasGroup",   completeCG);
        SetRef(so, "timeLabel",     timeLbl);
        SetRef(so, "starsLabel",    starsLbl);
        SetRef(so, "restartButton", restartBtn2);
        SetRef(so, "nextButton",    nextBtn);
        so.ApplyModifiedProperties();
    }

    // ── Add LevelTimerUI to existing TimerLabel in InventoryCanvas ────────────
    var timerGO = GameObject.Find("TimerLabel");
    if (timerGO != null)
    {
        if (!timerGO.TryGetComponent<LevelTimerUI>(out var timerUI))
            timerUI = timerGO.AddComponent<LevelTimerUI>();
        var so = new SerializedObject(timerUI);
        if (timerGO.TryGetComponent<TMPro.TMP_Text>(out var tmp))
            SetRef(so, "label", tmp);
        so.ApplyModifiedProperties();
    }

    Debug.Log("[SceneSetup] GameCanvas created.");
}

private static void StretchFull(GameObject go)
{
    var rt = go.GetComponent<RectTransform>();
    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
    rt.offsetMin = rt.offsetMax = Vector2.zero;
}

private static TMPro.TMP_Text MakeTMPLabel(GameObject parent, string name, string text,
    float fontSize, Vector2 anchoredPos, Vector2 sizeDelta)
{
    var go   = GetOrCreateChild(parent, name);
    var rt   = go.GetComponent<RectTransform>();
    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
    rt.pivot     = new Vector2(0.5f, 0.5f);
    rt.anchoredPosition = anchoredPos;
    rt.sizeDelta        = sizeDelta;
    if (!go.TryGetComponent<TMPro.TextMeshProUGUI>(out var lbl))
        lbl = go.AddComponent<TMPro.TextMeshProUGUI>();
    lbl.text      = text;
    lbl.fontSize  = fontSize;
    lbl.alignment = TMPro.TextAlignmentOptions.Midline;
    lbl.color     = Color.white;
    return lbl;
}

private static UnityEngine.UI.Button MakeButton(GameObject parent, string name, string label,
    Vector2 anchoredPos, Vector2 sizeDelta)
{
    var go  = GetOrCreateChild(parent, name);
    var rt  = go.GetComponent<RectTransform>();
    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
    rt.pivot     = new Vector2(0.5f, 0.5f);
    rt.anchoredPosition = anchoredPos;
    rt.sizeDelta        = sizeDelta;
    if (!go.TryGetComponent<UnityEngine.UI.Image>(out var img))
        img = go.AddComponent<UnityEngine.UI.Image>();
    img.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
    if (!go.TryGetComponent<UnityEngine.UI.Button>(out var btn))
        btn = go.AddComponent<UnityEngine.UI.Button>();

    // Label child
    var lblGO = GetOrCreateChild(go, "Label");
    var lrt   = lblGO.GetComponent<RectTransform>();
    lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
    lrt.offsetMin = lrt.offsetMax = Vector2.zero;
    if (!lblGO.TryGetComponent<TMPro.TextMeshProUGUI>(out var txt))
        txt = lblGO.AddComponent<TMPro.TextMeshProUGUI>();
    txt.text      = label;
    txt.fontSize  = 20;
    txt.alignment = TMPro.TextAlignmentOptions.Midline;
    txt.color     = Color.white;
    return btn;
}
```

**In `WireSceneReferences()`**, extend to wire `GameManager.currentLevel`. After the block that wires LevelController, add:

```csharp
// Wire GameManager.currentLevel
if (levelCtrlGO != null && levelCtrlGO.TryGetComponent<GameManager>(out var gm))
{
    var so = new SerializedObject(gm);
    SetRef(so, "currentLevel",
        AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Gameplay/Levels/Level_Test.asset"));
    so.ApplyModifiedProperties();
    EditorUtility.SetDirty(gm);
    Debug.Log("[SceneSetup] Wired GameManager.currentLevel.");
}
```

Also **remove** `SetRef(so, "timerLabel", timerLabel);` and the `TMP_Text timerLabel` lookup block from the LevelController wiring section (that field no longer exists on LevelController).

---

##### Step M — After all files are written

1. Save all files.
2. Wait for Unity to compile (check console for errors).
3. Fix any compile errors before proceeding.
4. Run `Sidekickers → Setup Scene` from the Unity menu to rebuild scene with all new UI.
5. Run `Sidekickers → Wire Scene` to re-wire all references.
6. Enter Play mode and verify: timer shows "--:--.---" during sidekicker phase, switches to counting during hero phase, pause menu opens on ESC, complete overlay shows on hero finish, death flash appears on death.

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

- **LevelController + GameManager share a DontDestroyOnLoad GO**: `GameManager` uses `DontDestroyOnLoad(gameObject)` which also persists `LevelController` on the same GO. On scene reload, the new scene creates a fresh `LevelController`; `LevelController.Awake()` detects the stale instance and calls `Destroy(Instance)` to remove the old component, then sets `Instance = this`. The fresh controller gets all new scene refs from `Wire Scene`. This pattern keeps the architecture simple without splitting the GO.
- **Coordinate conversion:** Godot pixel ÷ 16 = Unity world unit (PPU = 16). Godot cell (cx, cy) → Unity cell (cx, -cy - 1). Y-axis flipped because Godot Y is down, Unity Y is up.
- **External impulse system:** `PlayerController._extraVelocity` lives alongside `_velocity` and isn't clamped by `CalcHorizontalVelocity`'s max-speed clamp. Decays via air friction. Used by boost + spring so impulses feel punchy.
- **Placed solid items go on Ground layer** so the player's `OverlapCircle` ground check picks them up as standable surfaces.
- **Spike auto-rotation** is computed at level-setup time from adjacent ground tiles (not at runtime). Priority: below > above > left > right.
- **Event-driven communication:** `GameEventBus` static class with C# events. Used for player ↔ item ↔ UI communication, avoids tight coupling.
- **Star tiers apply to Hero phase only** (the run). The Sidekicker planning phase is not graded — only the final hero-run time matters for stars. This keeps the loop "plan freely, then execute fast".
- **LevelData assets created via editor script** (`Sidekickers → Setup Level Data Assets`), not by hand-rolling YAML. The script is idempotent (`EnsureLevel` skips existing assets) so re-running is safe. New levels: add an `EnsureLevel(...)` call to `LevelDataSetup.cs` and re-run.
- **Placeholder star times for Level_Test:** 20s / 35s / 90s for 3/2/1 stars. These are guesses pre-playtesting and will get tuned later.

### Phase 1 implementation specifics (decided 2026-05-17, do not re-litigate)

**1.3 GameManager architecture:**
- Singleton MonoBehaviour, `DontDestroyOnLoad`. On Awake: if Instance already set, destroy self.
- Uses `SceneManager.sceneLoaded` callback to re-find scene objects (`FindFirstObjectByType`) after each scene load. LevelController does NOT hold a reference to GameManager — GameManager finds LevelController.
- `LevelController` keeps all phase logic (Sidekick→Hero transition, spawning). It calls `GameManager.Instance?.OnHeroPhaseStarted()` when hero spawns and `GameManager.Instance?.OnLevelComplete()` when hero finishes. If GameManager is null those calls are no-ops (safe to run without GameManager in scene).
- GameManager state machine: `Idle → Playing → Paused/Dead → Complete`. `Dead` is transient: auto-returns to `Playing` after respawn (no blocking overlay, just a flash).
- New events added to `GameEventBus`: `HeroPhaseStarted`, `LevelPaused`, `LevelResumed`, `LevelCompleted(float time, int stars)`. Level events fire from GameManager, not LevelController.

**1.4 Death flow:**
- Death = instant respawn. No blocking "You Died" overlay — just a brief full-screen red flash (CanvasGroup alpha 0→0.5→0 over 0.4s). LevelController already handles spawning on `PlayerDied`; GameManager just triggers the flash.
- "Restart from scratch" lives in the Pause menu only (not on death). Keeps "failure is cheap" feel.

**1.5 Level complete overlay:**
- Shown on `Complete` state. Activated via `CanvasGroup` (alpha 0 → 1, `blocksRaycasts = true`). Shows: hero time formatted `M:SS.fff`, star icons (filled/empty), Restart button (reloads scene), Next button (disabled until Phase 2 level select exists).
- Stars displayed as 3 Unicode star chars ★/☆ sized large, colored gold/grey.

**1.6 Pause:**
- `Time.timeScale = 0f` is the pause mechanism. All FixedUpdate (physics, player movement) halts automatically. `Update()` still runs (Unity behaviour), so ESC input still works.
- ESC handling REMOVED from `PlayerController` — move to `GameManager.Update()`. `PlayerController`'s `_paused`, `_savedVelocity`, `_savedState`, and `TogglePause()` are all deleted.
- Pause overlay: semi-transparent dark panel over screen, Resume / Restart / (Settings disabled) / (Menu disabled) buttons.

**1.7 Level timer:**
- Owned by `GameManager` (a `float _heroTime` field). Starts running when `HeroPhaseStarted` fires. Stops on `LevelCompleted`. Respects pause because it uses `Time.deltaTime` (which is 0 when `timeScale=0`).
- Timer only runs during Hero phase. Sidekicker phase is not timed.
- `LevelController` removes its own `_levelTime` / `timerLabel` — GameManager owns timing. `TimerLabel` TMP_Text in scene is wired to `LevelTimerUI` component which listens to GameManager.
- Format: `M:SS.fff` (e.g. "0:23.456"). During Sidekick phase the label shows "--:--.---".

**1.8 Save system:**
- `JsonUtility` can't serialize `Dictionary`. Use `[Serializable] class SaveData { public List<LevelRecord> levels; }` with `LevelRecord { string id; float bestTime; int stars; bool completed; }`.
- `SaveManager`: static class, loads on first access, auto-saves on `LevelCompleted`. Path: `Application.persistentDataPath + "/save.json"`.
- Editor menu `Sidekickers → Reset Save` deletes the file and clears the in-memory cache.

**1.9 Stars:**
- Computed in `GameManager.OnLevelComplete()` using `CurrentLevel.ComputeStars(heroTime)`. Stored in save, displayed in complete overlay.
- `LevelData.ComputeStars(t)`: returns 3 if `t <= threeStarTime`, 2 if `t <= twoStarTime`, 1 if `t <= oneStarTime`, else 0. Zero stars = finished but slow; still marks `completed = true`.

**Scene wiring approach for Phase 1 UI:**
- All new UI (DeathFlash, PauseMenu, LevelCompleteOverlay, TimerLabel) lives inside a single `GameCanvas` (Screen Space Overlay, sort order 10 so it's above InventoryCanvas).
- `SceneSetup.cs` extended to create `GameCanvas` and all its children. Running `Sidekickers → Setup Scene` again after code changes rebuilds the canvas cleanly.
- `WireSceneReferences` extended to wire `GameManager` component refs to those UI objects.

**File list for Phase 1.3–1.9:**
- NEW: `Assets/Gameplay/GameManager.cs`
- NEW: `Assets/Gameplay/SaveManager.cs`
- NEW: `Assets/UI/DeathFlash.cs`
- NEW: `Assets/UI/PauseMenuUI.cs`
- NEW: `Assets/UI/LevelCompleteUI.cs`
- NEW: `Assets/UI/LevelTimerUI.cs`
- MODIFY: `Assets/Gameplay/GameEventBus.cs` — add `HeroPhaseStarted`, `LevelPaused`, `LevelResumed`, `LevelCompleted`
- MODIFY: `Assets/Gameplay/LevelController.cs` — remove `_levelTime`/`timerLabel`, add `GameManager.Instance` calls on hero start + hero finish
- MODIFY: `Assets/Player/Scripts/PlayerController.cs` — delete `_paused`, `_savedVelocity`, `_savedState`, `TogglePause()`, and the `Update()` ESC check
- MODIFY: `Assets/Editor/SceneSetup.cs` — add `GameCanvas` setup + extended `WireSceneReferences`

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
- Completed 1.1 LevelData + 1.2 TMP migration (committed to dev)
- Wrote out full architectural decisions for 1.3–1.9 in Decisions section above
- No commit for 1.3+ yet — accumulate until Mike says to commit
- Next: implement 1.3 GameManager through 1.9 Stars in one pass

### 2026-05-18
- Completed all Phase 1 steps K, L, M (Reset Save menu item, GameCanvas setup, Setup+Wire Scene ran)
- Fixed all 7 Phase 1 Bug Fix Pass items:
  - Fix 1: Deleted corrupt Levels.meta
  - Fix 2: Restored GameManager calls in LevelController
  - Fix 3: Springs set isReusable = true in Awake
  - Fix 4: SpikeZone.TakeDamage(ignoreShield:true); PlayerHealth accepts ignoreShield param
  - Fix 5: Ceiling collision cancels upward velocity in PlayerController.OnCollisionEnter2D
  - Fix 6: PlacementManager guards slot.Remaining; UpdateCountLabel called from Start
  - Fix 7: GoToMainMenu() in GameManager; mainMenuButton in PauseMenuUI; MainMenu scene created via editor tool; build scenes configured via menu item
- Fixed FontSetup.cs API error (TMP_FontAsset.CreateFontAssetInstance → ScriptableObject.CreateInstance)
- Fixed AnimationSetup.cs CS0618 warning (pragma disable around spritesheet access)
- Second bug-fix pass after playtesting:
  - Restart spawn fix: GameManager.Awake Destroy(gameObject) → Destroy(this) (preserves fresh LevelController on reload)
  - Item sprite aspect: InventorySlot.Refresh sets preserveAspect = true on icon Image
  - Spike visual regression: SampleScene.unity patched to use tile 55 guid + sprite fileID (tile 51 was a ground/decoration tile)
  - CS0618 fix: Tarodev PlayerStats.cs FindObjectsOfType → FindObjectsByType with FindObjectsSortMode.None
- Level select deferred to Phase 2.3 (no LevelDatabase yet)
- **Restart → sidekicker finish ends level bug fixed**: `LevelController` now has a singleton `Awake` that `Destroy`s the stale old instance from the DontDestroyOnLoad GO when a fresh scene creates a new one. Previously both the old (phase=Hero) and new (phase=Sidekick) LevelControllers responded to `PlayerFinished`, causing immediate level-complete when the sidekicker reached the end.
- Proactive audit fixes:
  - `ItemSetup.cs`: `UpsertItemData` now takes `autoRotateToGround` param; `BuildBlock` adds `Block` component so fresh Setup Items run includes IPlaceableItem
  - `GameManager.OnSceneLoaded`: was setting `State = Playing` on ALL scenes including MainMenu (ESC on menu would freeze timeScale). Now checks `scene.name != "MainMenu"` — menu loads set Idle, gameplay loads set Playing. Also added `Time.timeScale = 1f` safety reset on every scene load
- Not yet committed — awaiting Mike's go-ahead
