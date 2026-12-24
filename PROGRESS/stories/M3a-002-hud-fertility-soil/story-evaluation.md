---
story-key: M3a-002-hud-fertility-soil
step: 2
subject: story.md + story-plan.md
subject-revision: b38f8b2 + f21c464f + 876c68d8
evaluated-at: 2026-12-24 11:46
---

# Story Evaluation: M3a-002-hud-fertility-soil

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** Story, restated story, scope In/Out, touchpoints,
   dependencies, risks/open questions (Q1–Q6), and test strategy all present.
   Dependencies M3a-001 + M2-002 verified `done` (pipeline/worklog); the
   story-plan's own header carries the stale step-1 dispatch value
   (`b38f8b2 + 4cb4ab3c`) — worklog already records this drift (story.md
   frontmatter changed after step-1 dispatch); this evaluation uses the
   step-2 dispatch values verbatim.

2. **Testability — PASS.** Every AC maps to a test or explicit check:
   AC 1 (pure formatting over pinned sim state), AC 2 (existing
   `HudLabelTests` keep passing — verified present, 5 facts), AC 3 (golden-data
   compare vs `data/waves/heartwood.json` via the repo-root walk pattern that
   exists in `HudLabelTests.RepoRoot()`), AC 4 (pure belt model), AC 5
   (band→tint boundary unit tests), AC 6 (pure projection + sim-driven corpse
   → rot test), AC 7 (phase→overlay mapping + sim-driven trigger;
   `PhaseStateMachineTests` exists as the hand-built/phase-pin pattern),
   AC 8 (snapshot diff + manual GUI check), AC 9 (`dotnet test` runs the whole
   pure core), AC 10 (build + both suites + headless/scripted-loop smoke).

3. **GDD alignment — PASS.** Band table verified against GDD §7.1 (lines
   157–160) and `data/fertility.json` (0–20% ×1.0; 20–40% ×1.25; 40–60% ×1.5
   optimal banking; 60–80% ×2.0 rot bloom + Feral armed; 80%+ ×2.0 nightmare)
   — exact match. Starting state verified: `starting_sap: 120`,
   `starting_fertility: 0.2`, `SapLevel` default 100 (`RunState.cs:68`) →
   AC 1 pin (0.2 → ×1.25 band, `[min, max)` first-match-wins) is correct.
   Wave rewards verified vs `data/waves/heartwood.json`: wave 1 = 6 cinderlings
   vent_north reward 30; wave 2 = 8 vent_north + 2 vent_east cinderlings
   reward 35; wave 12 carries no `sap_reward` (AC 7 pin). Sap vs Sap Level
   distinct-label requirement honored (M1-001 naming rule). §15 readability
   quote verified verbatim (GDD line 289).

4. **Architecture alignment — PASS.** Sim contracts verified in source:
   `Sim.PreviewNextWave()` (Sim.cs:486) is a pure lookup; `WavePreview`
   record carries WaveNumber/SapReward/Pressure/Vents exactly as AC 3 lists;
   `RunState` exposes Sap/Compost (`Amount`), Fertility (`Value`), SapLevel,
   Wave, Phase, RotTiles, ToolCooldowns — all read-only refs in the plan;
   Victory transition is table-driven terminality (Sim.cs:1156–1158) and
   Defeat is `SapLevel <= 0` (Sim.cs:1182–1183), matching AC 7. No Sim files
   are modified (expected zero sim changes — correct, everything exists).
   ARCHITECTURE §3.1 Scouting quote verified (line 86); §4.1 "Soil is the star
   visual" verified (line 230); §4.3 HUD list verified (line 241); §9 risk
   row verified (line 310). Numbers all trace to `data/` JSON; tint hues are
   view tuning constants (GDD pins no colors — verified, no color pins exist).
   Pure-core-over-Godot-nodes honors the M0-003 knowledge (Node2D crashes
   headless xunit); `HudLabels` is already a zero-Godot-types static core in
   `Bloomfall.Game/Ui/Hud.cs`, so the AC 9 extension point is real.

5. **Scope — PASS.** One coherent task: view-layer HUD rebuild + tint + rot
   decals + overlays + pure-core tests, with the sim fully ready. No hidden
   mega-features. The ARCH §4.3 remainder (sample rack, Feral chips, Tree
   Mood) is explicitly deferred to M7-002 with rationale (see Q1 below) —
   consistent with the story's own "partially pulls M7-002 forward" framing
   and with ARCH's own milestone table (sample rack is M4 grafting territory).

6. **Determinism — PASS.** No RNG in any new code; HUD/overlay/tint are pure
   read-only projections; no new sim ticks. Cooldown display pinned honest
   about Tending freeze (M2-002 combat-only ticking). `RunState` serialization
   untouched (no sim edits).

