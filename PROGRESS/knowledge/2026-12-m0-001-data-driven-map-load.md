# Knowledge — M0-001 data-driven map load (2026-12-20)
verified-on: 2026-12-20

Story: M0-001-data-driven-map-load (PR https://github.com/Dmytro-Kupchenko1/towers/pull/1, commit ccedb42).

Reusable learnings:

1. **Git remote exists** — the `2026-12-backlog-001` note "no remote configured" is outdated.
   Remote: github.com/Dmytro-Kupchenko1/towers. Push via SSH works; the HTTPS OAuth token
   lacked `workflow` scope needed for `ci.yml`, so run `gh auth setup-git` before pushing
   anything touching workflows. The remote had no branches until this story pushed `main`
   (030372d) as the PR base.
2. **Map loader contract** — `MapGridLoader.Load(path)` in `Bloomfall.Sim/Grid/` fails fast
   with `MapLoadException(FilePath, Field, RuleId)`; message convention
   `"{FilePath}: [{RuleId}] {Field} — {detail}"`. 16 pinned rule ids; order: json_parse →
   id_present → grid_present → grid_dims → heartwood_present → heartwood_bounds →
   root_node_count → vent_count → vent_sides → tile_bounds → tile_distinct → lane_count →
   lane_bounds → lattice_bounds → lattice_adjacent → lattice_unique. M0-002+ (flow field,
   waves) should reference vent ids `vent_north`/`vent_east` and lane ids verbatim.
3. **Golden map geometry** — `data/maps/heartwood.json`: 24×16; Heartwood [12,8] sap 100;
   root-node ring = 8 Moore-neighbors of [12,8]; vent_north [12,0], vent_east [23,8];
   lanes column 12 (y 1–6) and row 8 (x 22–14); 12 lattice chokepoint segments. Any geometry
   change must update the golden file and `MapGridLoaderTests` together.
4. **Known nits (deferred)** — missing map file throws `FileNotFoundException`, not
   `MapLoadException`; missing vent/lane `id` throws `KeyNotFoundException`. Wrap when the
   loader gets wired into `Sim`/`Run` construction.
5. **ArchitectureTests gotchas** — maps guard only mechanically enforces top-level `id`/`grid`
   (not `seasons`); source-scanning guards strip XML comments; record structs compare via
   generated equality — be careful asserting `Lane` paths with `IReadOnlyList<Vec2i>`.