---
story-key: VIS-003-environment-repin
step: 5
head-sha-at-dispatch: 03610e5
subject: PROGRESS/stories/VIS-003-environment-repin/impl-plan.md
subject-revision: 03610e5 + 3f54123e
produced-at: 2026-12-26 (solo mode, QA loop 3 — human Option A override, BUG-08/09/10 fixes, cycles L8–L9)
---

# Implementation Report: VIS-003-environment-repin (QA loop 3)

## Dispatch context

Step 6b loop 2 returned FAIL ×3 MAJOR on the shipped (fog-on) frame: BUG-08
(column seams render as bright background void, +35.1/+35.6/+31.7), BUG-09
(vent_east base contact ring inverted: +39.8 fog-on / +0.6 fog-off vs the ≤ −2
bar), BUG-10 (soil ember-warm fog-on: R−G = 16.0 ≥ 8). The max-2-loops rule was
reached, so the orchestrator escalated; the human chose **Option A** — one more
step-5 loop with the dark-void-plane lever + fog R-bias cooling (far−near delta
re-pin authorized as fallback), then one final QA re-run. Step 5 dispatched solo
(loop 3 of human override). Branch `sdlc/VIS-003-environment-repin` continued
from the uncommitted story work (HEAD 03610e5 base); not committed — step 7 owns
the commit/PR. QA evidence under `PROGRESS/shared/VIS-003/evidence/` left intact.

Loop history: loop 0 (3 cycles, base re-pin) + loop 1 (R1–R3, BUG-01..03) +
loop 2 (L4–L7, BUG-04..07) + this loop 3 (L8–L9, BUG-08/09/10).

## Cycles (TDD, solo)

### Cycle L8 — BUG-08 + BUG-09: dark void slab under the grid

**RED** — `GridContrastTests.GridRenderer_VoidSlab_DarkUnderGrid` added: pins
`VoidColor` Rec.709 luminance ≤ 0.5× TileColor, `VoidMargin` ∈ [64, 200], slab
BoxMesh consumes `gridW + 2f * VoidMargin`, `AddChild(slabNode)`, Position below
`ExtrusionDepth`. Failed as expected ("GridRenderer.cs missing VoidColor").

**GREEN** — `GridRenderer.cs`:
- `VoidMargin = 96f`, `VoidColor = (0.045, 0.05, 0.04)` — Rec.709 luminance
  ≈ 0.048 ≈ 0.32× Tile (0.151).
- `Setup` adds one `GroundVoid` BoxMesh slab (grid + 2×96 margin × ExtrusionDepth
  thick), top face at y = −16.25 (0.25 below the box bottoms — no z-fighting with
  the down-facing box bottoms; SSAO 20/3.0 adds the crease darkening at the slab
  edges). BoxMesh, not PlaneMesh: real thickness avoids the Cycle-6 flat-AABB
  frustum-culling trap under the pitched ortho frustum.

**Geometry reasoning (why this fixes both bugs):**
- *Column seams (BUG-08):* at 40° camera elevation the 8f x-slot lets ~59% of
  view rays leak out the bottom of the 16-unit extrusion (the yaw-10° x drift over
  the descent is only ≈ 3.3 < slot width 8). With no floor they rendered the
  fog-dimmed background through the slot (+35.1/+35.6/+31.7 vs tile centres ≈ 95);
  the ±X gap walls get zero key (light travels purely in YZ). The leaking rays now
  land on the slab → column seam patch ≈ 40–70, delta ≈ **−25..−55 ≤ −2** (bar).
  The wall portion (ambient-only, ≈ 85) keeps the patch dark regardless of the
  leak/wall split.
- *Row seams preserved:* every z-slot ray hits the south tile's key-lit north
  face (N·L ≈ 0.57) within descent ≤ 6.8 < slab depth — the slab is invisible
  through row seams, so the passing −2.6/−2.9 (margin 0.6–0.9) is untouched by
  construction.
- *vent_east ring (BUG-09):* the ring probes (1039,387)/(1003,387) sit on the
  grid-edge gap + off-grid void (vent_east is tile (23,8), the LAST column — there
  is no soil to the east). Those rays now land on the slab: ring ≈ 40–55 fog-on
  vs soil 95.7 → **≤ soil − 2 (93.7)** with ≈ 40 points of margin; fog-off
  ≈ 28–35 vs 86.2 → **≤ −2** with ≈ 50 points of margin. The vent tile top itself
  is untouched (TC-07 a vent R−G 24.2/22.7 ≥ 8 stays; the slab is below it).
