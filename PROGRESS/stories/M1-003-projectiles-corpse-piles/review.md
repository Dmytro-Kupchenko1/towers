---
story-key: M1-003-projectiles-corpse-piles
step: 6
subject: impl-report.md + impl-plan.md + impl-plan-evaluation.md
subject-revision: 20f558c + 354a82ea + aad510b7 + 1e6d9900
produced-at: 2026-12-21 19:29
---

# Review: M1-003-projectiles-corpse-piles

## Verdict: DONE

PR opened; all nine acceptance criteria verified against the approved plan
(story-evaluation APPROVED with 6 pinned defaults; impl-plan-evaluation APPROVED).
No BLOCKER/MAJOR findings. One NIT (doc wording), documented below.

## Findings

### NIT 1 — Corpse-pile merge-age docstring vs code (min vs Max)

`tests/Bloomfall.Sim.Tests/CorpsePileTests.cs:14` and `:103` docstring/comments say
"age = min of merged ages"; `src/Bloomfall.Sim/Core/Sim.cs:424` actually takes
`formed.Max(p => p.AgeSeconds)` ("oldest formed age wins", per impl-report's
documented merge/aging rule). Behavior is consistent with AC 6 in every tested
scenario: merged entries are young deaths with Age 0, so min == max == 0 and the
tests pin the contract either way. The divergence only matters for a merge that
includes an already-aged formed pile — an edge the story defers to M2-001 decay
semantics. Fix the docstring wording when M2-001 pins decay behavior; no test or
code change required now.

### Observation — cycles 6–7 passed immediately (impl-report deviation)

impl-report deviation: pool-reuse and determinism contract tests went green on
first run. Verified acceptable: the contracts were built by construction in
earlier cycles, and the tests genuinely pin them — `RunState_RoundTripsCombatState`,
`RestoredState_PoolEmpty_FreshAllocation`, `Determinism_IdenticalStateSameSeed`,
and `CombatPath_DrawsNoRng` all exist in `CombatTests.cs` and would fail on
regression. TDD evidence holds.

### Observation — 2 pre-existing CS8600 warnings

`src/Bloomfall.Sim/Core/Sim.cs:225` and `:332` (null-literal-to-non-nullable
conversions). Baseline-verified in impl-report and re-confirmed by forced
`--no-incremental` rebuild at step 6: exactly these 2 warnings, none introduced
by this story. Not a blocker; cleanup belongs to a future hygiene pass.

## Verification (re-run at step 6)

- `dotnet build BLOOMFALL.sln` — **green**, 0 errors, 2 pre-existing CS8600 warnings (see above).
- `dotnet test tests/Bloomfall.Sim.Tests` — **132/132 passed** (matches impl-report; 24 new tests: CombatTests ×18, CorpsePileTests ×6).
- `dotnet test tests/Bloomfall.Game.Tests` — **19/19 passed** (matches impl-report).
- `dotnet test tests/Bloomfall.Tool.Tests` — **56/56 passed** (matches impl-report).
- Godot headless smoke (gate active — `data/` changed): `SyncData` run, `dotnet build src/Bloomfall.Game` green, headless boot logged `Bloomfall boot` + `Bloomfall sim tick` through tick 420, killed after 8 s (exit-143 acceptance per impl-report); error scan for `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`: **0 hits**.
- `data/` ↔ `src/Bloomfall.Game/res/data`: `diff -rq` clean after SyncData.
- Boundary checks: `Bloomfall.Sim.csproj` net8.0, zero Godot refs (only comments mention Godot); no unseeded `Random`/transcendentals in Combat/Projectile/CorpsePile code; combat path draws no RNG (ties break by Id); `RunState.CorpsePiles`/`Projectiles` + `Organism.Cooldown` round-trip tested; combat order in `Sim.Step`: cooldown-tick → fire → travel/hit → pile aging → Id-order death sweep → leak.
- AC 5 tick arithmetic spot-check: impl-report observed first shot tick 60, death tick 126, delta 66 ticks ≤ 150 bound; pinned test asserts the same.
- `gh pr checks https://github.com/Dmytro-Kupchenko1/towers/pull/8` — best-effort, run once: **pending** (build-test, data-sync, godot-boot). Not blocking; local verification above is authoritative for this gate.

## Commit

- `4a58ffc` — `feat(sim): pooled projectiles, DamagePipeline, and corpse piles (M1-003-projectiles-corpse-piles)` (23 files, +2146/−19): sim code, tests, data/organs.json + res copy, story artifacts, M1-002 knowledge entry, orchestrator board-state edits (story.md `todo → in progress`, INDEX.md).
- Base: `20f558c` (docs: mark M1-002 done after PR #7 merge — local-only board-state commit, rides along in the PR since origin/main lacks it).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/8 (base `main`, head `sdlc/M1-003-projectiles-corpse-piles`; not merged — human reviews/merges).

## Escalation

None. Dependency M1-002 satisfied (PR #7, merge commit 5c91e5d). Orchestrator runs
`storyboard set` for the state transition; nothing hand-edited here.