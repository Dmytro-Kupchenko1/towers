---
story-key: M1-002-plant-organisms-root-nodes
step: 3
subject: story.md + story-plan.md + story-evaluation.md
subject-revision: 6ce0853 + 07c27159 + 5a2c3512 + f7af0493
produced-at: 2026-12-21 14:09
---

# Implementation Plan: M1-002-plant-organisms-root-nodes

Grounded in: `src/Bloomfall.Sim/Run.cs` (M1-001 wiring order: map → enemies →
waves → fertility), `Core/Sim.cs`, `Core/RunState.cs`, `Core/RunPhase.cs`,
`Entities/Organism.cs` (stub, unused elsewhere — verified by grep),
`Grid/MapGrid.cs` (`RootNodes`, 8 nodes in golden `data/maps/heartwood.json`:
[11,7] [12,7] [13,7] [11,8] [13,8] [11,9] [12,9] [13,9]; Heartwood at [12,8]),
`Economy/SapWallet.cs` (`Spend` clamps at 0, returns spent),
`Economy/EconomyConfig.cs` (fail-fast loader pattern), `Grid/MapLoadException.cs`
(message contract `{path}: [{rule_id}] {field} — {detail}`),
`tests/Bloomfall.Sim.Tests/{EconomyTests,RunDataRootTests,ArchitectureTests}.cs`,
M1-001 knowledge entry (phase set directly in tests until M3-001; additive keys
fail fast; wallet Sap ≠ SapLevel).

## Criterion → test map

All tests live in one new suite `tests/Bloomfall.Sim.Tests/PlantingTests.cs`
(xunit, no Godot). Helpers mirror `EconomyTests`: `RepoRoot()` walk,
`GoldenDataDir`, and a `MakeCombatRun()` helper that builds
`new Run(seed: 1234, dataRoot: GoldenDataDir)` and sets
`run.Sim.State.Phase = RunPhase.Combat` directly (M1-001 knowledge #2 — no
phase transitions exist until M3-001).

| AC (story-plan) | Test(s) in `PlantingTests.cs` |
|---|---|
| 1. Data + schema validation | `FramesJson_LoadsGoldenData` (bulb sockets 2 / sap_cost 40; stalk 3, maw 2, bloom 3, spire 4); `OrgansJson_LoadsGoldenData` (thorn dmg 12 / rate 1.0; all 9 organ ids load); `FrameCatalog_MissingFile_FailsFast` (raw `FileNotFoundException`); `FrameCatalog_MissingKeys_FailFast` (`frames` top key, per-frame `id`/`sockets`/`sap_cost` → `MapLoadException` rule ids); `OrganCatalog_MissingKeys_FailFast` (`organs` top key, per-organ `id`/`kind`); `FrameCatalog_DuplicateIds_FailFast` |
| 2. Catalog seam + unknown ids | `Plant_UnknownFrameId_Rejected` (reason `UnknownFrame`, detail names the id); `Plant_UnknownOrganId_Rejected`; `Run_MissingFramesJson_FailsFast` (temp data root without frames.json → raw `FileNotFoundException`, per-file contract consistent with RunDataRootTests) |
| 3. Command seam | `PlantOrganism_AppliesImmediately_InOrder` (two commands applied in sequence → both organisms + wallet deltas present immediately after each apply) |
| 4. Phase gate | `Plant_Combat_Accepted`; `Plant_Tending_Accepted`; `Plant_Scouting_Rejected` (pins `RunPhase.Scouting` as the fresh-run default, plan Risk 4); `Plant_VictoryAndDefeat_Rejected` |
| 5. Root Node occupancy | `Plant_OnRootNode_Succeeds` (golden node [12,7]); `Plant_SecondOnSameNode_Rejected` (`Occupied`); `Plant_OnNonRootNodeTile_Rejected` (lane tile [12,5] and Heartwood tile [12,8]); `Occupancy_QueryablesFromRunState` (`RunState.Organisms` list carries node tile) |
| 6. Sap cost | `Plant_DeductsFrameSapCost_FromWallet` (120 → 80 for Bulb 40); `Plant_InsufficientSap_Rejected_NoPartialSpend` (wallet set to 10 → rejected, wallet still 10, no organism); `Plant_WalletNeverTouchesSapLevel` (SapLevel stays 100, M1-001 AC-7 contract) |
| 7. Socket enforcement | `Plant_Bulb_TwoOrgans_Accepted`; `Plant_Bulb_ThreeOrgans_Rejected` (`TooManyOrgans`); `Plant_Stalk_ThreeOrgans_Accepted` (per-frame socket count is data-driven); `Plant_ZeroOrgans_Accepted` + `Plant_DuplicateOrgans_Accepted` (Risk 6 defaults, evaluator-accepted) |
| 8. Organism state + serializability | `PlantedOrganism_CarriesState` (FrameId, OrganSlots, Tile, `GrowthStage = 0`, `FedCompost = 0`, `IsFeral = false`); `RunState_Organisms_SerializeRoundTrip` (System.Text.Json round-trip preserves organisms — mercy checkpoint/replay, ARCHITECTURE §1/§5) |
| 9. Bulb+Thorn baseline | `BulbThorn_Baseline_DataLevel` (catalog: bulb SapCost 40 / Sockets 2; thorn Dmg 12 / Rate 1.0; planted organism wallet 120 → 80, slots ["thorn"] — data-level only, DamagePipeline is M1-003) |
| 10. Determinism + regression | `SameSeed_SameCommandSequence_IdenticalState` (two `Run(seed: 1234)` + identical plant sequence → JSON-serialized `RunState` equality; planting draws no RNG stream); regression = full `dotnet test tests/Bloomfall.Sim.Tests` + `dotnet test tests/Bloomfall.Game.Tests` green |

