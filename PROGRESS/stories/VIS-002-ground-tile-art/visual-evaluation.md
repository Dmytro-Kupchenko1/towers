---
story-key: VIS-002-ground-tile-art
step: 6c
subject: PROGRESS/stories/VIS-002-ground-tile-art/ux-spec.md + PROGRESS/stories/VIS-002-ground-tile-art/test-report.md
subject-revision: 1972911 + af715995 + 40842724 (HEAD 1972911; ux-spec.md af715995; test-report.md 40842724)
produced-at: 2026-12-27 03:31
---

# Visual Evaluation: VIS-002-ground-tile-art

## Verdict: REVISE

## Evidence graded

- `PROGRESS/shared/VIS-002/evidence/golden-wave-combat.png` — F1 band-1 safe
  golden (tick 258, Combat, fert 0.2, band-1 tint `#6e7a30` wash; wave-1
  enemies on the top lane). Near-identical twin `TC-07.band1-safe.png`
  (both evidence dirs; capture anim-time 150 vs 142, same state per 6b
  reconciliation).
- `PROGRESS/shared/VIS-002/evidence/golden-high-fertility-rot.png` — c2
  band-3 rot-armed golden (tick 1757, Tending, fert 0.64, rot decals
  {(12,4),(12,6)}, dream modal `ash_snow` open). `golden-modal-open.png`
  is the same byte-identical c2 frame, so *high-fertility-rot* and
  *modal-open* golden states are covered by one frame.
- `PROGRESS/shared/VIS-002-ground-tile-art/evidence/TC-07.pixels.txt` —
  measured probes: SW region σLum 48.4 (F1) / 51.1 (c2); rot(12,4) top
  strip mean lum 35.8, R−B **+28.7**, Δ16.7 over lane(12,3); band SW mean
  RGB F1 (63.2,54.1,31.7) vs c2 (57.6,51.0,32.1).
- Concept/style references: `assets/Map_Objects.jpeg` + `art_prompts/15`
  (Rot Tile = purple-black toxic soil patch with veins; Vent = cracked ash
  with ember glow; Heartwood = amber), `assets/The_Fertility_Gamble.jpeg` +
  `art_prompts/19` (purple-black rot blooming under corpse piles, ember
  veins; warm amber left half vs decayed right half).
- Not graded as frames: the 64×64 headless PNGs (`TC-05/09b/10/12.png`) —
  dummy-renderer plumbing proofs with null pixel store, per 6b.

## Axis 1 — Art direction & lighting: FAIL

What passes:

- Warm amber Eternal-Summer rig reads correctly: the surrounding field is the
  warm brown of bg (0.30,0.21,0.12) under AgX in both goldens; no cool
  default fog/ash mood, no gray chrome anywhere in the ground/tint/rot stack.
- Ground soil reads painterly dark moss-brown, low-frequency and calm — it
  supports the organisms instead of competing (GDD §12 via bible §3).
- Lanes read as bark-brown R-dominant strips converging on the Heartwood
  (F1: vertical lane top-center + horizontal lane right) — the App. B
  "two open ground lanes" silhouette survives the 39×25 px budget.
- Heartwood marker reads as the warm amber anchor disc at map center under
  the VIS-003 rig (lit-albedo check, not hex) — agrees with GDD App. B and
  the shipped rig; green Root Node discs read as a distinct green cluster.
- Band wash hue family matches the pinned hues: F1 field olive-green
  (band 1), c2 field deep green-black (band 3).

Defects:

