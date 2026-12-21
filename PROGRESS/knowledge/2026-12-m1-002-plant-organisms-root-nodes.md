# Knowledge — M1-002 plant organisms on root nodes (2026-12-21)
verified-on: 2026-12-21

Story: M1-002-plant-organisms-root-nodes (PR https://github.com/Dmytro-Kupchenko1/towers/pull/7,
merge commit 5c91e5d).

Reusable learnings:

1. **Fail-fast catalogs leak into every temp-data-root test helper** — wiring
   `FrameCatalog`/`OrganCatalog` into `Run.cs` (after fertility) means any test that
   builds its own data root must copy `frames.json` + `organs.json` too, or the ctor
   throws. Fixed in `EconomyTests.MakeTempDataRoot`. Nuance: the trickle/SameSeed tests
   use `GoldenDataDir`, which carries the catalogs after cycle 1 — only
   `Run_TrickleRate_ReadsFromData` strictly needed the helper patch, but the helper fix
   is the right general shape for future catalogs (enemies, waves, …).
2. **Additive data fields, GDD-pinned where possible** — `sap_cost` on frames
   (Bulb = 40) and `dmg`/`rate` on organs (Thorn = 12 / 1.0) come from GDD Appendix A
   line 304 ("bare Bulb + one Thorn ≈ 12 DMG at 1.0 RATE ≈ 12 DPS for 40 Sap").
   Non-Bulb frame costs are tuning defaults marked in the file's `$comment` — the GDD
   does not pin them; don't treat them as canon. Sockets (Bulb 2, Stalk 3, Maw 2,
   Bloom 3, Spire 4) were already in `data/frames.json` and were validated, not invented.
3. **Planting validation order is pinned** — phase → frame id → organ ids → root-node
   → occupancy → socket cap → cost, with a pre-spend balance check because
   `SapWallet.Spend` clamps (no partial spend). Phase gate per ARCHITECTURE §3.1:
   planting legal in Combat + Tending, rejected in Scouting. Phase is still set
   directly in tests until M3-001 (same pattern as M1-001).
4. **Root Node occupancy** — one organism per node; golden map root nodes are
   [11,7]…[13,9] with Heartwood at [12,8]. Maw's lane-tile planting is explicitly
   deferred (not a root node). Organisms are static Sprouts here; growth/feeding is
   M2-002, Thorn actually shooting is M1-003.
5. **Determinism contract held** — `RunState.Organisms` is a serializable list with a
   JSON round-trip test; no RNG anywhere in the planting path (Thorn's projectile RNG
   lands in M1-003 and must use a named stream).
6. **Orchestrator state bumps dirty story.md/INDEX.md** — `storyboard set` edits the
   story frontmatter and INDEX between steps, so impl-report claims of "no PROGRESS
   changes" can be false (step 6 caught this as a MINOR). When a story's state changes
   mid-pipeline, recompute subject hashes before the next dispatch and expect
   `story.md` to differ from its step-1 hash.