---
story-key: M3a-008-first-minute-onboarding
state: todo
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (new pure HintChain projection + Ui/Hud.cs + Scenes/Boot.cs feedback hooks + tests/Bloomfall.Game.Tests). Q2–Q5 yes (no sim-rule/GDD changes; hint chain is a read-only projection over RunState; M6-002 owns the full beat framework later)."
branch: —
pr: —
---

# User Story: The first minute teaches itself — plant → feed → Ready

As a new player, I want the first minute to tell me what to do next — plant on a root node,
feed with compost, press Ready when done — with diegetic feedback when I do something wrong,
so I can play wave 1 without reading anything.

## Context

- Today the only guidance is the rejection hint line (`Boot.Report` → `_hud.ShowHint(detail)`);
  a first-time player sees a marching wave and an empty garden with no next step
  (baseline `PROGRESS/shared/WAVE1-SLICE/baseline/wave1-combat-t4.png`).
- The loop's teaching beats for wave 1 are exactly: plant (root nodes glow/selectable via
  `InputMapper` planting scope), feed (right-click, `fertility.json` compost amount), harvest
  (sickle on corpse piles), Ready (Space/Enter in Tending). M6-002 owns the full five-beat
  tutorial framework (plant/kill/harvest/feed/dream) post-M6; this slice is the wave-1 subset.
- VISUAL_UX_BIBLE §6: **diegetic rejection cues preferred over text hints** (Sap flash + subtle
  shake on a rejected `InputMapper` command); §5 motion envelopes (anticipation → impact → settle).
- M3a-002 AC 8 contract: HUD refresh is snapshot-diff (`HudModel.HudSnapshot` + `NeedsUpdate`) —
  the hint chain must ride the same snapshot, never per-frame re-text.

## Acceptance criteria (draft — refined in step 1)

- [ ] Pure `HintChain` projection (zero Godot, Bloomfall.Game side like `HudModel`): state machine
      over a RunState snapshot → current hint id (plant / feed / harvest / ready / cleared / none)
      with transition-only changes; headless tests cover each state + ordering (e.g. plant hint
      until first organism; feed hint when compost > 0 and an organism exists; ready hint only in
      Tending; cleared hint on wave advance).
- [ ] HUD shows the chain hint as one line (themed by VIS-005 kit if merged, else styled label);
      no hint spam — changes only on state transition, snapshot-diff preserved (AC 8 tests green).
- [ ] Diegetic rejection feedback per BIBLE §6: rejected plant/feed/tool/harvest command triggers
      a Sap/compost flash + subtle shake on the relevant HUD element or tile (view-side tween,
      anticipation → impact → settle; durations recorded in worklog).
- [ ] Leak feedback: Heartwood flash + Sap-Level pip drop tick on `EnemyLeaked` (consumes the
      M7-005 EventBus beat if merged, else a snapshot diff on Sap Level — record the choice).
- [ ] Root-node affordance: selectable root nodes get a persistent subtle glow/pulse while a
      frame is selected and the node is free (combat-gated clock, BIBLE §5), so "plant here" is
      visible before clicking.
- [ ] Playtest AC: scripted first-run on a fresh seed (no `--sprite-qa` seeding) clears wave 1
      with ≤ 2 leaks using only hint guidance; run log + golden PNGs in
      `PROGRESS/shared/M3a-008/evidence/`.
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green; headless smoke gate green.

## Constraints / notes

- Sim core and `RunState` untouched; chain reads state only.
- M6-002 replaces the chain with the beat framework wholesale — the chain is a subset, not a
  foundation to preserve (noted in worklog so M6-002 doesn't inherit dead UI).
- Coordinates VIS-006 (tree sap feedback) and M7-005 (leak beat): one mechanism, shared consumer.