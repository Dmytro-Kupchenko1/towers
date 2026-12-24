---
story-key: M3-005-dream-framework-three-dreams
step: 1
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/story.md
subject-revision: 7d73de1 + 1004fc7f
produced-at: 2026-12-23 23:19
---

# Story Plan: M3-005-dream-framework-three-dreams

## Restated story

As a player, I want the three scripted Heartwood dreams (after waves 2, 6, and 10) to
fire with two options each — boons, curses, or Codex lore — applied as run modifiers,
so the run carries its dream texture. M3-002 already emits `DreamEvent(AfterWave = n)`
at waves 2/6/10; this story builds the dream content: the data script, the
`GameCommand.ChooseDream` command, `RunModifiers` application, Codex meta-save stub
recording, and a `DreamModal` Godot scene (build-verify only).

## Acceptance criteria

1. **Data populated:** `data/dreams/heartwood.json` contains exactly 3 dreams × 2
   options with the exact GDD Appendix B effects:
   - Dream A, after wave 2 — *"I dreamt of ash falling like snow."*
     Option A (boon): **+20 Sap now**; Option B (curse): **all organisms grow +1
     stage faster, but Fertility starts +10%**.
   - Dream B, after wave 6 — *"I dreamt of a voice singing my name backwards."*
     Option A (boon): **reveal all Wave 7+ compositions**; Option B (curse):
     **first Spore Thief wave drops 2 extra Organ Samples**.
   - Dream C, after wave 10 — *"I dreamt I was afraid. Do you remember that?"*
     Option A (boon): **Heartwood +15 Sap Level**; Option B (curse, "Enraged
     Soloist"): **starts at 40% HP, rewrites an organ every 10% HP lost (4 rewrites
     vs. the standard 3), drops 5 Seeds** — and per GDD §10 dream-interaction note,
     **raises the Feral cap 3→4**.
2. **Trigger consumption:** the `DreamEvent(AfterWave = n)` emitted by Sim for waves
   2/6/10 (M3-002) is consumed by a pending-dream state in `RunState`; exactly one
   dream becomes choosable per trigger wave, in order 2 → 6 → 10.
3. **Command:** `GameCommand.ChooseDream(dreamId, optionId)` exists in
   `Bloomfall.Sim/Core/GameCommand.cs` and is legal only during Tending while a
   dream is pending (ARCHITECTURE §3.1 phase action matrix: "Dream choice (when
   scheduled): Scouting ✗, Combat ✗, Tending ✓"); it rejects in Scouting/Combat,
   rejects unknown dream/option ids, and rejects a second choice for the same dream.
4. **Effects as RunModifiers:** choosing an option applies its exact effects via a
   new `Waves/RunModifiers.cs` (ARCHITECTURE §2 layout) — modifiers are state objects
   the sim queries, not hardcoded branches. Pinned values: `+20 Sap` immediate wallet
   mutation; `growth_stage_bonus = +1` and `fertility_start_shift = +10%`;
   `reveal_wave_7_plus = true`; `spore_thief_extra_samples = 2` (first Spore Thief
   wave = wave 8); `heartwood_sap_level_bonus = +15`; Soloist params
   `start_hp_fraction = 0.4`, `rewrite_every_10pct_hp` (4 rewrites vs standard 3),
   `soloist_seed_payout = 5`; `feral_cap = 4` (default 3).
5. **Feral cap visible:** after Dream C Option B, the run's feral cap modifier reads
   4 (default 3 without it). The Feral mutation system itself lands M5-001 — AC
   means the modifier is queryable/serializable and pinned by test, not that a Feral
   spawn respects it yet.
6. **Codex stub:** each dream choice records a Codex lore entry in a meta-save stub
   (minimal persistence stub per ARCHITECTURE §5 `user://saves/grove.json` concept);
   the entry survives a `RunState` snapshot/restore (dream choices are part of
   RunState per ARCHITECTURE §5).
