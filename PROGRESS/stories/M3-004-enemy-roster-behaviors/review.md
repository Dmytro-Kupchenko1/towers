---
story-key: M3-004-enemy-roster-behaviors
step: 7
subject: PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-plan.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/impl-report.md + PROGRESS/stories/M3-004-enemy-roster-behaviors/test-report.md
subject-revision: 6959785 + 8a27ea32 + a4319aed + deb47d4c
produced-at: 2026-12-23 22:32
---

# Review: M3-004-enemy-roster-behaviors

## Verdict: APPROVED

Full lane. Steps 1–6b complete (worklog.md; test-report.md PASS 11/11, no
bugs). Step 7 re-ran verification, reviewed the diff (`cc40fb9..HEAD`,
29 files +2870/−64), committed the QA artifacts (`c6b7cb2`), and opened the
PR (#16).

## Findings

No BLOCKER / MAJOR findings. The implementation matches the approved
impl-plan.md's pinned decisions 1–8 one-for-one:

- **Armor math** (`Combat/DamagePipeline.cs`): `Hp = max(0, Hp − max(0, dmg −
  armor))` — flat reduction, armor-0 identity preserved, clamp at 0; `TODO
  M3b` marker removed; husk pins armor 3 in `data/enemies.json` with
  `$comment_m3_004_tuning` provenance (target arithmetic 12−3=9, plan decision
  1). Loader fail-fast `enemy_armor_invalid` (Run.cs).
- **FlyingMovement dispatch** (`Pathing/MovementArchetypes.cs`, `Core/Sim.cs`):
  straight-line axis rule (larger |delta| first, X wins ties, delta-zero →
  current tile), integer math, ignores Blocked; cached static archetypes via
  `MovementFor` replace the hardcoded `new GroundMovement()` (no per-tick
  allocation; unknown/ground → GroundMovement; soloist stays ground until M6).
- **Burrower latch** (`Enemy.PassedFirstLine` + Sim movement-step hook):
  unlatched → beeline axis rule ignoring Blocked (same math as flying);
  latched → `field.NextStep` gradient. Latch = first organism-tile entry
  (list-scan `State.Organisms`, plan decision 3); idempotent.
- **Thief steal/flee/carry** (`Enemy.CarriedSample/Fleeing/FleeFromTile`,
  `Sim.FleeStep`): steal = first slot-order organ from a Mature
  (`GrowthStage >= 2`) organism with slotted organs (C9), slots rebuilt
  without it; flee = reverse flow field (highest finite-distance neighbor,
  strict `>` keeps Orthogonals-order ties; no finite neighbor → beeline away,
  sign flipped — plan decision 7); flee-clear when distance strictly exceeds
  the steal tile's distance → wave completion can never stall (plan Risk 3
  mitigation is in the code).
- **ResolveDrops** (`Sim.cs`, death-sweep slot (d) after `RecordCorpseDeath`,
  Id order preserved): (1) carried sample guaranteed (C9 + plan decision 2 —
  in addition to type rules); (2) first kill of type records TypeId +
  guarantees primary with NO draw (unknown-type/empty-primary skip mirrors the
  spawn block); (3) repeat kills draw the `drops` stream EXACTLY ONCE at
  0.25 → secondary on hit. `AddSample`: under cap 6 → acquisition order; at
  cap → `Compost.Grant(5)`. Draw discipline pinned by `DropTests` reference-Rng
  state comparisons + `DropsStream_Only_Draws` (main Rng + other four streams
  unchanged).
- **Anti-air targeting** (`Combat/Targeting.cs`, `Entities/OrganCatalog.cs`,
  `data/organs.json`): additive `hits_air` bool (hum is the only carrier;
  plan decision 5), `OrganDef.HitsAir` trailing optional + fail-fast
  `organ_hits_air_invalid`; `SelectTarget(..., hitsAir = false)` trailing
  optional; eligibility `ground || (flying && hitsAir)`; burrower excluded
  (M4 TODO kept); Sim fire site passes `organ.HitsAir`. `Targeting_Ignores
  _FlyingEnemy` (ground-only thorn) stays green.
- **Checkpoint 19-prop envelope + carry restore**: `RunState` gains serializable
  `Samples` (SampleRack) + `FirstKilledTypes` (17→19); `Capture_Produces
  VersionedEnvelope` pin updated; `Restore_MutatesEveryField` mutates/restores
  both new fields; `Samples_FirstKilledTypes_CarryState_SurviveSnapshotRestore`
  proves rack/first-kills/carry/`FleeFromTile` + identical drops-stream
  position + byte-identical RunState survive snapshot/restore. Schema stays v1
  (plan decision 4; no literal hash pins exist — verified).
- **Determinism pins**: `Determinism_DropSequenceIdenticalSameSeed` (dual
  same-seed runs with kills → byte-identical RunState incl. rack + identical
  drops-stream state); `CombatPath_DrawsNoRng` rewritten to the isolated
  single-kill cross-seed form (1234 vs 9999 → RunState byte-identical, main
  Rng unmoved, drops stream at pre-combat position — first kill draws nothing).
  No transcendentals, no unseeded `System.Random`; all drop numbers live in
  `data/enemies.json` `sample_drops`.

### NITs (non-blocking)

1. **Missing EOF newlines** in `SampleRack.cs`, `Sim.cs` (SampleDropRules
   record), `Enemy.cs`, `OrganCatalog.cs` — matches the pre-existing repo
   pattern (`Enemy.cs`/`EnemyStats` were already newline-less before this
   diff); cosmetic only.
