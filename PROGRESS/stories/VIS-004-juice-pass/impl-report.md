---
story-key: VIS-004-juice-pass
step: 5
subject: PROGRESS/stories/VIS-004-juice-pass/impl-plan.md
subject-revision: 897733a + 0b8e35dd
produced-at: 2026-12-26 13:05
---

# Implementation Report: VIS-004-juice-pass

## Summary

The juice pass delivers all 9 ACs across 6 TDD cycles (split mode: test/code workers
per cycle, orchestrator-verified each GREEN). The game now has ambient life (breathing
idle with per-entity phase seeds, Combat-gated so Tending freezes), growth-stage pop
tweens, death→pile morph ghosts with a 3-quad corpse mound, stretched tracer quads with
yaw alignment and target hit-flash, and the project's first particle systems: looping
vent embers + grid-extent spore drift via GPUParticles3D, plus a juice-QA marker line on
the `--sprite-qa` hook.

Files touched:

- `src/Bloomfall.Game/View/JuiceMath.cs` — **new**: pure math core (zero Godot types),
  pinned presentation constants (0.04 breathe amp / 2.4s period / 0.25 pop overshoot /
  0.25 ghost shrink / 0.35 morph duration / 0.12 flash seconds), integer-mix phase seeds,
  BreatheScale / PopScale / MorphT / GhostScale / GhostAlpha / PileGrow / FlashIntensity /
  TracerLength / TracerYaw + combined Tracer helper.
- `src/Bloomfall.Game/View/ViewSyncNode.cs` — breathing idle + bottom-edge re-pin on
  enemy/organism sprite children; `_popElapsed` pop tween (anim-time-derived delta);
  Soloist gray-organ overlay; `_morphGhosts` bounded wrapper-side ghost list (kill-vs-leak
  via `CorpsePiles.ContainsKey(tile)`); 3-quad corpse mound stack with `_growElapsed`;
  "Tracer" stretched quad replacing the bare 8×8 ThornDot (RenderPriority 10 transparent
  pass, yaw rotation, ApplyTracer length); hit-flash timer + cached modulate color;
  released-projectile flash targeting (alive target or morph ghost via `MorphGhost.EnemyId`).
- `src/Bloomfall.Game/Scenes/Boot.cs` — `_animTime` field incremented only in
  `RunPhase.Combat` (mirrors the Sim.Advance gate); two explicit vent GPUParticles3D
  embers at (800,0,32)/(1504,0,544) via `ViewMath.TileCenterWorld(new Vec2i(12,0)/(23,8))`
  with shared ember process material (color 1.0/0.55/0.2, Amount 24, Lifetime 3.0);
  ambient "SporeDrift" GPUParticles3D (box emission, half-extents 768/64/512 = the
  1536×1024 grid, pale green 0.62/0.78/0.55 slow drift); juice-QA marker line
  `Bloomfall juice QA — embers at vents, spores drifting` inside the `if (_spriteQa)` hook.

New test files: `JuiceMathTests.cs` (5), `JuiceWiringTests.cs` (13 source pins),
`JuicePoolSteadyTests.cs` (1 headless pool-flatness test).

## Branch

`sdlc/VIS-004-juice-pass` (uncommitted — step 7 owns commits).

## Cycles executed (from worklog, all orchestrator-verified)

