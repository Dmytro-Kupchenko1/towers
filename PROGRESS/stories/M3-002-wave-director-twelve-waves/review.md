---
story-key: M3-002-wave-director-twelve-waves
step: 7
subject: PROGRESS/stories/M3-002-wave-director-twelve-waves/impl-plan.md + PROGRESS/stories/M3-002-wave-director-twelve-waves/impl-report.md + PROGRESS/stories/M3-002-wave-director-twelve-waves/test-report.md
subject-revision: 83e9f21 + 8207bad6 + 436d4896 + f0ad2a38
produced-at: 2026-12-23 12:22
---

# Review: M3-002-wave-director-twelve-waves

## Verdict: APPROVED

## Findings

No BLOCKER/MAJOR issues. The diff matches the approved impl-plan (cycles 1–9)
and the story-plan AC 1–10:

- **AC 1–2 (table + reward curve):** `data/waves/heartwood.json` carries all 12
  waves; waves 1–4 shapes unchanged; reward curve 30/35/40/45/50/55/60/65/70/80/90
  (wave 8 = 65, wave 10 = 80 — the placeholder fix); wave 12 has no `sap_reward`.
  Pinned by `WaveDataTests` (9 facts).
- **AC 3 (pressure {4,8,10}):** wave 11 explicitly unflagged per CONSISTENCY_AUDIT
  M1 / v1.3 changelog; `$comment` cites both.
- **AC 4 (dreams {2,6,10}):** `DreamEvent` record + transient `Sim.DreamEvents`;
  emission sits behind the reward one-shot gate in step 5b — once per dream wave,
  no RunState field (story-plan Touchpoints). Emission-only; content deferred to
  M3-005 as scoped.
- **AC 5 (real director + determinism):** `WaveDirector` holds Script + seeded Rng
  (`director` seam, zero M3-002 draws) + optional Sim ref; `Run.cs` wires
  `sim.Director`. `WaveDirectorTests.TwoRuns_IdenticalSpawnLogs1To12` pins
  dual-run spawn-log equality across all 12 waves; `All12Waves_ParkReadyProgression`
  drives the M3-001 phase seams.
- **AC 6 (wave 12 → Victory):** table-driven terminality `Script.HasWave(Wave + 1)`
  → Victory instead of Tending park; `GrantWaveReward` no-op for wave 12;
  over-feed reset kept coherent (Risk 7). `Wave12Completion_Victory` +
  retargeted `PhaseStateMachineTests` pin it (terminal 8522, SapLevel 43).
- **AC 7 (enemy stats):** ash_moth 25/3/3.5, burrower 40/4/2.0, spore_thief
  30/2/4.0, soloist 300/25/1.0 — exact §10 hp/leak; speeds flagged as invented
  tuning in `$comment_m3_002_tuning` (M0-002/M2-003 precedent).
- **AC 8 (soft-lock guard):** params data-only (`soft_lock_guard` block: 5/600/
  wave_sap_reward); step 7b Combat-only, wallet 0 + no organisms, per-wave cap
  counter transient and reset in `Ready()`; integer arithmetic, no RNG.
  `SoftLockGuardTests` 4 facts.
- **AC 9 (season schedule):** `SeasonSchedule` from map `seasons` bias
  ("fixed" → Eternal Summer); query-only, no RunState field. 2 facts.
- **AC 10 (referential integrity):** `WaveDataTests.ReferentialIntegrity_*` —
  every wave enemy id resolves with the full stat triple (the silent-skip trap),
  vents exist in the map, `vents_by_wave` covers 1–12.

Conventions (AGENTS.md):

- `Bloomfall.Sim` is net8.0 with zero Godot references (csproj verified; all new
  files plain C#).
- All game numbers live in `data/` JSON — zero C# literals for compositions,
  rewards, guard params, enemy stats.
- Determinism: no RNG draws added; spawns data-driven; dual-run test pins it.
- `RunState` untouched (no diff) — DreamEvents, guard counter, Director, Seasons
  are all transient Sim-level; serializability preserved.
- `data/` ↔ `src/Bloomfall.Game/res/data` synced (SyncData; `diff -r` clean).
- No `.tscn` changes; `Boot.cs` untouched as the plan expected.
- TDD evidence: 9 red→green cycles logged in worklog.md; new tests assert
  behavior (spawn logs, phase transitions, completion pins, wallet deltas), not
  implementation internals.

Deviations recorded in impl-report.md (all reviewed, all benign): wave-9 spawn
pin fix (4767/4796/… per the due-0-at-anchor+1 release rule); Wave4PressureE2E
runs unhealed deliberately (wave-5 park coincides with the last escort leak);
wave-12 `LastRewardedWave = 12` marked unconditionally (GrantWaveReward no-op);
enemies.json roster completion.

NIT (not fixed): `WaveDirector.cs` lacks a trailing newline.

## Verification

- `dotnet build BLOOMFALL.sln` — 0 warnings, 0 errors (re-run at step 7).
- `dotnet test tests/Bloomfall.Sim.Tests` — 226/226 passed.
- `dotnet test tests/Bloomfall.Game.Tests` — 34/34 passed.
- `dotnet test tests/Bloomfall.Tool.Tests` — 57/57 passed.
- Godot smoke gate (diff touches `data/`): SyncData → build → headless run,
  killed after ~6 s — boot line + 5 `Bloomfall sim tick` lines, 0 SCRIPT ERROR /
  null instance / invalid set index (re-run at step 7; QA evidence TC-15/TC-16
  also pass).
- CI (PR #14, checked once at review time): **build-test pass, data-sync pass,
  godot-boot pass** — all green.

## Manual QA

`test-report.md` — **Verdict PASS, 16/16 cases, 0 bugs.** Every PASS case has a
linked evidence file under `PROGRESS/shared/M3-002-wave-director-twelve-waves/evidence/`
(TC-01…TC-14 xunit probe logs, TC-14 full-suite regression log, TC-15 headless
smoke log, TC-16 GUI log + screenshot). No `bugs/BUG-NN.md` reports exist.
QA deviation (TC-16 ran the binary directly in a fresh process instead of a
reloaded editor) is acceptable — fresh process loads assemblies from disk after
the post-build rebuild, satisfying the stale-assembly gate's intent.

## Commit

- `83e9f21` — feat(sim): wave director 12-wave Heartwood table (M3-002-wave-director-twelve-waves)
  (48 files: sim code, tests, data + res/data sync, all story artifacts, QA
  evidence, INDEX/frontmatter `state: in test`).
- Follow-up docs commit: review.md + worklog final entry.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/14 (base `main`, head
`sdlc/M3-002-wave-director-twelve-waves`; CI green at review time; not merged —
night-shift foreman owns the merge).

## Escalation

None — APPROVED.