7. **Determinism:** dream choice is deterministic given the player's command order —
   no RNG in dreams; same command sequence → identical state hash (extends the
   existing determinism contract).
8. **DreamModal scene:** `src/Bloomfall.Game/Scenes/DreamModal.tscn` exists (two-option
   impressionistic-text modal per ARCHITECTURE §10); build-verify only — `dotnet
   build BLOOMFALL.sln` passes and a headless Godot boot run succeeds.
9. **Tests:** in `tests/Bloomfall.Sim.Tests` (xunit, zero Godot): trigger→pending
   wiring for waves 2/6/10; every option applies its exact pinned effect; Dream C
   Option B feral cap = 4; data schema/referential validation (dream effect ids
   resolve against RunModifiers, per ARCHITECTURE §9 data-integrity row); phase
   gating of ChooseDream; checkpoint round-trip includes dream state.

## Scope

**In:**
- `data/dreams/heartwood.json` population (3 dreams × 2 options, exact Appendix B numbers).
- `src/Bloomfall.Sim/Waves/RunModifiers.cs` (new) + `GameCommandChooseDream` + Sim
  application + pending-dream state in `RunState`/`Sim`.
- Dream loader in `Run.cs` (data-driven, fail-fast like other loaders).
- Minimal Codex/meta-save stub recording dream lore entries.
- `src/Bloomfall.Game/Scenes/DreamModal.tscn` (+ thin Boot wiring, build-verify only).
- Tests in `tests/Bloomfall.Sim.Tests`.

**Out:**
- Real Codex UI / meta-Grove persistence (M4-003/M7); Feral mutation system itself
  (M5-001) consuming the cap; Soloist boss fight (M6-001) consuming Enraged params;
- Dream modal gameplay polish (animations, Tree voice shifts with Sap level);
- Other maps' dream scripts (Heartwood only); dream RNG streams (no RNG in dreams).

## Touchpoints

- `data/dreams/heartwood.json` — populate the skeleton stub.
- `src/Bloomfall.Sim/Waves/RunModifiers.cs` — new; modifier state object.
- `src/Bloomfall.Sim/Core/GameCommand.cs` — new `GameCommandChooseDream`.
- `src/Bloomfall.Sim/Core/Sim.cs` — consume `DreamEvents`, pending-dream state,
  `ChooseDream` handler + outcome enum; `RunState` gains dream-choice state.
- `src/Bloomfall.Sim/Run.cs` — load `data/dreams/heartwood.json` (fail-fast).
- `src/Bloomfall.Sim/RunCheckpoint.cs` — dream state rides the envelope (additive
  RunState property; M3-003 captures all RunState properties).
- `src/Bloomfall.Game/Scenes/DreamModal.tscn` + `Boot.cs` — modal scene, build-verify.
- `tests/Bloomfall.Sim.Tests/` — new dream tests + ArchitectureTests data guard.
- `data/waves/heartwood.json` — read-only (dream flags already set by M3-002).

## Dependencies & constraints

- **depends-on M3-002 (done):** wave data carries `"dream": true` on waves 2/6/10;
  `Sim.DreamEvents` emits `DreamEvent(AfterWave = n)` on dream-wave completion
  (pinned by `WaveDataTests.DreamTriggers_Waves2610`,
  `WaveDirectorTests.DreamEvents_OnlyAfterWaves2610`). M3-002 explicitly left modal +
  RunModifiers to this story.
- **M3-003 (done):** RunState snapshot/restore, versioned `CheckpointEnvelope`;
  `Sim.DreamEvents` is deliberately OUT of the v1 envelope (append-only transient) —
  dream *choices* must be serializable RunState, not event-log state.
- **M3-001 (done):** phase state machine — ChooseDream legality rides the Tending
  phase (ARCHITECTURE §3.1 matrix row "Dream choice (when scheduled)").
