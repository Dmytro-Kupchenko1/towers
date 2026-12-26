# Wave-1 Playable Slice Plan — "first wave is enough"

**Author:** game-dev architect (orchestrator) · **Date:** 2026-12-26
**Baseline:** M0→M3a done + VIS-001/003/004 merged. Build green; 485 tests (309 Sim + 176 Game) pass.
**Verified state (2026-12-26):** headless `--scripted-loop` plants a bulb, clears wave 1
(6 cinderlings, vent_north), banks 30 Sap, parks Tending, Ready → wave 2. GUI movie capture at
t=4 s / t=12 s (`PROGRESS/shared/WAVE1-SLICE/baseline/`) shows the real current look.

---

## 0. What "playable and looking good, wave 1" means here

The loop already exists and is deterministic. The slice closes the gap between *systems that
work* and a *game a player enjoys for ten minutes*:

1. **The map reads as a place** — painterly ground, lanes/vents/root nodes distinguishable
   (VIS-002), and the Heartwood reads as the living tree it is (VIS-006).
2. **Entities read at the 39×25 px diamond budget** — enemy silhouettes, vent telegraphs and
   corpse piles survive the pitched ortho fit on textured ground (VIS-007).
3. **The interface is grown, not drawn** — bark panels, seed-pod belt, display font (VIS-005).
4. **The game has a voice** — first audio: SFX for the wave-1 beat set + ambient bed, wired
   through the dead `EventBus` seam (M7-005).
5. **A player can start and understand** — title screen → run, and a first-minute hint chain
   that teaches plant → feed → Ready without a manual (M7-006, M3a-008).
6. **Wave 1 is winnable and staged** — a competent play kills all six Cinderlings with zero
   leaks (M1-005), and the first minute uses both lanes with telegraphed groups and visible
   beats instead of one column of blobs (M3a-009).
7. **The game fills the screen** — borderless fullscreen + windowed modes with a HiDPI-safe
   camera fit and picking (M7-007).
8. **The look is verifiable** — scripted screenshot harness so "looks good" is evidence, not
   opinion (BACKLOG-005, enabler).

## 1. Current-state audit (evidence)

| Area | State | Evidence |
|---|---|---|
| Wave-1 loop | Works E2E headless + GUI | `/tmp` scripted-loop log: wave 1 cleared, wave 2 active |
| Ground | One map-wide tint quad (α 0.5) washes 24×16 into a single olive slab; lane ≈ invisible | baseline captures t=4 s |
| Heartwood | Green 0.9-scale marker box at (12,8) — indistinguishable from the 8 root-node markers | baseline t=4 s; `GridRenderer` albedo table |
| Enemies | Cinderlings = muddy brown blobs on olive; husk/corruptor unreadable at diamond budget | baseline t=4 s/t=12 s |
| HUD | Default chrome: white labels on nothing, gray belt slots, tiny meter; dev "Tick" label | baseline t=4 s |
| Audio | **None.** Zero `AudioStream*` in repo; `Sim/Core/EventBus.cs` unused (dead seam) | grep |
| Entry | `Boot._Ready` hardcodes seed 1234, drops straight into Combat; no title | Boot.cs |
| Onboarding | Hints only on command rejection; no guidance chain | Boot.Report |
| Wave-1 killability | **Structural leaks:** thorn rng 4 covers the lane only ~2 tiles before the Heartwood; 1 bulb exposes each cinderling ≈1.7 s ≈ 1 kill/1.6 s vs 2 spawns/s; starting Sap 120 = max 3 bulbs; even perfect 3-bulb play is marginal | numbers + baseline captures |
| Wave-1 staging | One vent, one lane, uniform 0.5 s trickle; east lane + half the map empty for the whole first minute | waves/heartwood.json + baseline |
| Display | Fixed default window (1152×648), no fullscreen/windowed modes, no HiDPI verification | project.godot + grep |
| QA look | Desktop `screencapture` only; `--qa-screenshot` absent | BACKLOG-005 todo |

## 2. Stories in the slice

