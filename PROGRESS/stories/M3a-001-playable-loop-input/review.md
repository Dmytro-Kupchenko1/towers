---
story-key: M3a-001-playable-loop-input
step: 7
subject: PROGRESS/stories/M3a-001-playable-loop-input/impl-plan.md + PROGRESS/stories/M3a-001-playable-loop-input/impl-report.md + PROGRESS/stories/M3a-001-playable-loop-input/test-report.md
subject-revision: e1d9d72 + cbfeabce + 0bed316e + 63622275
produced-at: 2026-12-24 11:20
---

# Review: M3a-001-playable-loop-input

## Verdict: APPROVED

Pure view/input wiring over tested sim seams, delivered exactly per the approved 6-cycle
plan. No BLOCKER/MAJOR findings; QA 18/18 PASS with 0 bugs; all three test suites green
(Tool.Tests 57/57 after the addendum regex fix); Godot smoke gate re-run and PASS.

## Findings

| Severity | Location | Note |
|---|---|---|
| — | diff vs plan | All 6 cycles implemented as planned; files match the plan's touchpoints exactly (`src/Bloomfall.Game/Input/{GameCommand,InputMapper}.cs` new, `Scenes/Boot.cs` mod, `tests/Bloomfall.Game.Tests/InputMapperTests.cs` new 22 tests, `.github/workflows/ci.yml` scripted-loop step). No scope creep: `Bloomfall.Sim` and `data/` untouched, `Hud.cs` untouched (ShowHint/ClearHint sufficed). |
| — | AGENTS.md boundaries | `InputMapper` is a pure sealed class — zero Godot types/`using Godot` (read-verified); emits the sim's own `GameCommand*` records (no duplication); no RNG, no phase gating (grep `Phase|Cooldown` over `src/Bloomfall.Game/Input/` → 0 matches, QA TC-10). Numbers are data-driven: tool order from `data/tools.json`, frame order from `data/frames.json` ordered array, feed amount from `data/fertility.json` — loaded at runtime in Boot (`LoadToolIds`/`LoadFrameIds`/`LoadCompostPerGrowthStage`) and in tests, never hardcoded. Deterministic fixed-delta scripted loop (TickClock.Dt, 1e-6 tolerance); `RunState` untouched. |
| — | TDD evidence | 22 `InputMapperTests` assert behavior through real sim seams on the golden-map `Run(1234, data/)` (ClickToPlantTests pattern), not implementation details; `ClickToPlantTests` 3/3 regression pin green every cycle (M1-004 default preserved). Cycle 4's GREEN-IMMEDIATE was the plan's documented conditional-RED outcome — honest, recorded. |
| MINOR (recorded, not gated) | QA TC-13 | Wave 1 clears ≈5.2 s real-time before the first injected click lands, so the GUI plant happens in **Tending** rather than Combat. Legal per ARCH §3.1 (Plant is legal Combat+Tending) and the phase where planting is the point; both Space and Enter verified in separate runs. |
| NIT | tests/Bloomfall.Game.Tests/InputMapperTests.cs:51 | `MakeMapper` hardcodes `feedAmountPerStage: 10` (a brief pin) instead of reading fertility.json; the cycle-3+ `MakeGoldenMapper` does read it. Cycle 1–2 tests never assert the amount, so no pin gap — cosmetic inconsistency only. |
| NIT | src/Bloomfall.Game/Scenes/Boot.cs | No newline at EOF (pre-existing style carried through the rewrite). |
| Observation (pre-existing, out of scope) | QA TC-17 | Bulb sprites render ≈+1 tile x / −0.7 tile y off `ViewMath.TileCenter` in captures — M1 organism sprite-path cosmetic; sim tile placement authoritative and pinned (feed-rejection at (11,8), ClickToPlantTests 3/3). Candidate for a future view story. |

### Addendum (orchestrator decision, outside the original plan)

Pre-existing CI blocker fixed in its own conventional commit: `tests/Bloomfall.Tool.Tests/IndexGeneratorTests.cs:134` used regex `^(M[0-7]|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$`, which rejects the six committed `M3a-*` story keys (fails on main too — verified by the orchestrator and re-confirmed here at HEAD e1d9d72 before the fix). Aligned with `tools/StoryBoard/SetCommand.cs:21` and `PROGRESS/README.md:15` → `^(M[0-7][a-z]?|BACKLOG)-[0-9]{3}-[a-z0-9]+(-[a-z0-9]+)*$`. Tool.Tests verified **57/57** after the fix.