1. **MAJOR — rot decal reads olive-brown on screen, not purple-black.**
   Where: `golden-high-fertility-rot.png`, rot(12,4) top strip (display
   ≈x450–480, y169–178; actual x602–638, y226–238, above the modal edge) and
   rot(12,6) faintly behind the modal. Expected: purple-black toxic soil with
   veins — `art_prompts/15` ("Rot Tile (purple-black toxic soil patch with
   veins)"), `art_prompts/19` (purple-black rot blooming, ember veins),
   ux-spec readability table rot row ("purple-black hue vs every green/brown
   band tint + ground kinds"), bible §3 rot_patch mean (0.188,0.133,0.220) =
   (48,34,56) i.e. B>R purple. Actual: 6b-measured strip R−B **+28.7**
   (olive-brown, mean lum 35.8) — same hue family as lane bark, not toxic
   purple; veins invisible at 39×25 px (texture vein Δ+12.7/255 pre-multiply
   crushes to a few /255 under the olive multiplier). Cause: `RotTileView`
   shared material multiplies `AlbedoColor = RotColor (0.38,0.32,0.14)` into
   the purple-black texture → per-channel ≈ (0.071,0.043,0.031), a dark
   olive; the texture's purple (B>R) is inverted by the olive albedo
   multiplier (R 0.071 > B 0.031). Suggested fix: in `RotTileView.Setup`,
   when `GroundTextures.Get("rot_patch")` resolves, set
   `_material.AlbedoColor = Colors.White` (keep `RotColor` as the texture-miss
   fallback only); re-capture the golden and confirm strip R−B < 0 with mean
   lum ≥ 30 (else re-pin with measured numbers).
2. **MINOR — vent ember accent not confirmable in either golden.** Where:
   vents at tiles (12,0)/(23,8); in F1 the top vent is occluded by the wave-1
   enemy cluster and the right vent is lost in the band tint at ~31×20 px.
   Expected: ux-spec 6c grade 5 "vent ember accent still distinct" (and
   `art_prompts/15` Vent = cracked ash + ember glow). Actual: the vent texture's
   26 ember specks are sub-pixel at this projection and the marker doesn't
   read as a distinct element in either frame. Suggested fix: author the
   ember specks in `vent.png` as 2–3 px blobs at R−G ≥ +40/255 over the body,
   or capture a combat frame where the vent is unoccluded.
3. **MINOR — BoxMesh side-UV wrap (plan's deferred taste call): acceptable.**
   The extrusion sides read as a clean warm-brown rim band around the slab in
   both goldens; no smearing or stretched-texture artifacts at this scale.

## Axis 2 — Squint / silhouette: PASS (minor defects listed)

- **Lane vs base: PASS.** Brown lane strips pop in <1 s against the dark
  olive field; measured fog-on lane-vs-base 42.7–49.3/255 per band (cycle-4
  re-run) is visible on screen, not just in tests.
- **Heartwood amber anchor vs VIS-003 rig: PASS.** Amber center disc reads as
  the warm anchor; Root Node green discs separate by hue + silhouette; wave
  sprites (organisms) are the first read in the squint test, ground second —
  the ux-spec load-flag priority holds.
- **384-tile stamp / seam check (ux-spec grade 4): PASS.** Seam creases read
  as clear dark grid lines (visibly ≥2/255), quadrant-variant mottling reads
  as natural soil variation with no repeated-stamp look, and the noise stays
  low-frequency/low-internal-contrast so entities dominate.
- **Band 1 vs band 3 tint (the story's biggest flagged risk): MINOR.**
  Separation exists but is marginal on screen: SW mean RGB F1 (63.2,54.1,31.7)
  vs c2 (57.6,51.0,32.1) → ΔLum ≈ **3.4/255**, G−R shift −9.1 → −6.6.
  Side-by-side squint distinguishes the fields (F1 lit olive vs c2 deep
  green-black); alone, the tint wash does not carry the band — the top meter
  (filled swatches + "Fertility: 0.64 (band 3, ×2)" label) carries the §15
  "giant visible soil-color meter", which satisfies GDD §15. Mechanically
  `BandSeparationTests` hue floors pass (0.0896 / 0.0603 ≥ 0.04), but the
  Multiply blend at α 0.5 compresses the on-screen multiplier ratio to ~0.92
  (0.5·(1+hue_lin) per band), which is why the on-screen gap is 3.4/255.
  Defect 3 in the payload opens this with a per-band alpha ladder.
- **Rot patch separability: PASS on luminance** (Δ16.7 over the adjacent lane
  strip reads clearly), hue family fails under Axis 1 defect 1 — after the
  fix, purple-black also separates from every green/brown band tint.

## Axis 3 — UI craft & hierarchy: PASS

- Fertility meter: band-swatch strip + white label on the warm bg, top-center,
  unclipped; filled-swatch count reads (1 in F1 vs 3 in c2) as the primary
  band readout.
- Dream modal: bark-panel dark brown with white text, options spaced and
  legible over the frozen Tending world; the rot(12,4) strip stays faintly
  readable through the semi-transparent panel top (planner probe lum 32.5 vs
  panel ≈25) — acceptable diegetic layering, and the dump-state RotTiles
  count remains the authoritative second-tile proof.
- Belt: 7 slots, no clipping, "Ready" states legible; flat dark-slate rects
  rather than the seed-pod bark kit are pre-existing M3a-002/VIS-005 kit
  scope, not a VIS-002 regression — noted only.
- No text-over-soil contrast failures: HUD text sits on the bg amber, not on
  ground textures. Zero default Godot gray chrome in the ground/tint/rot stack.

## Defects for step 5

1. **Rot decal purple-black multiply crush (MAJOR).** `src/Bloomfall.Game/View/RotTileView.cs`
   Setup: when the guarded `GroundTextures.Get("rot_patch")` resolves, set
   `_material.AlbedoColor = Colors.White` so the texture's purple-black mean
   (0.188,0.133,0.220) shows; keep `RotColor (0.38,0.32,0.14)` as the
   texture-miss fallback only. Expected on re-captured golden: rot(12,4) top
   strip R−B < 0 (B>R purple), mean lum ≥ 30, veins faintly readable; keep
   `RotLift = 3`, pooling, `DecalTransform`, `RotDecalLayout.Projection`
   untouched. Re-run `RotTileViewTexturePins` + `RotDecalTests`.
2. **Vent ember accent sub-pixel (MINOR).** `tools/ground_gen/gen.py` vent
   ember specks → 2–3 px blobs at R−G ≥ +40/255 over the vent body (brighter
   than the current low-contrast specks so they survive the 31×20 px
   projection + band tint); keep the guarded-cache/mean-albedo pins green
   (vent mean stays ≈ (0.220,0.122,0.078) ± tolerance). Re-capture a combat
   frame where vent (12,0) or (23,8) is unoccluded, or accept the prior
   TC-07a ember pin with the new capture as evidence.
3. **Band 1 vs band 3 on-screen tint gap marginal (MINOR, actionable).**
   Add a per-band tint alpha ladder in `SoilTintView` (e.g. α 0.5 for bands
   0–2, 0.65–0.75 for bands 3–4) so the dark green bands open a visible
   luminance gap on textured ground; keep the `TintAlpha ≥ 0.5` floor pin, the
   cached-band gate, and `BlendMode.Mul`. Target on re-measured goldens:
   SW-region band-1-vs-band-3 ΔLum ≥ 8/255 (mirroring the lane-vs-base pin),
   with `BandSeparationTests` hue floors still green. Alternative if the ladder
   fights the gate: darken band 3/4 hues further (#355c1b → e.g. #2c4d16).

## Taste calls escalated

None. Every grade above is grounded in ux-spec pins, bible §3, the art
prompts/15+19, or 6b-measured numbers; no pure-taste blocking call remains
for this story.
