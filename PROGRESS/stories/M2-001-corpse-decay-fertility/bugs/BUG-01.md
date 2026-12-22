# BUG-01: Merge-age doc fix incomplete — "min of merged ages" comments survive in CorpsePileTests.cs
- Severity: MINOR
- Test case: TC-12 (part b; part a passed 7/7)
- Repro: On branch `sdlc/M2-001-corpse-decay-fertility` @ `f75cd7a` (uncommitted
  working tree, as QA'd), from repo root run:
  `grep -rn "min of merged" src/Bloomfall.Sim/Entities/CorpsePile.cs tests/Bloomfall.Sim.Tests/CorpsePileTests.cs`
  (no seed involved — pure doc grep).
- Expected: grep exits **1** — no matches. AC8's deliverable is the merge-age doc
  fix: the wrong "min" rule documented nowhere; the Max/0 rule documented instead
  (plan TC-12 mechanical criterion; coverage map: "Doc-fix verified by grep
  (no 'min of merged' remains)").
- Actual: grep exits **0** with two matches, both in
  `tests/Bloomfall.Sim.Tests/CorpsePileTests.cs`:
  - line 104: `// both triggers ONE merged pile at the triggering death's tile,`
    `Members = 3, age timer starts (formation age = min of merged ages).`
  - line 121: `Assert.Equal(0, pile.AgeSeconds); // formation age = min of merged ages`
  (inside `ThirdDeath_MergesAdjacentEntries`). Cycle 8 of the impl-report fixed the
  `CorpsePile.cs` AgeSeconds docstring and the `CorpsePileTests.cs` **class**
  docstring (both now carry the correct Max/0 rule), but missed these two inline
  comments in the test body. The asserted value is behaviorally correct (young
  merge → 0, where min == max == 0) and the `FormedJoin_MultipleFormedPiles_TakesMaxAge`
  pin passes — so this is a cosmetic/comment deviation, not a rule or number error.
- Evidence:
  - `PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/TC-12.grep.txt` (grep exit 0, both matches)
  - `PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/TC-12.log` (part a: 7/7 passed, exit 0)

## Resolution: FIXED (verified in step 6b re-run, 2026-12-22T09:03:44Z)

Step 5 loop 2 fixed the two inline comments (comments-only change). Re-run
verification on `sdlc/M2-001-corpse-decay-fertility` @ `f75cd7a` (working tree):

- `grep -rn "min of merged" src/Bloomfall.Sim/Entities/CorpsePile.cs tests/Bloomfall.Sim.Tests/CorpsePileTests.cs tests/Bloomfall.Sim.Tests/CorpseDecayTests.cs` → **exit 1, no matches**
  (`PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/TC-12-grep-rerun.txt`).
- Fixed comments inspected: `CorpsePileTests.cs` line 104 now reads
  "formation age = max of the formed piles' ages; 0 for young merges"; the
  line-122 inline comment now reads "formation age = max of formed ages; 0 here
  (all piles young)"; class docstring (line 14) documents the same Max/0 rule.
- `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~CorpsePileTests"`
  → 7/7 passed, exit 0 (behavior unchanged, as expected for a comments-only fix)
  (`PROGRESS/shared/M2-001-corpse-decay-fertility/evidence/TC-12-rerun.log`).
- Full regression re-run green: Sim 160/160, Game 37/37, Tool 57/57
  (`evidence/TC-14.{sim,game,tool}-rerun.log`, `evidence/TC-14.build-rerun.log`).

TC-12 now PASSes in full; story verdict updated to PASS.