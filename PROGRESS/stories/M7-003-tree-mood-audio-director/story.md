---
story-key: M7-003-tree-mood-audio-director
state: todo
depends-on: [M2-002-sickle-feeding-growth]
---

# User Story: Tree mood system + audio director

## Story

As a player, I want the Tree's mood (from `data/mood.json` bands) to modify sim rates
and growth, with an AudioDirector driving mood drones and tape-hiss by Sap Level, so
the grove feels alive.

## Context

- GDD Tree Mood system (bands ordered/disjoint per CONSISTENCY_AUDIT C12), §7 (mood
  modifiers). ARCHITECTURE §8 M7; mood.json exists as skeleton.
- Current state: fertility bands exist (M2-001); no mood system; no audio.

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/mood.json` populated: mood bands (ordered, disjoint — C12 verified), each
  with RATE/growth modifiers + audio cues.
- [ ] Sim-side: mood computed from run state (fertility, rot coverage, Feral count,
  Sap Level); modifiers applied to organism RATE/growth through the same pipeline as
  fertility bands.
- [ ] `AudioDirector` (Game layer): mood drone crossfade + tape-hiss intensity keyed
  to Sap Level; no sim dependency (reads projections).
- [ ] Tests: band computation at boundaries; modifier application; disjointness guard
  test (C12 regression).

## Constraints / notes

- May start early (after M2-002) — parallel capacity in wave 8 if needed.
- Mood is deterministic given state (no RNG).