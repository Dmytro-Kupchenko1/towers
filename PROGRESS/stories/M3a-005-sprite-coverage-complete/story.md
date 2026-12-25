---
story-key: M3a-005-sprite-coverage-complete
state: in test
depends-on: [M3a-003-25d-view-conversion]
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/22
---

# User Story: Sprite coverage — every entity renders, every growth stage shows

## Story

As a player, I want all 7 enemy types (6 + Soloist) and all 3 playable frames at all 4
growth stages (Sprout→Juvenile→Mature→Ancient) to have real sprites cut from the
concept sheets, so nothing renders as a fallback and growth is visibly readable.

## Context

- Audit finding D6: `res/sprites/` has only 3 frame sprites at **stage s0 only**
  (bulb/maw/stalk) and **2 of 7 enemies** (cinderling, husk). Ash Moth, Burrower,
  Corruptor, Spore Thief, Soloist have no sprites. Growth-stage swaps
  (ARCH §4.1 "sprite/scale stage swaps") are unrenderable.
- M1-004's exit said "production sprites"; current art was cut from concept JPEGs via
  `tools/sprite_cut/cut.py` — placeholder grade. ARCH §9 flagged this exact risk
  ("concept JPEGs are not sprites"); Open Question #2 resolution lands in M3a-003.
- `SpriteRegistry` maps (kind, id, stage) → `res://` paths; the cut pipeline exists.

## Acceptance criteria (draft — refined in step 1)

- [ ] Enemy sprites for all of: ash_moth, burrower, corruptor, spore_thief, soloist
      (cinderling/husk may be re-cut at higher quality).
- [ ] Frame sprites for bulb/stalk/maw at stages s0–s3 (12 sheets minimum), cut from
      `assets/Organism_Frames.jpeg` (+ `Key_Hybrids.jpeg` where relevant) via the
      sprite_cut tool or a documented manual pass.
- [ ] `SpriteRegistry` + view layer wire stage-based sprite selection (OrganismView
      picks `_s{stage}`; fallback to s0 when a stage sheet is missing, with a logged
      warning — no magenta placeholders in a normal run).
- [ ] Data-integrity test: every enemy id in `data/enemies.json` and every playable
      frame in `data/frames.json` resolves to an existing sprite file.
- [ ] Visual smoke: GUI run screenshot shows distinct sprites per enemy type and at
      least one growth-stage change.

## Constraints / notes

- Art quality bar: readable silhouettes at 64px tile scale, GDD §12 palette (warm
  saturated organisms vs desaturated Ashen + ember-orange accent). Perfectionism is
  M7 juice-pass territory.
- Sprite format (billboard/cutout/plane) follows the M3a-003 decision.
- `assets/` concept JPEGs stay git-tracked as source; cut PNGs live in
  `src/Bloomfall.Game/res/sprites/` (SyncData territory — decide path in plan).