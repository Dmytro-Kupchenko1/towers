---
story-key: M3a-004-soloist-minimal-boss
step: 6b
subject: PROGRESS/stories/M3a-004-soloist-minimal-boss/test-plan.md + PROGRESS/stories/M3a-004-soloist-minimal-boss/impl-report.md
subject-revision: af365c7 + 1653f51a + 557aa407
produced-at: 2026-12-25 00:14
---

# Manual QA Report: M3a-004-soloist-minimal-boss

## Verdict: PASS

All 13 test cases (TC-01–TC-13) PASS. No bugs found.

## Environment

- **Branch:** `sdlc/M3a-004-soloist-minimal-boss`, HEAD `af365c7` (verified with
  `git branch --show-current` + `git rev-parse --short HEAD`). Step-5 cycles
  1–3 churn **uncommitted** in the working tree — verified as-is per dispatch.
- **Build:** `dotnet run --project tools/SyncData` (data/ → res/data synced,
  confirmed) → `dotnet build BLOOMFALL.sln` → 0 warnings / 0 errors →
  `dotnet build src/Bloomfall.Game` (Debug assembly Godot loads) → clean.
- **Godot:** `/Applications/Godot_mono.app/Contents/MacOS/Godot`,
  v4.8.stable.mono.official.6b1d9928d (from run logs).
