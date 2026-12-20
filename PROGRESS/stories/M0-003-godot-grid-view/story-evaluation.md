# Story Evaluation: M0-003-godot-grid-view

## Verdict: APPROVED

Re-gate after revision loop 1. Evaluated against: `story.md`, revised `story-plan.md`,
ARCHITECTURE.md (§2, §3.1, §4.1, §7, §8, §9, §10), BLOOMFALL_GDD.md (§10, Appendix B),
CONSISTENCY_AUDIT.md, AGENTS.md, `PROGRESS/knowledge/` (m0-001, m0-002 notes), and the
actual source: `Run.cs`, `Sim.cs`, `TickClock.cs`, `RunState.cs`, `FlowField.cs`,
`MovementArchetypes.cs`, `Enemy.cs`, `MapGrid.cs`, `Heartwood.cs`, `Vent.cs`, `RootNode.cs`,
`Lane.cs`, `Vec2i.cs`, `Scenes/Boot.cs`, `Scenes/Boot.tscn`, `project.godot`,
`Bloomfall.Game.csproj`, `Bloomfall.Sim.csproj`, `tests/Bloomfall.Sim.Tests/ArchitectureTests.cs`,
`data/maps/heartwood.json`, `data/enemies.json`, `data/waves/heartwood.json`,
`tools/SyncData/Program.cs`.

## Revision loop 1 — verification

Both required revisions from the prior evaluation are addressed:

1. **ViewMath pin — FIXED.** AC 3 (worked pin) and the test strategy now pin
   Tile=[12,1], Progress=0.5, Alpha=0.5, speed 3.0 → extrapolation `3.0 × (1/60) × 0.5 =
   0.025` tiles, `t = 0.525`, next step `[12,2]` → render position `(12.5, 2.025)` tiles =
   `(800, 129.6)` px. Arithmetic verified: `TileCenter([12,1]) = (12.5, 1.5)`; `+ (0,1) ×
   0.525 = (12.5, 2.025)`; `× 64 = (800, 129.6)`. The float-exact note (`t ≈ 0.525000002`
   because `1f/60f` is not exact) matches M0-002 knowledge note 1 (`3.0f * (1f/60f) ≈
   0.050000004`). ±1e-4 tiles tolerance pinned; clamp case retained.
2. **Godot data path — FIXED.** AC 5 now pins `Project.GetResourcePath("res://res/data")`
   (a real GodotSharp API), states that SyncData copies `data/` →
   `src/Bloomfall.Game/res/data` and `res://` maps to the project root, explicitly notes
   `res://data` would resolve to the nonexistent `src/Bloomfall.Game/data`, and adds the
   repo-root-walk fallback when `maps/heartwood.json` is absent (editor before first
   SyncData). The "Run data-root" risk bullet and the knowledge-constraint line were updated
   consistently.

No regressions: ACs 1, 2, 4, 6–9, scope IN/OUT, touchpoints, and dependencies are unchanged
from the prior revision. The Alpha-clamp risk bullet was reworded to match the prior
evaluation's note (clamp at `t=1` → next tile's center along the current direction; visible
snap on direction change) — an improvement, not a regression.

## Checklist results

