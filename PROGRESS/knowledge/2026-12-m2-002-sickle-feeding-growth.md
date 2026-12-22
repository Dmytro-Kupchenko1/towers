# 2026-12 — M2-002-sickle-feeding-growth

Story: seven-tool belt (`ToolBelt`, data-driven `data/tools.json` with per-tool
`cooldown_seconds` + `mvp_hero` mapping), Maren attunement (−30% cd, +50% effect →
Sickle Compost yield 12→18, fertility proration unscaled), Sickle harvest seam reuse
from M2-001 (12 Compost + age-prorated Fertility, radius 2 flagged for balance),
feeding 10 Compost/stage with uniform Ancient cap, fertility band multiplier applied
to effective RATE/DMG at fire time, over-feed >40 Compost latch per tending phase on
RunState with `ResetOverfeedCounter()` seam. PR #11, branch
`sdlc/M2-002-sickle-feeding-growth`.

## Learnings

- **Cooldowns tick combat-only** (GDD §7.1): the tick is gated in `Sim.cs` where the
  combat gate already lives; Tending-phase cooldowns freeze. Test-pin the phase gate,
  not just the cooldown math.
- **Attunement is data-driven, fail-fast on unknown hero** — hero mapping lives in
  `data/tools.json` (`mvp_hero`), not C#; unknown hero name throws at load rather
  than silently no-op'ing.
- **Band multiplier lands at fire time on effective RATE/DMG**, not on stored base
  stats — this forced re-pinning CombatTests (Dmg 12→15 at the ×1.25 band) and a
  WaveOneLoop rewrite (5 kills/1 leak). When a multiplier changes effective stats,
  grep every pin that asserts raw numbers first.
- **Spaced test names break `--filter`**: `Attunement_AppliesToSickleAndShears Only`
  required an IL-level rename (D1) because dotnet test filter can't carry the space.
  Prefer no spaces in test names, or pin the IL rename as a documented deviation.
- **Test-class typos in plans surface in QA**: TC-12's plan filter said `ToolBeltTests.`
  but the C12 tests live in `FeedingTests.cs` — QA re-ran with the corrected filter and
  recorded the deviation instead of silently re-pinning. The "do not re-pin silently"
  rule works.
- **Measured interval pins beat nominal**: the feeding interval pinned at 49 ticks
  (measured), not 48 (nominal) — pin what the code does after red→green, not what the
  plan guessed.
- **Over-feed latch is strict `>40`** per tending phase, run-wide on RunState; reset
  seam exists but M3-001 owns phase-reset wiring (noted, non-blocking).
- **tools.json loads last** in the data-loader order and all three `MakeTempDataRoot`
  test helpers had to copy it — new data files must update every helper or tests fail
  confusingly.
- **Dependency-vs-board drift**: M2-001 was merged (PR #10) while the board still read
  `code review`; the merge commit in main's history was the source of truth. Check
  `git log` before treating a board dependency as unsatisfied.