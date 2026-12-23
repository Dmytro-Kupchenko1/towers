---
story-key: M3-002-wave-director-twelve-waves
step: 2
subject: story.md + story-plan.md
subject-revision: f23e258 + f45a7639 + 69b7efb6
evaluated-at: 2026-12-23T12:45:00Z
---

# Story Evaluation: M3-002-wave-director-twelve-waves

## Verdict: APPROVED

Re-evaluation after revise loop 1. The prior REVISE (R1: AC 7 enemy stats vs GDD
§10) is fully resolved, and the two additions (AC 8 soft-lock cap, AC 3 changelog
citation) check out against the GDD and ARCHITECTURE. All checklist items 1–5 PASS.

## Checklist results

### 1. Completeness — PASS

Unchanged from the first evaluation: all six draft ACs in `story.md` map onto the
plan (ACs 1–10), scope In/Out is explicit, deferrals match ARCHITECTURE §8
(snapshot/restore → M3-003/M6, behaviors → M3-004, dream content → M3-005,
Soloist mechanics + Seeds ×3 → M6-001), and risks 1–9 are all present with
dispositions. The revise loop added detail (cap param, §10 exact pins) without
dropping anything.

### 2. Testability — PASS

Every AC maps to a mechanical test in `tests/Bloomfall.Sim.Tests`. The loop-1
updates strengthen this:

- AC 7: data-integrity test now asserts the **exact §10 hp/leak** for all four new
  rows (ash_moth 25/3, burrower 40/4, spore_thief 30/2, soloist 300/25) plus
  referential integrity through Run wiring.
- AC 8 cap: `SoftLockGuardTests` specifies "+5 lands every 600 ticks; drip stops
  once the wave's cumulative drip reaches its `sap_reward`; inert when organisms
  exist, wallet > 0, on wave 12, or outside Combat" — fully mechanical, including
  trickle disabled via the settable `Sim.SapTricklePerSecond`.
- AC 3: flagged set == {4, 8, 10} unchanged; the changelog citation is now
  verifiable (see item 3).

Existing test files named all exist (`WaveDataTests.cs`, `WaveScriptTests.cs`,
`WaveOneLoopTests.cs`, `PhaseStateMachineTests.cs`, `DeterminismTests.cs`,
`EnemyMarchTests.cs`); regression list and the AGENTS.md stale-assembly /
BACKLOG-004 no-`timeout` manual-check notes are intact.

### 3. GDD alignment — PASS

**R1 resolution verified against GDD §10:**

| Enemy | GDD §10 | Plan AC 7 pins | Match |
|---|---|---|---|
| ash_moth | hp 25, leak 3, Fast | hp 25, leak 3, speed 3.5 (tuning) | ✓ exact |
| burrower | hp 40, leak 4, Medium | hp 40, leak 4, speed 2.0 (tuning) | ✓ exact |
| spore_thief | hp 30, leak 2, Very fast | hp 30, leak 2, speed 4.0 (tuning) | ✓ exact |
| soloist | hp 300, leak 25, Slow | hp 300, leak 25, speed 1.0 (tuning) | ✓ exact |

Speeds remain invented tuning flagged in `$comment` — consistent with the
repo's own convention (`data/enemies.json` pins cinderling 3.0 for "Fast" and
husk/corruptor 1.5 for qualitative speeds; M0-002/M2-003 `$comment` precedent).
Movement tags match the existing rows (ash_moth `flying`, burrower `burrower`
already in the JSON; spore_thief/soloist `ground` matches Run.cs's default).
Dependencies section's full-roster recap (cinderling 20/2, husk 90/6,
corruptor 50/3 already in JSON) is accurate.

**AC 8 cap adjudicated — ACCEPT, no contradiction:**

- GDD Appendix B's guard (+5 Sap/10s "until resolved") and ARCHITECTURE §3.6
  (line 144: "+5 Sap/10s when player has no Sap and no organisms") carry no
  explicit cap. The plan says so honestly and anchors the cap to the only
  canonical wave-income cap in the docs: C.3's Leacher rule ("capped at the
  wave's Sap reward... can eat your wave income, never your banked stock").
  The §7.2 citation discrepancy is openly noted (§7 has only §7.1) — no false
  citation shipped.
- The cap is coherent with "until resolved": it equals one wave's payout
  (30–90 Sap), which is enough to plant an organism and resolve the
  no-organisms condition, so it cannot reintroduce a soft-lock in practice.
  It also matches C.8's guardrail philosophy ("never fully soft-lock").
