# Worklog — M3a-002-hud-fertility-soil

## 2026-12-24 11:30 — intake (orchestrator)
- done: Fixed story.md frontmatter (stray leading `/` broke the `---` delimiter; state parsed as ''), added `lane: full`. Created pipeline.json (full lane, steps 1–7 incl 6a/6b, all pending). Set state `new`. Dependencies M3a-001 + M2-002 both `done`.
- position: intake complete, about to dispatch step 1.
- next: dispatch step 1 (`sdlc-planner`, skill `sdlc-plan-story`) → story-plan.md + brief.md.
- gotchas: story.md had a leading `/` before frontmatter; StoryBoard report now parses state correctly.
## 2026-12-24 11:38 — step 1 (sdlc-planner, sdlc-plan-story)
- done: story-plan.md + brief.md written. 10 ACs (economy+meter, wave/phase retained,
  preview vs heartwood.json, 7-slot belt+cooldowns, band→tint boundaries, rot decals,
  Victory/Defeat overlays, value-change caching, pure HudModel core, no regressions).
  Dependencies M3a-001/M2-002 verified `done`.
- key findings: (1) story's "RotTileView already exists" is FALSE — no such type in
  src/Bloomfall.Game/View/ (grep); rot decals are new view work (plan Risks Q2).
  (2) ARCH §4.3 full HUD list (sample rack, Feral chips, Tree Mood) not in story ACs —
  default: ship story's explicit list, M7-002 finishes rest (Risks Q1).
  (3) Starting fertility 0.2 lands in the ×1.25 band ([min,max) first-match-wins) —
  pinned in AC 1. (4) Victory test drive: use phase pin / hand-built sim, not a full
  12-wave run (Risks Q4).
- provenance note: dispatch gave subject-revision `b38f8b2 + 4cb4ab3c` and pipeline.json
  step 1 matches; current story.md hashes to f21c464f (HEAD version 09a8054b) — recorded
  the dispatch-time value verbatim per supply rule. Orchestrator may want to refresh
  pipeline.json step 1 subject-revision if story.md changes again.
- next: step 2 (evaluate story plan).
## 2026-12-24 11:46 — step 2 (sdlc-evaluate-story, gate)
- done: story-evaluation.md written. Verdict APPROVED — all six checklist items
  PASS (completeness, testability, GDD alignment, architecture alignment, scope,
  determinism). Provenance header uses step-2 dispatch values verbatim
  (`b38f8b2 + f21c464f + 876c68d8`); story-plan.md header's stale step-1 value
  (`4cb4ab3c`) noted as non-blocking drift.
- open-question rulings: Q1 endorse story-explicit scope (rack/feral chips/
  Tree Mood → M7-002); Q2 confirmed false — no RotTileView exists, rot decals
  are new view work; Q3 endorse Scouting+Tending preview pin (verified against
  PreviewNextWave semantics: Run ctor sets Wave=1, Scouting previews wave 1);
  Q4 endorse pure phase→overlay mapping + hand-built sim; Q5 endorse hues as
  tuning constants (GDD pins no colors); Q6 endorse ReloadCurrentScene back
  action (no menu scene exists yet).
- verified in source: data/fertility.json bands + starting values, tools.json
  order, heartwood.json waves 1/2/12 pins, Sim.cs Victory terminality (1156) +
  Defeat (1182), WavePreview record shape, RunState fields, HudLabels 4-tuple +
  caching pattern, PhaseStateMachineTests + HudLabelTests repo-root patterns,
  ARCHITECTURE §3.1/§4.1/§4.3/§9 + GDD §7.1/§15 quotes.
- next: step 3 (sdlc-plan-implementation → impl-plan.md).
- gotchas for step 5: keep HudLabels.Format 4-tuple signature intact (AC 2);
  mirror first-match-wins band resolution exactly (1.0 falls through to ×2.0);
  test all 9 boundary pins, not band middles.
## 2026-12-24 11:53 — step 3 (sdlc-planner, sdlc-plan-implementation)
- done: impl-plan.md written. 7 TDD cycles (≥4 → split step-5 orchestrator):
  (1) HudModel pure core — wallets/meter bands/wave-phase (AC 1,2,9);
  (2) wave preview formatting vs heartwood.json pins (AC 3);
  (3) tool belt model — data order/cooldowns/selection (AC 4);
  (4) soil tint mapping — 9 boundary pins + sim-multiplier agreement sweep (AC 5);
  (5) rot decals — pure projection + sim-driven aged-corpse-pile (AC 6);
  (6) Victory/Defeat overlay mapping — phase pin + SapLevel-drain Defeat (AC 7);
  (7) Godot wiring — Hud rebuild, SoilTintView, RotTileView, overlays +
  ReloadCurrentScene back action, HudSnapshot caching (AC 8,10; full verify
  block incl. SyncData + headless boot + --scripted-loop gate).
- grounded in source: HudLabels 4-tuple + Hud caching pattern (Ui/Hud.cs),
  HudLabelTests RepoRoot/AdvanceTicks/park-tick-309 patterns, Sim.PreviewNextWave
  (Sim.cs:486) + WavePreview/VentPreview records, FertilityMeter.GrowthMultiplier
  fallthrough (FertilityMeter.cs:25-34), RunState fields (SapLevel default 100,
  ToolCooldowns dict, RotTiles list, Phase settable), Sim step-6 Defeat
  (SapLevel<=0, Sim.cs:1182) + Victory terminality (Sim.cs:1156), ToolDef record
  (no Name — belt display names come from data/tools.json), CorpseDecaySystem
  rot conversion (CorpseDecaySystem.cs:72-88), PhaseStateMachineTests.MakeRun
  Combat-pin pattern, heartwood.json wave 1/2/4/12 pins, InputMapper.SelectedToolId.
- provenance: header uses dispatch values verbatim (b38f8b2 + f21c464f +
  876c68d8 + 7f125d80). Drift note: story.md now hashes 38a1e3f3 (orchestrator's
  `state: in progress` transition landed after step-2 dispatch) — non-blocking,
  same pattern as steps 1–2.
- next: step 4 (sdlc-evaluator, skill sdlc-evaluate-plan).
## 2026-12-24 12:00 — step 4 (sdlc-evaluate-plan, gate)
- done: impl-plan-evaluation.md written. Verdict APPROVED — all six checklist
  items PASS (coverage, TDD ordering, realism, boundaries, determinism, size).
  Provenance header uses dispatch values verbatim (`b38f8b2 + 5a76719a`).
- verified in source: HudLabels 4-tuple + cached pattern + tick int cast
  (Hud.cs:17-19/35-38/68), FertilityMeter.GrowthMultiplier first-match-wins +
  last-band fallthrough (Economy/FertilityMeter.cs:25-34 — plan cites without
  folder, cosmetic), RunState Phase:14/SapLevel:68/RotTiles:102/ToolCooldowns:122,
  Sim PreviewNextWave:486 + FertilityBands:228 + Tools:212 + Victory:1156 +
  Defeat:1182 + Combat-gated cooldown tick:1227, CorpseDecaySystem rot pass
  :69-89, WaveScript.TryGetActive = plain dict lookup (Tending wave-2 preview
  composition valid pre-arm) + SpawnQueue.PendingEntries pure peek, ToolDef has
  no Name (Tool.cs:12 — belt names must come from tools.json), InputMapper.cs:45
  SelectedToolId + SelectToolSlot, TickClock.Dt, Run ctor + Wave=1 (Run.cs:226)
  + starting fertility (Run.cs:268), HudLabelTests 5 facts + RepoRoot/
  AdvanceTicks/park-309, PhaseStateMachineTests.MakeRun:36, data pins
  (fertility.json bands/rot_threshold 90/starting 120+0.2, tools.json order,
  heartwood.json waves 1/2/4(pressure,45)/12(no reward)), RotTileView absent
  from View/ (rot decals = new work, Q2), Boot.cs wiring points (Refresh:188,
  ShowHint/ClearHint, DreamModal:105-111, scripted-loop log:222).
- cycle-7 AC 1–7 projection + AC 8/10 verify block confirmed; 7 cycles
  naturally scoped → split step-5 orchestrator correct.
- non-blocking notes for step 5: Boot BeginWave in _Ready → Scouting preview
  panel only visible in pure tests + post-wave-1 Tending (matches Q3);
  Cycle 5 pile aging works (CombatStep ages before CorpseDecaySystem step);
  Cycle 6 Defeat drive sound; FertilityMeter path citation cosmetic.
