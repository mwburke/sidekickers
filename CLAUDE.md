# Claude session instructions

## Read these first, every session

1. **`PLAN.md`** — the ONLY source of truth for what's done, in progress, and next. Read it before touching code. It is the plan. Do not maintain a separate mental model.
2. This file (`CLAUDE.md`) — project conventions below.

## The loop rule

**PLAN.md drives execution.** The loop prompt is just an entry point — the real instructions live in PLAN.md.

Each iteration:
1. Read PLAN.md.
2. Find the **first unchecked step** (first `- [ ]` item in the current phase).
3. Execute that step and nothing else.
4. **Check it off in PLAN.md (`- [ ]` → `- [x]`) before starting the next step.** This is what keeps the document and reality in sync. Do not batch-check; check immediately after the step is done.
5. Return to step 1.

This means if the loop is interrupted mid-session, the document reflects exactly which steps completed and which didn't.

## Maintaining PLAN.md

- **Checkbox discipline:** check off a step the moment it is done, before moving on. Never leave a completed step unchecked.
- **Architecture decisions:** add to `Decisions` section immediately when made. Don't defer to end of session.
- **Session log:** append a short note at the end of each session (date + what changed).
- **Open Questions:** only for decisions that are genuinely reversible-but-costly to change later. Everything else: decide and document, don't ask.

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