- *Background preserved (TC-06 a):* VoidMargin 96 stays clear of the screen-corner
  bg rays — their ground footprint ≈ (−351, −260) per QA calibration (bg (5,5) =
  (184,144,94), world x ≈ −351 via the (800→647, 1504→1021) screen calibration;
  world z ≈ −260 via (32→138, 544→371)). bg (5,5) keeps the warm clear color,
  R−B = 90 ≥ 12. Margin 96 covers the ~20–40-unit off-grid ring band with
  headroom while staying < 260 (the corner-footprint binding axis).
- *Side shaping (TC-07 c) preserved:* the south-edge strip is the ambient-only
  tile south face (N·L < 0 for the key), unchanged by a slab below; if any
  south-edge-gap pixels are included they darken toward the slab, widening the
  ≥ 6 diff vs the lit top.

**Verification:** GridContrastTests 9/9 (loop-2 8/8 + new slab fact).

### Cycle L9 — BUG-10: cool the fog R bias + G-dominant band-1 hue

**RED** — two pin updates:
- `SoilTintTests.Band1_Hue_NotEmberWarm_BUG07` tightened: sRGB R−G ≤ 12 → **≤ 0**
  (G-dominant). Current "#7d7a30" (R−G = 3) fails as expected.
- `BootEnvironmentRepinTests.Boot_FogLightColor_RCool_BUG10` added: pins
  FogLightColor == (0.72, 0.60, 0.38) + R > G > B. Current (0.80, 0.58, 0.34)
  fails as expected.

**GREEN** —
- `Boot.cs`: FogLightColor (0.80, 0.58, 0.34) → **(0.72, 0.60, 0.38)** — R−G
  0.22 → 0.12 (still warm R > G > B, the WarmFogLightColor pin holds); Rec.709
  luminance ≈ 0.609 ≈ unchanged vs the old 0.610, so the far−near fog delta
  (3.6 ≥ 2, TC-06 c) and the far R>G>B depth tint survive **without thinning the
  fog** — density 4e-5 / energy 1.0 pins untouched (FogThin_ForLaneContrast).
- `HudModel.cs`: SoilHues[1] "#7d7a30" → **"#6e7a30"** (olive-green, sRGB R−G =
  −12). The 0.5-alpha tint contribution flips from +1.5 to −6 encoded R−G (Δ
  −7.5); hues stay distinct (Tint_Hues_DistinctPerBand) and the luminance ladder
  band 0 (0.64) > band 1 (0.43) > band 2 (0.29) holds.

**Expected on-screen (derived from the loop-3 measurements):** soil (581,234)
R−G fog-on = 16.0 − 4.1 (fog bias: 8.9 × 0.12/0.22 ≈ 4.85, Δ ≈ −4.1) − 7.5
(tint Δ) ≈ **4.4 < 8** (bar); fog-off ≈ −0.4 (G-dominant floor, no pin).
Heartwood G−R fog-on ≈ +29 ≥ +6 (fog bias reduction adds ≈ +4 to the +25);
root ≈ +15 ≥ +3; root lum delta +30.9 unchanged (fog luminance preserved);
vent R−G ≈ 23.5 ≥ 8; lane diffs ≈ 19/45 ≥ 8 (fog luminance unchanged); bg R−B
≈ 82 ≥ 12; far−near delta ≈ 3.6 ≥ 2 preserved by construction (fog luminance
0.609 ≈ 0.610). **No far−near re-pin fallback needed** — the authorized fallback
exists because fog *thinning* would eat the delta; this fix cools the fog colour
at constant luminance instead, so the delta is untouched.

**Verification:** SoilTintTests 4/4 + BootEnvironmentRepinTests 11/11 (loop-2
10/10 + new fog-cool fact) = 15/15.

## Bug → change mapping

| Bug | Change | Expected on-screen margin |
|-----|--------|---------------------------|
| BUG-08 (column seams bright void) | GridRenderer GroundVoid slab (VoidColor (0.045,0.05,0.04), VoidMargin 96, top y = −16.25) catches the ~59% of x-slot rays that leaked to sky | seam patch ≈ 40–70 vs tile centres ≈ 95 → delta ≈ −25..−55 ≤ −2 (bar); row seams untouched (−2.6/−2.9 stays) |
| BUG-09 (vent_east ring inverted) | same slab extends 96 past the grid edge — the edge-gap + off-grid ring band reveals the slab, not background | ring ≈ 40–55 fog-on ≤ soil − 2 = 93.7 (≈ 40 margin); fog-off ≈ 28–35 ≤ 86.2 (≈ 50 margin); vent R−G 22.7/24.2 ≥ 8 untouched |
| BUG-10 (soil ember-warm fog-on) | FogLightColor R−G 0.22 → 0.12 at constant luminance + band-1 hue "#7d7a30" → "#6e7a30" (R−G −12) | soil R−G fog-on ≈ 4.4 < 8; heartwood/root G−R margins widen (+29/+15); far−near delta ≈ 3.6 preserved |

