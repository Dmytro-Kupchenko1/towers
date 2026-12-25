---
story-key: M3a-004-soloist-minimal-boss
step: 7
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-plan.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-report.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/test-report.md
subject-revision: af365c7 + 49b5d93f + 557aa407 + bea89019
produced-at: 2026-12-25 09:02
---

# Review: M3a-004-soloist-minimal-boss

## Verdict: APPROVED

## Findings

No BLOCKER / MAJOR findings. Diff reviewed in full against story-plan.md (10
ACs), impl-plan.md (5 cycles, pinned decisions 1–13), impl-report.md, and
test-report.md (PASS 13/13).

### AC coverage (all 10 verified in diff + tests)

1. **Spawn + boss movement** — `MovementFor` gains `"boss"` case
   (Sim.cs L92–99); `BossMovement.NextTile` = FlyingMovement axis-rule math
   (MovementArchetypes.cs), ignores flow field + Blocked; soloist spawns due 0
   at tick wave-active+1 (`Soloist_SpawnsDueZero_MarchesSealedLaneToHeartwood`,
   leak tick 481, never frozen). ✓
2. **Knockback-immunity flag** — data `boss: true` → `EnemyStats.IsBoss` /
   `Enemy.IsBoss` (serializable); soloist true, six other enemies pinned false
   (`Soloist_GoldenData_BossFlagsPinned`). `KnockedBack` doesn't exist yet —
   flag is the future contract, as AC 2 states. ✓
3. **Thresholds order-independent** — `Soloist.ThresholdHpPoints` integer math
   {300, 180, 60} standard / {120, 90, 60, 30} Enraged; CombatStep slot (b2)
   pinned between projectile travel (b) and pile aging/death sweep (c)/(d);
   fire loop starts at `RewritesFired` → burst-cross fires each once
   (`Thresholds_BurstCross_200to50_...`). ✓
4. **Highest-DPS copy (A.9)** — `Soloist.HighestDpsOrganId`: raw
   `(Dmg ?? 0) × (Rate ?? 0)`, strict `>` with NegativeInfinity seed → tie goes
   to first in scan order (organism list × slot), all-statless → first slotted
   organ, empty → null. ✓
5. **Copy fires** — `FireSoloistCopy`: pooled projectile, `TargetEnemyId == 0`
   sentinel, raw Dmg (12, no fertility scaling — decision 9), Speed = organ
   projectile_speed; `NearestOrganismTile` min Chebyshev strict `<` → list-order
   ties; no organisms → targets soloist's own tile (distance 0 → fizzle, no
   damage — GDD C.1). ✓
6. **RunModifiers variants** — fraction 0 → full HP (Risk-7 reading documented
   in `Soloist.StartHp`); Enraged 0.4 × 300 = 120 via 1e-9 epsilon; integer
   step = startHp/count catches the 0.3 × 300 = 89.99… float trap (Hp-exactly-90
   pinned). ✓
7. **Escorts** — wave-12 table unchanged (pin only): `Wave12_EscortSquads_
   DuesCountsAndStatsPin` — exactly 17 spawns, soloist tick 1 vent_north +
   2×8 cinderlings vent_east dues 300/540 interval 30, cinderling block pinned. ✓
8. **Death payout** — Id-order sweep: `DeathCompost > 0` → `Compost.Grant(60)`
   before `ResolveDrops`; `CorpseMembers ≥ 3` → direct-seed giant pile
   {Tile, Members 3, AgeSeconds 0} (evaluator note 1); non-boss solo path
   regression pinned. ✓
9. **Victory** — existing step-5b terminality, pin only
   (`Wave12_SoloistAndEscortsDead_LandsVictory_NoSapReward`; wave 12 absent
   from WaveSapRewards, Sap unchanged). ✓
10. **Determinism + serializability** — zero RNG in `Soloist.cs`, b2 slot, and
    `FireSoloistCopy` (grep-verified step 5 cycle 4); six RNG positions
    bit-identical across a full soloist fight; dual-run `Serialize(State)`
    byte-identical; mid-fight checkpoint round-trips bit-identically; boss state
    rides `RunState.Enemies`/`Projectiles` wholesale — no new RunState property,
    19-property envelope pin untouched. ✓

### AGENTS.md hard boundaries

- **Sim zero Godot**: `Boss/Soloist.cs` uses only `Bloomfall.Sim.*` namespaces;
  no Godot refs added anywhere (csproj untouched). ✓
