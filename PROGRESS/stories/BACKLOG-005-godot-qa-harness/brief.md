---
story-key: BACKLOG-005-godot-qa-harness
step: 1
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/story.md
subject-revision: ff62309 + b6bd3f5f
produced-at: 2026-12-26 12:00
---

# Brief: BACKLOG-005-godot-qa-harness

## Story

Build a scripted QA harness in the Godot build so step 6b manual QA can drive the
game deterministically: `--qa-script <file>` (seed / advance / place / dump-state
actions), `--qa-screenshot <path>` (viewport PNG via `get_image().save_png()`),
canonical `RunState` JSON dumps, byte-identical determinism, a Godot-editor-PID
pre-flight, and a `sdlc-manual-test` skill update making harness cases the default
execution mode. Pure-core parser/dispatcher (ViewMath/InputMapper pattern) so
xunit tests it without the scene tree; Boot.cs is the Godot-side wiring.
Full draft: `PROGRESS/stories/BACKLOG-005-godot-qa-harness/story.md`.

## Acceptance criteria

1. `--qa-script <file>` flag + pure-core script parser. Actions: `seed <int>`,
   `advance <ticks>` (fixed-delta `Sim.Advance(TickClock.Dt)`), `place <organ> <x> <y>`
   (mapper→`Sim.PlantOrganism` seam; `<organ>` validated against `data/frames.json`,
   default organ `thorn`), `dump-state <path>`. Unknown/malformed line → hard error
   with line number, non-zero exit. Zero-Godot-types core; Boot.cs only wiring.
2. Seed override precedes `Run` construction: script (at least its `seed` line)
   parsed before `new Run` in `_Ready`; default seed 1234; `seed` must be first.
3. `--qa-screenshot <path>`: capture after the script's final action (or after
   `--qa-ticks <n>` with no script; else first frame) via
   `GetViewport().GetTexture().GetImage().SavePng(path)`; valid PNG headless and
   GUI; script action set reaches the four BIBLE §9 states.
4. `dump-state` writes `RunCheckpoint.CaptureJson(run)` — canonical schema-v1
   envelope; round-trips through `RunCheckpoint.Restore`.
5. Determinism: same script + seed ⇒ byte-identical dump JSON (test runs the
   harness twice over a real `Run` and compares bytes).
6. Headless tests in `tests/Bloomfall.Game.Tests`: end-to-end script run against a
   real `Run`, exact tick counts, dump round-trip, determinism, line-number errors;
   plus Boot.cs source-text pins (SpriteQaHookTests pattern).
7. Godot-editor-PID pre-flight: detect running editor processes, fail loudly with
   the offending PID(s) (documented `pgrep` command in the skill; Boot.cs logs a
   `Bloomfall QA preflight` line when QA flags are active).
8. `.opencode/skills/sdlc-manual-test/SKILL.md` updated: harness cases become the
   default execution mode; log-grep/`screencapture` cases remain as fallbacks.

## GDD excerpts

No GDD game numbers are touched (script format is tooling; no `data/` changes).
The only pinned content ids: enemy/frame ids come from `data/frames.json` array
order (M3a-001 knowledge: `FrameCatalog.All` is unordered — never derive order
from it); compost-per-stage feed amount = `data/fertility.json`
`feeding.compost_per_growth_stage` (10, used by `--sprite-qa` precedent).

## Architecture constraints

- ARCHITECTURE §1: `Bloomfall.Sim` stays untouched (net8.0, zero Godot); the
  harness lives in `src/Bloomfall.Game` (Godot.NET.Sdk, net10.0). Sim diff must
  be empty — `Run(int seed, string? dataRoot)` already accepts any seed.
- Determinism (ARCHITECTURE §3): seeded `Rng`, fixed 60 Hz `TickClock.Dt`; the
  scripted path uses fixed-delta `Advance` exactly like Boot's `ScriptedStep`
  (no frame-count/wall-clock dependence).
- `RunState` fully serializable (mercy checkpoint / replay depend on it) —
  `RunCheckpoint.CaptureJson` / `Restore` (schema v1: seed, tick, map blocked
  bitmap, RunState, sim transients, main + 5 named RNG streams) is the existing
  canonical serializer; reuse, don't fork.
- AGENTS.md: Node2D/scene-tree code crashes headless xunit — keep parse/dispatch
  in a pure core; Boot.cs is the only Godot-side wiring (M3a-001 InputMapper pattern).
- Data root: `res://res/data` (SyncData output) with repo-root fallback — keep
  Boot's existing resolution for the harness.

## Consistency notes

None relevant (no doc contradictions touched; `CONSISTENCY_AUDIT.md` untouched).

## Knowledge

- `2026-12-m3a-001-playable-loop-input.md` (game/input, game/scenes, tests/game):
  InputMapper pure seam pattern — zero-Godot-types mapper emits `GameCommand*`
  records; Boot.cs is the only Godot wiring; 22 xunit tests run without Node2D.
  Frame order from `frames.json` array order, never `FrameCatalog.All`.
