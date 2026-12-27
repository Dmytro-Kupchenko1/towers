---
story-key: VIS-002-ground-tile-art
step: 6c
subject: PROGRESS/stories/VIS-002-ground-tile-art/test-report.md + PROGRESS/stories/VIS-002-ground-tile-art/ux-spec.md
subject-revision: 5f0d64e + ab5d78c4 + af715995
produced-at: 2026-12-27 08:40
---

# Visual Evaluation: VIS-002-ground-tile-art (RE-GRADE — loop-2 goldens)

## Verdict: APPROVED

Replaces the loop-0 03:31 REVISE evaluation. Loop-0's three defects are resolved:
defect-1 (rot olive crush) → BUG-02 fixed & closed loop-2 (strip R−B −5.9 purple-black);
defect-3 (band tint no-op) → BUG-01 mechanically real on screen (3.4 → 5.7 ΔLum) and
ACCEPTED & CLOSED per ESCALATION.md option 1 (SW target re-pinned ≥ 5; the §15 meter
carries the canonical band readout); defect-2 (vent ember specks) → cycle-8 blobs,
484 on-screen ember px (R−G ≥ 40) in F1.

## Evidence graded

- `PROGRESS/shared/VIS-002/evidence/golden-wave-combat.png` — F1 band-1 safe
  (tick 258, Combat, fert 0.2; sha 072ea75c…; byte-identical to loop-0 except the
  111-px vent region). Viewed at 1152×648.
- `PROGRESS/shared/VIS-002/evidence/golden-high-fertility-rot.png` — c2 band-3
  rot-armed (tick 1757, Tending, fert 0.64, rot {(12,4),(12,6)}, dream modal
  `ash_snow` open). Viewed at 1152×648.
- `PROGRESS/shared/VIS-002/evidence/golden-modal-open.png` — byte-identical c2
  frame per test-report (same pixels, modal open); not re-graded separately.
- `PROGRESS/shared/VIS-002-ground-tile-art/evidence/TC-07.band1-safe.png` /
  `TC-07.band3-rot.png` — hash-identical parallel set; `TC-07.pixels.txt` (12
  probe lines) read in full.
- Source textures viewed: `src/Bloomfall.Game/res/sprites/ground/` base.png,
  lane.png, vent.png, rootnode.png, heartwood.png, rot_patch.png.
- Concept refs: `assets/Map_Objects.jpeg` (viewed) + `art_prompts/15_map_objects.md`
  (rot = purple-black toxic soil with veins; vent = cracked ash with ember glow;
  root node = woven roots; heartwood = amber).
- Pins: ux-spec.md (af715995) readability budget + 6c grade list; test-report.md
  loop-2 canonical (ab5d78c4 — the **uncommitted local** 419-line PASS report, the
  graded subject; the GitHub-committed copy 40842724… is the loop-0-era file and is
  superseded by the step-7 follow-up commit).

## Axis 1 — Art direction & lighting: PASS

- Warm Eternal-Summer mood honored on both frames: warm tan backdrop + bark-brown
  board plate, consistent with GDD App B / bible §3 and the VIS-003 rig (bg
  (0.30,0.21,0.12), ambient (0.75,0.62,0.38)). No season/mood drift.
- Band tint reads as a state readout: F1 field warm olive (SW meanRGB
  (63.2,54.1,31.7), mean 54.4) vs c2 darker brown-olive (56.3,48.1,32.1, mean 48.7)
  — the loop-1 byte-identity symptom is gone; the shift is real on screen. It is
  subtle within a single frame (ΔLum 5.7/255) → MINOR M2, accepted per ESCALATION
  option 1; ux-spec line 32 designates the §15 meter as the band readability
  mechanism, and the meter reads unambiguously in both frames ("band 1, ×1.25",
  1 bar vs "band 3, ×2", 3 bars).
- Rot: c2 strip RGB (53.0,43.9,59.0) is blue-dominant violet-black; on screen it
  reads as a dim violet sliver clearly distinct from the brown lane and the
  near-black field (Δ-vs-lane +37.1). Texture carries the vein network
  (rot_patch.png: indigo field + violet crack veins), matching art_prompts/15.
  Hue skews indigo rather than violet-black — within every pin (R−B −5.9, B−R +42,
  lum 46.9); non-blocking note, see Taste calls.
