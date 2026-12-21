---
story-key: M1-003-projectiles-corpse-piles
state: done
depends-on: [M1-002-plant-organisms-root-nodes]
branch: sdlc/M1-003-projectiles-corpse-piles
pr: 8
---

# User Story: Combat — Thorn fires, enemies die, corpses pile

## Story

As a player, I want planted organisms to shoot enemies, kills to leave corpse piles near
each other, so the death→compost economy loop becomes visible.

## Context

- ARCHITECTURE §3.5 (DamagePipeline, Targeting), §3.4 (Projectile pooled, CorpsePile: death
  within 1 tile of 2+ existing deaths forms a pile). GDD §7.1, §10 (Cinderling 20 HP).
- Current state: no combat; enemies walk but take no damage.

## Acceptance criteria (draft — refined in step 1)

- [ ] `Targeting` (ground eligibility, nearest-in-range) + pooled `Projectile` (straight).
- [ ] `DamagePipeline`: DMG × RATE application; armor/DoT/crit hooks stubbed for later milestones.
- [ ] Bulb+Thorn kills a 20 HP Cinderling in ~2s (GDD §10 reference scale).
- [ ] `CorpsePile`: death within 1 tile of 2+ existing deaths joins/forms a pile (position,
  member count, age timer starts).
- [ ] Tests: DPS timing; pile formation/joining rules; projectile pooling reuse.

## Constraints / notes

- Decay/harvest of piles lands in M2-001; piles here are inert until then.