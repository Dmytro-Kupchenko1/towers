---
story-key: M2-003-corruptor-rot-wave-four
step: 7
subject: diff + impl-report.md + test-report.md + impl-plan.md
subject-revision: 08a22ea + b2e05959 + effe5c32 + 13429e6c
produced-at: 2026-12-22 17:52
---

# Review — M2-003 Corruptor + Rot Bloom, Waves 2–4 Playable (step 7)

## Verdict: APPROVED

No BLOCKER or MAJOR findings. The branch implements all 10 acceptance criteria of the
approved story plan via the approved TDD impl plan; QA passed 14/14 test cases with no
bugs filed; build and all three test suites re-verified green at review time; the Godot
headless smoke gate re-ran clean. PR opened on `sdlc/M2-003-corruptor-rot-wave-four`,
not merged (night-shift mode — merge gate is a separate step).

## Commit

- Branch: `sdlc/M2-003-corruptor-rot-wave-four` (forked from main @ `08a22ea`).
- Implementation commit: `4c9f056` — `feat(sim): M2-003 corruptor walk-poison, rot bloom, waves 2-4 (M2-003-corruptor-rot-wave-four)` (85 files, +2890/−251).
- Review-report commit: this file, committed on the same branch before push.

## Findings

### Acceptance criteria (story-plan AC 1–10)

| AC | Status | Evidence |
|----|--------|----------|
| 1. Corruptor stats from data (50/3/1.5 ground, `soil_poison`) | PASS | `data/enemies.json`, `Run.cs` loader (fail-fast on missing cinderling), `EnemyStatsDataTests`, TC-01 |
| 2. Husk stats from data (90/6/1.5 ground) | PASS | `data/enemies.json`, TC-01 |
| 3. Corruptor walk-poison: rot 0.3 on tile transitions, idempotent, 0.6 bloom | PASS | `Sim.cs` poison pass, `RotTile` source tracking, `CorruptorPoisonTests`, TC-04 |
| 4. `rot_bloom_threshold` required in fertility.json, fail-fast | PASS | `EconomyConfig.cs` (required key, throws `DataLoadException`), `EconomyTests`, TC-02 |
| 5. Rot bloom one-shot latch per tile | PASS | `CorpseDecaySystem` `FirstRotBloomFired` latch, `RotBloomTests`, TC-05 |
| 6. Waves 2–4 playable, back-to-back, per-vent queues, sim-side one-shot rewards | PASS | `WaveScript.cs`, `RunState.WaveActiveSinceTick`/`LastRewardedWave` (serializable), `WaveScriptTests`, TC-06..TC-09 |
| 7. Wave-4 terminality (no wave 5) | PASS | script has no wave 5; terminal state tested, TC-09 |
| 8. Wave 4 pressure (corruptor + husk mix) | PASS (empirical crossing deferred) | E2E pressure test in `WaveScriptTests`; bloom-crossing wave unobservable in current view — tracked as BACKLOG-005 view gap, not a story defect |
| 9. Determinism preserved (seeded streams, no unseeded RNG) | PASS | `DeterminismTests`; grep confirms no `new Random` outside seeded `Rng`; same-seed identical-state test |
| 10. Data-driven numbers only in `data/` JSON | PASS | all new numbers (husk/corruptor stats, 0.6 threshold, wave dues/rewards) live in `data/`; no C# constants for them |

### Plan deviations (documented in impl-report, acceptable)

1. **SapLevel formula includes husk leak (52 total)** — impl-plan formula omitted husk; impl-report documents the correction. Consistent with GDD §10 husk leak_damage 6 × 4 leaks + wave rewards; tested and pinned. Not a blocker.
2. **Planted-tick march pins 289/717/1307/2047** — empirically pinned in `WaveScriptTests` (float drift of speed-1.5 crossing), documented in the test header. Fine.
3. **GUI visual (rot trail/bloom rendering) deferred to QA** — QA ran the GUI (TC-14 screenshot) and recorded the view gaps as known, non-defect. Acceptable per story scope (sim-first).

### Boundary checks (AGENTS.md / ARCHITECTURE §1–§3)

- `Bloomfall.Sim.csproj`: net8.0, zero Godot references — clean.
- No unseeded `System.Random` anywhere in Sim or Game (grep verified).
- `RunState` additions (`WaveActiveSinceTick`, `LastRewardedWave`) are plain serializable fields with doc comments — mercy-checkpoint/replay contract intact.
- Numbers live in `data/` JSON; `tools/SyncData` run before the smoke test (mirrors under `src/Bloomfall.Game/res/data` updated in the commit).
- `WaveRewardGate.cs` + its 5 tests retired cleanly; Boot now watches `State.Wave` for the advance beat. No dangling references (build green).

## Verification (re-run at review time, 2026-12-22)

- `dotnet build BLOOMFALL.sln` — 0 errors, 0 warnings.
- `dotnet test tests/Bloomfall.Sim.Tests` — **197/197 passed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **32/32 passed** (37 − 5 retired gate tests).
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**.
- Godot headless smoke gate (re-run by reviewer, AC 1 active since diff touches `src/Bloomfall.Game/**` and `data/`): SyncData → build → `Godot --headless` for 15 s → **0 error canaries** (`SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`), **14 `Bloomfall sim tick` lines**, **2 `Bloomfall wave advance` beats**, clean boot line (`phase=Combat`). Kill-by-timeout as expected.
- `.tscn` diff: empty (no scene-file changes; Boot.cs code-only).
- CI: `gh pr checks` run once after PR creation — see PR section below.

## Manual QA (test-report.md)

- Verdict **PASS**, 14/14 test cases, no bug reports filed (`bugs/` empty — confirmed).
- Evidence spot-check: all TC-01..TC-14 logs/test-files present under `PROGRESS/shared/M2-003-corruptor-rot-wave-four/evidence/`; TC-13 smoke log has 14 tick lines / 0 canaries; TC-14 GUI screenshot (9.2 MB) + crops present; TC-10 determinism test log shows 1/1 passed. Consistent with report claims.
- Known view gaps (rot trail/bloom not rendered; corruptor placeholder sprite; AC 8 empirical bloom-crossing wave) recorded by QA as non-defects — backlog items, not story blockers.

## PR

- PR: https://github.com/Dmytro-Kupchenko1/towers/pull/12 (base `main`, head `sdlc/M2-003-corruptor-rot-wave-four`; not merged — night-shift mode, merge gate is a separate step).
- CI at review time: `build-test`, `data-sync`, `godot-boot` all **pending** (run 51115386628). Local equivalents all green; merge gate must wait for CI green.

## Escalation

None. No human decision required; no NEEDS_HUMAN triggers (no contradictory docs, no scope ambiguity, no failing gate).