- Wave 12 inert (no `sap_reward`) is consistent with AC 6 (Victory, no reward).
- Params stay data-driven (`soft_lock_guard: { sap_per_burst: 5,
  period_ticks: 600, cap: "wave_sap_reward" }`), per the numbers-in-data rule.

**AC 3 changelog citation verified:** GDD v1.3 changelog (line 4) states
verbatim "Pressure-wave flag moved to wave 10 (§11↔Appendix B)" — the plan's
quote is exact, and it agrees with CONSISTENCY_AUDIT M1 (pressure = 4/8/10,
wave 11 unflagged pre-boss assault).

Everything from the first evaluation stands: reward curve 30/35/40/45/50/55/60/
65/70/80/90 for waves 1–11 with wave 12 no-sap (Appendix B / §7.1, replacing the
54/60/66/72/78/84/90 placeholder); compositions/vents per Appendix B; dreams
after 2/6/10 as event emission only; canonical soft-lock-guard wording; Heartwood
Eternal Summer fixed (`"seasons": "fixed"` exists in `data/maps/heartwood.json`).

### 4. Architecture alignment — PASS

§3.6 (guard wording + combat trickle +1/8s), §3.10 (WaveDirector/SeasonSchedule/
DreamEvent), §3.14 (determinism), §2 layout (`Waves/DreamEvent.cs`,
`Waves/SeasonSchedule.cs` new), §6 test rows, §8 M3 — all consistent. Verified
seams from the first evaluation remain valid: `Sim.SapTricklePerSecond` settable
(Sim.cs:42), step-5b sap-only gate exists and goes inert once waves 5–11 are
scripted (risk 8 keeps its shape for future maps), `RunPhase.Victory` exists,
`Sim.PreviewNextWave` exists (Sim.cs:197), `Run.cs` skips stat-less types
(Run.cs:54–57) so AC 7's premise holds, `vents_by_wave` covers 1–4 only. Zero-Godot
boundary and RunState serializability (transient Sim-level dream sink preferred)
respected.

### 5. Scope — PASS

Unchanged and coherent: wave 12 → Victory directly (risk 7), escorts
schedule-driven now / HP-threshold rewire in M6-001 (risk 3), sap-only gate kept
but inert (risk 8), Appendix B "30s tending" resolved in favor of M3-001's
player-paced Ready (risk 6), Leacher drain interaction stays M5 (risk 5, now with
the guard-cap question resolved in AC 8). One coherent slice; M3 exit criterion
("full 12-wave Heartwood run loop") reachable.

### 6. Determinism — PASS

No RNG draws in M3-002; the 12-wave schedule is deterministic by construction
(dual-run spawn-log equality test proves it). Named-stream split correctly
deferred to M3-004+ per §3.14. TickClock 1e-6 epsilon pins inherited from M3-001.
No unseeded `System.Random`, no transcendentals.

## Notes for implementer

- **Cap semantics pin:** "cumulative drip stops at the wave's `sap_reward`" —
  track per-wave cumulative guard drip (reset on wave arm), stop firing bursts
  once `drip_total >= sap_reward`; wave 12 (no reward) never fires. Test both
  the stop condition and the per-wave reset.
- **Vent alternation (risk 2):** N→E→N→E in Appendix B table order is invented
  (GDD gives vents per wave, not per type) — flagged in the plan; put it in the
  JSON `$comment` per the M0-002/M2-003 precedent. Concrete assignments are
  internally coherent.
- **Wave-12 escort pacing (risk 3):** soloist due 0, squad 1 `start_due: 300` as
  an invented boss-entrance anchor, squad 2 on the stagger convention — fine for
  M3-002; do not implement the GDD's 60%/20% HP triggers here (M6-001).
- **Soloist test approach (risk 4):** inline `EnemyStats` in the wave-12
  completion test, not shipped-data manipulation — per the Sim contract.
- **M3-001 seams:** build on wave-completion → Tending park, `ReadyCommand` arms
  Wave+1 (Tending-only), Scouting kickoff owns wave 1. Wave 12 is the only wave
  that goes straight to Victory (branch before the generic park, risk 7).
- **Minor misattribution, harmless:** risk 5 calls the cap "the evaluator's cap
  question (R1)" — R1 was the enemy-stats revision; the cap grew out of the
  risk-5 note. The substance is sound and C.3-anchored; no action needed.
- **Provenance:** plan frontmatter lists `subject-revision: f23e258 + f45a7639 +
  4ff72d48` (its consumption of the loop-0 evaluation); this artifact's header
  copies the dispatch set `f23e258 + f45a7639 + 69b7efb6` verbatim. Risk 1's
  working-tree drift note (`state: todo → new`, body identical) is acknowledged;
  the orchestrator owns the `state` key and INDEX.