2. **Worklog gap**: the last step-6b entry ends "next: write test-report.md"
   and no entry records test-report.md's creation — covered by this step-7
   entry; QA verdicts/evidence are complete regardless.

### QA deviation sanity-check (D1–D9, test-report.md)

All nine deviations are plan-arithmetic or environment artifacts; none hides
an AC violation:

- **D1 (rack prefix)**: plan missed that thorn's rng-4 Chebyshev covers column
  12 → thief 1 (descending column 12) dies before the first cinderling. Actual
  rack `[thorn, lure, lure, thorn]` is correct per C9 + §6 (carry guaranteed
  on kill + first-kill primary). Game behavior correct.
- **D2/D9 (cumulative enemy Ids)**: Ids increment across waves (wave-8 thief =
  Id 79); probes pin by spawn order/carry — behavior identical.
- **D3 (GUI wave-8 parks anyway)**: better than predicted; plan marks
  do-not-fail either way.
- **D4 (TC-11 wave-advance line)**: unreachable on UNPATCHED Boot — wave-1
  leak-only completion parks Tending at ~tick 309 and Boot has no Ready input
  (documented M3-002 gap, BACKLOG-005). Underlying behavior proven: park at
  ~309 = wave-1 completion, and the literal "wave 1 cleared, wave 2 active"
  line is proven on the real binary in TC-09 (waves 1→12 all advance).
- **D5 (plan key typo)**: schema is `leak_damage`/`speed_tiles_per_sec`;
  assertions re-run with correct keys, all hold.
- **D6/D7/D8**: verbosity, probe-cleanup ordering (both runs in evidence),
  no `timeout` binary (python3 wrapper, exit 124 = expected) — environment
  artifacts only.

## Verification

Re-run at step 7 (HEAD `c6b7cb2`, post step-5 code; no code changed since the
step-5 smoke gate):

- `dotnet build BLOOMFALL.sln` — **0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **262/262 passed**.
- `dotnet test tests/Bloomfall.Game.Tests` — **34/34 passed**.
- `dotnet test tests/Bloomfall.Tool.Tests` — **57/57 passed**.
- Exact counts match impl-report.md and test-report.md (TC-08) — no drift.
- SyncData parity: `data/enemies.json` / `data/organs.json` identical to
  `src/Bloomfall.Game/res/data/` copies (verified at step 7).
- AGENTS.md boundaries: zero Godot refs in `Bloomfall.Sim` (grep — comments
  only); numbers live in `data/` (husk armor + `sample_drops` block + hum
  `hits_air`); named `drops` stream only; RunState fully serializable (19 props
  + enemy carry state).
- `.tscn` eyeball (AC 4): no `.tscn` files in the diff — nothing to check.
- Godot smoke gate (AC 1, data/ touched): step 5 PASS (SyncData → build →
  headless 15 s: exit 124 expected kill, 0 error patterns, `Bloomfall sim tick`
  ×5 to tick 300, log `/tmp/godot-smoke-5.log`); re-proven on the real binary
  in step 6b TC-09 (patched Boot: waves 1→12 incl. wave-8 park, 142 tick
  lines) and TC-11 (unpatched: 300 ticks with the new serializable enemy
  fields rendering without crashing). Not re-run at step 7 — no code changed
  since those runs (docs/QA artifacts only).
- GUI frame capture (AC 2, "see X"): TC-10 screenshots
  (`evidence/TC-10.before.png` wave 5, `TC-10.after.png` wave 7; valid
  4112×2658 PNGs; 1172 flying-on-blocked-tile lines, 10 burrower-surfaced
  lines) — QA evidence satisfies the visible-outcome ACs.
- CI (best effort, `gh pr checks` once at 22:32): build-test / data-sync /
  godot-boot all **pending** — not waited on; the `in test` state (orchestrator-
  set) covers awaiting CI.

## Manual QA

- `test-report.md` verdict: **PASS** — 11/11 cases (TC-01…TC-11), no bugs
  filed (no `bugs/BUG-NN.md` to disposition).
- Evidence spot-check: all 19 evidence files present under
  `PROGRESS/shared/M3-004-enemy-roster-behaviors/evidence/` (TC logs 01–11 +
  TC-03-06 combined, probe copies ×4, TC-10 screenshots ×2 + screencapture
  err); TC-08 log confirms exact suite counts; TC-10 screenshots are valid
  PNGs.
- Stale-assembly checklist honored by QA (SyncData → build → Debug assembly →
  run; test-report.md Environment section).
- Handoff cleanup verified: `Boot.cs` reverted (git status clean at commit
  time), throwaway `M3004WaveProbe.cs`/`M3004Diag.cs` deleted from `tests/`.

## Commit

On branch `sdlc/M3-004-enemy-roster-behaviors`:

- `cc40fb9` — branch point (main, M3-003 merge)
- `74a49c9` — feat(sim): enemy roster behaviors — armor, flying/burrower
  movement, thief steal/flee, sample drops, anti-air targeting (step 5;
  28 files +2733/−64)
- `6959785` — docs(progress): impl-report + final worklog (step 5)
- `c6b7cb2` — chore(progress): M3-004 QA artifacts — test plan, test report
  (11/11 PASS), evidence logs (step 7; 25 files)
- (follow-up commit: this review.md + worklog step-7 entry)

## PR

https://github.com/Dmytro-Kupchenko1/towers/pull/16 (base `main`, opened by
step 7 with the standard SDLC description incl. the "Manual checks for the
reviewer" section; CI pending at review time — see Verification).

## Escalation

None. No BLOCKER/MAJOR findings; QA PASS with evidence; all deviations
documented and sanity-checked. Board state transition after PR creation
(`in test`) is the orchestrator's per board rules.