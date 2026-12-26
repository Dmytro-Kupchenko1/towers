# Escalation: VIS-003-environment-repin

## When / which step
Step 6b (manual QA), final re-run — 2026-12-26. Max-2-loops rule reached: step 5
was re-dispatched twice (loops 1 and 2), and both QA re-runs failed.

## Situation
The story re-pins the view-layer environment to a warm Eternal-Summer look (AgX
tone map, warm glow/fog, angled key light, SSAO, re-derived AmbientCompensation,
deliberate contrast re-pins). The rig itself is in good shape — warm background,
depth fog, lane contrast, marker hue separation, vent ember glow, and all headless
pins/suites pass (Sim 309 / Game 149 / Tool 58). Three MAJOR visual criteria still
fail on the shipped fog-on frame after two fix rounds.

## What was tried
- **Loop 1 (step 5) → QA loop 2:** fixed the cool fog wash (BUG-01 FIXED: density
  0.0008 → 5e-5, warm FogLightColor) and attacked SSAO/marker hue. QA FAIL: lane
  contrast compressed to 5.0 (BUG-04), seams 1.8 < 2 (BUG-05), vent ring inverted
  (BUG-06), marker hue flip persisted fog-on (BUG-07).
- **Loop 2 (step 5) → QA final:** LaneColor lift + fog thinning (BUG-04 FIXED:
  lane_east 19, lane_north 45), SeamGap 8f, SSAO 20/3.0, VentColor darken, albedo
  G/R lifts 2.4/2.12 + cooled rig + olive band-1 hue. QA FAIL ×3:
  - **BUG-08** — column seams render as BRIGHT background void (+35.1/+35.6/+31.7):
    the 8f vertical x-gap at 40° camera elevation exposes the sky through the slot;
    ±X-facing gap walls get zero key (light travels purely in YZ). Row seams pass
    (−2.6/−2.9) but barely.
  - **BUG-09** — vent_east base contact ring fog-on +39.8 brighter than soil (needs
    ≤ −2); ring probes sit on the grid-edge gap (vent_east is tile (23,8), the last
    column), and SSAO 20/3.0 produces no contact darkening anywhere at marker bases
    (markers are albedo variants, not lifted meshes).
  - **BUG-10** — soil R−G = 16.0 ≥ 8 fog-on (needs < 8): the warm FogLightColor
    (0.80,0.58,0.34) re-adds ≈ +9 R bias over the fog-off floor of 7.1. Thinning
    fog further eats the far−near depth cue, which is now the binding constraint
    (3.6 vs the ≥ 2 bar).
- Artifacts: `test-report.md` (FAIL, dispositions BUG-01..10), `bugs/BUG-08..10.md`
  (each with root cause + fix direction), evidence in `PROGRESS/shared/VIS-003/evidence/`.

## Blocking question
How should the three remaining seam/contact/fog-bias criteria be resolved?

## Options considered
- **Option A — one more fix round with the geometry lever:** add a dark void plane
  (or filler quads) under the grid so the SeamGap reveals a dark surface instead of
  background; this fixes BUG-08 and BUG-09 together, and BUG-10 via a cooled fog R
  bias. Pros: all three bugs have concrete fix directions in the bug reports; the
  lever is view-layer-only (GridRenderer/Boot), within story scope. Cons: exceeds
  the max-2-loops rule, so it needs explicit human authorization; the fog-vs-depth-cue
  tradeoff (BUG-10 vs TC-06c) may need a criteria re-pin rather than a value change.
- **Option B — accept the current frame, re-pin the three criteria:** record BUG-08/09/10
  as accepted deviations (column seams read as warm void lines, no contact AO at
  grid-edge vents, soil R−G 16), re-pin TC-07 d/d2/e thresholds to the measured
  values, and proceed to step 7 (review/commit/PR). Pros: the story's core ACs
  (warm look, angled key shaping, marker separation, contrast re-pin, screenshots,
  tick contract) all pass; ships the Eternal-Summer re-pin now. Cons: three MAJOR
  visual criteria formally waived; seam/contact quality deferred.
- **Option C — fold seam/contact work into VIS-002-ground-tile-art:** VIS-002 (still
  `todo`, the declared-art coordination story) owns tile art; move the void-plane /
  contact-AO work there and re-scope VIS-003 to the rig only (Option B's re-pin for
  the three criteria). Pros: right home for baked AO/tile geometry; unblocks VIS-003
  immediately. Cons: requires editing VIS-002's story plan (not yet started), and
  VIS-003 ships with the same waived criteria as B.

## Recommendation
Option A, with Option B's re-pin as fallback inside the same round: authorize one
more step-5 loop implementing the dark void plane (BUG-08/09) and the fog R-bias
cooling (BUG-10, re-pinning the far−near bar to the measured value if needed), then
one final QA re-run. If that QA fails again, take Option B and ship.

## Artifact paths
- Branch: `sdlc/VIS-003-environment-repin` (uncommitted story changes; step 7 owns
  the commit — none made yet).
- `PROGRESS/stories/VIS-003-environment-repin/test-report.md` (final QA, FAIL ×3)
- `PROGRESS/stories/VIS-003-environment-repin/bugs/BUG-01..10.md`
- `PROGRESS/stories/VIS-003-environment-repin/impl-report.md` (QA loop 2 version)
- `PROGRESS/stories/VIS-003-environment-repin/test-plan.md` (REV 3)
- `PROGRESS/shared/VIS-003/evidence/` (TC-01..08 logs, day + fog-off shots, vent crop)
## Resolution (2026-12-26)
Human chose Option A (one more fix round). Step 5 loop 3 landed the GroundVoid
slab + fog R-bias cooling + band-1 hue #6e7a30; final QA re-run (REV 4 plan)
PASSED 8/8 — BUG-08/09/10 all FIXED (column seams −4.5/−4.6/−3.3; vent ring
−5.3 fog-on / −7.3 fog-off; soil R−G EXACT 3.0 < 8). Escalation resolved;
story resumed and advanced to step 7 (code review).