## Verification

Re-run at step 7 (working tree = post-story state):

- `dotnet build BLOOMFALL.sln` — **succeeded, 0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed: 284, Failed: 0** (regression pin; no sim changes).
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed: 56, Failed: 0** (InputMapperTests 22/22, ClickToPlantTests 3/3).
- `dotnet test tests/Bloomfall.Tool.Tests` — **Passed: 57, Failed: 0** after the addendum regex fix (was 56/57 with exactly the pre-existing `BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` failure).
- Godot smoke gate (ACTIVE — diff touches `src/Bloomfall.Game/**`), re-run at step 7:
  - SyncData → synced (no-op); `dotnet build src/Bloomfall.Game` → 0 errors.
  - Plain headless boot (15s wall-clock cap, macOS background-kill per BACKLOG-004): `Bloomfall boot — run seeded, phase=Combat` + 5× `Bloomfall sim tick` (tick=60..300), 0× `SCRIPT ERROR`/`Invalid set index`/`null instance`/`Cannot instantiate C# script` — **PASS**.
  - Scripted loop (60s cap): `Bloomfall scripted loop — planted (11,8) ok=True`, `— Ready issued (ok=True)`, `— wave 2 active`, `Bloomfall wave advance — wave 1 cleared, wave 2 active`, 5× `Bloomfall sim tick`, 0× `SCRIPT ERROR`, 0× `FAILED` — **PASS**.
- GUI frame capture (AC 2 visible-outcome): fresh GUI boot run, full-screen capture committed at `PROGRESS/shared/M3a-001-playable-loop-input/step7-gui-boot.png` (boot log healthy: Metal renderer, `Bloomfall boot` + sim tick). Full interactive GUI evidence (plant/Ready/wave-2, belt hints, feed/harvest/prune hints, frame-cycle hints) is step 6b's TC-13..TC-18 screenshot set in the evidence dir.
- `.tscn` diff: **none** (no scene files touched).
- CI (`gh pr checks` at PR creation): **pending** — build-test / data-sync / godot-boot all queued; not blocking (the `in test` state covers awaiting CI).

## Manual QA

- `test-report.md` verdict: **PASS — 18/18 test cases, 0 bugs** (step 6b, stale-assembly checklist run before every Godot execution).
- Evidence spot-check: all 18 TCs have linked files under `PROGRESS/shared/M3a-001-playable-loop-input/evidence/` (62 files: TC logs, grep outputs, GUI screenshots TC-13..TC-18) — verified present in the committed tree.
- `bugs/BUG-NN.md`: none exist (0 bugs found); nothing to disposition.
- Deviations recorded in the test report are all non-gating and echoed above (TC-13 Tending-phase plant, TC-15 evidence substitution from a macOS focus race, TC-16 vk slip kept as extra evidence, TC-17 sprite-offset observation, run bookkeeping).

## Commit

On `sdlc/M3a-001-playable-loop-input` (base main @ e1d9d72):

- `ee88e86` — feat(M3a-001-playable-loop-input): wire full action matrix to keyboard/mouse — playable loop input (Input mapper + GameCommand glue, Boot rewiring + `--scripted-loop` hook, CI scripted-loop step, 22 InputMapperTests)
- `4165256` — fix(tests): accept letter-suffixed milestone keys in StoryBoard key regex (M3a-001-playable-loop-input) (addendum; Tool.Tests 57/57)
- `9ca99d9` — chore(progress): M3a-001 step 1-6b artifacts — plans, evaluations, reports, QA evidence, worklog (story dir + shared evidence + board state flip)
- This review artifact + final worklog entry land in a follow-up `docs(progress)` commit on the same branch (self-referential SHA omitted).

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/18 — base `main`, head `sdlc/M3a-001-playable-loop-input`; description links `test-report.md` and its evidence dir. Not merged (merge gate is a separate step).

## Escalation

None — no BLOCKER/MAJOR, no unresolved bugs, no tooling blockers.