- `2026-12-m3a-003-25d-view-conversion.md` (game/view, game/scenes): 2.5D Node3D
  stack, 64 px/tile, ortho camera; sim untouched during view work.
- `2026-12-m3a-007-25d-depth-pass.md` (game/view): depth pass, sim diff empty —
  precedent that view stories keep `Bloomfall.Sim` untouched.
- `2026-12-vis-004-juice-pass.md` (game/view, game/scenes): `--sprite-qa` hook
  (Boot.cs, seed 1234, seeds 7 enemy types + bulb fed to s2); **no in-code
  screenshot hook existed** — GUI evidence used timed `screencapture -x` under
  `caffeinate` (run 1 caught the desktop). Combat-gated `_animTime` clock.
- `2026-12-backlog-004.md`: provenance header protocol — copy dispatch-time
  HEAD sha + sha256-first-8 verbatim; orchestrator verifies.
- `2026-12-m0-003-godot-grid-view.md`: `res://` maps to project root → runtime
  data path is `res://res/data`; SyncData before Godot builds; `project.godot`
  `C#` features entry required for editor script attach; GodotSharp 4.8 API gaps
  (verify against SDK before pinning API names).

## Touchpoints

- `src/Bloomfall.Game/Scenes/Boot.cs` — flag detection (`OS.GetCmdlineUserArgs`),
  `_Ready` reorder (script parse before `new Run`), `_Process` scripted execution,
  screenshot capture, pre-flight log line. Existing hooks to mirror: `--scripted-loop`
  (fixed-delta `ScriptedStep`, 4000-tick budget precedent), `--sprite-qa` (state seeding).
- `src/Bloomfall.Game/` new file — pure-core QA script parser/dispatcher (suggested
  `View/QaScript.cs` or `Scenes/QaScript.cs`).
- `src/Bloomfall.Sim/RunCheckpoint.cs` — read-only: `Capture`/`CaptureJson`/`Restore`.
- `src/Bloomfall.Game/Input/InputMapper.cs`, `View/ViewMath.cs` — read-only patterns.
- `tests/Bloomfall.Game.Tests/` — new `QaScriptTests` + fixtures; `SpriteQaHookTests.cs`
  is the source-text-pin template.
- `.opencode/skills/sdlc-manual-test/SKILL.md` — default-mode + pre-flight update.

## Verification commands

```bash
dotnet build BLOOMFALL.sln
dotnet test tests/Bloomfall.Game.Tests          # QaScriptTests + existing pins
dotnet test tests/Bloomfall.Sim.Tests           # regression (sim diff must be empty)
git diff --stat -- src/Bloomfall.Sim            # must be empty

# Headless harness proof (after SyncData + build):
dotnet run --project tools/SyncData
cd src/Bloomfall.Game && timeout 30 /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . \
  -- --qa-script <fixture> --qa-screenshot /tmp/qa.png 2>&1 | tee qa.log
# Expect: exit 0/124, dump-state JSON valid (schema_version 1), PNG file exists.

# Editor-PID pre-flight (mechanical check):
pgrep -fl "Godot"   # editor running → non-zero/loud PID list per skill recipe
```

Golden 1152×648 pixels are GUI-mode only (step 6b); headless PNG validity is the
hard headless criterion (Risk 1: headless rendering may be blank).
## Visual digest (step 1b — pins this story uses)

- §1: ortho cam, pitch 50°/yaw 10°, Size 1045.985 @ 1152×648; 64-px tile →
  ~39×25 px diamond; px/unit 0.61951. Readability: tell-apart must survive it.
- §2: z-layers ground [−16,0] < markers +1 < soil tint +2 (α 0.5) < rot +3.
- §3: lane #574229 vs base #21291F (Δ ≥ 8/255, GridContrastTests); fertility
  tints #b0a18c/#6e7a30/#5c4a1e/#3e6b1f/#1e7a3c; Heartwood warm-amber env.
- §5: `_animTime` advances only in Combat (Boot.cs:491) — Tending freezes world
  idle motion; stage pop 0.25 s overshoot→settle; death morph shrink/fade.
- §6: default window 1152×648; belt = 7 slots; nested Controls need explicit
  Size; diegetic rejection cues over text hints.
- §9: golden PNGs 1152×648 for wave-combat / tending-hud / high-fertility-rot /
  modal-open; today captured via `--sprite-qa` + `screencapture -x`;
  `--qa-script`/`--qa-screenshot` land with BACKLOG-005.
- data pins: dreams on waves 2/6/10 (waves/heartwood.json); rot_bloom_threshold
  0.6, starting fertility 0.2, corpse decay +0.04 fertility (fertility.json);
  feed amount 10/stage (compost_per_growth_stage); default seed 1234 (Boot.cs).
