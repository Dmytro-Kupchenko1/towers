---
story-key: M2-003-corruptor-rot-wave-four
step: 4
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md
subject-revision: 08a22ea + 13429e6c + 7541b3cf + 0faeb0b9 + a144e901
evaluated-at: 2026-12-22 14:13 UTC
---

# Impl-Plan Evaluation: M2-003-corruptor-rot-wave-four

## Verdict: APPROVED

Evaluated the TDD implementation plan (`impl-plan.md`, 10 cycles) against
`story.md`, `story-plan.md` (10 ACs), the approved step-2 evaluation, and the
repo at HEAD `08a22ea`. Every red-state claim in the plan was re-verified
against actual source/data; all claims hold.

## Checklist

### 1. Coverage — PASS

The plan's criterion→test map covers all 10 ACs of `story-plan.md`:

- AC-1 (Corruptor stats: HP 50, leak 3, Slow) → Cycle 1 data test
  (`data/enemies.json` gains husk/corruptor stat blocks; GDD §10 lines 212/215
  verified: husk 90 HP/leak 6, corruptor 50/3, both slow).
- AC-2 (Corruptor poison → pure Rot, no Compost/Fertility) → Cycles 2–3
  (`RotTile.Source` default "corpse"; harvest branch corpse→12 / corruptor→0
  compost, +0 fertility; CONSISTENCY_AUDIT M2 line 42 verified: corruptor
  poison is pure Rot).
- AC-3 (walk-poison on tile transition, idempotent) → Cycle 3 test on
  tile-transition poisoning + repeat-tick idempotence.
- AC-4 (rot bloom >60% Fertility) → Cycle 4 (`rot_bloom_threshold: 0.6`
  required key; GDD §7 line 142 verified).
- AC-5 (waves 2–4 data) → Cycle 5 (`vent_groups` shape; Appendix B lines
  429–431 verified: wave 2 N+E pairs, wave 3 4 husks + 6 cinderlings N,
  wave 4 3 corruptors + 8 cinderlings E, rewards +35/+40/+45).
- AC-6 (WaveScript replaces `Sim.Spawns`, wave-1 regression intact) → Cycle 6
  with pinned wave-1 regression values (completion tick 289, spawnTicks
  [1,30,60,90,120,150,290,320], Enemies=2 at tick 340, wallet 70, SapLevel
  98, leak E5 at (279,2)).
- AC-7 (wave-4 pressure E2E) → Cycle 7 (pressure: true, no defeat: waves
  1–4 SapLevel drain 12+20+36+25 = 93 → 7 remaining).
- AC-8 (determinism) → Cycle 8 two-run JsonSerializer equality.
- AC-9 (retire WaveRewardGate, Boot watches State.Wave) → Cycle 9
  (`WaveRewardGate.cs` IsComplete @48 and Boot.cs lines 28–33/67–92/110–121
  verified as claimed).
- AC-10 (EconomyConfig fail-fast ordering + fixtures) → Cycles 4–5; validation
  order pinned trickle → starting_sap → starting_fertility →
  rot_bloom_threshold → corpse_pile → maw → bands → feeding; the six
  `Sim.Spawns` test call sites and EconomyTests fixture line refs verified
  (~135/159/167/174/257/283/289/295/385/428).

No AC left unmapped; no orphan test without an AC.

### 2. TDD ordering — PASS

Every cycle is red → green → verify with explicit failing-test-first
construction and the standard commands (`dotnet build BLOOMFALL.sln`,
`dotnet test tests/Bloomfall.Sim.Tests`, `dotnet test tests/Bloomfall.Game.Tests`,
compact contiguous `--filter` names). Dependency order is sound: stats data
(C1) before rot source/harvest (C2) before walk-poison (C3) before bloom
(C4) before economy fixtures (C5); wave data (C5) before WaveScript (C6)
before E2E (C7) before determinism (C8); gate retirement (C9) after WaveScript
provides `State.Wave` observation; manual gate (C10) last. The breaking
`Sim.Spawns` → `WaveScript` swap in C6 pins all 6 call sites
(EnemyMarchTests.cs:107,237; CorpseDecayTests:37/469; ToolBeltTests:48;
CorpsePileTests:39; CombatTests:163) — verified all exist.