| Key | Title | Lane | Depends on | New/Existing |
|---|---|---|---|---|
| VIS-002-ground-tile-art | Painterly ground — map stops being a flat slab | full | — | existing todo |
| VIS-005-hud-bark-theme | HUD grown, not drawn — bark/seed-pod kit | full | — | existing todo |
| VIS-006-heartwood-tree-presence | The Heartwood reads as a living tree | full | — | **new** |
| VIS-007-combat-readability-pass | Entity/vent/corpse readability at the diamond budget | full | VIS-002 | **new** |
| M7-005-wave-one-audio-slice | First audio — SFX beat set + ambient bed via EventBus | full | — | **new** |
| M7-006-minimal-title-run-setup | Title screen → begin run (seed passthrough) | full | — | **new** |
| M3a-008-first-minute-onboarding | Hint chain plant→feed→Ready + diegetic feedback | full | — | **new** |
| M1-005-wave-one-killable-tuning | Wave 1 killable: bot play = 0 leaks, naive play bleeds | full | — | **new** |
| M3a-009-wave-one-choreography | Both lanes, telegraphed groups, first-pile + leak beats | full | M1-005 | **new** |
| M7-007-fullscreen-display-modes | Borderless fullscreen + windowed + HiDPI-safe fit | full | M7-006 | **new** |
| BACKLOG-005-godot-qa-harness | `--qa-script`/`--qa-screenshot`/state dump | full | — | existing todo (enabler) |

Out of slice (still todo, later waves of the MVP plan): M4 grafting, M5 ferals, M6 boss/mercy/
full tutorial beats, M7-001..004 meta, VIS-002's rot-decal texture is inside VIS-002.

## 3. Sequencing

| Wave | Stories | Gate |
|---|---|---|
| 1a | BACKLOG-005 ∥ M1-005 ∥ VIS-002 ∥ VIS-005 ∥ VIS-006 | now (dependency-free; harness first in batch upgrades all evidence) |
| 1b | M7-005 ∥ M7-006 ∥ M3a-008 | night-shift cap 5 |
| 2 | VIS-007 ∥ M3a-009 ∥ M7-007 | VIS-002 / M1-005 / M7-006 merged respectively |

Batching respects the night-shift cap of 5 and the declared deps: BACKLOG-005 and M1-005 lead
because every other story's evidence and feasibility numbers depend on them. M3a-009 waits for
M1-005 (same wave table + feasibility numbers); M7-007 waits for M7-006 (title options row).

## 4. Slice Definition of Done

- [ ] Boot → title → Begin → wave 1: plant, feed, harvest, Ready all discoverable without docs.
- [ ] Bot play (3 bulbs, sensible nodes) clears wave 1 with **0 leaks**; 1-bulb play leaks ≥ 3
      (mechanical feasibility test, M1-005).
- [ ] Wave 1 stages on screen: both lanes active, telegraphed groups, first pile + leak beat (M3a-009).
- [ ] Fullscreen borderless play works with correct fit + picking; windowed mode still green in CI (M7-007).
- [ ] Ground reads painterly per kind with per-tile variation; band tint stays readable (VIS-002 pins).
- [ ] Heartwood tree visible, dominant, breathing; sap-level state legible on the tree.
- [ ] Wave-1 enemy silhouettes + vent telegraph + corpse piles pass the squint/diamond test on textured ground.
- [ ] HUD/DreamModal/Title on the bark kit; zero default gray chrome in wave-1 states.
- [ ] Audio: plant/fire/hit/death/leak/wave-clear/freeze-sting beats audible in a GUI run; log proves triggers.
- [ ] Golden evidence at 1152×648 for wave-combat / tending-hud / title via BACKLOG-005 harness.
- [ ] Existing gates stay green: build, 3 test suites, headless smoke (`--scripted-loop` wave-1 clear), AssetImportGuard.
- [ ] Step 6c visual-critic APPROVED on the four golden states.

## 5. Risks

| Risk | Mitigation |
|---|---|
| Contrast pins (lane-vs-base Δ ≥ 8/255) break when ground gets textured | VIS-002 re-pins mechanically; VIS-007 adds entity-vs-ground pins in tests |
| Audio assets: no pipeline exists | M7-005 commits a small synth-generated set with provenance in worklog; no external deps |
| Title scene switch breaks CI godot-boot greps | M7-006 keeps Boot as main scene with a title overlay gate + `--auto-begin`; scripted-loop auto-begins |
| Parallel stories thrash shared view files (Boot.cs, Hud.cs, waves/heartwood.json) | Sequencing batches + lane contracts: each story owns disjoint view files; Boot.cs edits confined to M7-006/M7-007/M3a-008 (merge order M7-006 → M7-007/M3a-008); wave-table edits confined to M1-005 → M3a-009 |
| Balance re-tune breaks later waves or GDD intent | M1-005 bot harness extends to waves 2–4 as smoke; deltas recorded worklog/audit-style per M3-002 precedent |
| Fullscreen fit/picking regressions at odd aspects | M7-007 pure round-trip tests at two viewports + Retina GUI evidence; CI stays windowed-default |
| Onboarding hint chain vs M6-002 beat framework overlap | M3a-008 chain is a pure projection subset; M6-002 replaces it wholesale later (noted in story constraints) |