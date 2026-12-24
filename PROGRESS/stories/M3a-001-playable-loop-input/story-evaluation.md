---
story-key: M3a-001-playable-loop-input
step: 2
subject: PROGRESS/stories/M3a-001-playable-loop-input/story.md + PROGRESS/stories/M3a-001-playable-loop-input/story-plan.md
subject-revision: e1d9d72 + 81497491 + 6711f6bf
evaluated-at: 2026-12-24 09:06
---

# Story Evaluation: M3a-001-playable-loop-input

## Verdict: APPROVED

Evaluated `story-plan.md` (step 1, 10 refined ACs) against `story.md`, the repo source/data,
ARCHITECTURE.md, BLOOMFALL_GDD.md, and the cited knowledge entries. All claims in the plan
were spot-verified against the actual tree; findings below.

## Checklist results

1. **Completeness — PASS.** Story, restatement, scope in/out, dependencies (both verified
   `state: done`: M3-001, M3-002), touchpoints table, risks (6, each with mitigation), and a
   concrete test strategy are all present. Audit D1 ("no Ready input exists") is accurately
   restated and matches `Boot.cs` (only `_UnhandledInput` left-click → `PlantOrganism`
   "bulb"/`["thorn"]`, lines 133–145; no Ready path anywhere).
2. **Testability — PASS.** Every AC maps to a check: ACs 1/3/7/8 → new pure
   `InputMapperTests` (xunit, golden-map `Run` seed 1234 + `data/` root per the verified
   `ClickToPlantTests` pattern); ACs 2/4/5/6/9 → mapper tests + sim-enforced rejections
   (`PhaseIllegal` in Scouting) with non-null detail strings; AC 10 → `--scripted-loop`
   headless run with pinned wave-2 log lines and wall-clock cap (BACKLOG-004 workaround).
   Regression pins named (`ClickToPlantTests`, 284 Sim tests).
3. **GDD alignment — PASS.** Ready pacing rule quoted verbatim from GDD line 56 ("pauses until
   the player presses 'Ready.' … player-paced"). Numbers all trace to `data/`: feed amount 10 =
   `compost_per_growth_stage: 10` (fertility.json:26, verified); tool belt order = tools.json
   order sickle/prune_shears/graft_knife/lantern/wheelbarrow/rain_calling/seed_cache (verified);
   frame cycle = frames.json order bulb/stalk/maw/bloom/spire (verified). Run arc (12 waves,
   season turns → Rot) consistent with M3-002. No CONSISTENCY_AUDIT resolution is relevant.
4. **Architecture alignment — PASS.** §2 layout matches (`Bloomfall.Game/Input/ InputMapper.cs,
   GameCommand.cs` — directory verified absent); §4.4 quote verified verbatim (ARCHITECTURE.md:247).
   §3.1 matrix honored: Plant/Feed/Prune/Tools legal Combat+Tending, Ready Tending-only,
   Scouting read-only — and the plan correctly delegates all gating to the sim (verified seams:
   `ReadyCommand` Tending-only + `DreamPending` gate, Sim.cs:342–352; `UseTool` gate order
   phase→catalog→cooldown→behavior with remaining-time detail, Sim.cs:677–716; all six seams
   exist with the signatures the plan cites). All `GameCommand*` records live in
   `Sim/Core/GameCommand.cs` (+`GameCommandReady.cs`, `GameCommandDream.cs`) — plan mandates
   emission, not duplication. Sim stays untouched (net8.0, no Godot refs); InputMapper is a pure
   class per M0-003 knowledge #2 (Node2D crashes headless xunit). Frozen-Tending cooldown keeps
   rejecting (`UseTool` gate 3) — plan cites this correctly (§3.12).
5. **Scope — PASS.** One implementable task: 2 new files + Boot rewiring + minimal Hud hint +
   1 new test file. Deferrals are explicit and sane (cooldown HUD → M3a-002; organ picker,
   bench-graft UI, keybind settings, tablet seam → out). No hidden mega-feature: the draft AC's
   "organ picker, or hotkey-driven" is refined to frame-cycle + fixed thorn (Risk 5), the
   simplest data-driven option.
6. **Determinism — PASS.** InputMapper holds no RNG and no internal state beyond selection;
   commands apply in issue order (ARCH §3.1/§3.14 quoted); no unseeded `System.Random` anywhere
   in the plan; scripted loop polls sim state, not wall clock, for wave-1 clear.

## Required revisions

None.

## Notes for implementer

- **CI grep nit (non-blocking):** the plan says the existing `godot-boot` job greps
  `Bloomfall boot`, `Bloomfall sim tick`, and no `SCRIPT ERROR`. The actual job (ci.yml:106–113)
  greps only absence of `SCRIPT ERROR` and presence of `Bloomfall sim tick`; `Bloomfall boot` is
  emitted by Boot.cs but not grepped. Keep all lines emitted regardless — AC 10's "stay green"
  requirement is unaffected.
- **Stale Boot comment:** Boot.cs:82–83 says "no auto-resume input in Boot yet — M3-002", but
  M3-002 is done and shipped no Ready input (that gap is this story). Update the comment when
  rewiring.
- **Shears-on-empty-tile path:** with `prune_shears` selected on a tile with no organism, AC 8
  precedence (b) fires `UseTool("prune_shears")`, which hits the sim's stub branch
  ("behavior lands M4/M5/M7") — this is the documented AC 6 behavior, not a bug; pin it in a
  mapper test so the stub detail string is asserted rather than swallowed.
- **GodotSharp 4.8 API gap (M0-003 knowledge #1):** verify `InputEventKey` keycode property
  names (`Keycode` vs `PhysicalKeycode`) and right-click capture against the actual SDK, not
  memory; the neutral input-descriptor design (Risk 1) keeps this confined to Boot's thin
  translation layer.
- **Scripted loop:** poll for `Tending` under a wall-clock cap (`cmd & pid=$!; sleep N; kill $pid`
  — macOS has no `timeout`); wave-1 clear tick is unpinned (M3-002 knowledge pins only wave-5 at
  2677 and wave-12 Victory at 8522), so a tick-budget fallback is the right hedge (Risk 2).
- **Verification order:** SyncData → `dotnet build` → editor restart/reload before any GUI run
  (stale-assembly checklist, AGENTS.md standing item / Risk 6).