### 3. Realism — PASS

All red-state claims verified against the repo:

- `data/enemies.json`: husk/corruptor have no hp/leak/speed yet; corruptor
  carries `soil_poison: true`; cinderling {20, 2, 3.0} — matches.
- `data/waves/heartwood.json`: waves 2–11 linear placeholders,
  `vents_by_wave: {}` — matches.
- `data/fertility.json`: no `rot_bloom_threshold`; corpse_pile 45s decay /
  90s rot; decay 8 compost / sickle 12 — matches.
- `data/maps/heartwood.json`: vent_north [12,0], vent_east [23,8] — matches.
- `RotTile.cs` has no `Source`; `Sim.cs:26` `Spawns`; `SpawnQueue` has
  VentTile + ReleaseDue only (no pending query); `Run.cs` wave-1-only block
  lines 76–98 with `sim.Spawns = new SpawnQueue(...)` at 98; `WaveDirector`
  still a stub; `Enemy.Movement` string-field precedent exists — all match.
- `CorpseDecaySystem` ToxicSoilSeconds=10 and sickle rot-clear behavior match
  GDD §7.1 lines 146–150 and CONSISTENCY_AUDIT C4 line 27.

Cycle sizes are achievable slices; the breaking-change surface (SpawnQueue →
WaveScript) is fully enumerated rather than hand-waved.

### 4. Boundaries — PASS

- Sim stays zero-Godot: WaveScript/SpawnQueue/rot-bloom logic all live in
  `Bloomfall.Sim` (net8.0); no Godot API in rule code.
- `Bloomfall.Game` stays a thin shell: Cycle 9 only retires `WaveRewardGate`
  and points Boot at `State.Wave`; Hud.cs:57 comment update is cosmetic.
- `WaveDirector` untouched (stub stays stub) — consistent with the plan not
  inventing a new system boundary.
- Data-driven numbers: all new gameplay numbers (hp/leak/speed, threshold,
  wave dues, rewards) go into `data/` JSON, per AGENTS.md convention.

### 5. Determinism — PASS

- Cycle 8 pins two-run `RunState` JsonSerializer equality with seed 1234 and
  identical inputs — the repo's stated determinism contract.
- No new RNG streams introduced: rot bloom is a deterministic threshold rule;
  walk-poison is tile-state deterministic; no unseeded `System.Random`.
- Rule code remains `+ − × ÷ sqrt` + table lookups; dues/schedules are static
  data. `RunState` stays serializable (no new non-serializable members
  claimed).

### 6. Size — PASS

10 cycles for one story is reasonable given the surface area (3 enemy/wave
systems + economy key + breaking spawn-queue swap + gate retirement + E2E +
determinism + manual gate). Each cycle is individually small and testable;
the two largest (C6 WaveScript swap, C5 wave data) are both mechanical with
pinned regression values. The manual gate (C10) is correctly the final cycle,
not folded into a code cycle.

## Notes (non-blocking)

1. **Wave-2 simplification is pinned, not hidden.** GDD Appendix B says wave 2
   is "6 Cinderlings + 2 split-spawn pairs" (8 enemies); the plan pins 10
   cinderlings = 6 singles (dues 0–150) + 2 pairs at 180/210 (one N + one E
   each, same tick). This is explicitly recorded in story-plan Risk 1 and
   impl-plan Risk 1 with a data-only retune fallback. Acceptable for M2 MVP;
   flag for the GDD owner if the 8-enemy reading is authoritative.
2. **Bloom timing.** The plan correctly notes bloom may cross 0.6 during
   waves 2–3 rather than 4 (Risk 2) — kept as a QA observation, not a sim
   assertion. Correct call; no test should pin bloom-onset wave.
3. **EconomyConfig ordering trap (Risk 6)** is handled by pinning the full
   validation order in C4/C5 and updating the six fixture sites — the
   fail-fast ordering is the most likely red-herring breakage and it is
   pre-identified.

No contradictions found between the plan and GDD v1.3, ARCHITECTURE.md,
CONSISTENCY_AUDIT.md, or the current source/data. Plan is ready for step 5.
