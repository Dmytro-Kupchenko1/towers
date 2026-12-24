# Brief: M3-005-dream-framework-three-dreams

## Story

Populate the Heartwood dream script: 3 dreams firing after waves 2/6/10 (triggers
already emitted as `DreamEvent` by M3-002), each with two options (boon / curse /
Codex lore) whose exact GDD Appendix B effects apply as `RunModifiers` via a new
`GameCommand.ChooseDream(dreamId, optionId)`; dream choices persist in RunState and a
minimal Codex/meta-save stub; `DreamModal.tscn` Godot scene is build-verify only.
Full source: `PROGRESS/stories/M3-005-dream-framework-three-dreams/story.md`.

## Acceptance criteria

1. `data/dreams/heartwood.json` populated: exactly 3 dreams × 2 options with exact
   Appendix B effects (Dream A after 2: +20 Sap now / grow +1 stage faster + Fertility
   starts +10%; Dream B after 6: reveal all Wave 7+ compositions / first Spore Thief
   wave drops 2 extra Organ Samples; Dream C after 10: Heartwood +15 Sap Level /
   Enraged Soloist 40% start HP, rewrite every 10% HP lost (4 vs 3), drops 5 Seeds,
   Feral cap 3→4).
2. `DreamEvent(AfterWave = n)` consumed into pending-dream state; exactly one dream
   choosable per trigger wave, order 2 → 6 → 10.
3. `GameCommand.ChooseDream(dreamId, optionId)` legal only in Tending while pending;
   rejects Scouting/Combat, unknown ids, double choice.
4. Effects applied via new `Waves/RunModifiers.cs` — queryable state, not hardcoded
   branches; pinned values per story-plan AC 4.
5. After Dream C Option B, feral cap modifier reads 4 (default 3); Feral system itself
   is M5-001 — AC means queryable + test-pinned.
6. Each choice records a Codex lore entry in a meta-save stub; survives RunState
   snapshot/restore.
7. Deterministic: no RNG in dreams; same command order → identical state hash.
8. `DreamModal.tscn` exists; `dotnet build` + headless Godot boot pass.
9. Tests in `tests/Bloomfall.Sim.Tests`: trigger wiring, all 6 option effect pins,
   feral cap, data schema/referential validation, phase gating, checkpoint round-trip.

## GDD excerpts

Appendix B — Dreams (tutorial map script), GDD lines 449–457:

> Three dreams fire, each a two-option choice:
>
> | After wave | Dream | Option A (boons) | Option B (curse + payoff) |
> | 2 | *"I dreamt of ash falling like snow."* | +20 Sap now | All organisms grow +1 stage faster, but Fertility starts +10% |
> | 6 | *"I dreamt of a voice singing my name backwards."* | Reveal all Wave 7+ compositions | First Spore Thief wave drops 2 extra Organ Samples |
> | 10 | *"I dreamt I was afraid. Do you remember that?"* | Heartwood +15 Sap Level | **Enraged Soloist:** starts at 40% HP but rewrites an organ every 10% HP lost (4 rewrites vs. the standard 3), drops 5 Seeds |

GDD §10 dream interaction (line 544):

> the "Do you remember that?" dream (Appendix B) Option B doubles Soloist seed payout
> *and* raises Feral cap to 4 — the curse option for players who want the full rot economy.

GDD §15 (line 283): MVP includes "**3 scripted dreams**". GDD line 422: first dream
fires after Wave 2, "teaches by occurrence, not lecture". GDD line 183: dream choices
give run modifiers: boons, curses, or Codex lore. Standard Soloist: 300 HP, 3 organ
rewrites (100%/60%/20%), win = 60 Compost + 3 Seeds (Appendix B lines 443–447);
ARCHITECTURE line 195 pins dream B → 5 Seeds.

## Architecture constraints

- §2 layout: `Waves/... RunModifiers.cs`; `Scenes/... DreamModal.tscn`; `Grafting/... CodexLog.cs`.
- §3.1 phase matrix: "Dream choice (when scheduled) | Scouting ✗ | Combat ✗ | Tending ✓";
  wave end: "dream event fires if scheduled (Appendix B)". Tending = zero tick
  advancement; commands apply immediately in deterministic input order.
- §3 Waves: "`DreamEvent`: after-wave script → two-option modal; options apply
  `RunModifiers` (boons/curses: growth+, Fertility start+, composition reveal, extra
  samples, Sap Level+, Enraged Soloist params, Feral cap+). Modifiers are objects the
  sim queries — not hardcoded branches."