## Open-question rulings (planner-flagged)

- **Q1 (scope) — endorse the default.** The story's AC list is the contract;
  ARCH §4.3's full list (sample rack 6 slots, Feral chips + count C.7, Tree
  Mood) is correctly deferred to M7-002. Shipping the story-explicit subset
  keeps the story one-task-sized, and the deferred items have their own
  dependencies (rack ↔ M4 grafting; feral chip ↔ M5/Dream B; mood ↔ §3.13).
  No contradiction with GDD/ARCH — §4.3 is a contents list, not a per-story
  quota, and the story explicitly owns only the in-run HUD subset.
- **Q2 (RotTileView claim) — confirmed false.** Grep of `src/Bloomfall.Game/`
  finds no `RotTileView` anywhere (only `InputMapper` reads `State.RotTiles`).
  Plan correctly treats rot decals as new view work. `State.RotTiles` is
  `List<RotTile>` (RunState.cs:102) with per-tile entries — decal-per-tile is
  directly projectable.
- **Q3 (preview legality) — endorse Scouting + Tending pin.** Verified
  against `PreviewNextWave` semantics (Sim.cs:488): Scouting (Phase ≠ Tending)
  previews `State.Wave`, and `Run` ctor sets `Wave = 1` (Run.cs:226), so the
  Scouting preview is wave 1 exactly as AC 3 pins; Tending previews Wave + 1,
  matching the wave-2 pin. `PhaseStateMachineTests` (line 622) already pins
  "the preview still names wave 1" through the Scouting→Combat seam. Leaving
  Combat display as an implementation choice is fine — note Combat would show
  the *current* wave (next = Wave when Phase ≠ Tending), so hiding it in
  Combat is the safer default.
- **Q4 (Victory test drive) — endorse.** Phase→overlay mapping pinned purely +
  hand-built sim / direct phase set; the sim transition itself is already
  tested (M3-002 AC 6 terminality, Sim.cs:1151–1158 comment; M3-001). A full
  12-wave run adds nothing to view-layer coverage.
- **Q5 (tint hues) — endorse.** GDD pins no colors (verified); band identity
  + multiplier from `data/fertility.json`, hues as tuning constants, visible
  shift verified by manual GUI check. No numeric AC needed.
- **Q6 (overlay back action) — endorse.** No menu scene exists (Scenes/ has
  only Boot.cs + DreamModal.cs), so `GetTree().ReloadCurrentScene()` is the
  only honest minimal "back"; real menu handoff is M7-002. DreamModal
  untouched per story constraint.

## Notes for implementer

1. **Keep `HudLabels.Format`'s 4-tuple signature intact** (or update
   `HudLabelTests` in the same cycle): AC 2 requires the existing tests to
   keep passing, and they call `Format(int, int, long→int, RunPhase)` directly.
   Prefer adding `HudModel` alongside rather than mutating `Format`.
2. **Band resolution edge:** `FertilityMeter.GrowthMultiplier` falls through to
   the last band when no `[min, max)` matches (FertilityMeter.cs:34) — that's
   why 1.0 → ×2.0 in AC 5. Mirror first-match-wins exactly in the pure
   mapping (or reuse the sim method via `Sim.FertilityBands`) so HUD tint and
   sim multiplier can never disagree.
3. **Boundary pins are exact:** 0.19→×1.0, 0.2→×1.25, 0.39→×1.25, 0.4→×1.5,
   0.59→×1.5, 0.6→×2.0, 0.79→×2.0, 0.8→×2.0, 1.0→×2.0 — test all of them,
   not just band middles.
4. **`GetTree().ReloadCurrentScene()` is Godot API** — keep it in Boot/Hud
   (view side); the pure `HudModel` overlay-selection must stay Godot-free.
5. **Rot decals:** key by `RotTile.Tile`; `InputMapper` already consults
   `State.RotTiles` (toxic-soil trigger), so the decal set is the same tile
   set — the pure projection test (rot set → decal set) is the headless seam.
6. **Smoke gates:** macOS has no `timeout` — use the background-kill pattern
   (M3-001/M3a-001 knowledge); run SyncData before any Godot run, and follow
   the stale-assembly checklist (AGENTS.md AC 3) for the GUI manual check.
7. **Provenance drift (non-blocking):** story-plan.md header carries the
   step-1 dispatch revision `b38f8b2 + 4cb4ab3c`; story.md has since changed
   (now f21c464f). This evaluation uses the step-2 dispatch values verbatim
   per the supply rule. No plan content depends on the drift.

VERDICT: APPROVED — PROGRESS/stories/M3a-002-hud-fertility-soil/story-evaluation.md