- **ARCHITECTURE §2:** `Waves/RunModifiers.cs`, `Scenes/DreamModal.tscn` locations.
- **ARCHITECTURE §3.1:** wave end fires dream event if scheduled; Tending = sim frozen,
  commands apply immediately in deterministic input order.
- **ARCHITECTURE §5:** RunState includes dream choices; meta-save `user://saves/grove.json`.
- **ARCHITECTURE §9:** data integrity — dream effect ids must exist in RunModifiers.
- **GDD Appendix B:** dream table (after-wave, text, option effects) — the numbers.
- **GDD §10 dream interaction:** Dream C Option B doubles Soloist seed payout AND
  raises Feral cap to 4.
- **Determinism:** no RNG in dreams; fixed 60 Hz tick; Bloomfall.Sim stays zero-Godot.

## Risks & open questions

1. **Pending-choice vs. Ready:** GDD doesn't say what happens if the player Readies
   without choosing. Pin (step 3): a pending dream blocks Ready until resolved —
   forces the choice ("teaches by occurrence"), no silent default. Alternative:
   auto-pick Option A. Flag for step 2.
2. **"Fertility starts +10%" mid-run:** Dream A fires after wave 2, so "starts" can't
   mean run-start Fertility (20%). Pin interpretation: the +10% shifts the run's
   Fertility baseline for all subsequent fertility computations; exact mechanics
   (baseline shift vs. immediate +10 points) decided in step 3 with a pinned test.
3. **Future-system consumption:** Feral cap (M5-001), Soloist Enraged params (M6-001),
   and Spore Thief extra samples (wave 8 drops, M3-004 drop rules) are stored as
   modifiers now; "visible to systems" = queryable + pinned, not full wiring. AC 5
   wording carries this.
4. **Checkpoint envelope growth:** adding dream state to RunState changes the M3-003
   envelope content/hash. Additive field is expected; step 3 must pin whether
   `schema_version` bumps (recommend: keep v1 only if M3-003's restore treats unknown
   fields tolerantly — verify `RunCheckpoint.cs` behavior first; else bump to v2).
5. **Wave 7+ reveal (Dream B Option A):** wave compositions are already loaded by
   M3-002; "reveal" is a flag consumed by the Scouting view. Sim-side test = flag set
   + data present; view consumption is manual QA (step 6b).
6. **Meta-save stub scope:** no meta-save exists in code yet. Keep the stub minimal
   (append dream lore entries to a JSON file under a test-injectable path); full
   grove.json is M7. Risk of scope creep — pin file shape in step 3.

## Suggested test strategy

- **Project:** `tests/Bloomfall.Sim.Tests` (xunit, net8.0, zero Godot).
- **New file** `DreamTests.cs` (or extend `WaveDirectorTests.cs` patterns):
  - Trigger wiring: driving waves 2/6/10 to completion yields exactly one pending
    dream each, in order; non-dream waves yield none.
  - Per-option effect pins: each of the 6 options applies its exact Appendix B values
    (wallet +20, growth +1, fertility +10%, reveal flag, +2 samples, SapLevel +15,
    Soloist 0.4/4-rewrites/5-seeds, feral cap 4 vs default 3).
  - Phase gating: ChooseDream rejected in Scouting/Combat; rejected twice for one
    dream; rejected for wrong dream/option ids.
  - Determinism: same command order → identical state hash; no RNG consumption by
    dreams (Rng positions unchanged).
  - Checkpoint: dream choices survive capture/restore (extends CheckpointTests style).
  - Data validation: `data/dreams/heartwood.json` schema + effect-id referential
    integrity (ARCHITECTURE §9 row).
- **ArchitectureTests:** Godot-free boundary for new Sim files; `data/` loader guard.
- **Godot smoke:** headless boot run after adding DreamModal.tscn (build-verify AC 8):
  `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .`
- **Manual QA (step 6b):** DreamModal renders two options with GDD text; choice
  reflects in HUD wallet/SapLevel.