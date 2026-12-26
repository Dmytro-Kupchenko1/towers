---
story-key: BACKLOG-005-godot-qa-harness
step: 7
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-plan.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/impl-report.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/test-report.md
subject-revision: ff62309 + fe531fc7 + f70110d0 + f30af72c
produced-at: 2026-12-26 19:19
---

# Review: BACKLOG-005-godot-qa-harness

## Verdict: APPROVED

Full lane, surface view-ux. All 8 ACs met; 6 TDD cycles + 2 revision loops
executed with observed red→green per the worklog; manual QA PASS 16/16
(loop-1 matrix re-run on the revised build + loop-2 targeted re-checks);
visual gate APPROVED (final re-grade, loop 2 of 2); BUG-01 fixed-verified.

## Findings

No BLOCKER / MAJOR. MINOR / NIT carries (all non-blocking, logged):

- **MINOR (VIS-owned carry):** wave-combat golden — the two mid-lane cinderlings
  sit on vertically adjacent tiles (12,5/12,6) and fuse into one brown clump at
  squint; the dump-pinned projectile tracer is not discernible in-frame.
  Juice is dump-pinned per the bounded-jitter contract (TC-08: 2 enemies,
  1 organism, Projectiles ≥ 1). Natural territory: VIS-007-combat-readability-pass.
- **MINOR (VIS-owned carry):** fertility band tint indistinguishable in-frame
  (band 1 ×1,25 vs band 2 ×1,5 read the same olive); saturation below the GDD
  §12 target. Pre-existing GridRenderer/HudModel maturity — exposure, not this
  story's blame (6c axis 1).
- **MINOR (VIS-owned carry):** DreamModal Option B button-box fill ≈ bark
  backing — separability relies on the gutter + text rows; seed-pod button
  styling is VIS-005/VIS polish beyond this story's checklist (6c axis 3).
- **MINOR (sanctioned deviation, loud pin):** Risk-5 rot state unreachable
  within budget — the high-fertility fixture achieves fertility **0.56 < 0.6**
  (9 latched piles; GDD pins untouched). The plan's Risk-5 hatch fires loudly:
  `DEVIATION: rot state unreachable within budget — fertility 0.56`
  (data-driven bounds via EconomyConfig + RotBloomThreshold seam, invariant
  `0.###` format; never a silent pass). TC-10's 0.28 variant likewise logged.
- **NIT (pin drift, logged):** the test-plan's verbatim F1 (`advance 60` →
  tick 60, 3 enemies) was superseded by the suite's probe-pinned revised F1
  (`place/advance/feed/advance` → tick 258, 2 mid-lane enemies, 1 projectile —
  6c defect 2 juice fix). test-report Deviations #7 records the re-evaluation;
  TC-05/06/08/12 all used the revised fixture consistently.
