---
story-key: M2-001-corpse-decay-fertility
step: 6b (re-run)
subject: test-plan.md + impl-report.md
subject-revision: f75cd7a + a9713ab3 + cfba0aee
produced-at: 2026-12-22T09:03:44Z
---

# Manual QA Report: M2-001-corpse-decay-fertility (re-run)

## Verdict: PASS

Re-run after step 5 loop 2 fixed BUG-01 (comments-only). All 15 test cases
PASS. TC-12(b) now meets its mechanical criterion: `grep -rn "min of merged"`
over `CorpsePile.cs` + both sim test files exits **1** (no matches), and the
two previously-wrong inline comments in `CorpsePileTests.cs` now document the
correct Max/0 rule. The full regression gate TC-14 re-ran green with the
plan's exact expected counts: Sim.Tests **160/160**, Game.Tests **37/37**,
Tool.Tests **57/57**. Spot re-checks of previously-passing cases (TC-01 decay
grant, TC-11 Maw bands/eat, TC-12a CorpsePileTests) all still pass.

## Environment (re-run)

- Branch: `sdlc/M2-001-corpse-decay-fertility`, HEAD `f75cd7a`
  (`git branch --show-current` / `git rev-parse --short HEAD`); implementation
  still uncommitted in the working tree per the plan's precondition
  (`CorpseDecaySystem.cs`, `RotTile.cs`, `CorpseDecayTests.cs` untracked;
  Sim/Economy/Entities/Core/Run.cs + CorpsePileTests/EconomyTests modified).
  Nothing stashed or committed by QA.
- Stale-assembly checklist (AGENTS.md): `dotnet run --project tools/SyncData` →
  confirmed ("Synced data/ → src/Bloomfall.Game/res/data");
  `dotnet build BLOOMFALL.sln` → exit 0, 0 warnings, 0 errors
  (evidence/TC-14.build-rerun.log). All re-run cases ran after this checklist.
- Godot: `/Applications/Godot_mono.app/Contents/MacOS/Godot` —
  `Godot Engine v4.8.stable.mono.official.6b1d9928d` (prior run, TC-15.log).
- Seeds: 1234 (Boot default) for TC-13 twin-run and TC-15 boot smoke (prior
  run); unit cases TC-01…TC-11 are self-contained (golden map,
  `MakeIsolatedCombatRun`, direct state manipulation). M2-001 draws no RNG.
- `data/` state: SyncData run confirmed; `git diff --name-only -- data/` empty
  (TC-10, prior run) — no data edits, matching impl-report "Data changes: None".
- Evidence root: `PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/`.
  Prior-run evidence files kept as-is; re-run evidence suffixed `-rerun`.

## Results