## Full verification

- `dotnet build BLOOMFALL.sln` — 0 errors (9 pre-existing xUnit warnings).
- `dotnet test tests/Bloomfall.Sim.Tests` — **309/309**.
- `dotnet test tests/Bloomfall.Game.Tests` — **151/151** (149 baseline + L8 slab
  fact + L9 fog-cool fact; keep-green filters all pass within the suite:
  ViewMath 16, GridMeshLayout 8, ProjectConfig 2, SceneBinding 6,
  GridFeatureLayout 1, RotDecal 2, SoilTint 4).
- `dotnet test tests/Bloomfall.Tool.Tests` — **58/58**.
- `tools/SyncData` — clean (data/ → res/data).
- Godot headless smoke (`--headless`, background + SIGTERM): exit 143,
  `Bloomfall boot — run seeded` ×1, `Bloomfall sim tick` ×5, zero error markers
  (SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate).
- GUI not run by step 5 — the final QA re-run (6b loop 3) owns it with the D3
  hook pattern (fresh `--qa-shot`, frame 150, hook removed, FogEnabled reverted).

## Boundary gates

- `git diff --stat -- src/Bloomfall.Sim` — **empty**.
- `git diff --stat -- src/Bloomfall.Game/View/ViewMath.cs` — **empty**.
- Changed set = the same 7-file story set: `Boot.cs`, `HudModel.cs`,
  `GridRenderer.cs` (M); `GridContrastTests.cs`, `SoilTintTests.cs`,
  `ViewNodeBindingTests.cs` (M); `BootEnvironmentRepinTests.cs` (??). No new
  files vs loop 2. (`PROGRESS/INDEX.md` + `story.md` mods are the orchestrator's
  storyboard state transitions, not step 5.)
- M3a-007 pins intact: extrusion depth 16, fat AABB (−64,−80,−64)/(1664,144,1152),
  Orthogonal shadows max distance 4000, camera pitch 50°/yaw 10°, Size 1045.985,
  KeyLight declared first (all greps verified within the 151/151 suite).

## Deviations

- **D1 (carryover):** single-test filter uses `FullyQualifiedName~<Name>`.
- **D2 (carryover):** `NightLight` grep = 1 is a historical comment
  (Boot.cs:228), not the rig node; `Name = "NightLight"` = 0.
- **D3 (carryover):** QA-hook snippet needs `StringComparison.Ordinal`; the GUI
  hook is applied fresh by QA, not present in the tree.
- **D6 (carryover):** `"#7d7a30"` count was 2 (value + comment) in loop 2; loop 3
  replaces both with `"#6e7a30"` (value + comments) — value-present intent holds.
- **Loop 3:** the far−near delta re-pin fallback (human-authorized) was **not
  needed** — the fog fix cools the colour at constant Rec.709 luminance
  (0.609 vs 0.610), preserving the 3.6 delta by construction. Fog density/energy
  pins (4e-5 / 1.0) untouched.
- **Loop 3 expected-margin honesty:** the slab/soil margins are derived from QA's
  measured pixel values and the rig's linear-light arithmetic (Rec.709 luminance
  ratios, fog transmittance, AgX), not from a GUI run — step 5 did not run the
  GUI (final QA re-run owns it). The column-seam and ring margins (−25..−55 and
  ≈ 40–50 points) are wide enough to absorb AgX nonlinearity; the soil R−G
  estimate (≈ 4.4) carries ≈ 3.5 points of margin over the < 8 bar and is the
  tightest projection — if QA measures it ≥ 8, the next lever is cooling the fog
  further (R−G 0.12 → 0.08) or pushing the band-1 hue more G-dominant, both
  without touching the fog luminance/delta.

## Hand-back

Step 5 loop 3 complete: BUG-08/09/10 fixed in the view layer (GridRenderer slab +
Boot fog colour + HudModel band-1 hue), all three test suites green (309/151/58),
boundary gates empty, headless smoke clean. No commit — step 7 owns it. Next:
step 6b final QA re-run (loop 3 of human Option A); if it fails again, Option B
(accept + re-pin + ship).