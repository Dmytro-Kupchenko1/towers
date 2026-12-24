# 2026-12 — M3-005-dream-framework-three-dreams: Dream framework + RunModifiers

## 2026-12-24 — M3-005-dream-framework-three-dreams — dream framework, RunModifiers, pending gate
verified-on: 2026-12-24
systems: sim/waves, sim/core, data/dreams, game/scenes
—

Story: M3-005-dream-framework-three-dreams (full lane, daytime, PR #17, merged 2026-12-24).

Learnings:

1. **RunModifiers is the queryable-modifier pattern:** `src/Bloomfall.Sim/Waves/RunModifiers.cs`
   holds dream effects as queryable state objects with standard defaults (feral cap 3,
   Soloist Enraged params, Spore Thief extra samples) — future systems (M5-001 feral cap,
   M6-001 Soloist, wave-8 drops) READ modifiers, they don't get hardcoded dream branches.
   Static members were forced by the fixed reflective tests in cycle 1.
2. **Dream B "+10% fertility" is an immediate shift:** `Fertility.Add(0.10)` (0.2→0.3) at
   wave-2 choice plus a queryable `FertilityStartShift` — behaviorally identical to a
   baseline shift for all shipped rules (impl-plan D2).
3. **DreamPending gates only the command:** a pending dream blocks `ReadyCommand`, but the
   internal `sim.Ready()` stays ungated — every multi-wave test harness calls `sim.Ready()`
   directly, so the gate is regression-safe. Dream choice is deterministic given command
   order (no RNG in dreams).
4. **Checkpoint stayed v1:** `RunCheckpoint` embeds `RunState` wholesale, so `RunState.Modifiers`
   rides along with no schema bump; the `Capture_ProducesVersionedEnvelope` property-list pin
   (19→22 properties) is the churn point, there are no literal hash pins.
5. **DreamScript loads last in `Run.cs`** (after tools) to preserve partial-root pins, and the
   loader tolerates a missing `dreams/` directory — throwaway test roots (EconomyTests,
   ToolBelt) lack it (cycle-1 deviation).
6. **Codex persistence is a stub:** `CodexLog.cs` writes a file (record inheritance shape forced
   by fixed reflective tests); real Codex UI is M4-003/M7.
7. **QA gotchas:** GUI display sleeps mid-session — use `caffeinate` + a screencapture loop and
   correlate window crops against watcher timestamps; a 2-frame modal latch is too short to
   catch a screenshot (extended to 90 frames in TC-09); keep evidence frames minimal — 617 MB
   of captures got committed in TC-10 and had to be trimmed (review finding, `a8e47b2`).