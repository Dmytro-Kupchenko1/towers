---
story-key: M3a-001-playable-loop-input
state: done
depends-on: [M3-001-phase-state-machine, M3-002-wave-director-twelve-waves]
branch: sdlc/M3a-001-playable-loop-input
pr: https://github.com/Dmytro-Kupchenko1/towers/pull/18
---

# User Story: Playable loop input — the full action matrix wired to the view

## Story

As a player, I want every legal action from the ARCHITECTURE §3.1 phase action matrix
reachable from the keyboard/mouse in the Godot build — Ready, tool belt (hotkeys 1–7),
feed, harvest, prune, plant (frame/organ choice) — so a full 12-wave Heartwood run is
playable end-to-end without touching the sim API directly.

## Context

- Audit finding D1 (2026-12-24 evaluation): `Boot.cs` wires exactly ONE command
  (`PlantOrganism` via left-click, always Bulb+Thorn). Wave 1 clears → sim parks at
  `Tending` → **no Ready input exists anywhere in `src/Bloomfall.Game`** → the run is
  stuck forever. M3's exit criterion ("full 12-wave run loop") is only true headless.
- Sim side is ready: `Sim.ReadyCommand`, `Sim.UseTool`, `Sim.FeedOrganism`,
  `Sim.HarvestCorpsePile`, `Sim.PruneOrganism`, `Sim.PlantOrganism` all exist and are
  tested (284 tests green).
- ARCHITECTURE §4.4: `InputMapper` produces `GameCommand`s; mouse + hotkeys 1–7 for MVP.
  §2 lists `Input/InputMapper.cs`, `Input/GameCommand.cs` — neither exists yet.

## Acceptance criteria (draft — refined in step 1)

- [ ] `Input/InputMapper.cs` + `Input/GameCommand.cs` (or direct wiring in Boot if the
      plan prefers): produces `GameCommand`s for plant / feed / harvest / prune /
      tool-select / tool-use / Ready.
- [ ] Ready: a key (e.g. Space/Enter) and/or HUD button calls `Sim.ReadyCommand` when
      phase is Tending; wave 2+ starts.
- [ ] Tools: hotkeys 1–7 select tool slots; click/activate uses the selected tool via
      `Sim.UseTool` with cursor tile targeting; cooldowns visible (see M3a-002).
- [ ] Feed: right-click (or modifier+click) on an organism → `Sim.FeedOrganism`.
- [ ] Harvest: click on a corpse pile → `Sim.HarvestCorpsePile`.
- [ ] Prune: Shears-targeted click → `Sim.PruneOrganism`.
- [ ] Plant: frame/organ selection (minimal: cycle Bulb/Stalk/Maw + organ picker, or
      hotkey-driven) → `Sim.PlantOrganism`; rejections still surface sim detail strings.
- [ ] Phase gating honored client-side: illegal-phase commands are rejected by the sim
      and surfaced in the HUD hint line (no view-side state mutation).
- [ ] Godot smoke gate: headless scripted run boots, plants, clears wave 1, presses
      Ready, starts wave 2 (or GUI QA proves the full loop if M3a-001 lane is manual).

## Constraints / notes

- View never mutates sim state except through `GameCommand`s (ARCH §9 risk).
- No new sim features — this story is pure view/input wiring over tested sim APIs.
- Deterministic input order preserved: commands apply in the order issued.