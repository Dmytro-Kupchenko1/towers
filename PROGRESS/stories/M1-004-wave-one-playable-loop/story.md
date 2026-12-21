---
story-key: M1-004-wave-one-playable-loop
state: code review
lane: full
depends-on: [M1-003-projectiles-corpse-piles, M0-003-godot-grid-view]
branch: sdlc/M1-004-wave-one-playable-loop
---

# User Story: Wave 1 playable end-to-end with production sprites

## Story

As a player, I want to play wave 1 of the Heartwood in the Godot client — plant, shoot,
watch corpses pile — with real organism/enemy sprites, so M1 exits: wave 1 playable
end-to-end with production sprites.

## Context

- ARCHITECTURE §8 M1 exit; §9 art risk ("budget the sprite-sheet cut pass in M1, not M7").
- GDD Appendix B wave 1: 6 Cinderlings from North vent.
- Current state: sim loop works headless; views show placeholder tiles only.

## Acceptance criteria (draft — refined in step 1)

- [ ] Minimal wave-1 spawner (6 Cinderlings, North vent) runs headless to completion.
- [ ] `OrganismView`/`EnemyView`/`CorpsePileView` synced from sim; growth-stage-ready sprite swaps.
- [ ] **Sprite-sheet cut pass:** Bulb/Stalk/Maw frames + Cinderling/Husk from `assets/` concept
  sheets into production sprite sheets (the budgeted art risk).
- [ ] Planting + Sickle-less harvest loop visible: corpses pile on screen.
- [ ] `dotnet build` green; sim unchanged except view wiring.

## Constraints / notes

- Art pipeline decision (billboards vs cutouts, ARCH §10 Q2) must be settled here; record in
  `PROGRESS/knowledge/`.