---
story-key: M7-006-minimal-title-run-setup
state: todo
lane: full
depends-on: []
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (Scenes/Boot.cs seed gate + new title overlay/scene code + tests/Bloomfall.Game.Tests + CI godot-boot job args). Q2–Q5 yes (no sim-rule/GDD changes; sim frozen until Begin is a view-side gate, RunState untouched)."
branch: —
pr: —
---

# User Story: A way in — title screen → Begin run

As a player, I want the game to open on a title screen with a Begin run button (and an optional
seed), instead of dropping me mid-combat with a hardcoded seed, so a run feels chosen, not spawned.

## Context

- `Boot._Ready` hardcodes `new Run(seed: 1234, ...)` and calls `_run.Sim.BeginWave()` immediately;
  the first frame a player sees is Combat with 6 cinderlings already marching (baseline capture
  `PROGRESS/shared/WAVE1-SLICE/baseline/wave1-combat-t4.png`).
- M7-002-menus-hud-complete owns the **full** menu (run setup, heroes, map select) post-M6;
  this slice is the minimal way-in only. M7-002 will replace/extend the kit (noted in constraints).
- Title key art exists: `assets/Title_Key_Art.jpeg` + `art_prompts/18_title_key_art.md`.
- CI contract: the godot-boot job greps `Bloomfall boot` / `Bloomfall sim tick` lines and the
  `--scripted-loop` sequence (Boot.cs, M3a-001 Cycle 6). A scene switch must not break them.
- DreamModal already demonstrates the code-built-scene-with-tscn-fallback pattern (Boot.cs M3-005 D12).

## Acceptance criteria (draft — refined in step 1)

- [ ] Boot opens on a title gate: sim constructed but **frozen** (no `Sim.Advance`, no
      `BeginWave`) until Begin; title overlay shows key art (committed still/cut under `res/ui/`
      or `res/sprites/`, provenance recorded), game title, **Begin run** button, optional seed
      text field (default 1234), Quit.
- [ ] Begin constructs the run with the chosen seed and calls `BeginWave()`; seed passthrough
      removes the hardcoded 1234 in `Boot._Ready`.
- [ ] CI/smoke compatibility: `--scripted-loop` and the CI godot-boot job auto-begin (user arg
      `--auto-begin` or equivalent) so existing greps and the scripted wave-1 clear stay green;
      headless default run (no args) also auto-begins after a fixed tick-free delay OR stays
      frozen with a logged `title shown` line — record the choice; CI job updated accordingly.
- [ ] Window pin 1152×648 (BIBLE §6); theme kit placeholder acceptable (VIS-005 themes the kit
      later — do not hand-theme here beyond layout).
- [ ] Headless tests: title gate state machine pure-tested (frozen-until-begin, seed passthrough,
      auto-begin arg) in Bloomfall.Game.Tests.
- [ ] Golden evidence 1152×648: title state + post-begin combat state in
      `PROGRESS/shared/M7-006/evidence/`.
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green; headless smoke gate green.

## Constraints / notes

- Main scene stays `res://Scenes/Boot.tscn` (CI contract); the title is a gate/overlay inside Boot,
  not a scene switch — unless step 1 proves a switch is cleaner with the CI job updated in-story.
- Sim untouched: freezing is `Boot._Process` gating `Advance`, mirroring the existing phase gate.
- M7-002 replaces this overlay with the full menu; keep the seed passthrough seam reusable.