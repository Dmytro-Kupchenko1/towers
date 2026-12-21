# Knowledge — M1-001 sap/compost wallets (2026-12-21)
verified-on: 2026-12-21

Story: M1-001-sap-compost-wallets (PR https://github.com/Dmytro-Kupchenko1/towers/pull/6,
merge commit 256c9f2).

Reusable learnings:

1. **`sap_trickle_seconds` is a rate, not seconds-per-Sap** — `data/fertility.json`
   `sap_trickle_seconds: 0.125` means 0.125 Sap/s (≡ GDD §7.1's 1 Sap/8 s). The 7–11 Sap
   per 60–90 s combat band (AC-4 test) corroborates the reading; `EconomyConfig` carries a
   rate ≤ 1 Sap/s sanity guard (`trickle_rate_out_of_range`). Don't reinterpret it as
   seconds-per-Sap in later stories.
2. **Trickle gate is strictly `RunPhase == Combat`** — not "not Tending". Nothing
   transitions `RunPhase` to `Combat` until M3-001 (phase state machine), so economy
   tests set the phase directly. Trickle math pins (float-exact): 480 ticks → 1 Sap,
   3600 → 7, 5400 → 11 via a double accumulator in `Sim.Step`.
3. **Additive `data/fertility.json` keys** — `starting_sap: 120` and
   `starting_fertility: 0.2` (0–1 fraction, matching the `fertility_bands` scale) implement
   GDD Appendix B starting state (line 413, confirmed in CONSISTENCY_AUDIT.md). The
   ArchitectureTests fertility guard is presence-only (requires `fertility_bands`), so
   additive keys stay green; missing keys must fail fast (`FileNotFoundException`), never
   silently default to 0. Compost = 0 stays the existing default (no new key).
4. **Sap pools are distinct** — wallet `Sap` (economy currency) ≠ Heartwood `SapLevel`
   (§7 naming rule). SapLevel = 100 is map-sourced (heartwood.json record) and untouched
   by wallet init; leak-only pin at 88 in tests. `RunState` owns `SapWallet`/
   `CompostWallet`/`FertilityMeter` instances and stays fully serializable (mercy
   checkpoint/replay contract).
5. **Wave rewards** — `GrantWaveReward` reads the `sap_reward` table from
   `data/waves/heartwood.json` (wave 1 = +30; 30→90 for waves 1–11). The full 12-wave
   table and Leech conversion cap (8 Sap/wave/hybrid) land in M3-002/M5.
6. **Gate caught a planner gap** — step 2 evaluation flagged the unaddressed Appendix B
   starting state (the plan's "no schema changes" constraint locked out a data-driven
   init); the step-1 revision scoped it in as AC-10. When a story rewrites existing
   RunState fields, check the GDD Appendix B starting state explicitly.
7. **Known nit (pre-existing)** — CS8600 nullability warning at `Sim.cs:109` predates this
   story and is out of economy scope; clean up when Sim gets its next touch.