- next: step 5 (sdlc-implement, split orchestrator — 7 cycles).

## 2026-12-24 — step 5 (sdlc-implement, split orchestrator — 7 cycles)
- done: Branch verified `sdlc/M3a-002-hud-fertility-soil` @ b38f8b2. Read brief/impl-plan/
  impl-plan-evaluation (APPROVED)/story-evaluation (APPROVED)/worklog. No cycles completed
  yet — starting cycle 1. Provenance (computed once, dispatched to every cycle):
  subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`,
  subject-revision `b38f8b2 + 5a76719a` (HEAD b38f8b2 + impl-plan sha256-first-8 5a76719a).
- next: cycle 1 RED (sdlc-test-implementer) → cycle 1 GREEN (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 1 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 1 red (compile-red, tests/Bloomfall.Game.Tests/HudModelTests.cs) — 4 facts (Wallets_InitialRunPin, MeterBand_InitialFertility, MeterBand_Fallthrough_1_0, WavePhase_Passthrough); `dotnet build BLOOMFALL.sln` fails with CS0103 "The name 'HudModel' does not exist" ×7, all errors confined to the new file (expected RED kind: missing type).
- API shape pinned for GREEN: new `src/Bloomfall.Game/Ui/HudModel.cs` (static, zero Godot types) — `Wallets(RunState)` → (Sap, Compost, SapLevel) strings asserting "Sap: 120" / "Compost: 0" / "Sap Level: 100" (distinct labels, M1-001 rule); `MeterBand(double, IReadOnlyList<FertilityBand>)` → (bandIndex, multiplier), [min, max) first-match-wins with last-band fallthrough at 1.0 (mirrors FertilityMeter.GrowthMultiplier); `WaveLabel(RunState)` / `PhaseLabel(RunState)` → honest "Wave: N" / "Phase: P" passthrough. `HudLabels.Format` 4-tuple untouched.
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: CS0103 ×7); `dotnet test tests/Bloomfall.Game.Tests --filter HudModelTests` (compile-red, same CS0103); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by HudModelTests.cs compile error — no other Game.Tests errors).
- next: cycle 1 green (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 1 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 1 green — new `src/Bloomfall.Game/Ui/HudModel.cs` (static pure class, zero Godot types, alongside Ui/Hud.cs): `Wallets(RunState)` → ("Sap: 120", "Compost: 0", "Sap Level: 100") distinct labels per M1-001; `MeterBand(double, IReadOnlyList<FertilityBand>)` → (bandIndex, multiplier), [min, max) first-match-wins with last-band fallthrough (mirrors FertilityMeter.GrowthMultiplier, FertilityMeter.cs:25-34; empty bands → (-1, 1.0)); `WaveLabel`/`PhaseLabel` honest "Wave: N" / "Phase: P" passthrough. HudLabels.Format 4-tuple untouched; no data changes (data/fertility.json read-only).
- verify: `dotnet build BLOOMFALL.sln` green (0 warn/0 err); `dotnet test tests/Bloomfall.Game.Tests --filter HudModelTests` → 4 passed / 0 failed (GREEN, all 4 facts); full `dotnet test tests/Bloomfall.Game.Tests` → 60 passed / 0 failed; `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed.
- gotchas: Bloomfall.Game.csproj has no ImplicitUsings — `using System.Collections.Generic;` needed explicitly for `IReadOnlyList` (first build failed CS0246 until added).
- next: cycle 2 (RED → GREEN: wave preview formatting vs heartwood.json pins, AC 3).
- done: cycle 1 green (split) — orchestrator verified: HudModelTests 4/4, Game.Tests 60/60, Sim.Tests 284/284, src/Bloomfall.Game/Ui/HudModel.cs new, HudLabels.Format untouched.
- next: cycle 2 (wave preview formatting, AC 3).

## 2026-12-24 — step 5 cycle 2 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 2 red (compile-red, tests/Bloomfall.Game.Tests/WavePreviewHudTests.cs) — 4 facts (Preview_Scouting_Wave1, Preview_Tending_Wave2, Preview_PressureFlag_Formats, Preview_HiddenInCombat); `dotnet build BLOOMFALL.sln` fails with CS0117 "'HudModel' does not contain a definition for 'PreviewFor'" ×8, all confined to the new file (expected RED kind: missing member — CS0117 not CS0103/CS1061 because HudModel exists from cycle 1 but lacks the preview API).
- API shape pinned for GREEN: add to `src/Bloomfall.Game/Ui/HudModel.cs` — `public static string? PreviewFor(RunPhase phase, WavePreview preview)`: null for Combat/Victory/Defeat (Q3 ruling: Combat hides, safer default); non-null multi-line string for Scouting/Tending. Format pinned by the tests: line 1 `Wave: {WaveNumber}` + ` (PRESSURE)` suffix when `preview.Pressure`; line 2 `Sap: +{SapReward}`; one line per vent `{VentId}: {count1} {enemy1}, {count2} {enemy2}, ...` (composition entries joined ", "). Input types: `Bloomfall.Sim.Waves.WavePreview(int WaveNumber, int SapReward, bool Pressure, IReadOnlyList<VentPreview> Vents)` / `VentPreview(string VentId, IReadOnlyList<(string EnemyId, int Count)> Composition)` (already exist, sim read-only).
- Test pins (golden reads via RepoRoot walk, data/waves/heartwood.json read-only): wave 1 = Scouting preview (Sim.cs:488 `next = Tending ? Wave+1 : Wave`; Run ctor Wave=1), reward 30, vent_north 6 cinderling; wave 2 = Tending preview at the tick-309 park (HudLabelTests pattern; State.Wave still 1, wave-2 queues fully pending pre-arm), reward 35, vent_north 8 + vent_east 2 cinderling, vent order = queue/group order; wave 4 hand-built `WavePreview(4, 45, true, vent_east 8 cinderling + 3 corruptor)` matches data pin (pressure: true, sap_reward 45).
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: CS0117 ×8); `dotnet test tests/Bloomfall.Game.Tests --filter WavePreviewHudTests` (compile-red, same CS0117); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by WavePreviewHudTests.cs compile error — no other Game.Tests errors).
- next: cycle 2 green (sdlc-code-implementer).