- §5: RunState includes "dream choices"; meta-save `user://saves/grove.json`.
- §9 data integrity: "dream effect ids exist in `RunModifiers`".
- §8 M3b: "dream framework + 3 dreams — Full Heartwood roster + dream script live".
- Determinism: same seed + same GameCommand sequence → identical state hash; no
  transcendentals in sim rules. No Godot API in Bloomfall.Sim.

## Consistency notes

None dream-specific in CONSISTENCY_AUDIT.md. Related: v1.3 changelog moved the
pressure-wave flag to wave 10 and aligned wave-12 handling — wave data already
reflects these (M3-002). "Dream 10 Option B rebalance" (v1.1) is the 40% HP / 5 Seeds
shape in Appendix B above.

## Knowledge

Filtered PROGRESS/knowledge/ by touchpoint systems (dreams, waves, RunState,
data loading, phase machine):

- `2026-12-m3-002-wave-director.md` (waves, economy, phase-machine): wave data has
  `"dream": true` on 2/6/10; `DreamEvents_OnlyAfterWaves2610` pins one
  `DreamEvent(AfterWave=n)` per trigger wave; modal/RunModifiers explicitly deferred
  to M3-005. Determinism pin: tick-4000 wave 7/SapLevel 62/wallet 375.
- `2026-12-m3-003-runstate-snapshot-restore.md` (sim/core, persistence):
  `CheckpointEnvelope` v1 captures all 17 RunState properties + Sim transient state +
  6 RNG positions; `Sim.DreamEvents` deliberately OUT of envelope (append-only
  transient) — dream *choices* must be serializable RunState. Schema mismatch throws.
- `2026-12-m3-001-phase-state-machine.md` (phase machine): TickClock float epsilon
  needs 1e-6 tolerance in tick pins; macOS has no `timeout` — use
  `cmd & pid=$!; sleep N; kill $pid` for Godot smoke runs.
- `2026-12-m0-001-data-driven-map-load.md` (data loading): loader convention —
  fail-fast `MapLoadException(FilePath, Field, RuleId)`, message
  `"{FilePath}: [{RuleId}] {Field} — {detail}"`; dream loader should follow.
- `2026-12-m3-004-enemy-roster-behaviors.md` (sim/waves, data/enemies): Spore Thief
  steal/flee/carry + drop rules (`ResolveDrops`, rack cap 6, overflow → compost) —
  Dream B Option B's "+2 extra Organ Samples" hooks into these drop rules at wave 8.

PROGRESS/shared/: `M3-002-wave-director-twelve-waves/`, `M3-003-runstate-snapshot-restore/`,
`M3-001-phase-state-machine/` dirs hold prior test evidence; M3-002 test-plan TC-04 is
the DreamEvent trigger pin to extend.

## Touchpoints

- `data/dreams/heartwood.json` — skeleton stub to populate (3 dreams × 2 options).
- `data/waves/heartwood.json` — read-only; dream flags on waves 2/6/10 already set.
- `src/Bloomfall.Sim/Waves/RunModifiers.cs` — new modifier state object.
- `src/Bloomfall.Sim/Waves/DreamEvent.cs` — existing record; consumed, not changed.
- `src/Bloomfall.Sim/Core/GameCommand.cs` — add `GameCommandChooseDream`.
- `src/Bloomfall.Sim/Core/Sim.cs` — pending-dream state, ChooseDream handler, DreamEvents consumption.
- `src/Bloomfall.Sim/Core/RunState.cs` — dream-choice state (serializable).
- `src/Bloomfall.Sim/Run.cs` — load dreams JSON (fail-fast loader convention).
- `src/Bloomfall.Sim/RunCheckpoint.cs` — dream state rides the envelope (additive).
- `src/Bloomfall.Game/Scenes/DreamModal.tscn` + `Boot.cs` — modal scene, build-verify.
- `tests/Bloomfall.Sim.Tests/DreamTests.cs` — new; extend ArchitectureTests data guard.

## Verification commands

- `dotnet build BLOOMFALL.sln`
- `dotnet test tests/Bloomfall.Sim.Tests`
- `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~Dream"`
- `dotnet test tests/Bloomfall.Sim.Tests --filter "FullyQualifiedName~WaveDirectorTests.DreamEvents_OnlyAfterWaves2610"` (regression)
- Godot smoke (build-verify AC 8): `cd src/Bloomfall.Game && dotnet run --project tools/SyncData` from repo root first, then `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (kill after a few seconds; macOS: `cmd & pid=$!; sleep 5; kill $pid`).