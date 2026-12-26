# Knowledge: VIS-004-juice-pass

## 2026-12-26 — VIS-004-juice-pass — juice-pass patterns pinned (breathing clock, morph, QA tooling)
verified-on: 2026-12-26
systems: game/view, game/scenes, tests/game
The view layer gained juice without touching `Bloomfall.Sim` (`git diff --stat --
src/Bloomfall.Sim` empty across the PR). Pinned decisions:
1. **Combat-gated anim clock:** `Boot.cs` keeps `_animTime`, advanced only while
   `RunPhase == Combat` (mirrors `Sim.Advance`'s gate, Core/Sim.cs:951–954);
   `SyncViews(run, animTime)` is the two-param convention. Tending freezes all
   idle motion (breathing, pop tweens) because the clock stops — no per-node
   phase checks.
2. **Kill-vs-leak for death morph:** deaths record a `CorpsePile`
   (Sim.cs:1420–1423) but **leaked enemies are consumed without one**
   (Sim.cs:1108–1117). Morph ghosts therefore check `State.CorpsePiles` for the
   enemy's tile: killed → shrink/fade into the growing pile; leaked → plain
   fade. Pile render is a 3-quad mound stack; the members formula
   `MathF.Min(2f, 0.6f + 0.25f * Members)` is kept green by existing pins.
3. **QA tooling reality:** `--qa-script` does NOT exist (BACKLOG-005 `todo`).
   The real hook is `--sprite-qa` (Boot.cs:317–340): fixed seed 1234, seeds all
   7 enemy types incl. soloist at the vents, logs the sprite-QA lines + the
   juice marker. There is **no in-code screenshot hook** — GUI evidence uses
   timed `screencapture -x` wrapped in `caffeinate`; run 1 caught the desktop
   (focus drift), so assert frontmost via `osascript` before grabbing.
4. **Sub-latency tweens aren't GUI-capturable:** the 0.25 s stage pop is shorter
   than window draw latency — no mid-pop frame exists; the tween is carried by
   unit pins (`PopScale_OverShootsThenSettlesExactlyToOne`). Don't burn QA time
   on frame-hunting it.
5. **Godot 4.8 naming:** `GPUParticles3D` compiles via the `GpuParticles3D`
   alias spelling used in-repo; vent embers at world (800,0,32)/(1504,0,544)
   (= tiles (12,0)/(23,8)) and the SporeDrift emitter passed the headless smoke
   gate (zero SCRIPT ERROR, 300 ticks) — GPUParticles are headless-safe here,
   no MultiMesh fallback needed.
6. **Baseline correction:** Game.Tests baseline is **151**, not 129 (m3a-007
   knowledge is stale on this number); VIS-004 added 19 → 170.
7. **Soloist gray organ:** no thorn frame art exists (`res/sprites/frames/` has
   only bloom/bulb/maw/spire/stalk), so the GDD App-B wave-12 "gray organ on
   body" copy landed as a gray placeholder quad in `ViewSyncNode` (before the
   texture-path early return) with an M6-001 hand-off comment.