## 2026-12-24 12:24 — step 5 cycle 2 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 2 green — `src/Bloomfall.Game/Ui/HudModel.cs` extended (only file changed): added `using Bloomfall.Sim.Waves;` + `public static string? PreviewFor(RunPhase phase, WavePreview preview)` — null for Combat/Victory/Defeat (Q3), non-null multi-line for Scouting/Tending: line 1 `Wave: {N}` + ` (PRESSURE)` suffix when `preview.Pressure`, line 2 `Sap: +{SapReward}`, one line per vent `{VentId}: {count} {enemy}, ...` (composition joined ", ", lines joined "\n"). Read-only projection over WavePreview/VentPreview (sim untouched, data/waves/heartwood.json read-only — no SyncData needed); HudModel stays static pure zero-Godot-types; HudLabels.Format 4-tuple intact; no RNG/transcendentals.
- verify: `dotnet build BLOOMFALL.sln` green (0 warn / 0 err); `dotnet test tests/Bloomfall.Game.Tests --filter WavePreviewHudTests` → 4 passed / 0 failed (GREEN: Preview_Scouting_Wave1, Preview_Tending_Wave2, Preview_PressureFlag_Formats, Preview_HiddenInCombat); full `dotnet test tests/Bloomfall.Game.Tests` → 64 passed / 0 failed; `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed.
- next: cycle 3 (RED → GREEN: tool belt model — data order/cooldowns/selection, AC 4).
- done: cycle 2 green (split) — orchestrator verified: WavePreviewHudTests 4/4, Game.Tests 64/64, Sim.Tests 284/284; PreviewFor added to HudModel.cs.
- next: cycle 3 (tool belt model, AC 4).

## 2026-12-24 — step 5 cycle 3 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 3 red (compile-red, tests/Bloomfall.Game.Tests/ToolBeltHudTests.cs) — 4 facts (Belt_Order_MatchesData, Belt_Cooldowns_FromState, Belt_Cooldowns_FrozenInTending, Belt_Selection_Highlight); `dotnet build BLOOMFALL.sln` fails with CS0117 "'HudModel' does not contain a definition for 'Belt'" ×6, all errors confined to the new file (expected RED kind: missing member — CS0117 not CS0103/CS1061 because HudModel exists from cycles 1–2 but lacks the belt API).
- API shape pinned for GREEN: extend `src/Bloomfall.Game/Ui/HudModel.cs` (static pure class, zero Godot types) — nested `public sealed record BeltSlot(string ToolId, string Name, double CooldownSeconds, bool Selected)` + `public static IReadOnlyList<BeltSlot> Belt(IReadOnlyList<string> toolOrder, IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, double> cooldowns, string? selectedToolId)`: one slot per toolOrder entry (i-th slot = toolOrder[i], data/tools.json array order); `Name = names[id]` (display names from the JSON's `name` field — ToolDef has no Name); `CooldownSeconds = cooldowns.TryGetValue(id, out v) ? v : 0` (0/missing → ready); `Selected = selectedToolId != null && id == selectedToolId` (null → no highlight). Belt_Cooldowns_FrozenInTending spends a real sickle cooldown in Combat (BeginWave → UseTool, tools.json base 10s / maren attunement ×0.7 → 7s), drives wave 1 to the tick-309 park (309 × 1/60 ≈ 5.15s combat ticking → still nonzero at park), then asserts unchanged across 120 parked Tending ticks (Sim.cs:1227 strict Combat gate, M2-002) and that the belt displays the frozen value.
- Test pins (golden reads via RepoRoot walk, data/tools.json + data/frames.json read-only): belt order sickle, prune_shears, graft_knife, lantern, wheelbarrow, rain_calling, seed_cache; names Sickle, Prune Shears, Graft Knife, Lantern, Wheelbarrow, Rain Calling, Seed Cache; fresh run ToolCooldowns has all 7 tools at 0 (Run.cs:302); InputMapper built with tools.json order + frames.json order + empty root nodes + feedAmountPerStage 10 (InputMapperTests pattern); SelectedToolId null by default (M1-004), SelectToolSlot(1) → sickle.
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: CS0117 ×6); `dotnet test tests/Bloomfall.Game.Tests --filter ToolBeltHudTests` (compile-red, same CS0117); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by ToolBeltHudTests.cs compile error — no other Game.Tests errors).
- next: cycle 3 green (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 3 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 3 green — `src/Bloomfall.Game/Ui/HudModel.cs` extended (only file changed): added nested `public sealed record BeltSlot(string ToolId, string Name, double CooldownSeconds, bool Selected)` + `public static IReadOnlyList<BeltSlot> Belt(IReadOnlyList<string> toolOrder, IReadOnlyDictionary<string, string> names, IReadOnlyDictionary<string, double> cooldowns, string? selectedToolId)` — one slot per toolOrder entry (data/tools.json array order); `Name = names[id]` (JSON `name` field, ToolDef has no Name); `CooldownSeconds = cooldowns.TryGetValue(id, out v) ? v : 0` (0/missing → ready); `Selected = selectedToolId != null && id == selectedToolId` (null → no highlight, M1-004). Read-only projection over RunState.ToolCooldowns; sim untouched, data/tools.json read-only (no SyncData needed); HudModel stays static pure zero-Godot-types; HudLabels.Format 4-tuple intact; no RNG/transcendentals.
- verify: `dotnet build BLOOMFALL.sln` green (0 warn / 0 err); `dotnet test tests/Bloomfall.Game.Tests --filter ToolBeltHudTests` → 4 passed / 0 failed (GREEN: Belt_Order_MatchesData, Belt_Cooldowns_FromState, Belt_Cooldowns_FrozenInTending, Belt_Selection_Highlight); full `dotnet test tests/Bloomfall.Game.Tests` → 68 passed / 0 failed; `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed.
- next: cycle 4 (RED → GREEN: next impl-plan cycle — orchestrator dispatch).
- done: cycle 3 green (split) — orchestrator verified: ToolBeltHudTests 4/4, Game.Tests 68/68, Sim.Tests 284/284; BeltSlot+Belt added to HudModel.cs.
- next: cycle 4 (soil tint mapping, AC 5).