1. **Completeness — PASS.** Story, restatement, 9 refined acceptance criteria, IN/OUT scope,
   touchpoints, dependencies, risks/open questions, and test strategy all present; dependency
   M0-002 confirmed `done` (frontmatter + PR #2 merge per knowledge note).

2. **Testability — PASS.** Every AC maps to a test or an explicit deferred check. The two
   previously-wrong pins are now correct and internally consistent (AC 3 ↔ test strategy;
   AC 5 ↔ risk bullet ↔ knowledge constraint). AC 9's manual editor run is honestly deferred
   (no Godot editor on this machine) with build-green + headless tests as the declared
   machine-verifiable proxy, flagged for the human reviewer at step 6.

3. **GDD alignment — PASS.** Heartwood Sap Level 100 (GDD §10 + CONSISTENCY_AUDIT
   verified-consistent ledger), Cinderling leak damage 2 / hp 20 (GDD §10 roster), wave 1 =
   6 Cinderlings from North vent (Appendix B, `data/waves/heartwood.json`). 64 px tile is
   presentation-only, consistent with ARCHITECTURE §10 Q1 deferring tile resolution/2.5D.
   No CONSISTENCY_AUDIT finding bears on this story.

4. **Architecture alignment — PASS.** Layout matches ARCHITECTURE §2 (`View/GridRenderer.cs`,
   `View/ViewSync.cs`, `View/EnemyView.cs`, `Ui/`); §4.1/§3.1 (Alpha interpolation, `Sim.Alpha`
   exists, [0,1)), §7 (pooled views, no per-frame allocations), §9 (read-only projections).
   The `dataRoot` change is a pure string path — `Bloomfall.Sim` stays net8.0 zero-Godot with
   Boot doing the `res://` resolution; ArchitectureTests guards unaffected. `Sim.Field.NextStep`,
   `Sim.Grid`, `Sim.Tick`, `Sim.Alpha`, `RunState` exposure verified in source.

5. **Scope — PASS.** One coherent M0-sized task (GridRenderer + ViewSync + EnemyView + ViewMath +
   minimal HUD + Boot wiring + Camera2D + `Run` dataRoot overload + new test project). OUT list
   correctly defers sprites/MultiMesh/2.5D (M1-004), organism/projectile/corpse views (M1),
   WaveDirector/phases (M3), full HUD (M7-002). Uncommitted `project.godot` tweak left alone.

6. **Determinism — PASS (N-A for new RNG).** No RNG and no sim ticks added; interpolation is a
   pure read of `Progress`/`Alpha`/`SpeedTilesPerSec`; orthogonal unit steps, no transcendentals,
   no unseeded `System.Random`.

## Notes for implementer

- **`RunDataRootTests` nuance (re-verified in `Run.cs`):** the `MapLoadException` contract
  covers the map file (`map_file_missing`/`map_key_missing`), missing cinderling stats
  (`enemy_stats_missing`), and unknown vent ids (`vent_id_unknown`) — but a missing
  `data/enemies.json` or `data/waves/heartwood.json` currently throws a raw
  `FileNotFoundException` from `File.ReadAllText` (Run.cs lines 45, 67). Assert the actual
  per-file behavior in the tests rather than assuming every missing file yields
  `MapLoadException`; wrapping those too would exceed the plan's "dataRoot is the only sim
  change" scope, so keep it as-is unless you deliberately extend the contract.
- **Export-run caveat (deferred AC 9, flag for step 6):** in an exported Godot build, files
  under `res://` are packed into the `.pck` by default, and `Project.GetResourcePath` may
  return a filesystem path that `File.Exists`/`File.ReadAllText` (used by `Run`'s loader)
  cannot see for packed resources. Editor runs are fine (real directory after SyncData, or
  the repo-root fallback). Verify during the deferred export run; if packing bites, either
  mark `res/data` as loose-exported in the export preset or bridge the files through
  `FileAccess.get_file` into a temp dir before constructing `Run`.
- `NextStep([12,1], [12,8])` = `[12,2]` verified: BFS distance 6 vs sibling distances 8 —
  the plan's "down column 12" direction is correct.
- `RunState.Wave` is 0 in M0 (no WaveDirector until M3-002) — the honest-0 HUD decision is
  correct.
- `RunState` is fully serializable and `Vec2i` round-trips (M0-002 knowledge note 3), so the
  AC 6 byte-identical JSON snapshot test is viable; serialize the same object graph
  before/after syncs.
- Verify the GodotSharp-in-xunit assumption in the first cycle: if `new Node2D()`/`AddChild`
  throws under xunit, fall back to the plan's documented pure-core path (ViewMath/ViewPool/
  sync-core logic tested headless; node wiring build-verified).
- Keep `FindRepoRoot` as the fallback in the `dataRoot` overload so headless tests and
  pre-SyncData editor runs keep working; ArchitectureTests stay green because the change is
  Godot-free.
- Boot.tscn is a minimal Node2D + script (verified); building the scene graph in code from
  `_Ready` is the right call without the editor. Run `tools/SyncData` before any export build.

VERDICT: APPROVED — PROGRESS/stories/M0-003-godot-grid-view/story-evaluation.md