- **Seeds/fixtures:** golden seed **1234** (`new Run(seed: 1234, dataRoot
  "data/")`, wave-12 arm at tick 0 via `WaveActiveSinceTick = Tick` +
  `BeginWave()`); sealed-lane march uses seed **7** (the test's own pin).
- **Harness:** BACKLOG-005 not landed — throwaway xunit probe
  `tests/Bloomfall.Sim.Tests/QaProbeM3a004.cs` (6 tests, all green) scripted
  the wave-12 fight and dumped spawn logs / RunState JSON / stat dumps /
  hashes to the evidence dir; named SoloistTests re-run by exact method name;
  Godot headless/GUI log greps + `screencapture` for the GUI case.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC 7 (+ AC 1 spawn) | headless (probe + unit pin) | PASS | evidence/TC-01.spawn-log.txt, evidence/TC-01.state.json, evidence/TC-01.probe.log |
| TC-02 | AC 1 (movement) | headless (probe + unit pin) | PASS | evidence/TC-02.trace.txt, evidence/TC-02.probe.log |
| TC-03 | AC 2 | headless (data probe) | PASS | evidence/TC-03.stats.txt, evidence/TC-03.probe.log |
| TC-04 | AC 3 | headless (probe) | PASS | evidence/TC-04.probe.log |
| TC-05 | AC 4 | headless (unit probe) | PASS | evidence/TC-05.probe.log |
| TC-06 | AC 5 | headless (probe) | PASS | evidence/TC-06.probe.log |
| TC-07 | AC 6 | headless (probe, statics route) | PASS | evidence/TC-07.probe.log |
| TC-08 | AC 8 | headless (probe) | PASS | evidence/TC-08.state.json, evidence/TC-08.probe.log |
| TC-09 | AC 9 | headless (probe) | PASS | evidence/TC-09.state.json, evidence/TC-09.probe.log |
| TC-10 | AC 10 | headless (probe ×3) | PASS | evidence/TC-10.hash.txt, evidence/TC-10.probe.log |
| TC-11 | regression (blast radius) | headless (dotnet test) | PASS | evidence/TC-11.log |
| TC-12 | regression (smoke gate ACTIVE) | headless (Godot) | PASS | evidence/TC-12.log, evidence/TC-12.grep.txt |
| TC-13 | regression (GUI boot, best-effort) | gui (best-effort) | PASS | evidence/TC-13.log, evidence/TC-13.window.png |

### Per-case mechanical criteria observed

- **TC-01:** exactly 17 spawns over 970 ticks — soloist at tick 1, vent_north
  [12,0], Hp 300 / leak 25 / 1.0 t/s / movement "boss" / IsBoss true; squad 1
  = 8 cinderlings at vent_east [23,8], spawn ticks 300/330/…/510; squad 2 at
  540/570/…/750 (interval 30); every escort 20 HP / leak 2 / 3.0 t/s / ground /
  IsBoss false. Final state: Phase 3 (Victory), Wave 12, SapLevel 43
  (100 − 25 − 16×2). `Wave12_EscortSquads_DuesCountsAndStatsPin` green.
- **TC-02:** probe march trace — soloist spawns tick 1 at [12,0]; crossings at
  ticks 61/121/181/241/301/361/421 → tiles [12,1]…[12,7] (float32 accumulation
  convention); tick 481 leak → SapLevel 75, Phase Victory; progress advances
  every tick (never frozen/soft-locked). Axis-rule unit pins green: (0,0)→
  goal (10,4) steps +X; tile (0,5)→goal (4,0) steps −Y; tile == goal → stay;
  tie → X wins; sealed grid → beeline onto Blocked tile.
- **TC-03:** stat dump — soloist `EnemyStats == (300, 25, 1.0f, "boss", false,
  0, false, "", "", true, 60, 3)` (IsBoss true, DeathCompost 60, CorpseMembers
  3); cinderling/husk/ash_moth/burrower/corruptor/spore_thief all IsBoss false /
  DeathCompost 0 / CorpseMembers 0. Spawned soloist `Enemy.IsBoss == true`
  cross-checked via TC-01 spawn record.
- **TC-04:** spawn tick 1 at 300 HP → t0 fires on the spawn tick
  (RewritesFired 1, CopiedOrganId "thorn"); ≤180 → t1, ≤60 → t2; 5 extra ticks
  at Hp ≤ 60 add no fires (cap 3); burst 300→200→50 in one tick fires both
  crossed thresholds exactly once (RewritesFired 3), order-independent.
- **TC-05:** [thorn, lash] → "thorn" (12 × 1.0 > 0); [spit, hum] statless →
  "spit" (first slot, strict `>` tie → scan order); organisms [lash], [thorn]
  → "thorn" (cross-organism scan); no organisms → null.
- **TC-06:** (a) exactly one new projectile: TargetEnemyId 0 (sentinel),
  Dmg 12 (raw, not 15 — no fertility scaling), Speed 10.0, OriginTile [12,4],
  TargetOrganTile [12,6]; (b) Chebyshev-2 tie → TargetOrganTile [12,6] (first
  in list order), CopiedOrganId "thorn"; (c) no organisms → rewrite fires
  (RewritesFired 1, CopiedOrganId null), distance-0 projectile arrives +
  fizzles next tick (Projectiles empty, Hp unchanged, boss alive, no piles).
- **TC-07:** statics route (SoloistStartHpFraction 0.4 / SoloistRewriteCount 4
  / EnragedSoloist true, try/finally reset to D4 defaults): spawn Hp == 120
  (floor(0.4 × 300)); thresholds exactly {120, 90, 60, 30} integer math —
  Hp exactly 90 fires t1 (catches the 0.3 × 300 = 89.99… float trap); t0 fires
  on spawn tick; chain 120→90→60→30 fires t1/t2/t3 → 4 rewrites; Hp = 10 burst
  caps at 4. Standard fraction-0 path (full 300 HP, 3 rewrites) covered by
  TC-04. ChooseDream seam needs Tending + pending dream — statics are the
  scripted path, as the plan pins.
- **TC-08:** probe dump — compost delta exactly **+60** (0 → 60); exactly one
  CorpsePile at [12,0] with Members == 3 (direct corpse_members seed, not a
  Members-1 solo) and AgeSeconds == 0; no sample drops. Regression:
  hand-placed cinderling Hp 0 → Members-1 solo pile at death tile, Compost
  unchanged.
- **TC-09:** probe dump — Phase Victory, Wave 12, LastRewardedWave 12,
  Sap.Amount 120 → 120 **unchanged** (wave 12 absent from WaveSapRewards),
  SapLevel 100 (no leaks), enemies empty.
- **TC-10:** (a) zero draws — full soloist fight (arm → spawn → 3 rewrites →
  death → payout) leaves main Rng + all five §3.14 streams bit-identical; no
  `soloist-copy` stream; (b) dual run — two golden Runs, identical fight
  script → hashes equal (`475e04fa05c98aeb640ffb5eead455fb6eda4e936ecc4f775f113d9f70b28de1`
  both runs, TC-10.hash.txt) AND `Serialize(State)` byte-identical;
  (c) mid-fight checkpoint — tick-1 capture (boss [12,0] 300 HP, RewritesFired
  1, CopiedOrganId "thorn", copy shot [12,0]→[12,6] in flight) → Restore into
  fresh Run → byte-identical State; boss fields + projectile ride
  RunState.Enemies/Projectiles wholesale (19-property envelope pin untouched);
  dual-run continuation 40 ticks past arrival/fizzle identical.
- **TC-11:** Sim.Tests **302/302 ×3 consecutive runs** (QA probes excluded —
  see Deviations), Game.Tests **107/107**, Tool.Tests **57/57**. Named pins
  green: WaveScriptTests 5/5 (TerminalTick 8522), CheckpointTests 11/11 incl.
  `Capture_ProducesVersionedEnvelope`, CorpsePileTests 7/7, CorpseDecayTests
  21/21, DropTests 7/7, EnemyStatsDataTests 5/5 (12-arg soloist pins),
  DreamTests 22/22 incl. `RunModifiers_Defaults`. Zero flakes across ×3
  (RunModifiersStatics collection gate holds).
- **TC-12:** Godot headless (stale-assembly checklist done first): clean boot
  line `Bloomfall boot — run seeded, phase=Combat`, 5× `Bloomfall sim tick`
  (ticks 60–300), **zero** hits for SCRIPT ERROR / Invalid set index / null
  instance / Cannot instantiate C# script; kill exit 143 (SIGTERM of the
  still-running healthy engine = expected timeout-kill semantics).
