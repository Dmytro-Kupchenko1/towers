# Knowledge — M0-003 Godot grid view (2026-12-20)
verified-on: 2026-12-20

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

## Post-merge manual verification bugs (2026-12-20, all fixed on main)
verified-on: 2026-12-20

AC 9 was verified on a machine WITH Godot 4.8.stable.mono installed; four real bugs
surfaced that headless tests and the merged PR could not catch:

1. **Invisible enemies (the headline bug)** — `ViewSyncNode` created bare `Node2D`s for
   enemy views: positioned correctly, but with no `_Draw` they rendered nothing, so the
   march looked empty while the sim leaked correctly (Sap 100→88 with no visible
   Cinderlings). Fix `8d63e77`: `EnemyViewNode : Node2D` with `_Draw` (ember dot + dark
   outline; `enemies.json` carries no color field yet). **Lesson: a scene-tree node that
   never overrides `_Draw` is invisible — "tests pass on the pure core" does not prove the
   view layer renders anything. Verify view output with a real GUI run + screenshot.**
2. **Editor stripped the tscn script binding** — the Godot editor rewrote `Boot.tscn` and
   dropped `[ext_resource ... Boot.cs]` + `script = ExtResource(...)`, leaving a bare
   `Node2D` main scene → grey screen with zero boot lines. Fix `da28b41` (restore binding,
   keep editor-assigned scene uid, commit the generated `.uid` files). **Lesson: after any
   editor session that saves a scene, diff `*.tscn` against git; the headless boot line
   (`Bloomfall boot — ...`) is the canary that the script actually loads.**
3. **Camera fit zeroed in editor runs** — `GetViewport().GetVisibleRect().Size` is zero
   inside `_Ready` in the editor's embedded run, so a fit computed there yields zoom 0 →
   whole grid collapses to a point (grey). Fix `6c50bcd`: defer the fit to the first
   `_Process` frame with a laid-out viewport. Same symptom as (2) — distinguish via the
   Console (`Cannot instantiate C# script` = (2); silent grey = (3)).
4. **Filled `DrawRect` ignores `width`** — grid lines drawn filled rendered solid black
   (384 warnings). Fix `0d8f757`: outline mode. **Lesson: Godot `DrawRect` with
   `filled=true` has no line-width parameter; warnings are signal, not noise.**

Also confirmed: stale in-memory assemblies run old sim code (restart/reload the editor
after `dotnet build`); CLI runs while an editor is open hand off to the editor instance
(single-instance) — to test the current code from the CLI, copy the project to a temp dir
and place fresh `Bloomfall.*.dll`s in `.godot/mono/temp/bin/Debug/`.