- **NIT (cosmetic):** `_animTime` capture logs print the engine culture comma
  (`0,146`) — the plan pins presence only, not format (test-report Deviations #3).

Conventions check (AGENTS.md):
- `git diff --stat -- src/Bloomfall.Sim` — **empty** (re-verified at review).
- Pure-core `src/Bloomfall.Game/Qa/` (QaScript.cs, QaScriptRunner.cs): zero
  Godot types, InputMapper pattern; Boot.cs is the only Godot-side wiring.
- Numbers stay in `data/` — frame ids read from frames.json array order (never
  `FrameCatalog.All`), feed amount from fertility.json
  `compost_per_growth_stage`, no literals; `data/` JSON untouched.
- Determinism: fixed-delta `Sim.Advance(TickClock.Dt)`; runner-side frozen-park
  corpse-decay tick is pure arithmetic/no RNG (Tick stays pinned while parked);
  two-run byte-identical dumps proven in-suite (QaCheckpointTests) and
  two-process (TC-05 `cmp` — evidence files re-checked byte-identical at review).
- `RunCheckpoint.CaptureJson` reused, not forked; schema-v1 envelope intact.
- `.tscn` diff: none (C#-only story, per plan scope) — nothing to eyeball.
- `.uid` files committed alongside the new Qa scripts — matches repo convention
  (`git ls-files '*.uid'` shows Boot.cs.uid etc. already tracked).
- Unrelated dirty files (WAVE1 slice plan, other story dirs, `.local/`,
  `Library/`, JuiceMath.cs.uid) deliberately left uncommitted.

## Verification

Re-run fresh at review (2026-12-26):

| Step | Result |
|---|---|
| `dotnet build BLOOMFALL.sln` | **Succeeded — 0 warnings, 0 errors** |
| `dotnet test tests/Bloomfall.Sim.Tests` | **Passed — 309/309** |
| `dotnet test tests/Bloomfall.Game.Tests` | **Passed — 205/205** (baseline 176 + 29 QA/revision pins) |
| `dotnet test tests/Bloomfall.Tool.Tests` | **Passed — 58/58** |
| `git diff --stat -- src/Bloomfall.Sim` | **Empty** |
| Godot smoke gate (SyncData → build src/Bloomfall.Game → headless, 10 s watchdog) | **PASS** — editor-PID pre-flight clean; exit 124 (watchdog kill, expected); canaries `SCRIPT ERROR`/`Invalid set index`/`null instance`/`Cannot instantiate C# script` ×0; `Bloomfall sim tick` ×5; boot line present |
| CI (`gh pr checks`, best effort, once) | **pending** at review time — build-test / data-sync / godot-boot all queued (run 51988856762); not blocking per the skill |

TDD evidence: every cycle's RED observed (compile-red C1/C2, assertion-red
C4/C5/C6, sanctioned pass-through C3 per the step-4 evaluator note) per the
worklog; tests assert behavior (tick exactness, dump round-trip, byte
determinism, line-numbered errors, data-driven frame/feed pins), not
implementation details; Boot.cs/DreamModal/Hud covered by source-text pins
(SceneTree code is not headless-xunit-testable — SpriteQaHookTests pattern).

## Manual QA

`test-report.md` verdict: **PASS** (16/16 loop-1 matrix re-run on the revised
build + loop-2 targeted re-checks: TC-10/TC-11 dump pins, BUG-01 regression
spot-check, both modal goldens re-captured at real 1152×648 with PIL forensics;
wave-combat/tending dumps re-verified byte-identical).

Evidence spot-check (skill requirement — every PASS case has linked evidence):
all TC-01…TC-16 artifacts present under
`PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/` (83 files at root,
plus `prior/` 65-file and `prior-loop1/` 12-file archives). The four §9
goldens verified at review: `file`/`sips` confirm 1152×648 8-bit RGB
(golden-wave-combat/tending-hud/modal-open/high-fertility-rot.png); TC-06.png
is the documented 64×64 headless plumbing fallback. TC-05 determinism dumps
re-verified byte-identical (`cmp` exit 0) at review.

Bugs: **BUG-01 (MINOR) — FIXED-VERIFIED** (broad catch + `_Process` null
guard; `evidence/BUG-01-reverify.log` + `BUG-01-loop2-recheck.log`; source pin
`QaBootHookTests.QaScriptMissingFile_CaughtAndQuits` green). No open bugs; no
deferrals needed.

Visual gate (6c): `visual-evaluation.md` — **APPROVED** (final re-grade, loop
2 of 2). Defect-resolution table: defects 1–3 + BUG-01 all resolved; axes
1–3 PASS with the MINOR carries listed above; before/after modal goldens in
`evidence/` + `evidence/prior-loop1/`; PR body carries the Visual evidence
section. No taste escalations.

## Commit

- `22e9e5e` — feat(game): scripted Godot QA harness — --qa-script/--qa-screenshot,
  canonical state dumps, byte determinism, editor-PID pre-flight
  (BACKLOG-005-godot-qa-harness) — 184 files, +16 423/−25 (story scope only:
  Qa core, Boot/DreamModal/Hud, 3 test files, SKILL.md, story dir, shared
  evidence, INDEX.md, story.md frontmatter).
- Follow-up docs commit (review.md + worklog) appended after PR creation.

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/28 (base main, head
sdlc/BACKLOG-005-godot-qa-harness). CI pending at review time (best effort,
once — not blocking).

## Escalation

None — verdict APPROVED.