- **TC-13:** GUI run with display available (Metal/Forward+, Apple M1 Max):
  window boots, console shows boot + 5× sim tick lines, zero SCRIPT ERROR;
  screenshot `TC-13.window.png` (4112×2658) shows the Bloomfall (Debug) window
  rendering the grid view / organisms / HUD. Wave 1 only as planned — soloist
  never appears on screen (no wave-skip input; BACKLOG-005 territory); boss
  visuals deferred to M3a-005/M6–M7. Stale-assembly checklist: SyncData +
  solution + Game Debug builds run before launch; the direct binary launch
  loads the freshly built Debug assembly (no editor in-memory state).

## Bugs found

None.

## Deviations

1. **TC-11 suite count:** the raw Sim.Tests suite is **308** (302 pinned + the
   6 throwaway QA probe tests in `QaProbeM3a004.cs`, which lives in the test
   project for the run). The plan's 302/302 ×3 criterion was verified with the
   probes excluded (`FullyQualifiedName!~QaProbeM3a004`) — 302/302 every run.
   Game 107/107 and Tool 57/57 exactly as planned.
2. **TC-01 trickle:** the plan's precondition says trickle zeroed; the QA
   probe left the economy trickle at default (final Sap.Amount 122). The
   mechanical criterion is the 17-spawn table + stats, which is fully pinned
   and unaffected; SapLevel 43 still matches the escort-leak pin.
3. **TC-13 capture:** `screencapture` captured the full screen (the game window
   is visible and rendering within it); no per-window crop — the plan allows
   "window screenshot if capturable", and the console log is the hard check.
4. **Probe file disposition:** `tests/Bloomfall.Sim.Tests/QaProbeM3a004.cs` is
   the throwaway probe the plan sanctions ("QA may add a probe file"); kept in
   the tree for step-7 reproducibility of the evidence dumps — safe to delete
   at step 7 (suite returns to 302).