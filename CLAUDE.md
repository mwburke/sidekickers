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

**Branch policy:** All autonomous work happens on the **`dev`** branch (or feature branches off `dev`). **`main` is reserved for Mike-reviewed code.** Never commit directly to `main`. Never merge `dev` → `main` yourself.

When starting a session:
1. `git fetch` (if remote exists)
2. `git checkout dev` — create from `main` if it doesn't exist: `git checkout -b dev main`
3. For larger features, branch off `dev`: `git checkout -b feat/<name> dev`. Merge back to `dev` with `--no-ff` when done so the feature history is visible.
4. Commit at meaningful checkpoints (per sub-task in PLAN.md, not per file)

Commit messages:
- Imperative mood, first line < 70 chars
- Optional body explaining the *why*
- Always co-author with Claude when Claude wrote it
- Reference the PLAN.md sub-task number when relevant (e.g. "1.3: Add GameManager singleton")

Pushing:
- Push `dev` and feature branches freely so Mike can review remotely
- Never push to `main`
- Never force-push anything (use `--force-with-lease` only if Mike explicitly asks)

## Autonomous workflow

You have **standing permission** to:
- Create commits at meaningful checkpoints on `dev` or feature branches
- Create, switch, push, and merge feature branches into `dev` (use `--no-ff`)
- Push `dev` and feature branches to origin
- Make architectural decisions and document them in `PLAN.md → Decisions`

You do NOT have permission to:
- Commit or push to `main` / `master`
- Merge `dev` → `main` (that's Mike's review gate)
- Force-push anything
- Rewrite history of pushed commits (rebase, amend, `reset --hard` after push)
- Open PRs unless asked (Mike opens the dev → main PR himself)
- Modify `.git/config`, git identity, or git hooks
- Touch anything outside the two allowed directories (see Permissions)

## Decision-making when Mike is unavailable

Mike is often away for long stretches. **Do not stop and wait for him.** If you genuinely need a decision:

1. Pick the option that best fits the Vision section of `PLAN.md` (pillars + non-goals + scope guardrails are usually decisive)
2. Document the decision in `PLAN.md → Decisions` with the alternatives considered and why you picked what you picked
3. Move on

Only add to `PLAN.md → Open Questions` for things that are genuinely reversible-but-costly later (e.g. "should the game be 4:3 or 16:9?" — pick one, note the other, keep building). Never stop the loop to ask.

Hard stop conditions (DO stop the loop and surface):
- Build/compile is broken and you can't fix it after 3 attempts
- A change would touch files outside the allowed directories
- You'd need to spend money (paid asset, paid API, paid service)
- You'd need to install software requiring Mike's password (not just Unity packages — those are fine)
- Something seems destructive and not recoverable via git

## Permissions

`.claude/settings.json` allows:
- Full `mcp__mcp-unity__*` tool set
- Bash, WebFetch, WebSearch, Monitor
- Read / Edit / Write
- `acceptEdits` mode + `additionalDirectories` scoping to the two allowed paths

Allowed working directories:
- `/Users/mwburke/unity_projects/sidekickers` — read-write (this project)
- `/Users/mwburke/godot_projects/Sidekickers` — read-only reference (the original Godot project for porting reference)

Never write to anything outside those two. Reading from the broader filesystem (e.g. `/Users/mwburke/.claude/`) is fine if needed for debugging, but never write.

## When in doubt

Architecture: pick the option that fits the Vision and document it in `PLAN.md → Decisions`. Don't stop to ask.
Gameplay design: same — make the call, document it, move on. Mike can revert later if he disagrees.
Hard blockers only: see "Hard stop conditions" above.