## 2026-12-24 — step 5 cycle 4 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 4 red (compile-red, tests/Bloomfall.Game.Tests/SoilTintTests.cs) — 3 facts (BoundaryPins_AllNine, Tint_MatchesSimMultiplier, Tint_Hues_DistinctPerBand); `dotnet build BLOOMFALL.sln` fails with CS0117 "'HudModel' does not contain a definition for 'SoilTintFor'" ×4 + CS0426 "The type name 'SoilTint' does not exist in the type 'HudModel'" ×3, all errors confined to the new file (expected RED kind: missing member/type — CS0117/CS0426 not CS0103 because HudModel exists from cycles 1–3 but lacks the tint API).
- API shape pinned for GREEN: extend `src/Bloomfall.Game/Ui/HudModel.cs` (static pure class, zero Godot types) — nested `public sealed record SoilTint(int BandIndex, double Multiplier, string Hue)` + `public static SoilTint SoilTintFor(double value, IReadOnlyList<FertilityBand> bands)`. BandIndex/Multiplier mirror `MeterBand` (FertilityMeter.GrowthMultiplier first-match-wins over [min, max), last-band fallthrough at 1.0, FertilityMeter.cs:25-34); Hue = view-layer named tuning constant per band (Q5: GDD pins no colors — identity/stability only, no numeric pin; 5 distinct hues for 5 bands, same band → same hue across calls). No data changes.
- Test pins (bands via run.Sim.FertilityBands from data/fertility.json, never hardcoded): BoundaryPins_AllNine = 10 pin values 0.0/0.19→×1.0, 0.2/0.39→×1.25, 0.4/0.59→×1.5, 0.6/0.79→×2.0, 0.8/1.0→×2.0 (1.0 = last-band fallthrough); Tint_MatchesSimMultiplier = integer sweep i/20.0 for i 0..20 (0.0, 0.05, …, 1.0 — no float drift) vs `new FertilityMeter { Value = v }.GrowthMultiplier(bands)` exact equality; Tint_Hues_DistinctPerBand = band interiors (Min+Max)/2, BandIndex == i, non-empty hue, stable across repeated calls, `hues.Distinct().Count() == 5`.
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: CS0117 ×4 + CS0426 ×3); `dotnet test tests/Bloomfall.Game.Tests --filter SoilTintTests` (compile-red, same errors); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by SoilTintTests.cs compile errors — no other Game.Tests errors).
- next: cycle 4 green (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 4 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 4 green — `src/Bloomfall.Game/Ui/HudModel.cs` extended (only file changed): added nested `public sealed record SoilTint(int BandIndex, double Multiplier, string Hue)` + `public static SoilTint SoilTintFor(double value, IReadOnlyList<FertilityBand> bands)` — BandIndex/Multiplier delegate to `MeterBand` (first-match-wins over [min, max), last-band fallthrough — identical to FertilityMeter.GrowthMultiplier, so HUD tint and sim multiplier can never disagree); Hue = view-layer named tuning constants (`SoilHues` array, 5 distinct: "#b0a18c" sandy → "#8b5a2b" → "#5c4a1e" → "#3e6b1f" → "#1e7a3c" lush; Q5 ruling — GDD pins no colors, identity/stability only). Empty bands → (-1, 1.0, fallback hue), matching MeterBand's existing convention. Bands from data/fertility.json, never hardcoded; HudModel stays static pure zero-Godot-types; HudLabels.Format 4-tuple intact; no RNG/transcendentals; no data changes (data/fertility.json read-only — no SyncData needed).
- verify: `dotnet build BLOOMFALL.sln` green (0 warn / 0 err); `dotnet test tests/Bloomfall.Game.Tests --filter SoilTintTests` → 3 passed / 0 failed (GREEN: BoundaryPins_AllNine, Tint_MatchesSimMultiplier, Tint_Hues_DistinctPerBand); full `dotnet test tests/Bloomfall.Game.Tests` → 71 passed / 0 failed; `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed.
- next: cycle 5 (RED → GREEN: rot decals — pure projection + sim-driven aged-corpse-pile, AC 6 — orchestrator dispatch).
- done: cycle 4 green (split) — orchestrator verified: SoilTintTests 3/3, Game.Tests 71/71, Sim.Tests 284/284; SoilTint+SoilTintFor added to HudModel.cs.
- next: cycle 5 (rot decals, AC 6).

## 2026-12-24 — step 5 cycle 5 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 5 red (compile-red, tests/Bloomfall.Game.Tests/RotDecalTests.cs) — 2 facts (Projection_OneDecalPerTile, RotDecals_SimDriven_AgedCorpsePile); `dotnet build BLOOMFALL.sln` fails with CS0103 "The name 'RotDecalLayout' does not exist in the current context" ×2 (lines 42/86), all errors confined to the new file (expected RED kind: missing type — CS0103 not CS0246 because the `using Bloomfall.Game.View;` namespace resolves but the type is new work).
- API shape pinned for GREEN: new `src/Bloomfall.Game/View/RotDecalLayout.cs` — `public static class RotDecalLayout` with `public static IReadOnlyList<Vec2i> Projection(IReadOnlyList<RotTile> rotTiles)`: one entry per distinct `RotTile.Tile`, deduped (first-occurrence order), zero Godot types. Bloomfall.Game.csproj has NO ImplicitUsings — needs explicit `using System.Collections.Generic;` + `using Bloomfall.Sim.Core;` + `using Bloomfall.Sim.Entities;` (cycle-1 gotcha repeats). Cycle 7 adds `src/Bloomfall.Game/View/RotTileView.cs` (Node2D thin drawer, build-verified only, NOT instantiated in tests — M0-003); story's "RotTileView already exists" is FALSE (Q2) — new work.
- Test pins: Projection_OneDecalPerTile = pure `RunState.RotTiles` {(3,4),(9,2)} → exactly 2 decals, Contains both tiles (one per tile, deduped). RotDecals_SimDriven_AgedCorpsePile = PhaseStateMachineTests.MakeRun pattern (`new Run(seed: 1234, GoldenDataDir)`, Phase=Combat, Wave=1, `SapTricklePerSecond = 0`); threshold read from data-loaded `run.Sim.CorpsePile.RotThresholdSeconds`, pinned 90 (data/fertility.json `corpse_pile.rot_threshold_seconds`, never hardcoded); pile `{ Tile = (11,8), Members = 1, AgeSeconds = 90 − TickClock.Dt }`; one `run.Sim.Advance(TickClock.Dt)` tick → CombatStep ages piles (+Dt) BEFORE CorpseDecaySystem.Step (Sim.cs step order) → pile crosses 90 s same tick (float-exact: (90 − float(1/60)) + float(1/60) == 90.0 in double, verified) → conversion: CorpsePiles empty, `Assert.Single` RotTile at (11,8), decal projection Contains (11,8). Fresh→Decaying grant (+8 Compost/+0.04 Fertility) fires harmlessly (evaluation note 3); fertility 0.2+0.04=0.24 < 0.6 `rot_bloom_threshold` → bloom pass does NOT fire, the aging path is the sole driver.
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: CS0103 ×2); `dotnet test tests/Bloomfall.Game.Tests --filter RotDecalTests` (compile-red, same CS0103 ×2); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by RotDecalTests.cs compile errors — no other Game.Tests errors).
- next: cycle 5 green (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 5 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 5 green — two new files (tests untouched): `src/Bloomfall.Game/View/RotDecalLayout.cs` — `public static class RotDecalLayout` with `public static IReadOnlyList<Vec2i> Projection(IReadOnlyList<RotTile> rotTiles)`: one entry per distinct `RotTile.Tile`, deduped via HashSet first-occurrence order, zero Godot types (explicit usings: System.Collections.Generic, Bloomfall.Sim.Core, Bloomfall.Sim.Entities — no ImplicitUsings); `src/Bloomfall.Game/View/RotTileView.cs` — `public partial class RotTileView : Node2D` thin drawer (GridRenderer pattern): `Setup(Run)` + `Refresh()` → QueueRedraw, `_Draw` projects `run.Sim.State.RotTiles` via RotDecalLayout and draws one 64 px tinted quad + subtle outline per decal tile (ViewMath.TileSizePx; placeholder rot tint, production sprites M7-002). Not instantiated in tests (M0-003) — build-verified only; Boot wiring is Cycle 7. Story's "RotTileView already exists" FALSE (Q2) — new work as planned. No data changes (no SyncData needed); HudModel untouched; sim untouched (read-only projection); no RNG/transcendentals.
- verify: `dotnet build BLOOMFALL.sln` green (0 warn / 0 err); `dotnet test tests/Bloomfall.Game.Tests --filter RotDecalTests` → 2 passed / 0 failed (GREEN: Projection_OneDecalPerTile, RotDecals_SimDriven_AgedCorpsePile); full `dotnet test tests/Bloomfall.Game.Tests` → 73 passed / 0 failed; `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed.
- next: cycle 6 (RED → GREEN: Victory/Defeat overlay mapping — phase pin + SapLevel-drain Defeat, AC 7 — orchestrator dispatch).
- done: cycle 5 green (split) — orchestrator verified: RotDecalTests 2/2, Game.Tests 73/73, Sim.Tests 284/284; new View/RotDecalLayout.cs + View/RotTileView.cs.
- next: cycle 6 (Victory/Defeat overlay mapping, AC 7).

## 2026-12-24 — step 5 cycle 6 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 6 red (compile-red, tests/Bloomfall.Game.Tests/OverlayHudTests.cs) — 4 facts (Overlay_PhaseMapping, Overlay_Defeat_DrainsSapLevel, Overlay_Victory_PhasePin, Overlay_Wave12_NoReward_Pin); `dotnet build BLOOMFALL.sln` fails with CS0117 "'HudModel' does not contain a definition for 'OverlayFor'/'OverlayKind'" ×16 + CS0426 "The type name 'Overlay' does not exist in the type 'HudModel'" ×2, all 18 errors confined to the new file (expected RED kind: missing member/type — CS0117/CS0426 not CS0103 because HudModel exists from cycles 1–5 but lacks the overlay API).
- API shape pinned for GREEN: extend `src/Bloomfall.Game/Ui/HudModel.cs` (static pure class, zero Godot types) — nested `public enum OverlayKind { None, Victory, Defeat }` + nested `public sealed record Overlay(OverlayKind Kind, string Title, string Body)` + `public static Overlay OverlayFor(RunPhase phase)`: Scouting/Combat/Tending → `OverlayKind.None` (Title/Body still non-empty strings — tests assert `!IsNullOrWhiteSpace` for Victory/Defeat panels only, but None-kind strings unconstrained); Victory → `OverlayKind.Victory`; Defeat → `OverlayKind.Defeat`. Pure enum mapping + title/body constants; no RNG, no transcendentals. Godot overlay panels + ReloadCurrentScene back action (Q6) are Cycle 7 wiring — not this cycle.
- Test pins: Overlay_PhaseMapping = all five phases' Kind mapping (Scouting/Combat/Tending → None, Victory → Victory, Defeat → Defeat) + non-empty Title/Body on the two terminal overlays. Overlay_Defeat_DrainsSapLevel = PhaseStateMachineTests.MakeRun pattern (`new Run(seed: 1234, GoldenDataDir)`, Phase=Combat, Wave=1, `SapTricklePerSecond = 0`), set `State.SapLevel = 0`, sanity Phase==Combat pre-tick, one `run.Sim.Advance(TickClock.Dt)` tick → Sim step 6 (Sim.cs:1182-1183, `SapLevel <= 0 → Defeat`, verified in source) flips Phase to Defeat (fires regardless of wave-1 completion state — step 6 sits after the completion step, evaluation note 4) → overlay maps Defeat. Overlay_Victory_PhasePin = Q4 hand-built pin: fresh run default Scouting (RunState.cs:14), set `State.Phase = RunPhase.Victory` (settable) → overlay Victory (wave-12 terminality already sim-tested: Sim.cs:1156-1158, M3-002 AC 6 — no full 12-wave run). Overlay_Wave12_NoReward_Pin = golden read via RepoRoot walk (data/waves/heartwood.json read-only): exactly 12 waves (terminality — wave 12 is last, `HasWave(13)` false), wave 12 has NO `sap_reward` key (Victory, not Tending park; GrantWaveReward safe no-op per Sim.cs:1151-1155), contrast: waves 1–11 all carry sap_reward (verified: rewards 30/35/40/45/50/55/60/65/70/80/90).
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: 18 errors — CS0117 ×16 + CS0426 ×2, all in OverlayHudTests.cs); `dotnet test tests/Bloomfall.Game.Tests --filter OverlayHudTests` (compile-red, same errors); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by OverlayHudTests.cs compile errors — no other Game.Tests errors).
- next: cycle 6 green (sdlc-code-implementer).

