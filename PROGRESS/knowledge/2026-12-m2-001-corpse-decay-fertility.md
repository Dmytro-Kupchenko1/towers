# 2026-12 — M2-001-corpse-decay-fertility

Story: corpse piles decay at 45 s → +8 Compost / +4% Fertility; over-age at 90 s → Rot
tile; Sickle harvest seam with age-prorated Fertility (C4); fertility bands ×1.0/×1.25/
×1.5/×2.0; Maw eating stubbed (1.5× Compost, no Fertility). PR #10, branch
`sdlc/M2-001-corpse-decay-fertility`.

## Learnings

- **Decay model is three-state (ARCHITECTURE §3.4):** pile → Decaying at 45 s (one-shot
  grant, latched per pile) → Rot tile at 90 s. The 45 s mark is 2700 ticks at
  `TickClock.Dt = 1/60`; latch on tick-crossing, not `>=` accumulation, to avoid
  double-grants when piles age in the same tick.
- **Double-dip risk pinned:** a Decaying pile can still be harvested; harvest grants
  12 Compost + prorated Fertility and the decay grant already fired — totals were
  explicitly test-pinned (+20 Compost/+8% Fertility for decay-then-harvest) rather than
  silently allowed.
- **Rot poison is trigger-only:** organisms have no HP (GDD C.1), so "poison" = the 10 s
  consecutive toxic-soil trigger exposed sim-side; `ToxicSoilSeconds = 10` is the sole
  code constant, a documented milestone-scoped deviation (mutation lands M5-001).
- **Merge-age rule (M1-003 NIT closed):** formed pile age = **Max** of the formed piles'
  ages, 0 for young merges. Docs/comments in `CorpsePile`/`CorpsePileTests` now match;
  QA caught two stale "min of merged" comments (BUG-01) — grep-based doc-fix criteria
  work well as mechanical AC checks.
- **Fertility bands are `[min, max)` first-match-wins** from `data/fertility.json`;
  boundary tests at 0.19/0.2/0.4/0.6/0.61/0.8/1.0. Bands exposed for M2-002 growth and
  the later Maw; meter is run-wide on `RunState`, not per-tile.
- **Sim-only stories:** when a story touches no `src/Bloomfall.Game/` or `data/` code,
  the Godot smoke gate is inactive and unit-test evidence (exact `--filter` commands +
  counts) is the primary QA channel; headless boot smoke stays optional.
- **Determinism:** M2-001 drew no RNG (pure arithmetic); the `rot-feed` stream doc drift
  is noted for M5-002 (wild hybrid roll). Season-turn rot conversion and >60% auto-bloom
  are deferred with explicit open questions in the story plan.