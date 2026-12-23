---
story-key: M3-004-enemy-roster-behaviors
state: done
depends-on: [M3-002-wave-director-twelve-waves]
branch: sdlc/M3-004-enemy-roster-behaviors
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/16
---

# User Story: Enemy roster — Husk, Ash Moth, Burrower, Spore Thief + drops

## Story

As a player, I want the full Heartwood enemy roster with distinct movement/behavior
archetypes and the §6.1 organ drop table, so M3b's roster requirement is met.

## Context

- GDD §10 (roster stats), §6.1 (drop table: first-kill guaranteed primary organ,
  25% secondary), Appendix B. ARCHITECTURE §3.4 (movement archetypes), §8 M3b.
- Current state: Cinderling (ground) + Corruptor (M2-003) only; `data/enemies.json`
  is a skeleton.

## Acceptance criteria (draft — refined in step 1)

- [ ] `data/enemies.json` populated: all 6 MVP enemies with HP, speed, leak damage,
  armor, behaviors, drop table refs (validate against GDD §10).
- [ ] Husk: armored (DamagePipeline armor reduction applied).
- [ ] Ash Moth: Flying archetype — bezier/straight-line flight ignoring lane walls,
  targets Heartwood directly.
- [ ] Burrower: tunnels past the first organism line (surface at second line or deeper).
- [ ] Spore Thief: steals a slotted organ on contact → carries sample; drop on kill.
- [ ] Drop system: `drops` RNG stream; first-kill guaranteed primary, 25% secondary.
- [ ] Tests: per-archetype movement; armor math; steal/drop determinism.

## Constraints / notes

- Soloist (boss) lands in M6-001; leave the Boss archetype interface here.
- Siege Bellow is out of MVP scope (audit M9) — don't implement knockback roar.