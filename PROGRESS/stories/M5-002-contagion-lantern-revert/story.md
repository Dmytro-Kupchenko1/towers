---
story-key: M5-002-contagion-lantern-revert
state: todo
depends-on: [M5-001-feral-triggers-gnasher-leacher]
---

# User Story: Contagion + Lantern revert + rot-feed wild hybrid

## Story

As a player, I want contagion to spread Feral status to At-Risk neighbors (blockable by
Lantern), Lantern revert to clear a Feral after one full wave, and rot-feed to gamble
30 Compost for a wild Spire hybrid, so the full Feral resolution set is live.

## Context

- GDD Appendix C.5 (contagion: At-Risk 2-tile radius, Lantern blocks), C.4 (Lantern
  revert: one full wave → normal Ancient; rot-feed 30 Compost → wild Spire hybrid ~40%,
  Fertility <60%). CONSISTENCY_AUDIT C4/C7 (Lantern 2-tile radius resolved).
  ARCHITECTURE §8 M5.
- Current state: Ferals exist (M5-001); no contagion/Lantern/rot-feed.

## Acceptance criteria (draft — refined in step 1)

- [ ] Contagion: each tending phase, Feral spreads At-Risk to organisms within 2 tiles;
  `contagion` RNG stream for spread order/targets; Lantern-protected tiles blocked.
- [ ] Lantern tool: revert command — Feral reverts to normal Ancient after one full wave
  of lantern coverage (tracked state).
- [ ] Rot-feed: `GameCommand.RotFeed(pile, 30 Compost)` — requires Fertility <60%;
  ~40% success (seeded `rot-feed` stream) → wild Spire hybrid organ; failure = Compost
  lost, no hybrid.
- [ ] Tests: contagion radius + Lantern block; revert timing; rot-feed odds deterministic
  per seed; fertility gate.

## Constraints / notes

- Spire frame is data-ready but only surfaces via this wild hybrid (GDD §15/§6).
- Window rules: contagion checks at wave-end (per C5) — confirm exact timing in step 1.