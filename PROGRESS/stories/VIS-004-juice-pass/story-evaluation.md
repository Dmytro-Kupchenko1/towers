---
story-key: VIS-004-juice-pass
step: 2
subject: PROGRESS/stories/VIS-004-juice-pass/story.md + PROGRESS/stories/VIS-004-juice-pass/story-plan.md
subject-revision: 897733a + 04221022 + c119bd41
evaluated-at: 2026-12-26 11:02
---

# Story Evaluation: VIS-004-juice-pass

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries the user story, 2026-12-25 visual-audit
   context, 7 draft ACs, and constraints; story-plan.md restates the story, refines to
   9 numbered ACs, and adds scope in/out, touchpoints, dependencies & constraints,
   7 risks/open questions, and a suggested test strategy. Nothing missing.

2. **Testability — PASS (one note).** ACs 1–4 map to pure-math tests (phase-seed
   divergence, sinusoidal oscillation, tween overshoot→settle, monotonic morph curve,
   tracer orientation/length pins); AC 6 defines the pure-helper test surface; AC 7 maps
   to `ViewSync.TotalCreated` flatness tests (ViewPoolTests pattern); AC 8 to build/test/
   log contract + headless smoke gate; AC 9 to GUI evidence. AC 5 (Soloist gray-organ
   overlay) is testable but is not explicitly named in the test strategy's source-pin
   list or in AC 9's evidence items — see Notes for implementer. Not a blocker: the
   overlay is a scene-tree addition covered by the SpriteQaHookTests/SceneBindingTests
   pin pattern the plan cites.

3. **GDD alignment — PASS.** Breathing = scale respiration, explicitly *not* vertical
   bobbing (GDD §12 Art, line 250); death→visible compost pile (§12 VFX, line 254);
   Soloist gray-organ overlay matches Appendix B wave 12 (lines 443–444: "it sprouts a
   gray version of the player's organ on its body"); vent coords (12,0)/(23,8) verified
   in `data/maps/heartwood.json`; no new game numbers (juice timing = presentation
   constants, ViewMath precedent). The M6-001 placeholder (gray thorn) is consistent
   with CONSISTENCY_AUDIT M7 row (copy = single highest-DPS organ — that is M6-001's sim
   mechanic, `todo`; the view-side placeholder with a recorded hand-off is the correct
   deferral). No relevant pile/leak contradictions in CONSISTENCY_AUDIT.

4. **Architecture alignment — PASS.** All touchpoints live in `Bloomfall.Game`
   (View/, Scenes/Boot.cs, res/sprites/, tests); sim core untouched (stage via
   `GrowthStage`, death via view release, piles via `State.CorpsePiles`, vents via map
   data — all verified in source). Pure JuiceMath/ViewMath helper follows the ViewMath
   precedent (zero Godot types, "float trig is view projection only"). ARCHITECTURE §4.1
   (line 231: sprout/unfurl/wilt VFX, GPUParticles spores/ash) and §7 (line 282: pooled
   views, no per-frame allocations in ViewSync) honored via AC 4/AC 7; §8 M7 exit
   criterion (line 299) names the juice pass this story owns. Anim clock mirrors the
   verified `Sim.Advance` Combat gate (Sim.cs:951–954), so Tending freezes idle motion.

5. **Scope — PASS.** One task, view-layer only; full lane justified (>2 source files).
   Nine ACs are each thin presentation additions (scale oscillation, one tween, one morph
   ghost, one tracer, particle emitters, one overlay sprite); no hidden mega-feature.
   Out-of-scope is explicit (sim core, M6-001 sim mechanic, Feral rules, VIS-002 art,
   VIS-005, audio). Risks 4–7 (GPUParticles headless proof, morph pool discipline,
   Sprite3D anchor-vs-scale trap, standalone pile art) are correctly identified with
   fallbacks.

6. **Determinism — PASS.** No new RNG streams and no unseeded `System.Random`: breathing
   phase seeds derive deterministically from entity identity (tile coords / enemy id);
   the anim clock is a pure Combat-gated accumulator. View juice is presentation float
   math per the ViewMath precedent.

## BACKLOG-005 (`--qa-script`) resolution — acceptable, no revision needed

The draft story AC itself offered "`--qa-script`-driven (or `--sprite-qa`)"; the plan
picks the tooling that actually exists. Verified: `--sprite-qa` is a real, proven GUI
hook (Boot.cs:317–340) that seeds all 7 wave-reachable enemy types — including the
soloist — at the two vents, plants a bulb at (11,8), and sets up a screenshot window.
That is sufficient to capture AC 9's breathe-offset / stage-pop / death-morph evidence
(and the Soloist overlay). The plan flags the BACKLOG-005 gap in impl-report and
commits to re-planning onto the harness if BACKLOG-005 lands before step 6b. This is
the correct resolution, not a gap to revise.

## Notes for implementer

1. **AC 5 coverage (only real gap):** add an explicit check in the step 3 plan — either
   a source pin that the Soloist view node carries a gray-organ overlay child, or a
   `--sprite-qa` screenshot of the soloist (the hook already seeds one). Currently AC 5
   appears in neither the test-strategy pin list nor AC 9's evidence items.
2. **Baseline re-verify:** Game.Tests baseline 129 matches the latest knowledge entry
   (m3a-007: 120 → 129); re-confirm at step 5 since no newer knowledge records a
   different count.
3. **Current pile art is a single brown placeholder quad** (ViewSyncNode.cs:357–394,
   `ViewPlaceholders.Quad("Mound", 48f, 24f, brown)` scaled by Members) — AC 3's
   "not a single flat rectangle" is well-grounded; new pile sprite or mesh stack,
   standalone (VIS-002 is `todo`).
4. **Sort order:** new tracer quads / morph ghosts / particles must respect the
   transparent-pass `ViewSpriteMaterial` RenderPriority 10 contract (ViewSyncNode.cs:
   170–183, VIS-001 BUG-01/02 lesson) — the plan already names this.
5. **Sprite path convention:** SyncData copies `data/` only; new sprites belong under
   `src/Bloomfall.Game/res/sprites/` — the plan flags verifying this in step 3.
6. **Cosmetic doc note:** story/brief cite "GDD §Art/§VFX" — these are the bold lead-ins
   inside GDD §12 Style & Audio Direction (lines 250/254); line numbers are correct.
7. **Leak fallback verified:** leaked enemies are consumed with Sap damage and no
   `CorpsePile` (Sim.cs:1108–1117); deaths record piles (Sim.cs:1420–1423,
   RecordCorpseDeath). AC 3's plain shrink/fade fallback for pile-less leaks is correct.