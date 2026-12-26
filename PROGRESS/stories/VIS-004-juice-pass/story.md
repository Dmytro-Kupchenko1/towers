---
story-key: VIS-004-juice-pass
state: in test
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (View/ViewSyncNode.cs entity nodes, new VFX/particle code, Scenes/Boot.cs wiring, tests). Q2–Q5 yes (no sim-rule/GDD changes; juice is a read-only view projection over RunState; Tending freeze honored)."
branch: sdlc/VIS-004-juice-pass
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/27
---

# User Story: Juice pass — growth is the star juice

As a player, I want organisms to breathe, growth stages to pop, deaths to morph
into visible piles, projectiles to have tracers and hit flashes, and spores/embers
to drift, so the game feels alive instead of a moving spreadsheet.

## Context

- 2026-12-25 visual audit: `View/ViewSyncNode.cs` renders **static** Y-billboard
  sprites that never animate; projectiles are an 8px green dot
  (`ProjectileViewNode`); corpse piles are a scaled brown rectangle
  (`CorpsePileViewNode`); no particles exist anywhere in the project.
- GDD §Art: "Organisms visibly *breathe* — idle animation is respiration, not
  bobbing." GDD §VFX: "Growth is the star juice: everything sprouts, unfurls,
  wilts. Death animations turn enemies into visible compost piles."
- ARCHITECTURE §4.1: "Organism growth = sprite/scale stage swaps with
  sprout/unfurl/wilt VFX (GPUParticles: spores, ash, ember-orange Feral veins)."
- ARCHITECTURE §8 M7 exit criterion names a "**juice pass**" — no story owned it
  until this one; M3a-004 also deferred the Soloist copy visual ("gray organ on
  body") to "M6/M7 juice".
- Steady-state allocation contract: ViewSync/ViewPool pattern (no per-frame
  allocs); Tending phase freezes the sim — view idle motion must freeze too.

## Acceptance criteria (draft — refined in step 1)

- [ ] **Breathing idle:** per-organism sine respiration (scale or vertical
      offset) on the sprite child, phase-offset per organism so the garden does
      not pulse in unison; frozen while `RunPhase.Tending` (mirrors sim freeze).
- [ ] **Stage swap pop:** on growth-stage change, a short sprout/unfurl scale
      tween ( overshoot + settle ), view-side only (stage already arrives via
      `OrganismViewNode.GrowthStage`).
- [ ] **Death → pile morph:** a leaking/killed enemy view shrinks/fades into the
      corpse pile node instead of popping out; piles render as a visible
      mound/stack (sprite or mesh stack), not a flat rectangle — pile art may
      reuse VIS-002 ground assets or a new pile sprite.
- [ ] **Combat juice:** projectile tracer (sprite/stretched quad, not an 8px dot)
      + hit flash on the struck enemy; vent ember particles at spawn vents;
      ambient spore drift over the garden (GPUParticles or MultiMesh particles —
      record choice).
- [ ] Pure-core testability: breathing phase/tween math lives in a pure helper
      (ViewMath pattern) with headless tests; scene-tree code stays thin.
- [ ] No steady-state per-frame allocation (ViewPool contract); `dotnet build` +
      both test suites green; headless boot log contract unchanged.
- [ ] QA evidence: `--qa-script`-driven (or `--sprite-qa`) GUI capture sequence
      showing breathe offset between two frames, a stage pop, and a death morph
      in `PROGRESS/shared/VIS-004/evidence/`.

## Constraints / notes

- Sim core untouched: all juice reads `RunState`/view state only; no new sim
  fields unless a stage/death event is genuinely missing (then propose, don't
  assume).
- Soloist copy visual ("gray organ on body", GDD Appendix B wave 12) lands here
  if M6-001 is not yet done; otherwise note it as handed off.
- Feral ember veins (ARCH §4.1) are in scope only as particle/emissive treatment;
  Feral rules stay M5.