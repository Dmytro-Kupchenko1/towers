---
story-key: M1-001-sap-compost-wallets
step: 2
subject: story.md + story-plan.md
subject-revision: 819f724 + 87f0cc72 + 1dff3cbe
evaluated-at: 2026-12-21T09:38:32Z
---

# Story Evaluation: M1-001-sap-compost-wallets

## Verdict: APPROVED

Revision loop 1 resolved the prior gap (Appendix B starting state) via option (a):
AC-10 pins the starting state data-driven, with scope, touchpoints, risks, and a
dedicated test all updated consistently. All checklist items 1–5 PASS.

## Checklist results

1. **Completeness — PASS.** story.md (unchanged, hash 87f0cc72) and the revised
   story-plan.md (produced-at 2026-12-21T09:35:12Z) contain restatement, 10 ACs,
   scope in/out, touchpoints, dependencies, 8 risks, and a test strategy. Dependency
   M0-002 verified `state: done`. The prior evaluation's required revision is
   addressed in full: AC-10 + Scope-In bullet + Touchpoints (`data/fertility.json`
   now marked **written**) + Risk #8 + a dedicated starting-state test.
2. **Testability — PASS.** Every AC maps to a concrete test, including the new
   AC-10: golden-map `Run` construction → Sap = 120, Compost = 0, Fertility = 0.2,
   SapLevel = 100 (map-sourced); missing `starting_sap`/`starting_fertility` in a
   temp data root → fail-fast. Prior pins still hold: trickle math (3600 ticks → 7,
   5400 → 11; arithmetic verified against GDD §7 "~7–11 Sap per wave"), phase
   gating, wave-1 +30 grant, floor/clamp, SapLevel-unchanged, double-run
   determinism, zero-Godot guard.
3. **GDD alignment — PASS.** The starting-state gap is fixed: GDD Appendix B line 413
   ("Starting state: 120 Sap, 0 Compost, Heartwood 100 Sap Level, Fertility 20%")
   and the CONSISTENCY_AUDIT.md "Starting state" row are both cited and pinned by
   AC-10 with data-driven keys (`starting_sap: 120`, `starting_fertility: 0.2`).
   Compost = 0 as wallet default is explicitly justified (not a tuning constant).
   SapLevel = 100 correctly stays map-sourced (`data/maps/heartwood.json`, per
   Run.cs/Sim constructor behavior verified earlier), untouched by wallet init.
   All other numbers re-verified: trickle 1 Sap/8 s combat-only (§7 line 140),
   rewards +30→+90 waves 1–11 (§7.1 line 166; `data/waves/heartwood.json` carries
   them), `sap_trickle_seconds: 0.125` exists in `data/fertility.json`, fertility
   bands 0.0–1.0, Leech cap 8 Sap/wave/hybrid real (GDD Appendix A line 401) and
   explicitly deferred. No contradictions with CONSISTENCY_AUDIT.md.
4. **Architecture alignment — PASS.** §2 Economy/ layout; §3.6 contracts; §3.1
   combat-only gate; §3.14 determinism (no RNG, `× ÷` only); net8.0/zero-Godot
   boundary; RunState serializable shape with round-trip test; M0-001 fail-fast
   loader contract extended to the new keys. Risk #8 verified against the repo:
   the ArchitectureTests fertility.json guard only requires `fertility_bands`
   (ArchitectureTests.cs line 79, presence-only check), so the two additive keys
   keep the guard green; the keys do not exist in data yet, which is exactly the
   implementation task.
5. **Scope — PASS.** Still one task: three small types + RunState wiring + trickle
   step + loader + reward hook + two additive data keys + tests. The schema lift is
   minimal (two keys, no renames/removals) and the rest of the "no schema changes"
   constraint is preserved. No hidden mega-features.
6. **Determinism — PASS.** Trickle is pure arithmetic (no new RNG stream); AC-8
   double-run test; 0.125 exact in binary float; no unseeded `System.Random`
   (existing guard covers it). Starting-state init is deterministic construction.

## Notes for implementer

- **`starting_fertility: 0.2` scale:** author as a 0–1 fraction to match the
  `fertility_bands` scale (0.0–1.0), not `20` — Risk #8 already pins this; keep the
  loader's fail-fast on missing keys so the Appendix B state can never regress
  silently to 0.
- **RunState.Sap doc comment** ("Trickle source: Heartwood Sap Level"): the plan now
  includes the fix (Touchpoints) so it doesn't imply trickle decrements Sap Level;
  AC-7 (leak is the only SapLevel mutator) remains the contract.
- **`sap_trickle_seconds` semantics:** the rate reading (0.125 Sap/s ≡ 1 Sap/8 s) is
  confirmed by the AC-4 band; keep the code comment and the suggested sanity guard
  (rate ≤ 1 Sap/s) so a future re-authoring to `8` fails loudly.
- **Phase is never `Combat` today:** tests must set `State.Phase = RunPhase.Combat`
  directly; do not gate on "not Tending" (AC-3 pins Combat-only; Risk #2 stands).
- **SyncData:** `data/fertility.json` changes this story, so run `tools/SyncData`
  before any Godot export build (already noted in the plan's constraints).
- **Wave rewards:** `data/waves/heartwood.json` carries `sap_reward` for waves 1–11
  (30 → 90); wave 12+ → no grant; M3-002 owns the full director.
- **Knowledge-base alignment:** M0-001 (loader contract, ArchitectureTests gotchas),
  M0-002 (RunState shape, data conventions), M0-003 (`Run(seed, dataRoot)` path
  resolution) are correctly reflected in Risk #7.