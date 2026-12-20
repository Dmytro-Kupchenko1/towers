# Knowledge — M0-003 Godot grid view (2026-12-20)

Story: M0-003-godot-grid-view (PR https://github.com/Dmytro-Kupchenko1/towers/pull/3, merged
ad7f135; branch sdlc/M0-003-godot-grid-view).

Reusable learnings:

1. **GodotSharp API gap** — `Project.GetResourcePath` does NOT exist in GodotSharp 4.8;
   the story plan pinned it and the implementer fell back to `GlobalizePath` + repo-root
   fallback (`FindRepoRoot`). Verify GodotSharp API existence against the actual SDK before
   pinning API names in plans/tests.
2. **Node2D in xunit** — instantiating Node2D (or touching the scene tree) crashes headless
   xunit runs (no server). Pattern that works: keep testable logic in pure cores
   (`ViewMath`, `ViewPool<T>`, `ViewSync` core over plain collections) and keep Godot node
   wrappers (`ViewSyncNode`, `GridRenderer`) thin and build-verified only.
3. **Data path resolution** — `tools/SyncData` copies `data/` → `src/Bloomfall.Game/res/data`,
   and `res://` maps to the project root, so the correct runtime path is `res://res/data`
   (NOT `res://data`). `src/Bloomfall.Game/res/` is derived output and is now gitignored;
   run SyncData before any Godot export build. `Run(seed, dataRoot)` overload keeps the
   headless repo-root walk as fallback.
4. **project.godot** — the `C#` entry in `config/features` is required for the editor to
   attach `Boot.cs` as a script; it shipped with this story.
5. **View interpolation pin** — ViewMath: `TileCenter + NextStepDir × clamp(Progress +
   speed·Dt·Alpha, 0, 1)` at 64 px/tile; golden pin Tile=[12,1], Progress=0.5, Alpha=0.5,
   speed 3.0 → t=0.525 (float-exact ≈ 0.525000002) → (800, 129.6) px. M0-002's march pins
   (spawns 1/30/…/150, first leak 160, all leaked 309, Sap 100→88) are reusable for view
   tests against a real golden-map Run.
6. **Deferred AC 9** — manual editor run (open `Scenes/Boot.tscn`, watch the march, Sap
   100→88) is deferred to a machine with Godot 4.8; `.pck` export needs SyncData first.
   M0 exit criterion is otherwise met headless.
7. **Known nits (deferred)** — O(V×E) alive-check in `ViewSync.Sync` (fine at M0 scale);
   `Sim.Tick` long→int cast in HUD; tile-boundary interpolation snap on gradient turns
   (pinned as acceptable M0 polish).