## 2026-12-24 — step 5 cycle 6 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 6 green — `src/Bloomfall.Game/Ui/HudModel.cs` extended (only file changed): added nested `public enum OverlayKind { None, Victory, Defeat }` + nested `public sealed record Overlay(OverlayKind Kind, string Title, string Body)` + `public static Overlay OverlayFor(RunPhase phase)` — pure switch mapping: Scouting/Combat/Tending → None (empty Title/Body), Victory → `("Victory — the Heartwood blooms", "All 12 waves held and the Heartwood stands. Replay the run, or head back to scouting for a fresh attempt.")`, Defeat → `("Defeat — the Heartwood withered", "Sap level drained to zero and the Heartwood failed. Try a new run with a different tool and graft strategy.")` (terminal overlays non-empty per test pin). Sim untouched (read-only projection over RunState.Phase; wave-12 terminality Sim.cs:1156-1158 + SapLevel≤0 Defeat Sim.cs:1182-1183 already sim-tested); HudModel stays static pure zero-Godot-types; HudLabels.Format 4-tuple intact; no RNG/transcendentals; no data changes (data/waves/heartwood.json read-only — no SyncData needed). Godot overlay panels + ReloadCurrentScene back action (Q6) deferred to cycle 7 as planned.
- verify: `dotnet build BLOOMFALL.sln` green (0 warn / 0 err); `dotnet test tests/Bloomfall.Game.Tests --filter OverlayHudTests` → 4 passed / 0 failed (GREEN: Overlay_PhaseMapping, Overlay_Defeat_DrainsSapLevel, Overlay_Victory_PhasePin, Overlay_Wave12_NoReward_Pin); full `dotnet test tests/Bloomfall.Game.Tests` → 77 passed / 0 failed; `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed.
- next: cycle 7 (RED → GREEN: Godot wiring — Hud rebuild, SoilTintView, RotTileView, overlays + ReloadCurrentScene back action, HudSnapshot caching, AC 8/10 + full verify block — orchestrator dispatch).
- done: cycle 6 green (split) — orchestrator verified: OverlayHudTests 4/4, Game.Tests 77/77, Sim.Tests 284/284; OverlayKind/Overlay/OverlayFor added to HudModel.cs.
- next: cycle 7 (Godot wiring + HudSnapshot caching + full AC-10 verify block).

## 2026-12-24 — step 5 cycle 7 RED (sdlc-test-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 7 red (compile-red, tests/Bloomfall.Game.Tests/HudSnapshotTests.cs) — 2 facts (Snapshot_Identical_NoUpdate, Snapshot_ValueChange_Updates); `dotnet build BLOOMFALL.sln` fails with CS0426 "The type name 'HudSnapshot' does not exist in the type 'HudModel'" ×1 (line 58 — the unresolved return type of BaseSnapshot() suppresses the cascade), all errors confined to the new file (expected RED kind: missing nested type — CS0426, same pattern as cycle 6's HudModel.Overlay).
- API shape pinned for GREEN: extend `src/Bloomfall.Game/Ui/HudModel.cs` — nested `public sealed record HudSnapshot(int Sap, int Compost, int SapLevel, double FertilityValue, int FertilityBand, int Wave, long Tick, RunPhase Phase, string? Preview, IReadOnlyList<BeltSlot> Belt, IReadOnlyList<Vec2i> RotTiles, OverlayKind Overlay)` + `public static bool NeedsUpdate(HudSnapshot prev, HudSnapshot cur)`. Field types: Sap/Compost = wallet amounts (int, RunState.Sap.Amount / Compost.Amount), SapLevel int, FertilityValue double + FertilityBand int (both stored — band marker display), Wave int, Tick long (Sim.Tick is long; Hud labels cast to int — convention kept), Phase RunPhase, Preview string? (PreviewFor output; null in Combat/Victory/Defeat), Belt = IReadOnlyList<BeltSlot> (cycle-3 record; cooldown + selection are displayed fields), RotTiles = IReadOnlyList<Vec2i> — Vec2i is a pure readonly record struct (value equality); RotTile is a class WITHOUT value equality, so the snapshot stores tiles projected from State.RotTiles (RotDecalLayout.Projection or tile extraction), not RotTile instances. NeedsUpdate: explicit field comparison — belt compared count + element-wise BeltSlot record equality, rot tiles count + element-wise Vec2i equality, preview null-safe; do NOT rely on record Equals (list members would be reference-equal — the test pins two independently-built identical snapshots with distinct belt/rot list instances → false).
- Test pins: BaseSnapshot = fresh-run values — Sap 120 / Compost 0 / SapLevel 100 (wallet pins M1-001), FertilityValue 0.2 → FertilityBand 1 (cycle-1 pin: [0.2, 0.4) ×1.25 band), Wave 1 / Tick 0 / Phase Scouting (fresh run), Preview "Wave: 1\nSap: +30\nvent_north: 6 cinderling" (cycle-2 wave-1 pin), belt = 7 slots in data/tools.json order with JSON names, all cooldown 0 / unselected (cycle-3 pins: Run.cs:302, M1-004), RotTiles empty (fresh run), Overlay None. Snapshot_Identical_NoUpdate: two independently-built snapshots (distinct belt/rot list instances) → NeedsUpdate false + same-instance false. Snapshot_ValueChange_Updates: single-field `with` mutations across all displayed fields → true (Sap/Compost/SapLevel; FertilityValue/FertilityBand; Wave/Tick/Phase; Preview null + text change; belt cooldown 7.0 + selection highlight; rot add/move/remove; overlay Victory/Defeat).
- verify commands run: `dotnet build BLOOMFALL.sln` (RED: CS0426 ×1, HudSnapshotTests.cs:58); `dotnet test tests/Bloomfall.Game.Tests --filter HudSnapshotTests` (compile-red, same CS0426 — test project cannot build); `dotnet test tests/Bloomfall.Sim.Tests` (green: 284 passed / 0 failed); `dotnet test tests/Bloomfall.Game.Tests` (full suite blocked only by HudSnapshotTests.cs CS0426 — full-project build reported exactly 1 error, in the new file; no other Game.Tests errors).
- next: cycle 7 green (sdlc-code-implementer) — large cycle: HudSnapshot + NeedsUpdate + `Ui/Hud.cs` rebuild (CanvasLayer; wallet labels; giant fertility meter with band markers from run.Sim.FertilityBands — never hardcoded; wave + phase labels keeping HudLabels.Format 4-tuple intact; preview panel Scouting/Tending only; 7-slot belt with cooldown + selection highlight; Victory/Defeat overlay panels with one "back" button → GetTree().ReloadCurrentScene() — Godot API stays in Boot/Hud, eval note 4 / Q6; extend cached-last-values to all fields via HudSnapshot; keep ShowHint/ClearHint for Boot). New `View/SoilTintView.cs` (Node2D full-map tint quad from HudModel.SoilTintFor hue; re-draws only when band changes — cached; GridRenderer stays static). `View/RotTileView.cs` (exists from cycle 5) decals per State.RotTiles via RotDecalLayout. Boot.cs wiring: SoilTintView + RotTileView children; Hud.Refresh extended to snapshot-based refresh; DreamModal untouched; scripted-loop path unchanged. Data changes: none. Full AC-10 verify block for GREEN: build; both suites; SyncData; headless boot (macOS background-kill); --scripted-loop gate ("Bloomfall scripted loop — wave 2 active"); manual GUI stale-assembly checklist.

## 2026-12-24 — step 5 cycle 7 GREEN (sdlc-code-implementer)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: cycle 7 green (final cycle — Godot wiring; tests untouched) — four files:
  - `src/Bloomfall.Game/Ui/HudModel.cs` (extended): nested `public sealed record HudSnapshot(int Sap, int Compost, int SapLevel, double FertilityValue, int FertilityBand, int Wave, long Tick, RunPhase Phase, string? Preview, IReadOnlyList<BeltSlot> Belt, IReadOnlyList<Vec2i> RotTiles, OverlayKind Overlay)` + `public static bool NeedsUpdate(HudSnapshot prev, HudSnapshot cur)` — explicit field comparison; preview null-safe string equality; belt/rot lists compared count + element-wise via private SameBelt/SameRotTiles helpers (BeltSlot record value equality / Vec2i readonly record struct value equality — NOT record Equals, whose list members compare by reference). One GREEN-half bug caught and fixed before full-suite run: rot-tiles diff was initially `return SameRotTiles(...)` (inverted — identical snapshots returned true, rot add returned false); corrected to `return !SameRotTiles(...)`. Static pure, zero Godot types; HudLabels.Format 4-tuple untouched.
  - `src/Bloomfall.Game/Ui/Hud.cs` (rebuilt): CanvasLayer — wallet labels (Sap / Compost / Sap Level distinct, M1-001 naming via HudModel.Wallets), giant fertility meter (360×28 px top-center) with fill width tracking FertilityValue + nested `BandMarkers : Control` drawing one tick per band boundary from `run.Sim.FertilityBands` (data-driven, never hardcoded; nested classes need `partial` — GD0001 caught by build), wave/tick/phase labels via the intact HudLabels.Format 4-tuple, preview panel (Visible only when PreviewFor non-null), belt slots built in `Setup(toolOrder, toolNames)` — one `BeltSlotView : Panel` per data/tools.json entry (count from data, not hardcoded 7) with name + cooldown readout (`Ready` at 0, frozen value honestly shown in Tending per M2-002) + selection Modulate tint; Victory/Defeat overlay (FullRect shade + centered panel + title/body from HudModel.OverlayFor + one "Back" button → `GetTree().ReloadCurrentScene()` — Q6, no menu scene; Godot API stays in Hud, eval note 4). AC 8: `Refresh(Run, string? selectedToolId)` builds a HudSnapshot, diffs via NeedsUpdate against `_lastSnapshot`, re-texts/rebuilds only on change (no per-frame string allocation). ShowHint/ClearHint kept (Boot/AC 9).
  - `src/Bloomfall.Game/View/SoilTintView.cs` (new Node2D): full-map tint quad (`Grid.Width/Height` × ViewMath.TileSizePx) from HudModel.SoilTintFor hue (Color.FromString hex — Godot API stays here); redraws ONLY when the resolved band changes (cached `_lastBand` — AC 5); TintAlpha 0.35 view constant (Q5: GDD pins no colors). Build-verified only, not instantiated in tests (M0-003).
  - `src/Bloomfall.Game/Scenes/Boot.cs` (wired): new `_soilTint` + `_rotTiles` children added after GridRenderer (draw order: grid base → soil tint over soil area → rot decals above tint → enemies above); `LoadToolNames` helper (data/tools.json `name` → id map) + `Hud.Setup(toolIds, toolNames)`; `_Process` drives `_soilTint.Refresh()` + `_rotTiles.Refresh()` + `_hud.Refresh(_run, _mapper.SelectedToolId)`. DreamModal untouched; scripted-loop path unchanged (its "wave 2 active" log line is the CI gate); sim read-only, zero sim changes; no data changes (no SyncData strictly needed, but run per verify block).
- verify (full AC-10 block): (1) `dotnet build BLOOMFALL.sln` green (0 warn / 0 err — GD0001 ×2 on nested GodotObject-derived classes fixed with `partial`); (2) `dotnet test tests/Bloomfall.Game.Tests` → 79 passed / 0 failed (77 + HudSnapshotTests 2 — GREEN: Snapshot_Identical_NoUpdate, Snapshot_ValueChange_Updates), `dotnet test tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed; extra: `dotnet test tests/Bloomfall.Tool.Tests` → 57 passed / 0 failed; (3) `dotnet run --project tools/SyncData` ran (data/ → res/data synced); (4) headless boot (macOS background-kill, 5s): clean — "Bloomfall boot — run seeded" + "Bloomfall sim tick" lines, zero SCRIPT ERROR / Invalid set index / null instance / Cannot instantiate C# script canaries (exit 143 = expected SIGTERM); (5) M3a-001 smoke gate `-- --scripted-loop` (20s cap): logged "Bloomfall scripted loop — planted (11,8) ok=True", "Ready issued (ok=True)", **"Bloomfall scripted loop — wave 2 active"** (CI contract line), zero error canaries; (6) Manual GUI (step 6b): stale-assembly checklist applies — SyncData → `dotnet build` → restart/reload Godot editor (Build → Reload Current Project) → run; editor GUI cannot be verified headlessly. Visual pins for QA: tint shifts visibly across fertility bands (SoilTintView cache); belt cooldowns freeze in Tending (RunState.ToolCooldowns read as-is); Victory/Defeat overlays show title/body + Back reloads the run (ReloadCurrentScene).
- next: finish — full verification + impl-report.md (orchestrator dispatch; this was the final cycle 7 of 7).
- done: cycle 7 green (split) — orchestrator verified: HudSnapshotTests 2/2, Game.Tests 79/79, Sim.Tests 284/284, Tool.Tests 57/57; files: HudModel.cs/Hud.cs/Boot.cs/SoilTintView.cs/RotTileView.cs/RotDecalLayout.cs + 7 test files; headless boot clean; scripted-loop logged "wave 2 active".
- next: finish dispatch (full verification + Godot smoke gate + impl-report.md).