| Cycle | RED (test) | Red kind | RED evidence (worklog) | GREEN (code) | GREEN counts |
|---|---|---|---|---|---|
| 1 — JuiceMath pure math | JuiceMathTests.cs (5 tests) | compile-red | build 68 errors, all CS0103/CS0246 "'JuiceMath' does not exist" | src/Bloomfall.Game/View/JuiceMath.cs (new, zero Godot types) | JuiceMathTests 5/5; Game.Tests 156/156 (baseline 151 + 5); Sim.Tests 309/309 |
| 2 — breathing idle + Combat-gated anim clock | JuiceWiringTests.cs (3 pins) | assertion-red | 3/3 FAIL: no `_animTime` field, 0 BreatheScale uses, no animTime signature; baseline 156 intact | Boot.cs `_animTime` (Combat-gated increment) + `SyncViews(Run, float animTime)` two-param convention; ApplyBreathing bottom-edge re-pin | JuiceWiring 3/3; Game.Tests 159/159; Sim.Tests 309/309 |
| 3 — stage pop tween + Soloist gray overlay | JuiceWiringTests.cs (+2 pins) | assertion-red | 2 new FAIL (no `_popElapsed`, no soloist branch), 3 cycle-2 pins pass; 161 total | `_popElapsed` + AdvancePop (anim-time delta, no third param); soloist GrayOrgan quad (0.55,0.55,0.58) 24×24 added BEFORE texture-path early return; M6-001 hand-off comment | JuiceWiring 5/5; Game.Tests 161/161; Sim.Tests 309/309 |
| 4 — death→pile morph + mound stack + leak fade | JuiceWiringTests.cs (+2) + JuicePoolSteadyTests.cs (+1) | assertion-red | no `_morphGhosts` field; "builds 1 quad(s)"; pool pin at JuicePoolSteadyTests.cs:135 (all pool-cycle assertions passed pre-impl → fixture proven sound) | `_morphGhosts` bounded list (MaxMorphGhosts 16, ghosts never touch ViewPool); 3 explicit mound quads (56×16/40×14/24×12), members formula kept; kill-vs-leak via CorpsePiles; manual lerp shrink | JuiceWiring 7/7; JuicePoolSteady 1/1; Game.Tests 164/164; Sim.Tests 309/309 |
| 5 — tracer quad + hit flash | JuiceWiringTests.cs (+2 pins) | assertion-red | "Tracer" absent from ProjectileViewNode body (bare ThornDot); `JuiceMath.FlashIntensity(` absent from ViewSyncNode.cs; baseline 164 intact | "Tracer" 8f-base quad, RenderPriority 10 transparent, ApplyTracer stretch, yaw rotation; `_flashElapsed`/cached `_flashColor` + StartFlash/AdvanceFlash; released-projectile flash rides morph ghost | JuiceWiring 9/9; Game.Tests 166/166; Sim.Tests 309/309 |
| 6 — vent embers + spore drift + QA markers | JuiceWiringTests.cs (+4 pins incl. zero-Godot guard) | assertion-red | 3 FAIL (Boot.cs builds 0 GPUParticles3D ×2; no juice-QA marker line), 10 pass (JuiceMath zero-Godot guard green immediately — documented regression guard) | TWO explicit vent GPUParticles3D (Godot 4.8 `GpuParticles3D` via alias), shared ember material, SporeDrift box emitter, juice-QA marker line | JuiceWiring 13/13; Game.Tests 170/170; Sim.Tests 309/309 |

## Files changed