- Vent: F1 carries 484 ember px (R−G ≥ 40), bbox x576–654/y134–302 — a warm ember
  accent on a dark cracked body, the painterly read of "cracked ash with ember
  glow" (brown ash instead of gray is within the style prefix's bark-brown/gray-ash
  range). MINOR M7 (new): in c2 the vent embers read dim — the tint quad sits at
  +2 lift above the +1 markers, so the band-3 0.55 scale crushes the embers too.
  F1 evidence carries the pin; non-blocking.
- Heartwood: MINOR M5 carried — heartwood.png is flat G-dominant green with zero
  amber content; the spec pins albedo #4DB842 and expects the amber read to come
  from the VIS-003 rig, but a flat-green texture will read warm-green, not warm
  amber. No heartwood marker exists in either golden (fixture limitation), so the
  lit-albedo check (6c item 3) is not gradable from this evidence. Non-blocking,
  carried since loop-0.

## Axis 2 — Squint / silhouette: PASS

- Squinted at 1152×648 (~39×25 px diamonds): organisms first, ground second —
  the root-node bulb (pale amber) and the wave-1 enemy cluster pop off the
  near-black field in F1; the bright green fert patch pops in F1. Ground reads
  as a uniform dark mass with the lane as a mid-brown stripe (R-dominance
  preserved, not flattened to grey) and the rot strip as a violet sliver.
- <1 s distinguishability: lane vs base ✓ (brown vs near-black), root node vs
  field ✓, rot vs lane ✓ (violet vs brown, +37.1 lum), vent embers ✓ in F1.
  Band 1 vs band 3 across frames: discernible up close, marginal at squint —
  MINOR M2 (accepted; meter carries the readout).
- No repeated-stamp look: base noise is intentionally low-frequency/low-contrast
  (ux-spec "ground texture noise must stay low-frequency"); seams read as faint
  diamond creases in F1 (seam pin ≥ 2/255 green in-suite).
- No clipping, z-fighting, or sprites floating off tiles. The dream modal
  occluding rot(12,6) and part of the board is the documented Tending-state
  overlay (dump-state RotTiles is the authoritative second-tile proof), not a
  defect. The c2 wave-banner text overlaps the board's left edge — white on
  near-black, readable; pre-existing HUD placement.

## Axis 3 — UI craft & hierarchy: PASS

- HUD top-left (Sap/Compost/Sap Level/Wave/Tick/Phase): white on warm tan, strong
  contrast, aligned, consistent across frames.
- Fertility meter top-center: green fill on dark track with the band annotation —
  legible; it is the §15 "giant visible soil-color meter" doing its job.
- Dream modal: dark brown panel, white text, centered choice lines, diegetic
  voice ("I dreamt of ash falling like snow."); padding clean, no smearing.
- Belt: 7 chips aligned, uniform sizing, white "Ready" legible. MINOR M6 carried:
  flat gray-brown rectangular chips are default-ish chrome, pre-existing and out
  of this story's ground scope; "UI grown, not drawn" wants bark/vine framing in
  a later belt story.
- No default Godot gray chrome elsewhere in either frame.

## Defects for step 5

None blocking. Carried MINORs (non-blocking; backlog/future-story material):

1. **M2** — band-1-vs-band-3 SW ΔLum 5.7/255 is subtle at squint (accepted per
   ESCALATION option 1; §15 meter carries the readout). If a future story wants
   the map itself to shout the band, deepen band-3/4 hue separation within the
   BandSeparationTests floors.
2. **M5** — heartwood.png flat green, no amber content; warm-amber read deferred
   to the VIS-003 rig and untestable from these fixtures (no heartwood in either
   golden).
3. **M6** — belt chips are flat gray-brown rectangles (pre-existing chrome).
4. **M7 (new)** — c2 vent embers dim: the band tint quad (+2 lift) multiplies over
   the +1 markers, crushing ember R−G under band 3. Consider exempting marker
   quads from the tint overlay or raising ember luminance in high bands.

## Taste calls escalated

None blocking. Non-blocking taste notes for the morning report:

- Rot hue reads indigo-violet on screen rather than the concept's violet-black;
  every mechanical pin is met, so this is a preference call, not a defect.
- Band-3 darkening depth (0.55 scale) trades band separation against texture
  crush; 5.7 ΔLum shipped per option 1.