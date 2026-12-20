---
story-key: M7-002-menus-hud-complete
state: todo
depends-on: [M6-002-mercy-replay-tutorial-beats]
---

# User Story: Menus + complete HUD

## Story

As a player, I want a main menu with Maren run setup and the full HUD (giant fertility
meter, tool-belt cooldowns, sample rack, Feral chips, mood indicator, scouting preview),
so the client is shippable.

## Context

- ARCHITECTURE §4 (scenes), §8 M7. GDD §7 (fertility readability — giant meter + soil
  tint are rendering requirements), §9 (tool belt UI), §15 (Maren-only setup).
- Current state: Boot.cs + minimal HUD readout (M0-003); placeholder art everywhere.
- Godot editor not installed — build-verify via dotnet only.

## Acceptance criteria (draft — refined in step 1)

- [ ] `MainMenu` scene: New Run (Maren fixed; other heroes grayed/hidden per §15),
  continue (grove load hook from M7-001), quit.
- [ ] Full HUD: giant Fertility meter (band-colored), 7-slot tool belt with cooldown
  sweeps, sample rack (cap 6), Feral chips (count/cap), Tree mood indicator, scouting
  phase wave preview.
- [ ] Soil tint: grid tiles tinted by rot/fertility state (read-only projection).
- [ ] All HUD state read from sim projections; mutations via GameCommands.
- [ ] `dotnet build` green.

## Constraints / notes

- Production sprite polish for HUD icons is acceptable placeholder here; final art
  pass folded into M7-004 tuning if time-boxed.