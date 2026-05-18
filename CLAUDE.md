# Claude session instructions

## Read these first, every session

1. **`PLAN.md`** — the single source of truth for what's done, in progress, and next. Read it before touching code. Update it before ending the session.
2. This file (`CLAUDE.md`) — project conventions below.

## Maintaining PLAN.md

- At session start: skim "Current State" and "Next Up" so you know where things stand.
- During the session: if you make a non-obvious architectural choice, add it to "Decisions". If you hit ambiguity that needs Mike's input, add to "Open Questions".
- At session end: move completed items from `Plan` → `Done`, update "Current State" if it changed materially, append a one-paragraph note to "Session log" with date.

## Project conventions

- **Engine:** Unity 6 (URP 2D). PPU = 16 throughout.
- **Coordinate conversion (Godot → Unity):** pixel ÷ 16 = world unit. Cell (cx, cy) → (cx, -cy - 1).
- **Event-driven:** prefer `GameEventBus` static events over direct component refs for cross-system communication (player ↔ items ↔ UI).
- **Ground detection:** player uses `OverlapCircle` against the `Ground` layer (layer 6). Anything the player should stand on must be on that layer.
- **Editor scripts:** live in `Assets/Editor/`. Add new ones under `Sidekickers/` menu (e.g. `[MenuItem("Sidekickers/...")]`).
- **Item placement system:** items implement `IPlaceableItem`. `Powerup` base class for one-shot/reusable triggers. `ItemData` SO holds metadata + prefab ref + adjacency rules.

## Code style

- C# 10+ features OK (target Unity's Mono).
- `[SerializeField] private` over `public` for inspector fields.
- XML doc comments on public APIs and non-obvious methods.
- Prefer `Mathf.MoveTowards` / `Mathf.Clamp` over manual clamping math.
- Use `Time.deltaTime` (or `Time.fixedDeltaTime` in `FixedUpdate`) consistently — never mix.

## Git workflow

- Commit at meaningful checkpoints (per feature, not per file).
- Commit messages: imperative mood, first line < 70 chars, optional body explaining why.
- Always co-author with Claude when Claude wrote it.
- Don't push without being told.

## Permissions

`.claude/settings.json` allows the full `mcp__mcp-unity__*` tool set + Bash + Web tools. Delete operations are allowed because git is the safety net — commit before any large destructive change.

## When in doubt

Ask. Don't guess at gameplay design decisions. Code-level architecture you can pick and document in `PLAN.md` → Decisions.
