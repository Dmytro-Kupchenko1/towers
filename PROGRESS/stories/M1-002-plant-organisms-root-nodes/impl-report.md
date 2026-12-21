# Impl Report — M1-002 Plant Organisms on Root Nodes

story-key: M1-002-plant-organisms-root-nodes
step: 5
subject: impl-plan.md + story.md + story-plan.md + story-evaluation.md + impl-plan-evaluation.md
subject-revision: `6ce0853 + 0097aecf + 07c27159 + 5a2c3512 + f7af0493 + b735bf82`
produced-at: 2026-12-21 14:40
branch: `sdlc/M1-002-plant-organisms-root-nodes` (from main @ `6ce0853`, **uncommitted** — step 6 commits)

## What was built

Organism planting on Root Nodes: frame/organ catalogs loaded fail-fast from
data JSON, a `GameCommandPlantOrganism` seam in Sim.Core, `Sim.PlantOrganism`
with the pinned validation order, and `RunState.Organisms` (fully serializable).

### Data (additive only)

- `data/frames.json`: added `sap_cost` per frame — bulb **40** (GDD), stalk
  60 / maw 70 / bloom 80 / spire 100 (tuning defaults, marked in `$comment`).
- `data/organs.json`: thorn gains `dmg: 12`, `rate: 1.0` (GDD Appendix A
  baseline); other 8 organs keep placeholders. `$comment` updated.
- SyncData run; `src/Bloomfall.Game/res/data/` mirrors the change.

### Sim code (net8.0, zero Godot)

- `src/Bloomfall.Sim/Entities/FrameCatalog.cs` (new): `FrameDef(Id, Sockets,
  SapCost)`, `Load`/`Find`, fail-fast `MapLoadException` rule ids
  (`frames_file_missing` raw FileNotFoundException per RunDataRoot contract;
  `frame_sockets_missing`, `frame_sap_cost_missing`, `frame_id_duplicate`).
- `src/Bloomfall.Sim/Entities/OrganCatalog.cs` (new): `OrganDef(Id, Kind,
  int? Dmg, double? Rate)`; same fail-fast shape.
- `src/Bloomfall.Sim/Entities/Organism.cs`: fleshed out — `{ get; set; }`
  properties `FrameId`, `OrganSlots`, `Tile` (Vec2i), `GrowthStage`,
  `FedCompost`, `IsFeral`. Static Sprout defaults until M2-002.
- `src/Bloomfall.Sim/Core/RunState.cs`: added `List<Organism> Organisms`
  (list + per-organism tile; no `Dictionary<Vec2i, …>` keys — plan Risk 7/8).
- `src/Bloomfall.Sim/Core/GameCommand.cs` (new): `GameCommandPlantOrganism`,
  `PlantRejection` enum, `PlantOutcome(bool Ok, PlantRejection, string? Detail)`.
- `src/Bloomfall.Sim/Core/Sim.cs`: `Frames`/`Organs` catalog properties
  (empty default → unknown-id rejection) + `PlantOrganism`. Validation order
  exactly as pinned: **phase → frame → organs → root-node → occupancy →
  sockets → sap cost**. Sap sufficiency is checked *before* spending because
  `SapWallet.Spend` clamps at 0 (AC 6 no-partial-spend). Success spends, adds
  the organism, applies immediately (ARCHITECTURE §3.1). No RNG drawn
  (§3.14 determinism).
- `src/Bloomfall.Sim/Run.cs`: catalog wiring after the fertility block —
  order pinned map → enemies → waves → fertility → frames → organs so the
  per-file exception pins stay intact; raw FileNotFoundException on missing
  catalog files.

### Tests

- `tests/Bloomfall.Sim.Tests/PlantingTests.cs` (new, **30 tests**, all green):
  - Cycle 1 (6): golden frames/organs load; missing file / missing keys /
    duplicate ids fail fast with pinned rule ids.
  - Cycle 2 (1): `RunState.Organisms` System.Text.Json round-trip.
  - Cycle 3 (8): Combat/Tending accepted; Scouting (pinned as fresh-run
    default) + Victory/Defeat rejected; unknown frame/organ ids rejected with
    id in detail; immediate in-order application; missing frames.json →
    raw FileNotFoundException.
  - Cycle 4 (4): Root Node [12,7] accepts; second plant on same node →
    Occupied (wallet untouched); lane [12,5] and Heartwood [12,8] →
    NotRootNode; occupancy queryable from RunState.
  - Cycle 5 (8): Bulb 120→80 then Stalk −60 (cost from data, not hardcoded);
    wallet 10 < 40 → InsufficientSap, wallet stays 10, nothing planted;
    Sap Level untouched by planting (M1-001 AC-7 contract); Bulb 2 organs ok /
    3 rejected; Stalk 3 organs ok (per-frame data); 0 organs and duplicate
    organs accepted (Risk 6 evaluator-accepted defaults).
  - Cycle 6 (3): planted organism carries frame/slots/tile + static Sprout
    defaults; Bulb+Thorn baseline at data level (40 Sap, 2 sockets, 12 DMG,
    1.0 rate); same seed + same command sequence → identical serialized
    RunState (Sap ends 120−40−40 = 40).
- `tests/Bloomfall.Sim.Tests/EconomyTests.cs`: `MakeTempDataRoot` copies
  frames.json + organs.json (pinned deviation, impl-plan Cycle 3).

Cycles 4–6 required no implementation beyond Cycle 3, exactly as the plan
predicted. Each cycle ran red → green (RED confirmed by compile failure /
assertion before implementation).

## Verification

| Command | Result |
|---|---|
| `dotnet build BLOOMFALL.sln` | Build succeeded (no new warnings; pre-existing CS8600 at Sim.cs:109 untouched) |
| `dotnet test tests/Bloomfall.Sim.Tests` | **108/108 passed** (78 pre-existing + 30 new) |
| `dotnet test tests/Bloomfall.Game.Tests` | **19/19 passed** |
| `dotnet test tests/Bloomfall.Tool.Tests` | **56/56 passed** |
| Godot headless smoke (`SyncData` → `--headless .`) | Boot seeded, phase=Scouting, data loaded from res/data, ticks advancing through 540 — catalog wiring survives the Godot build |

## Deviations & notes for step 6

- **Pinned deviation applied**: EconomyTests.MakeTempDataRoot gained 2
  File.Copy lines (frames/organs) — required by fail-fast Run wiring for every
  temp data root, not just `Run_TrickleRate_ReadsFromData`.
- Stalk/maw/bloom/spire `sap_cost` values (60/70/80/100) are tuning defaults,
  flagged in the data `$comment` — not GDD-pinned numbers.
- Maw lane-tile placement deferred (Risk 5, out of scope); Spire Compost cost
  M4; growth stages M2-002; phase transitions M3-001 (tests set RunPhase
  directly, per M1-001 knowledge #2).
- Working tree is intentionally **uncommitted** (step 6 commits + PRs).
  Untracked story artifacts (story-plan/evaluations/impl-plan) ride along on
  the branch; `PROGRESS/INDEX.md` + `story.md` frontmatter untouched per board
  rules (orchestrator-only via `storyboard set`).

VERDICT: DONE