| Case | AC | Mode | Result | Evidence |
|------|----|------|--------|----------|
| TC-01 | AC1 | headless (dotnet test) | PASS — re-run: 2/2, exit 0 (`DecayGrant_Crosses45s_OneShot_8Compost_4Pct`, `DecayGrant_TwoPilesSameTick_ResolvesInListOrder`) | evidence/TC-01.log, evidence/TC-01-rerun.log |
| TC-02 | AC2 | headless (dotnet test) | PASS — prior run: 2/2, exit 0 (rot conversion at 90 s + occupied-tile idempotence) | evidence/TC-02.log |
| TC-03 | AC3 | headless (dotnet test) | PASS — prior run: 2/2, exit 0 (590-tick not-yet-fired + 11-tick latch; off-tile reset) | evidence/TC-03.log |
| TC-04 | AC4 | headless (dotnet test) | PASS — prior run: 3/3, exit 0 (proration ages 0/15/44: +0 / +0.01333 / +0.03911) | evidence/TC-04.log |
| TC-05 | AC4 | headless (dotnet test) | PASS — prior run: 2/2, exit 0 (cap boundary ages 45/90 → +0.04) | evidence/TC-05.log |
| TC-06 | AC4 | headless (dotnet test) | PASS — prior run: 2/2, exit 0 (rot tile +12/+0 fertility; empty tile `NothingToHarvest`) | evidence/TC-06.log |
| TC-07 | AC4 | headless (dotnet test) | PASS — prior run: 5/5 (criterion ≥5), exit 0 (phase gate, Tending succeeds, double-dip +20 Compost / 0.2→0.28) | evidence/TC-07.log |
| TC-08 | AC5 | headless (dotnet test) | PASS — prior run: 1/1 theory method (9 band-boundary points inside), exit 0 | evidence/TC-08.log |
| TC-09 | AC6 | headless (dotnet test) | PASS — prior run: 3/3, exit 0 (golden exact values; stripped-key fail-fast) | evidence/TC-09.log |
| TC-10 | AC6 | headless (shell probe) | PASS — prior run: `jq -e` → `true`, exit 0 (all exact values incl. 5 bands); `git diff --name-only -- data/` empty | evidence/TC-10.txt |
| TC-11 | AC7 | headless (dotnet test) | PASS — re-run: 2/2, exit 0 (in-radius pile + diagonal rot → 12 Compost each, +0 fertility; out-of-radius untouched) | evidence/TC-11.log, evidence/TC-11-rerun.log |
| TC-12 | AC8 | headless (dotnet test + grep) | **PASS** — re-run: part (a) CorpsePileTests 7/7, exit 0 (incl. `FormedJoin_MultipleFormedPiles_TakesMaxAge`); part (b) grep for "min of merged" exits **1** (no matches) — BUG-01 fixed. Comments inspected: `CorpsePileTests.cs` line 104 now reads "formation age = max of the formed piles' ages; 0 for young merges", line 122 inline comment "formation age = max of formed ages; 0 here (all piles young)", class docstring line 14 documents the same Max/0 rule. | evidence/TC-12.log, evidence/TC-12.grep.txt (prior), evidence/TC-12-rerun.log, evidence/TC-12-grep-rerun.txt |
| TC-13 | AC9 | headless (dotnet test) | PASS — prior run: 1/1, exit 0 (twin runs seed 1234, byte-identical `RunState` serialization, equal tick counts) | evidence/TC-13.log |
| TC-14 | AC10 | headless (build + full regression) | PASS — re-run: build exit 0; Sim.Tests **160/160**, Game.Tests **37/37**, Tool.Tests **57/57**, all exit 0 (matches plan's expected counts exactly) | evidence/TC-14.build-rerun.log, evidence/TC-14.sim-rerun.log, evidence/TC-14.game-rerun.log, evidence/TC-14.tool-rerun.log (prior: TC-14.build.log, TC-14.sim.log, TC-14.game.log, TC-14.tool.log) |
| TC-15 | AC10 (secondary, optional) | headless (Godot boot smoke) | PASS — prior run: background-kill shape (no coreutils `timeout`, BACKLOG-004): exit **143**; log contains `Bloomfall boot — run seeded` (1×) and 4× `Bloomfall sim tick — tick=` lines; `grep -c "ERROR\|Exception"` → **0** | evidence/TC-15.log |

## Bugs found

- **BUG-01 (MINOR) — RESOLVED.** Merge-age doc fix was incomplete in the prior
  run (two inline comments in `CorpsePileTests.cs` stated "formation age =
  min of merged ages"). Step 5 loop 2 fixed them (comments-only). Re-run
  verification: grep for "min of merged" exits 1 (evidence/TC-12-grep-rerun.txt);
  comments at lines 104 and 122 now document the correct Max/0 rule;
  CorpsePileTests still 7/7 green (behavior unchanged, as expected for a
  comments-only fix). See bugs/BUG-01.md.

## Deviations

- None material. This re-run executed exactly the plan's commands for TC-12,
  TC-14, and the spot-check cases TC-01/TC-11/TC-12(a). Cases not re-run
  individually (TC-02…TC-10, TC-13, TC-15) are covered by the re-run of the
  full Sim.Tests suite (160/160, which includes all of them) and their prior
  PASS evidence is retained; the BUG-01 fix was comments-only in a test file
  and touched no sim behavior, so no other case could regress.
- Prior-run deviation notes stand: TC-06/TC-07/TC-09 OR-filters used the
  literal `|` (dotnet test's OR operator); TC-15 used the plan's
  background-kill shape per BACKLOG-004; TC-01 test names additionally
  confirmed via `--list-tests`.