---
story-key: VIS-007-combat-readability-pass
state: todo
lane: full
depends-on: [VIS-002-ground-tile-art]
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (View/EnemyView.cs, View/CorpsePileView.cs, View/SpriteTextures.cs or a new telegraph view + tests/Bloomfall.Game.Tests contrast pins). Q2–Q5 yes (no sim-rule/GDD changes; SpawnQueue read-only projection; juice envelopes stay inside VIS-004 pins)."
branch: —
pr: —
---

# User Story: Combat readability — every wave-1 actor survives the diamond

As a player, I want Cinderlings, vents, and corpse piles to read instantly against the
painterly ground — silhouette first, color second — so combat cause-and-effect is visible
without squinting at the 39×25 px diamond budget.

## Context

- Baseline captures (`PROGRESS/shared/WAVE1-SLICE/baseline/wave1-combat-t4.png`, `-t12.png`):
  Cinderlings are muddy brown blobs on the olive tint wash; the north vent is a dark box with
  faint ember particles; corpse piles read as brown smudges next to the soil.
- VIS-002 replaces the flat ground with per-kind painterly textures — contrast must be
  re-pinned **against the textured ground**, not the old albedos (existing pin: lane-vs-base
  Δ ≥ 8/255, `GridContrastTests`; BIBLE §1 diamond budget, §3 contrast pin).
- VIS-001 delivered cutouts with 1–2 px outline + baked contact shadow; on textured ground the
  outline/shadow budget needs re-validation, not redoing.
- Vent telegraph: GDD/BIBLE §4 — spawns must be legible from screen state before they happen;
  `Waves/SpawnQueue` exists in sim (read-only projection input); VIS-004 added ember particles
  at (12,0)/(23,8).
- Juice envelopes are pinned by VIS-004 (BIBLE §5): tracer + hit flash, death→pile morph.
  This story tunes them against the new ground; it does not redesign them.

## Acceptance criteria (draft — refined in step 1)

- [ ] Mechanical contrast pin: each wave-1-reachable enemy type (cinderling, husk, corruptor for
      wave 4; ash_moth/burrower/spore_thief for later waves may reuse the same test) vs base
      soil, lane, and tinted soil (all five bands) achieves Δ ≥ 8/255 luminance OR a pinned hue
      separation — new headless test in the `GridContrastTests` pattern (pure projection input).
- [ ] Silhouette/squint evidence: golden-fit PNGs of wave-1 combat show each enemy silhouette
      distinguishable from ground and from the other types; step 6c visual-critic runs the squint
      test on `PROGRESS/shared/VIS-007/evidence/`.
- [ ] Vent telegraph: pending spawns pulse the vent ring/embers (view-side, combat-gated clock;
      reads at the diamond budget); no spawn happens without the pulse being on-screen ≥ 1 s
      before the first spawn of a group (pure projection over `SpawnQueue`).
- [ ] Corpse piles: mound quads get a texture/outline pass so the compost loop reads as harvestable
      matter (coordinates VIS-002's ground/rot texture style); harvest affordance legible.
- [ ] Hit flash + tracer re-tuned against textured ground: flash still ≥ 8/255 above soil peak
      luminance (mechanical pin or recorded worklog rationale if re-pinned).
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green; headless smoke gate green.

## Constraints / notes

- Sim core and `RunState` untouched; `SpawnQueue`/`CorpsePile` state is read-only projection.
- No steady-state per-frame allocation (`ViewPool` contract).
- If VIS-005 (HUD kit) lands in the same batch, belt/vent colors stay out of this story's scope.