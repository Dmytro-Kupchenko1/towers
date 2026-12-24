---
story-key: M3-005-dream-framework-three-dreams
state: done
depends-on: [M3-002-wave-director-twelve-waves]
branch: sdlc/M3-005-dream-framework-three-dreams
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/17
---

# User Story: Dream framework — 3 Heartwood dreams with option effects

## Story

As a player, I want the three scripted dreams (after waves 2/6/10) to fire with two
options each (boon/curse/Codex lore), applied as run modifiers, so the run has its
dream texture.

## Context

- GDD Appendix B (dream script + option effects), §15 (dreams after 2/6/10).
  ARCHITECTURE §8 M3b.
- Current state: `data/dreams/heartwood.json` is a skeleton stub.

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/dreams/heartwood.json` populated: 3 dreams × 2 options with exact effects
  from Appendix B (including Dream B's Feral cap 3→4).
- [ ] `DreamEvent` emitted by WaveDirector at trigger waves; options presented via
  `GameCommand.ChooseDream(dreamId, optionId)`.
- [ ] Effects applied as `RunModifiers` (e.g. fertility shifts, cap changes, Codex
  entries recorded in meta-save stub).
- [ ] `DreamModal` Godot scene (build-verify only).
- [ ] Tests: triggers fire at correct waves; both options apply exact effects; Dream B
  cap change visible to Feral systems.

## Constraints / notes

- Dream choice is deterministic given the player's command order (no RNG in dreams).
- Codex persistence stub only; real Codex UI is M4-003/M7.