- `src/Bloomfall.Game/View/JuiceMath.cs` — new pure-math core (see Summary).
- `src/Bloomfall.Game/View/ViewSyncNode.cs` — breathing, pop tween, soloist overlay,
  morph ghosts, mound stack, tracer, hit flash (+526/−21 net across the story's diff).
- `src/Bloomfall.Game/Scenes/Boot.cs` — Combat-gated anim clock, vent embers + spore
  drift particles, juice-QA marker (+102).
- Tests (written by RED-half dispatches): `tests/Bloomfall.Game.Tests/JuiceMathTests.cs`,
  `JuiceWiringTests.cs`, `JuicePoolSteadyTests.cs`.

## Data changes

None. `data/maps/heartwood.json` read-only (vent positions 12,0 / 23,8 consumed);
SyncData run at finish was a no-op.

## Full verification

Run 2026-12-26 ~13:00–13:05:

- `dotnet build BLOOMFALL.sln` — **succeeded, 0 warnings, 0 errors**.
- `dotnet test tests/Bloomfall.Sim.Tests` — **Passed! Failed: 0, Passed: 309, Total: 309** (expected 309 ✓; untouched by the story).
- `dotnet test tests/Bloomfall.Game.Tests` — **Passed! Failed: 0, Passed: 170, Total: 170** (expected 170 ✓; baseline 151 + 19 new: JuiceMathTests 5, JuiceWiringTests 13, JuicePoolSteadyTests 1).
- `dotnet test tests/Bloomfall.Tool.Tests` — **Passed! Failed: 0, Passed: 58, Total: 58** (run per dispatch; not in the plan's expectations — all green).

### Godot smoke gate (AC 1 — ACTIVE, diff touches src/Bloomfall.Game/**)

Stale-assembly checklist followed: SyncData → `dotnet build src/Bloomfall.Game` → headless run.

```
Godot Engine v4.8.stable.mono.official.6b1d9928d - https://godotengine.org

Bloomfall boot — run seeded, phase=Combat, data=.../src/Bloomfall.Game/res/data
Bloomfall sim tick — tick=60
Bloomfall sim tick — tick=120
Bloomfall sim tick — tick=180
Bloomfall sim tick — tick=240
Bloomfall sim tick — tick=300
```

- Pipeline exit 143 (SIGTERM kill of the still-running engine after ~7 s — expected).
- `SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`: **0 occurrences** (full 8-line log; zero warnings either).
- Boot log line `Bloomfall boot — run seeded` present and unchanged (AC 8); `Bloomfall sim tick` present through tick 300 — sim advanced under the new particle load.
- **GPUParticles proof point (Risk 4):** the headless dummy rasterizer ran both vent
  embers + SporeDrift (GPUParticles3D/GpuParticles3D) for 300 ticks with zero script
  errors. No MultiMesh fallback needed.

## AC 4 — GPUParticles3D vs MultiMesh record (mandated)

**Choice: GPUParticles3D** (Godot 4.8 C# type `GpuParticles3D`, referenced via
`using GPUParticles3D = Godot.GpuParticles3D;` alias so the pinned construction names
stay literal). Rationale: continuous looping ambient effects (embers, spore drift) are
GPUParticles3D's native mode (looping, Emitting on / OneShot off); a MultiMesh approach
would need per-frame manual transform updates for the drift loop — more code, more
per-frame cost, no benefit here. Headless smoke gate outcome: clean 300-tick run, zero
script errors — first particle use in the project proven on the dummy rasterizer.

## AC 9 / BACKLOG-005 gap flag

QA evidence uses the real `--sprite-qa` GUI hook (Boot.cs:317+, seeds all 7 enemy types
incl. soloist, bulb fed to s2) + screenshots at step 6b. `--qa-script` (BACKLOG-005)
**does not exist** — BACKLOG-005 is `todo`. If BACKLOG-005 lands before step 6b, re-plan
the QA evidence onto the harness; otherwise the sprite-QA hook + juice-QA marker line
(`Bloomfall juice QA — embers at vents, spores drifting`, greppable in the log) is the
evidence path.

## Step 6b QA evidence checklist

Screenshots to `PROGRESS/shared/VIS-004/evidence/` via `--sprite-qa` (GUI run; SyncData →
build → editor reload first — stale-assembly checklist):

- [ ] `breathe-offset.png` ×2 — two entities mid-breath showing distinct phase offsets
- [ ] Tending freeze frame — anim clock frozen during Tending (no breathing drift)
- [ ] `stage-pop.png` — organism growth-stage pop overshoot
- [ ] `death-morph.png` — death morph ghost + corpse pile mound
- [ ] `soloist-overlay.png` — Soloist gray-organ overlay quad
- [ ] `vents-embers-spores.png` — vent embers + spore drift particles

The hook seeds all 7 enemy types incl. soloist at the vents and feeds the bulb to s2;
grep the run log for `Bloomfall juice QA — embers at vents, spores drifting`.

## M6-001 hand-off note

The Soloist gray-organ overlay is a **pinned gray placeholder quad** (GRAY THORN,
`ViewPlaceholders.Quad("GrayOrgan", 24f, 24f, (0.55,0.55,0.58))` at Position (0,60,0))
until M6-001 (Soloist sim copy field) exposes the real organ identity — hand-off comment
pinned in `EnemyViewNode`. No thorn* sprite art exists in `res/sprites/frames` (tested by
the cycle-3 filesystem pin), so this is deliberately not a missing-texture Sprite3D.

## Deviations from plan

1. **Godot 4.8 rename:** `GPUParticles3D` → `GpuParticles3D` is the C# type in GodotSharp
   4.8 (the old name is an engine-class alias only, not a C# type). Cycle 6 used
   `using GPUParticles3D = Godot.GpuParticles3D;` so the pinned construction names stay
   literal in code and tests.
2. **Baseline correction:** the knowledge entry m3a-007 recorded Game.Tests baseline 129;
   the actual baseline at cycle 1 was **151** (orchestrator-verified). All worklog/report
   counts use 151 → 170.
3. **Manual lerp:** GodotSharp 4.8 has no 3-arg static `Vector3.Lerp` — the morph-ghost
   shrink uses a manual lerp (`pos + (target − pos)·eased`).
4. **Godot 4 API details (cycle 6):** `Amount`/`Lifetime` live on the GPUParticles3D node,
   not the process material; `Direction` (not `Directionality`) is the C# property name.
5. **Two-param anim-time convention** (`SyncViews(Run run, float animTime)`) chosen at the
   cycle-1 orchestrator decision and held through cycles 3–4 (pop/grow deltas derived from
   anim-time diffs, no third param).

## Open issues

- BACKLOG-005 (`--qa-script` harness) — not implemented; AC 9 gap flagged above.
- M6-001 (Soloist sim copy field) — gray placeholder pinned; overlay upgrade lands there.
- VIS-002 (pile art) — standalone story; this pass delivered the placeholder mound stack.