## TDD cycles

Each cycle: write the failing test(s) first → minimal implementation → green
suite. Cycles are ordered so the suite stays green between them.

### Cycle 1: Frame/organ catalogs + additive data (AC 1, AC 2 loader half)

- **Failing tests** (`PlantingTests.cs`): `FramesJson_LoadsGoldenData`,
  `OrgansJson_LoadsGoldenData`, `FrameCatalog_MissingFile_FailsFast`,
  `FrameCatalog_MissingKeys_FailFast` (missing `frames` top key; frame missing
  `sockets`; frame missing `sap_cost`), `OrganCatalog_MissingKeys_FailFast`
  (missing `organs` top key; organ missing `id`), `FrameCatalog_DuplicateIds_FailFast`.
  Assert golden values: bulb `sockets = 2`, `sap_cost = 40`; thorn `dmg = 12`,
  `rate = 1.0`; all 9 organ ids (thorn, lash, spit, hum, leech, lure, beacon,
  rootlock, eye) load. Missing file → raw `FileNotFoundException` (matches the
  enemies/waves/fertility per-file behavior pinned in RunDataRootTests —
  evaluator note: keep the new loaders' exception contract consistent with it).
  Missing/malformed keys → `MapLoadException` with the EconomyConfig message
  contract (`{path}: [{rule_id}] {field} — {detail}`).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Entities/FrameCatalog.cs` — `FrameDef(string Id, int Sockets, int SapCost)`
    record + `FrameCatalog` with `static FrameCatalog Load(string path)` and
    `FrameDef? Find(string id)`. Validation: `File.ReadAllText` (raw
    FileNotFoundException); `JsonDocument.Parse` → `MapLoadException(path, "$",
    "json_parse", …)`; required top-level `frames` array (`frames_key_missing`);
    per frame required `id` (`frame_id_missing`), `sockets` int
    (`frame_sockets_missing`), `sap_cost` int (`frame_sap_cost_missing`);
    duplicate ids → `frame_id_duplicate`. Store as `Dictionary<string, FrameDef>`.
  - `src/Bloomfall.Sim/Entities/OrganCatalog.cs` — same shape:
    `OrganDef(string Id, string Kind, int? Dmg, double? Rate)`; required top-level
    `organs`, per-organ `id`/`kind`; `dmg`/`rate` **optional** (validated as
    numbers when present; `rate` may be fractional).
- **Data changes:**
  - `data/frames.json`: add `"sap_cost"` to every frame — **bulb: 40** (pinned,
    GDD Appendix A line 304); stalk: 60, maw: 70, bloom: 80, spire: 100
    (**tuning defaults**, plan Risk 1 — update the file's `$comment` to say so
    and note Spire's Compost planting cost is M4). Sockets stay 2/3/2/3/4
    (validated, not re-invented; evaluator note: don't "fix" to 2–3).
  - `data/organs.json`: add `"dmg": 12, "rate": 1.0` to **thorn** only (pinned,
    GDD Appendix A); update `$comment`: dmg/rate optional per organ, only Thorn
    is GDD-pinned, other organs gain stats as their systems land.
  - Top-level shapes unchanged → `ArchitectureTests.DataFiles_ParseAndKeepExpectedShape`
    stays green without edits (AC 10).
- **Verify:** `dotnet build BLOOMFALL.sln` (compiles new types) →
  `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~PlantingTests`
  (RED: catalog types don't exist / golden values missing) → implement →
  (GREEN) → `dotnet test tests/Bloomfall.Sim.Tests` (full suite green).

### Cycle 2: Organism shape + `RunState.Organisms` (AC 8 shape half)

- **Failing test:** `RunState_Organisms_SerializeRoundTrip` — build a
  `RunState`, add an `Organism { FrameId = "bulb", OrganSlots = ["thorn"],
  Tile = new Vec2i(12, 7), GrowthStage = 0, FedCompost = 0, IsFeral = false }`,
  serialize/deserialize, assert the organism survives with all fields.
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Entities/Organism.cs` — flesh out the stub: convert the
    public fields to `{ get; set; }` properties (Risk 7 / evaluator note —
    matches `SapWallet`; grep-verified the stub is referenced nowhere else, so
    the field→property change is safe), add `public Vec2i Tile;` → as property
    `Tile { get; set; }`. Keep `GrowthStage`/`FedCompost`/`IsFeral` (defaults 0/0/false).
    Kill-ledger/lantern fields stay out (§3.4 — M2-002+/M5-002).
  - `src/Bloomfall.Sim/Core/RunState.cs` — add
    `public List<Organism> Organisms { get; set; } = new();` (list + tile field,
    no `Dictionary<Vec2i, …>` keys — Risk 7/8; 8 nodes, list-scan occupancy).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~PlantingTests`
  (RED: `Tile`/`Organisms` missing) → implement → GREEN → full suite green
  (`RunState_Wallets_SerializeRoundTrip` in EconomyTests must stay green —
  additive list only).

### Cycle 3: `GameCommand` seam + phase gate + Run wiring (AC 3, AC 4, AC 2 runtime half)

- **Failing tests:** `Plant_Combat_Accepted`, `Plant_Tending_Accepted`,
  `Plant_Scouting_Rejected` (pin `Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase)`
  first — plan Risk 4, so M1-004 doesn't rediscover it),
  `Plant_VictoryAndDefeat_Rejected`, `Plant_UnknownFrameId_Rejected` (detail
  names the id), `Plant_UnknownOrganId_Rejected`,
  `PlantOrganism_AppliesImmediately_InOrder`,
  `Run_MissingFramesJson_FailsFast` (temp root with maps+enemies+waves+fertility
  but no frames.json → raw `FileNotFoundException`).
- **Minimal implementation:**
  - `src/Bloomfall.Sim/Core/GameCommand.cs` (sim-side per evaluator note —
    `Bloomfall.Game` references Sim, so M1-004's `InputMapper` emits the same
    type; don't duplicate it):
    `public readonly record struct GameCommandPlantOrganism(Vec2i Node, string FrameId, string[] OrganIds);`
    plus `public enum PlantRejection { None, PhaseIllegal, UnknownFrame,
    UnknownOrgan, NotRootNode, Occupied, TooManyOrgans, InsufficientSap }` and
    `public readonly record struct PlantOutcome(bool Ok, PlantRejection Rejected, string? Detail);`.
  - `src/Bloomfall.Sim/Core/Sim.cs` — add settable catalog properties mirroring
    the `EnemyStats`/`WaveSapRewards` pattern:
    `public FrameCatalog Frames { get; set; } = new();` /
    `public OrganCatalog Organs { get; set; } = new();` (empty defaults →
    unknown-id rejection on the empty default Sim). Add
    `public PlantOutcome PlantOrganism(GameCommandPlantOrganism cmd)` applying
    **immediately to `State`** (ARCHITECTURE §3.1), with the validation order
    **pinned** (deterministic first-failure reason):
    1. Phase: `Combat`/`Tending` only → `PhaseIllegal` (Scouting/Victory/Defeat rejected).
    2. `Frames.Find(cmd.FrameId)` → `UnknownFrame` (detail: frame id + frames.json path).
    3. Each `cmd.OrganIds` in `Organs` → `UnknownOrgan` (detail: organ id + organs.json path).
    4. `Grid.RootNodes` list-scan: tile must be a Root Node → `NotRootNode`.
    5. No existing organism on the tile (list-scan `State.Organisms`) → `Occupied`.
    6. `cmd.OrganIds.Length ≤ frame.Sockets` → `TooManyOrgans`.
    7. `State.Sap.Amount ≥ frame.SapCost` → `InsufficientSap` (check **before**
       spending — `SapWallet.Spend` clamps, so an unchecked spend would
       partially drain; AC 6 no-partial-spend).
    On success: `State.Sap.Spend(frame.SapCost)`; `State.Organisms.Add(new
    Organism { FrameId, OrganSlots = cmd.OrganIds.ToArray(), Tile = cmd.Node,
    GrowthStage = 0, FedCompost = 0, IsFeral = false })`; return
    `PlantOutcome(true, None, null)`. No RNG drawn anywhere in the path (§3.14).
  - `src/Bloomfall.Sim/Run.cs` — wire catalogs **after** the fertility block
    (order pinned: map → enemies → waves → fertility → frames → organs, so the
    per-file exception pins in RunDataRootTests — missing map/enemies/waves —
    and EconomyTests' `Run_MissingStartingKeys_FailFast` /
    `Run_MissingFertilityJson_FailFast` stay intact):
    `sim.Frames = FrameCatalog.Load(Path.Combine(dataDir, "frames.json"));`
    `sim.Organs = OrganCatalog.Load(Path.Combine(dataDir, "organs.json"));`
    (raw `FileNotFoundException` on missing files — per-file contract).
  - **Regression-suite touch (pinned deviation):** `EconomyTests.MakeTempDataRoot`
    gains two `File.Copy` lines for `frames.json` + `organs.json` (helper-only
    change; **no test assertions touched**). Required because fail-fast ctor
    wiring (AC 2) means every temp data root must carry the catalog files —
    otherwise `Run_TrickleRate_ReadsFromData`, the four trickle tests, and
    `SameSeed_IdenticalEconomyState` would throw on the missing frames.json.
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~PlantingTests`
  (RED: `PlantOrganism`/`GameCommandPlantOrganism` don't exist) → implement →
  GREEN → `dotnet test tests/Bloomfall.Sim.Tests` (full suite green, including
  the patched EconomyTests helper).

### Cycle 4: Occupancy + non-node rejection (AC 5)

- **Failing tests:** `Plant_OnRootNode_Succeeds` (golden node [12,7] → success,
  organism `Tile == new Vec2i(12, 7)`); `Plant_SecondOnSameNode_Rejected`
  (second plant on [12,7] → `Occupied`, wallet unchanged, organism count stays 1);
  `Plant_OnNonRootNodeTile_Rejected` (lane tile [12,5] → `NotRootNode`;
  Heartwood tile [12,8] → `NotRootNode`); `Occupancy_QueryablesFromRunState`.
- **Minimal implementation:** none expected beyond Cycle 3's steps 4–5 — if
  any assertion fails, fix the validation in `Sim.PlantOrganism` (list-scan at
  8 nodes; don't over-build, Risk 8). Maw lane-tile placement stays deferred
  (plan Risk 5 / Out scope).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~PlantingTests`
  (RED where unimplemented) → fix → GREEN → full suite green.

### Cycle 5: Sap cost + sockets (AC 6, AC 7)

- **Failing tests:** `Plant_DeductsFrameSapCost_FromWallet` (120 → 80 for Bulb
  40, cost read from catalog — no hardcoded 40 in sim code);
  `Plant_InsufficientSap_Rejected_NoPartialSpend` (set
  `run.Sim.State.Sap.Amount = 10` → rejected `InsufficientSap`, wallet still 10,
  `Organisms` empty); `Plant_WalletNeverTouchesSapLevel` (SapLevel stays 100 —
  M1-001 AC-7 contract, knowledge #4); `Plant_Bulb_TwoOrgans_Accepted`;
  `Plant_Bulb_ThreeOrgans_Rejected` (`TooManyOrgans`);
  `Plant_Stalk_ThreeOrgans_Accepted` (socket count is per-frame data, not a
  Bulb constant); `Plant_ZeroOrgans_Accepted`; `Plant_DuplicateOrgans_Accepted`
  (Risk 6 defaults).
- **Minimal implementation:** none expected beyond Cycle 3 steps 6–7; verify
  the pre-spend sufficiency check (step 7) makes rejection atomic.
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~PlantingTests`
  → GREEN → full suite green.

### Cycle 6: Baseline, organism state pins, determinism (AC 8, AC 9, AC 10)

- **Failing tests:** `PlantedOrganism_CarriesState` (frame/slots/tile correct,
  `GrowthStage = 0`, `FedCompost = 0`, `IsFeral = false` — static Sprout until
  M2-002); `BulbThorn_Baseline_DataLevel` (catalog bulb SapCost 40 / Sockets 2,
  thorn Dmg 12 / Rate 1.0; planted Bulb+Thorn: wallet 120 → 80, slots
  ["thorn"] — data-level assertion only, DamagePipeline application is M1-003);
  `SameSeed_SameCommandSequence_IdenticalState` (two `Run(seed: 1234,
  dataRoot: GoldenDataDir)`, phase set to Combat, identical plant sequence
  [Bulb@ [12,7] + thorn, Bulb@ [13,7] + thorn] → `JsonSerializer.Serialize`
  both `RunState`s and assert equality — covers organisms list + wallet amounts;
  Sap ends at 120 − 40 − 40 = 40; planting draws no RNG stream, §3.14).
- **Minimal implementation:** none expected — these pin Cycle 1–5 behavior.
  If the JSON equality fails on float fields, investigate before loosening the
  assertion (determinism is the contract, ARCHITECTURE §3.14).
- **Verify:** `dotnet test tests/Bloomfall.Sim.Tests --filter FullyQualifiedName~PlantingTests`
  → GREEN → **full regression:** `dotnet build BLOOMFALL.sln` +
  `dotnet test tests/Bloomfall.Sim.Tests` + `dotnet test tests/Bloomfall.Game.Tests`
  (story-plan AC 10: both test projects stay green; Game project untouched —
  view wiring is M1-004).

## Branch

`sdlc/M1-002-plant-organisms-root-nodes` (depends-on M1-001 `state: done`, PR #6
merge 256c9f2 — satisfied).

## Out of scope for this task

- Combat, projectiles, DamagePipeline, corpse piles → M1-003 (Thorn never
  shoots here; baseline is data-level only).
- Godot view wiring (`OrganismView`), sprite pass, wave-1 playable loop → M1-004
  (`src/Bloomfall.Game` gets no changes this story).
- Growth stages, feeding, fertility multipliers → M2-002 (organisms are static
  Sprouts: `GrowthStage = 0`).
- Phase state machine transitions (Scouting→Combat→Tending) → M3-001; tests set
  `RunPhase` directly (M1-001 knowledge #2).
- Grafting, bench, hybrids, sample rack → M4.
- Maw planting on open lane tiles + tile blocking/flow-field reroute (GDD §6) —
  deferred; placement validation is Root Nodes only (plan Risk 5; record the
  deferral in knowledge when done).
- Spire Compost-planting cost (GDD §6), seed-pool meta unlocks (§14), Seed
  Cache banking (§9).
- Sap trickle/wave rewards (done in M1-001).
- Organism kill ledger / Lantern coverage flag (§3.4) — stubbed later (M2-002+/M5-002).

## Risks / fallbacks

1. **Run-wiring order is load-bearing.** Catalogs load after fertility in
   `Run.cs` (map → enemies → waves → fertility → frames → organs). This keeps
   `RunDataRootTests`' per-file pins (missing map → `MapLoadException
   map_file_missing`; missing enemies/waves → raw `FileNotFoundException`) and
   `EconomyTests`' `Run_MissingStartingKeys_FailFast` /
   `Run_MissingFertilityJson_FailFast` intact. Reordering breaks them — pinned
   in Cycle 3.
2. **EconomyTests helper touch.** `MakeTempDataRoot` must copy frames.json +
   organs.json or five EconomyTests tests throw on the missing files (fail-fast
   ctor wiring). Helper-only change, assertions untouched; called out explicitly
   in Cycle 3 so the reviewer sees the one existing-suite edit.
3. **Frame costs beyond Bulb are unpinned** (GDD fixes only Bulb+Thorn = 40 Sap).
   Stalk 60 / Maw 70 / Bloom 80 / Spire 100 are tuning defaults marked in
   `data/frames.json` `$comment`; flag for M4/balance pass (plan Risk 1).
4. **Base organ stats beyond Thorn are unpinned** — `dmg`/`rate` optional per
   organ; only Thorn (12/1.0) traces to Appendix A (plan Risk 2). Thorn RNG range
   is unpinned — carry to the M1-003 plan (Risk 3).
5. **Fresh `Run` is Scouting where planting is illegal** — every planting test
   sets `RunPhase` directly; the Scouting test pins the default explicitly
   (plan Risk 4, M1-001 knowledge #2).
6. **0 organs / duplicate organs allowed** (Risk 6 defaults, evaluator-accepted):
   socket cap is the only count rule; revisit only if a later story needs a ≥1 rule.
7. **Serialization shape:** `Organism` uses `{ get; set; }` properties and
   `RunState.Organisms` is a `List<Organism>` with a `Vec2i Tile` field — no
   `Dictionary<Vec2i, …>` keys (Risk 7). The round-trip test (Cycle 2) is the
   guard; `Vec2i` is a record struct and serializes cleanly.
8. **Occupancy is list-scan** at 8 nodes (Risk 8) — don't build an occupancy
   dictionary; `Sim.PlantOrganism` step 5 is the single source of truth.
9. **Known pre-existing nit:** CS8600 nullability warning at `Sim.cs:109`
   (M1-001 knowledge #7) — out of scope here; Cycle 3 touches `Sim.cs` but
   doesn't need to fix it.
10. **Stale-assembly checklist** (AGENTS.md AC 3) applies only if the GUI is
    run; this story changes no Game-project code, so build + test run suffices
    (story-plan manual-check note). If a GUI check is ever wanted: SyncData →
    `dotnet build` → restart/reload the Godot editor → run.