- **Numbers in data/**: `movement: "boss"`, `death_compost: 60`,
  `corpse_members: 3` in `data/enemies.json` with a tuning comment; thresholds
  derive from `EnemyStats.Hp` via integer math. SyncData run and verified in
  sync (`data/enemies.json` ≡ `src/Bloomfall.Game/res/data/enemies.json`). ✓
- **Determinism**: no new Rng stream (copy is draw-free — decision 4); named
  streams untouched. ✓
- **RunState serializable**: `Enemy.IsBoss`/`CopiedOrganId`/`RewritesFired` and
  `Projectile.TargetOrganTile` are plain serializable properties. ✓
- **.tscn diff**: none in this diff (no scene changes) — AC 4 eyeball N/A.

### Findings (minor/nit, non-blocking)

- **MINOR** — `tests/Bloomfall.Sim.Tests/QaProbeM3a004.cs` (6 throwaway QA
  probe tests, BACKLOG-005 harness not landed) is committed and runs in the raw
  suite: step-7 re-run shows **308/308** vs the step-5 record of 302/302 raw.
  Documented deviation in test-report.md; all probe tests green and they dump
  the QA evidence. Probe→harness migration noted for BACKLOG-005.
- **NIT** — Sim.cs spawn block: `stats.IsBoss && RunModifiers.SoloistStartHpFraction > 0`
  guard is redundant with `Soloist.StartHp`'s own fraction check (harmless,
  documents intent).
- **NIT** — `Soloist.ThresholdHpPoints`/`StartHp` take a `RunModifiers mods`
  parameter but read the statics directly (consistent with the codebase's
  statics pattern; parameter kept for call-site clarity).
- **NIT** — `EnemyStats` record still lacks a trailing newline (pre-existing).

### TDD evidence

5 cycles with honest RED records: C1 compile-red (+1 fixture ping-pong),
C2 compile-red, C3 assertion-red (Compost 60 vs 0), C4 green-at-RED pin cycle
(+1 flake ping-pong → `[Collection("RunModifiersStatics")]` gate, Risk 3's
documented fallback; 8+ consecutive clean full-suite runs). 18 SoloistTests +
regression pins (WaveScriptTests 8522, CheckpointTests envelope, CorpsePile/
Decay/Drop, EnemyStatsDataTests, DreamTests).

## Verification

Re-run at step 7 (this review):

- `dotnet build BLOOMFALL.sln` — **succeeded, 0 warnings / 0 errors**
- `dotnet test tests/Bloomfall.Sim.Tests` — **308/308 passed** (302 raw + 6 QA
  probe tests; see MINOR finding)
- `dotnet test tests/Bloomfall.Game.Tests` — **107/107 passed**
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**
- Godot headless smoke: not re-run at step 7 per dispatch (step-5 cycle 5 +
  step-6b TC-12 both PASS; data/ and src/Bloomfall.Game churn unchanged since).
- **CI (best-effort, `gh pr checks` at 2026-12-25 09:02):** build-test,
  data-sync, godot-boot all **pending** — not awaited; merge gate owns CI.

## Manual QA

test-report.md verdict: **PASS — 13/13** (TC-01–TC-13), no bugs found.
Evidence spot-checked: all 23 files present under
`PROGRESS/shared/M3a-004-soloist-minimal-boss/evidence/` (TC-01 spawn/state/
probe, TC-02 trace, TC-03 stats, TC-04–TC-07 probes, TC-08 state+probe,
TC-09 state+probe, TC-10 hash+probe, TC-11 log, TC-12 log/grep/raw,
TC-13 log + window screenshot). No `bugs/BUG-NN.md` reports — nothing to
dispose. Stale-assembly checklist was executed by QA (SyncData + builds before
both headless and GUI runs).

## Commit

- `7f4e1d70e93a47f28d0330372ec093b4e66f6fe0` (short `7f4e1d7`) —
  `feat(sim): wave-12 soloist minimal boss — beeline, organ-copy rewrites,
  death payout (M3a-004-soloist-minimal-boss)` — 48 files: src/Bloomfall.Sim
  (incl. new `Boss/Soloist.cs`), data/enemies.json + synced res/data copy,
  tests (SoloistTests 18, QaProbeM3a004 6, EnemyStatsDataTests/DreamTests
  churn), full story artifact dir, 23 QA evidence files, INDEX.md (incl. the
  unrelated M3a-007 intake row — generated board state, per dispatch).
- Note: `PROGRESS/stories/M3a-007-25d-depth-pass/story.md` left untracked —
  unrelated story intake, belongs to the M3a-007 pipeline.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/21 (base main, head
sdlc/M3a-004-soloist-minimal-boss)

## Escalation

None — no BLOCKER/MAJOR findings, gh/auth/remote all healthy.