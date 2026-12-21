---
story-key: M1-002-plant-organisms-root-nodes
step: 1
subject: PROGRESS/stories/M1-002-plant-organisms-root-nodes/story.md
subject-revision: 6ce0853 + 8ee0d61d
produced-at: 2026-12-21 13:46
---

# Story Plan: M1-002-plant-organisms-root-nodes

## Restated story

As a player, I spend Sap to plant a **Bulb** frame with a **Thorn** organ on a **Root Node**
(ARCHITECTURE §3.2: fixed build platforms), so a tower organism exists on the map and the
plant→kill loop can start. Planted organisms are **static Sprouts** here — growth stages and
feeding land in M2-002; combat (Thorn actually shooting) lands in M1-003. This story delivers
the data-driven frame/organ catalogs, the organism occupancy model, and the
`GameCommand.PlantOrganism` seam with phase/occupancy/cost/socket validation in
`Bloomfall.Sim`.

## Acceptance criteria

Each is verifiable by `dotnet test` (xunit, `tests/Bloomfall.Sim.Tests`) unless marked manual.

1. **Data + schema validation (additive, fail-fast).** `data/frames.json` and
   `data/organs.json` load in the sim with schema validation per ARCHITECTURE §9 ("the sim
   validates every data file at load time … malformed content fails fast"): missing file or
   missing required key throws (M1-001 pattern — `FileNotFoundException`/`MapLoadException`-style,
   never silently defaults to 0). New additive fields:
   - `sap_cost` (int, Sap) per frame. **Bulb = 40**, pinned by GDD Appendix A stat
     conventions ("a bare Bulb frame with one Thorn organ ≈ 12 DMG at 1.0 RATE ≈ 12 DPS for
     40 Sap"). Other frames get tuning defaults marked as such in the file's `$comment`
     (GDD does not pin them — see Risks).
   - `dmg` / `rate` on organs, optional per organ. **Thorn = 12 DMG / 1.0 RATE**, pinned by
     the same Appendix A baseline.
   Sockets in `data/frames.json` match GDD §6: Bulb 2, Stalk 3, Maw 2, Bloom 3, Spire 4
   (already present; validated, not re-invented).
2. **Catalog seam.** A sim-side loader exposes frames/organs by id (e.g.
   `FrameCatalog`/`OrganCatalog` in `src/Bloomfall.Sim/Entities/`, wired from `Run.cs`).
   Planting with an unknown frame id or unknown organ id is rejected with a clear error
   naming the id and file.
3. **Command seam.** `GameCommand.PlantOrganism(node, frameId, organIds)` exists as a
   sim-side type and applies **immediately to run state in deterministic input order**
   (ARCHITECTURE §3.1); each application returns success or a rejection reason. (Per
   ARCHITECTURE §2/§4.4 the Godot `InputMapper` will produce these commands in M1-004; this
   story builds the sim-side seam tests drive directly.)
4. **Phase gate (ARCHITECTURE §3.1 action matrix).** Plant is legal in **Combat** and
   **Tending**; rejected in **Scouting** (the default `RunState.Phase`) and in terminal
   phases (Victory/Defeat). Tests set `RunPhase` directly — no phase transitions exist until
   M3-001 (M1-001 knowledge entry #2).
5. **Root Node occupancy.** One organism per Root Node (ARCHITECTURE §3.2): planting on an
   occupied node is rejected; planting on a tile that is not a Root Node is rejected.
   Occupancy is queryable from `RunState` (organisms list with node tile).
6. **Sap cost.** Successful plant deducts the frame's `sap_cost` from `SapWallet`
   (M1-001). Insufficient Sap → plant rejected, wallet unchanged, no organism created
   (no partial spend). Wallet ops never touch `RunState.SapLevel` (§7 naming rule, M1-001
   AC-7 contract preserved).
7. **Socket enforcement.** Organ count ≤ frame sockets: Bulb + 2 organs accepted,
   Bulb + 3 rejected. Organ ids must exist in `organs.json` (AC 2).
8. **Organism state.** A planted organism carries: frame id, organ slot array, node tile,
   `GrowthStage = 0` (Sprout — static until M2-002), `FedCompost = 0`, `IsFeral = false`
   (ARCHITECTURE §3.4 fields). Organisms live in `RunState.Organisms`; `RunState` stays
   fully serializable (ARCHITECTURE §1/§5) — a System.Text.Json round-trip preserves the
   planted organisms.
9. **Bulb+Thorn baseline.** A planted Bulb+Thorn organism reflects **12 DMG / 1.0 RATE**
   (from `data/organs.json`, GDD Appendix A) at a cost of **40 Sap** (from
   `data/frames.json`). Data-level assertion only — DamagePipeline application is M1-003.
10. **Determinism + regression.** Planting consumes no RNG (pure validation/arithmetic,
    §3.14 — no named stream is drawn); same seed + same command sequence → identical state
    (organisms list + wallet amounts). `dotnet build BLOOMFALL.sln` and both test projects
    stay green; `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape` keeps passing
    (top-level `frames`/`organs` keys unchanged).

## Scope

**In:**
- Additive fields in `data/frames.json` (`sap_cost`) and `data/organs.json` (`dmg`, `rate`;
  Thorn pinned, others optional/tuning).
- Frame/organ catalog loader with fail-fast schema validation, wired from `Run.cs`.
- `Organism` fleshed out (node tile, slot array, serializable shape).
- `RunState.Organisms` + Root Node occupancy validation.
- Sim-side `GameCommand` seam + `PlantOrganism` with phase/occupancy/cost/socket checks.
- xunit tests in `tests/Bloomfall.Sim.Tests` (new planting suite).

**Out:**
- Combat, projectiles, DamagePipeline, corpse piles → M1-003.
- Godot view wiring (`OrganismView`), sprite pass, wave-1 playable loop → M1-004.
- Growth stages, feeding, fertility multipliers → M2-002.
- Phase state machine transitions (Scouting→Combat→Tending) → M3-001.
- Grafting, bench, hybrids, sample rack → M4.
- Maw planting on open lane tiles + tile blocking/flow-field reroute (GDD §6 Maw) — deferred;
  this story's placement validation is Root Nodes only (see Risks).
- Spire Compost-planting cost (GDD §6), seed-pool meta unlocks (§14), Seed Cache banking (§9).
- Sap trickle/wave rewards (done in M1-001).

## Touchpoints

- `data/frames.json`, `data/organs.json` — additive fields only; top-level shapes unchanged.
- `src/Bloomfall.Sim/Entities/Organism.cs` — flesh out stub (node tile, serializable fields).
- `src/Bloomfall.Sim/Core/RunState.cs` — add `Organisms` list (serializable).
- `src/Bloomfall.Sim/Core/GameCommand.cs` — new sim-side command type (+ apply on `Sim` or a
  small applier); `Sim.cs` gets the plant application path.
- `src/Bloomfall.Sim/Entities/` (suggested) — frame/organ catalog loader(s).
- `src/Bloomfall.Sim/Run.cs` — wire catalogs from `data/` (fail-fast, M1-001 pattern).
- `tests/Bloomfall.Sim.Tests/` — new planting suite; existing suites untouched.
- `tools/SyncData` needs no change (copies `data/` wholesale).
- `src/Bloomfall.Game` — no changes required this story (view wiring is M1-004).

## Dependencies & constraints

- **depends-on `M1-001-sap-compost-wallets`: `state: done`** (PR #6, merge 256c9f2) —
  satisfied. Reuse its contracts: `SapWallet.Grant/Spend` (spend clamps at 0, returns spent),
  `starting_sap: 120` / Appendix B starting state from `data/fertility.json`, additive-key
  fail-fast pattern, tests-set-phase-directly pattern.
- **GDD §6** — frame table (sockets 2/3/2/3/4; frame determines footprint/cost/growth speed),
  organ vocabulary, "organisms planted as seeds" (Sprout stage).
- **GDD Appendix A stat conventions** — Bulb+Thorn baseline: 12 DMG, 1.0 RATE, 40 Sap. The only
  GDD-pinned plant cost and base-organ stats; everything else is a tuning target.
- **GDD §7 / Appendix B** — Sap is spent on planting; starting state 120 Sap, 0 Compost;
  Heartwood has 8 Root Nodes (one ring).
- **ARCHITECTURE §3.1** — phase action matrix (Plant: Scouting ✗ / Combat ✓ / Tending ✓);
  `GameCommand`s apply immediately in deterministic input order.
- **ARCHITECTURE §3.2** — Root Nodes = fixed build platforms, organism occupancy map.
- **ARCHITECTURE §3.4** — Organism fields (frame, organ slots, growth stage, fed-compost
  counter, kill ledger, Feral state); ledger/feral fields stay stubbed here.
- **ARCHITECTURE §1/§5** — `RunState` fully serializable (mercy checkpoint/replay); no Godot
  API in `Bloomfall.Sim` (net8.0); numbers live in `data/`, not C#.
- **ARCHITECTURE §3.14** — determinism: same seed + same commands → identical state; planting
  uses no RNG streams.
- **ARCHITECTURE §8 M1** — "Root Node placement, Bulb+Thorn" is M1 scope; M1 exit is the
  wave-1 loop (M1-004).
- **Knowledge (PROGRESS/knowledge/):** M1-001 entries — trickle rate is Sap/s not seconds-per-Sap
  (irrelevant here but don't reinterpret); phase set directly in tests until M3-001; additive
  `fertility.json` keys fail fast; wallet Sap ≠ Heartwood SapLevel; wave rewards table pattern.
  No other dated entries touch plant/organ work; `PROGRESS/shared/` holds only M0-003 images
  (irrelevant).

## Risks & open questions

1. **Frame costs beyond Bulb are unpinned.** GDD only fixes Bulb+Thorn = 40 Sap. Stalk/Maw/
   Bloom/Spire `sap_cost` values are tuning defaults in `data/frames.json` (marked in
   `$comment`); Spire plants with Compost (§6) — out of scope here. Flag for M4/balance pass.
2. **Base organ stats beyond Thorn are unpinned.** Only Thorn (12/1.0) traces to Appendix A.
   `dmg`/`rate` are optional per organ; other organs gain stats as their systems land.
   M1-003 needs Thorn only.
3. **Thorn RNG is unpinned.** GDD gives no range for base Thorn; M1-003 targeting needs one —
   carry to the M1-003 plan (open question there, not this story).
4. **No phase transitions until M3-001.** Fresh `Run` defaults to `Scouting`, where planting
   is illegal; tests (and Boot) must set the phase directly (M1-001 knowledge #2). Pin this
   explicitly in the planting suite so M1-004 doesn't rediscover it.
5. **Maw lane-tile placement deferred.** GDD §6 makes Maw the only frame plantable on open
   lane tiles (blocks tile, enemies reroute, never fully seals a lane). This story validates
   Root Nodes only. MVP roster includes Maw and M1-004 may want it — if M1-004 needs lane
   planting, it arrives with the flow-field/blocking work; record the deferral in knowledge.
6. **Planting with 0 organs / duplicate organs.** GDD is silent. Defaults: 0..sockets organs
   allowed (socket cap is the only count rule); duplicate organ ids allowed (A.1 Concentrates
   are bench grafts, not planting rules). Flag for step 2 evaluation if the team wants a
   ≥1-organ rule.
7. **Serialization shape.** `RunState` must stay JSON-round-trippable; keep `Organism` and the
   organisms list in a System.Text.Json-friendly shape (`{ get; set; }`, like `SapWallet`;
   avoid `Dictionary<Vec2i, …>` keys — use a list + tile field, trivial at 8 nodes).
8. **Occupancy structure.** List-scan occupancy is fine at M1 scale (8 nodes); don't over-build.
9. **ArchitectureTests only check top-level keys** — additive frame/organ fields stay green
   without test changes; the new catalog validation is the real schema gate.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, no Godot; pure sim per AGENTS.md).
  Verification: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`;
  `dotnet test tests/Bloomfall.Game.Tests` (regression).
- **New suite `PlantingTests.cs`** (plus catalog tests alongside or in the same file):
  - *Data integrity (ARCHITECTURE §6):* real `data/frames.json`/`organs.json` load; bulb
    sockets = 2, `sap_cost` = 40; thorn `dmg` = 12, `rate` = 1.0; missing file/key fails fast;
    unknown frame/organ id rejected on plant.
  - *Phase gate:* plant accepted in Combat and Tending; rejected in Scouting (default phase)
    and Victory/Defeat.
  - *Occupancy:* plant on a Root Node succeeds; second plant on the same node rejected;
    plant on a non-node tile rejected.
  - *Cost:* starting 120 Sap (Appendix B / M1-001) → plant Bulb (40) → wallet 80; wallet set
    to 10 → plant rejected, wallet unchanged, no organism; SapLevel untouched throughout.
  - *Sockets:* Bulb + 2 organs accepted; Bulb + 3 rejected.
  - *Organism state:* planted organism has correct frame/slots/node tile, `GrowthStage = 0`,
    `FedCompost = 0`, `IsFeral = false`; `RunState` JSON round-trip preserves organisms.
  - *Baseline:* Bulb+Thorn organism exposes 12 DMG / 1.0 RATE at 40 Sap cost (AC 9).
  - *Determinism:* two sims, same seed + identical command sequence → identical organism list
    and wallet amounts; planting draws no RNG (state hash unaffected by any stream position).
- **Regression:** existing `EconomyTests`, `ArchitectureTests`, `SimTests`, `RunDataRootTests`
  stay green unchanged (additive data fields; no RunState field rewrites beyond the new list).
- **Manual check (optional):** headless Godot boot still runs (`SyncData` → build → run) —
  nothing in the Game project changes this story, so a green build + test run suffices.