## 2026-12-24 13:31 — step 5 FINISH (sdlc-code-implementer, finish role)
- Provenance (copied verbatim from dispatch): subject `PROGRESS/stories/M3a-002-hud-fertility-soil/impl-plan.md`, subject-revision `b38f8b2 + 5a76719a`.
- done: full verification (fresh) — `dotnet build BLOOMFALL.sln` green (0 warn / 0 err);
  `dotnet test tests/Bloomfall.Game.Tests` → 79 passed / 0 failed; `dotnet test
  tests/Bloomfall.Sim.Tests` → 284 passed / 0 failed; `dotnet test
  tests/Bloomfall.Tool.Tests` → 57 passed / 0 failed; `dotnet run --project
  tools/SyncData` synced data/ → res/data.
- done: Godot smoke gate (macOS background-kill, no timeout cmd) — headless boot (5 s):
  exit 143 (expected SIGTERM), "Bloomfall boot — run seeded" + "Bloomfall sim tick"
  logged, zero canaries (SCRIPT ERROR / Invalid set index / null instance / Cannot
  instantiate C# script). M3a-001 `-- --scripted-loop` (20 s cap): exit 143, logged
  "planted (11,8) ok=True" / "Ready issued (ok=True)" / **"Bloomfall scripted loop —
  wave 2 active"** (CI contract line), zero canaries. Gate PASS.
- done: impl-report.md written — PROGRESS/stories/M3a-002-hud-fertility-soil/impl-report.md
  (provenance header verbatim above; AC 1–10 status table; 7-cycle RED/GREEN table with
  exact compile-red errors + suite counts; files changed; fresh verification + cycle-7
  AC-10 block; step-6b GUI stale-assembly checklist + visual pins; notes: Boot BeginWave
  in _Ready → Scouting preview only in pure tests + post-wave-1 Tending (eval note 2, Q3),
  GD0001 partial fix, cycle-7 NeedsUpdate rot-diff inversion caught pre-suite).
- done: full verification + impl-report.md
- next: step 6a via orchestrator.

## 2026-12-24 13:40 — step 6a (sdlc-planner, sdlc-test-plan)
- done: test-plan.md written. 11 mechanical cases (TC-01..TC-11) covering AC 1–10:
  headless `QA-HUD` dump greps (wallets 120/0/100 distinct labels, fertility 0.20 band
  1 ×1.25, wave/phase passthrough, preview hidden-in-Combat + Tending wave-2 pin
  8N+2E reward 35, belt 7 slots data order/Ready), GUI screenshot pixel checks
  (meter band markers at x=468/540/612/684 + fill; soil tint band shift incl.
  0.39/0.40 boundary pair, ordering R>G>B → G>R>B; rot decal at tile (11,8) via
  --qa-rot hook; Victory overlay png), overlay dumps both titles + real Defeat drain
  + Back → ReloadCurrentScene proven by boot log line ≥ 2, AC 8 apply-count equality
  over 300 parked Tending frames, AC 9 full suite no-scene-tree, AC 10 build + 3
  suites + SyncData + boot + scripted-loop "wave 2 active" + RunCheckpoint dump.
- key decisions: BACKLOG-005 harness absent → throwaway QA hook patch spec'd inline
  (--qa-hud-dump/--qa-tending/--qa-fertility/--qa-rot/--qa-phase/--qa-back/
  --qa-screenshot/--qa-apply-count, exact code in plan; remove ONLY hook blocks after
  — story changes are uncommitted, never `git checkout --` them); seeds pinned 1234
  (Boot.cs:67 + GoldenDataDir probes); exact FullyQualifiedName filters (M3-003
  substring gotcha); macOS background-kill for all capped Godot runs; pixel criteria
  difference/ordering-based with loose absolute ranges (gamma/blend tolerances; Q5
  pins no hues); screen math derived from Boot camera fit (zoom = min(w/1536,h/1024),
  cam (768,512)); viewport size printed by hook for robustness.
- provenance: header uses dispatch values verbatim (b38f8b2 + 876c68d8 + 5a76719a +
  6af640ea). Verified in source: Hud.cs (Apply/BandMarkers/BeltSlotView/Back button,
  layout constants 396/12/360×28/580), Boot.cs (seed 1234, BeginWave in _Ready,
  ScriptedStep pattern, --scripted-loop args), HudModel.cs (wallet/preview/belt/
  overlay/tint formats + hues), SoilTintView (TintAlpha 0.35, band cache), RotTileView
  (RotColor 0.38/0.32/0.14), GridRenderer base colors, data pins (fertility bands/
  rot_threshold 90/starting 0.2, tools order+names, heartwood waves 1/2/4/12),
  RunCheckpoint.CaptureJson, CorpsePile/RotTile shapes (AgeSeconds settable).
- next: step 6b (sdlc-qa execution) via orchestrator.

## 2026-12-24 13:50 — step 6b (sdlc-qa, sdlc-manual-test)
- Provenance (verbatim from dispatch): subject `test-plan.md + impl-report.md`,
  subject-revision `b38f8b2 + 0c4e0ae8 + 6af640ea`.
- done: read worklog/brief/test-plan/impl-report; verified branch
  sdlc/M3a-002-hud-fertility-soil @ b38f8b2 with story changes uncommitted (git
  status: Boot.cs/Hud.cs modified + 4 new src files + 7 test files + story
  artifacts). Evidence dir created. Applying the throwaway QA hook patch
  (--qa-hud-dump/--qa-tending/--qa-fertility/--qa-rot/--qa-phase/--qa-back/
  --qa-screenshot/--qa-apply-count) to Boot.cs + Hud.cs per test-plan.
- next: TC-01 (wallets + fertility readout headless dump).
- done: TC-01 PASS (headless --qa-hud-dump, seed 1234, LC_ALL=en_US.UTF-8): wallets=Sap: 120|Compost: 0|Sap Level: 100 (3 distinct labels), fertility=Fertility: 0.20 (band 1, ×1.25) — 0.2 → [0.2,0.4) first-match-wins. Env note: default machine locale (C.UTF-8) renders comma decimals (0,20/×1,25) — culture artifact, band resolution identical; LC_ALL=en_US.UTF-8 matches the plan literal. Evidence: TC-01.log.
- next: TC-02 (GUI meter band-marker pixels).
- done: TC-02 FAIL (GUI 1152×648, Metal M1 Max; png 40 KB). Fill pixel (432,26)=(75,106,48) green-dominant ✓, unfilled region (700,26)=(70,58,35) scene ✓, but ZERO white band-marker tick pixels anywhere in the meter band (scanned x 380–780, y 8–48, ≥200 threshold). Root cause: Hud.BandMarkers Control never sized — Size defaults (0,0), so _Draw's width=Size.X=0 collapses all 4 boundary ticks to relative x=0 and Size.Y=0 makes them zero-length → invisible. BUG-01 filed (MAJOR, AC 1 band markers).
- next: TC-03 (wave/phase passthrough + HudLabelTests).
- done: TC-03 PASS (headless dump: wave=Wave: 1, phase=Phase: Combat ✓; HudLabelTests 5/5). Deviation: plan's `--filter FullyQualifiedName=<Class>` matches nothing (vstest strict equality, class FQN has no method suffix) — used per-method exact FQNs joined with `|` instead (same exactness guarantee).
- next: TC-04 (preview panel: Combat hidden, Tending wave-2 preview).
- done: TC-04 PASS (headless: Combat preview=hidden ✓; --qa-tending → QA-TENDING tick=309 phase=Tending, preview=shown:Wave: 2\nSap: +35\nvent_north: 8 cinderling\nvent_east: 2 cinderling — exact plan pin ✓). Evidence: TC-04.combat.log, TC-04.tending.log.
- next: TC-05 (tool belt 7 entries, data/tools.json order).
- done: TC-04 tests WavePreviewHudTests 4/4. done: TC-05 PASS (dump belt=Sickle:Ready|Prune Shears:Ready|Graft Knife:Ready|Lantern:Ready|Wheelbarrow:Ready|Rain Calling:Ready|Seed Cache:Ready — 7 entries, data/tools.json order, all Ready at boot; ToolBeltHudTests 4/4). Evidence: TC-05.belt.txt, TC-05.tests.txt.
- next: TC-06 (fertility band pins via --qa-fertility, GUI band-3 hue screenshot).
- done: TC-06 PASS (SoilTintTests 3/3; --qa-fertility 0.10/0.35/0.55/0.75/0.95 → bands 0/1/2/3/4 ×1/1.25/1.5/2/2 ✓; GUI band1 (70,58,35) R>G>B vs band3 (43,64,30) G>R>B, clean-soil |ΔR|=27 ≥ 15 ✓ flip ✓; boundary 0.39 (70,58,35) vs 0.40 (54,52,30) Δ=16 ≥ 8 ✓ — tint shifts AT band boundary; blends match sRGB-space 0.35α over grid tile (33,41,31) exactly). Deviations: (1) test-plan hook bug — `qa.Contains("--qa-fertility")` exact-match fails for value form `--qa-fertility=0.39`; fixed hook to qaArg lookup (harness fix, not story bug); (2) plan's 9-point median (x∈{2,3,4},y∈{13,14,15}) is 6/9 under the belt panel (BeltY=580) → plan-literal |ΔR|=11 < 15; clean-soil y=13 row gives 27 — plan geometry defect, criterion intent met; (3) first b039 capture was all-black (Retina 4112×2580 frame artifact) — recaptured at 1152×648. Evidence: TC-06.*.png/log/pixels.txt.
- next: TC-07 (rot decal: RotDecalTests + GUI --qa-rot pixel (11,8) vs (12,8)).
- done: TC-07 PASS (RotDecalTests 2/2; GUI --qa-rot: QA-ROT tiles=1 last=(11,8); rot pixel (556,344) vs neighbor (596,344) — see TC-07.pixels.txt). Evidence: TC-07.rot.png, TC-07.log, TC-07.pixels.txt, TC-07.tests.txt.
- next: TC-08 (overlays Victory/Defeat + back-reload).
- done: TC-08 PASS (OverlayHudTests 4/4; Victory overlay=Victory:Victory — the Heartwood blooms ✓; Defeat overlay=Defeat:Defeat — the Heartwood withered with real drain SapLevel 0 → QA-PHASE=Defeat ✓; back: QA-BACK pressed ×1395 + 1395 boot lines ≥ 2 (ReloadCurrentScene re-runs Boot._Ready — hook re-applies --qa-phase=Defeat per reload → reload loop, harness artifact, criterion met); GUI victory png 48 KB > 10 KB, overlay shade darkens soil tile (70,58,35)→(28,23,14) = exact α0.6 black shade ✓). Evidence: TC-08.*.
- next: TC-09 (snapshot diff: HudSnapshotTests + QA-APPLY at-tending == after-300).
- done: TC-09 PASS (HudSnapshotTests 2/2; headless --qa-tending --qa-apply-count: QA-TENDING tick=309, QA-APPLY at-tending=1 == after-300=1 — value-change-only updates, zero per-frame Apply churn over 300 parked Tending frames). Evidence: TC-09.log, TC-09.tests.txt.
- next: TC-10 (full Bloomfall.Game.Tests suite, expected 79/79).
- done: TC-10 PASS (full Bloomfall.Game.Tests: Failed: 0, Passed: 79 — exact plan pin; HUD core runs with no scene tree/Godot runtime). Evidence: TC-10.log.
- next: TC-11 (no-regressions: build + Sim/Tool suites + SyncData + boot + scripted-loop gate + checkpoint dump).
- done: TC-11 PASS (build succeeded 0 errors — 15 warnings all pre-existing CS8600 in Sim.cs, unmodified on branch (git status src/Bloomfall.Sim/ empty), double-counted across project refs; plan's "0 Warning(s)" pin not met by committed code — deviation noted, not story-introduced; Sim.Tests 284/284 ✓; Tool.Tests 57/57 ✓; SyncData ✓; boot exit 143, phase=Combat, 4 sim-tick lines ≥2, 0 canaries; scripted-loop: planted (11,8) ok=True, Ready issued (ok=True), CI contract line "Bloomfall scripted loop — wave 2 active" ✓, 0 canaries; throwaway fact dumped TC-11.state.json: parses, schema_version 1, run_state present, seed 1234 — fact file removed after). Evidence: TC-11.suites.txt, TC-11.boot.log, TC-11.scripted.log, TC-11.state.json.
- next: write test-report.md + final verdict.
- done: test-report.md written (provenance: subject `test-plan.md + impl-report.md`,
  subject-revision `b38f8b2 + 0c4e0ae8 + 6af640ea`). Result: 10/11 PASS, 1 FAIL
  (TC-02 → BUG-01 MAJOR, band markers never sized → invisible). Bugs: 1
  (bugs/BUG-01.md). QA hooks kept in place per dispatch — step 7 decides stripping.
- next: step 7 (sdlc-review) — fix BUG-01 first (size _meterMarkers to the meter),
  re-run TC-02, then commit/PR.

## 2026-12-24 14:35 — step 5 re-dispatch loop 1 (sdlc-implementer, solo — BUG-01 fix)
- Provenance (copied verbatim from dispatch): subject `impl-report.md + bugs/BUG-01.md`,
  subject-revision `b38f8b2 + 6af640ea + ead7f04a`. Branch sdlc/M3a-002-hud-fertility-soil
  @ b38f8b2 confirmed; story changes uncommitted; QA hooks kept in place.
- done: BUG-01 cycle RED (compile-red, tests/Bloomfall.Game.Tests/BandMarkerTests.cs) —
  2 facts (MeterMarkerXs_DataBands_TC02Pin: data bands → 4 ticks, relative x
  72/144/216/288, screen x 468/540/612/684; MeterMarkerXs_EdgeCases); build fails
  CS0117 "'HudModel' does not contain a definition for 'MeterMarkerXs'" ×5, all
  confined to the new file.
- done: BUG-01 cycle GREEN — new pure seam `HudModel.MeterMarkerXs(bands, meterWidth)`
  (boundary Max / last Max × width, <2 bands or scale ≤ 0 → empty); Hud ctor sets
  `_meterMarkers.Size = new Vector2(MeterWidth, MeterHeight)` (THE sizing fix —
  Godot Controls don't auto-size from parent; same pattern as _meterFill);
  BandMarkers._Draw refactored to delegate tick math to the seam (M0-003 pattern).
  BandMarkerTests 2/2; Game.Tests 81/81 (79 + 2); Sim.Tests 284/284; Tool.Tests 57/57;
  build --no-incremental 0 errors, 15 warnings = exact TC-11 pre-existing pin.
- done: verify block — SyncData ✓; headless boot (6 s background-kill) exit 143,
  boot + sim-tick lines, 0 canaries; scripted-loop (20 s) planted ok=True /
  Ready ok=True / **"wave 2 active"** CI contract line, 0 canaries.
- done: GUI TC-02 re-run (bug's own criterion) — seed 1234, frame-30 capture,
  viewport 1152×648, LC_ALL=en_US.UTF-8: all 4 boundary ticks render as 28-px
  full-height white (255,255,255) lines (112 px total, y 12..39); 1px stroke
  rasterizes to columns 467/539/611/683 (Godot floor rasterization at geometric
  x 468/540/612/684 — ±2 px tolerance, geometry matches plan pins exactly);
  fill (432,26)=(75,106,48) green-dominant + unfilled (700,26)=(70,58,35)
  unchanged from QA baseline. TC-02 criterion MET. Evidence:
  PROGRESS/shared/M3a-002-hud-fertility-soil/evidence/BUG-01-fix.TC-02.meter.png
  + BUG-01-fix.TC-02.pixels.txt.
- done: impl-report.md updated (provenance header = dispatch values verbatim;
  BUG-01 fix section with RED/GREEN + verification; AC 1 note; files changed;
  open issues); bugs/BUG-01.md marked FIXED.
- gotchas: Godot rasterizes a width-1 DrawLine at coordinate x to pixel column
  x−1 (floor) — GUI pixel pins need ±1–2 px tolerance; QA's original scan used
  a ±wide band anyway. Full-rebuild warning count (15) matches incremental's
  deduped count; incremental builds hide pre-existing warnings.
- next: step 6b re-run TC-02 (formal close of BUG-01), then step 7 (review/commit/PR).
- done (re-dispatch loop 1, post-BUG-01-fix): fresh test-report.md written
  (provenance: subject `test-plan.md + impl-report.md`, subject-revision
  `b38f8b2 + 0c4e0ae8 + 531ead51`). Full re-run, 11/11 PASS. TC-02 independently
  re-verified: all 4 white band-marker ticks render (28 px full-height, columns
  467/539/611/683 = ±1 px floor rasterization of pinned 468/540/612/684) →
  BUG-01 closed. Regression: Game.Tests 81/81 (79+2 BandMarkerTests), Sim.Tests
  284/284, Tool.Tests 57/57; scripted-loop gate `wave 2 active` ✓; boot/sim-tick
  lines ✓ 0 canaries; TC-01/03/04/05/09 headless pins identical; TC-06 tint
  medians identical (ΔR=27, boundary Δ16); TC-07 rot pixel identical (97,81,35);
  TC-08 overlays/shade/back identical. Stale-assembly checklist done (SyncData →
  build → runs). Evidence: TC-02.rerun.*, TC-06.rerun.*, TC-07.rerun.*,
  TC-08.rerun.*, TC-01.rerun.log, TC-03.rerun.log, TC-04.rerun.*, TC-09.rerun.log,
  TC-10.rerun.log, TC-11.rerun.*. QA hooks kept in place — report recommends
  step 7 strip them before commit.
- next: step 7 (sdlc-review) — commit/PR; hooks strip decision.

## 2026-12-24 14:50 — step 7 (sdlc-review)
- Provenance (copied verbatim from dispatch): subject `impl-plan.md + impl-report.md + test-report.md`, subject-revision `b38f8b2 + 5a76719a + 531ead51 + 202f7794` (hashes re-verified: 5a76719a/531ead51/202f7794 match).
- done: full re-verification — build 0 err; Game.Tests 81/81, Sim.Tests 284/284, Tool.Tests 57/57; SyncData; headless boot (exit 143, boot + 5 sim-tick lines, 0 canaries); scripted-loop gate ("planted ok=True", "Ready ok=True", **"wave 2 active"**, 0 canaries). Zero sim/data/tools changes confirmed (git status clean).
- done: QA-hooks decision — **STRIPPED** (test-plan marks them throwaway; QA report recommends): all `--qa-*` hooks removed from Boot.cs (fertility/rot/phase/tending/apply-count/screenshot + counters) and Hud.cs (hud-dump/back + QaApplyCount/_qaBackButton/_qaBackFired); unused `using System.Linq` dropped from Hud.cs. Kept: pure seam `HudModel.MeterMarkerXs`, BandMarkerTests, all feature code + 8 test files. Re-verified post-strip (block above).
- done: review.md written — verdict APPROVED. Findings: all 10 ACs shipped; BUG-01 FIXED+closed (QA 11/11, evidence dir spot-checked); MINOR Hud.cs missing trailing newline (left as-is); NITs documented (Scouting preview visibility per Q3, placeholder rot sprites M7-002, pre-existing Sim.cs warnings).
- done: committed `ed93213` feat(M3a-002-hud-fertility-soil) — 107 files (src ×6, tests ×8, story artifacts + evidence, INDEX.md + story.md frontmatter); pushed; PR #19 opened: https://github.com/Dmytro-Kupchenko1/towers/pull/19. CI best-effort: build-test/data-sync/godot-boot pending (not blocking). NOT merged.
- next: none (step 7 complete) — docs commit (review.md SHA/PR fill + this worklog) follows immediately; orchestrator takes over (CI merge gate via sdlc-merge / night-shift).
