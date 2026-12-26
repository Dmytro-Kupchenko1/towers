---
story-key: M7-007-fullscreen-display-modes
state: todo
lane: full
depends-on: [M7-006-minimal-title-run-setup]
lane-rationale: "full lane — WP-6 table Q1 fails: touches >2 source files (Scenes/Boot.cs display gate + ViewMath fit verification + title options row + tests/Bloomfall.Game.Tests + CI golden evidence at fullscreen). Q2–Q5 yes (no sim-rule/GDD changes; display state is view-side Window/Server config, RunState untouched)."
branch: —
pr: —
---

# User Story: Fullscreen, and it still looks right — display modes + HiDPI-safe fit

As a player, I want to play fullscreen (borderless) on my display — and windowed if I prefer —
with the 2.5D grid fit, picking, and HUD scaling correctly at every resolution, so the game
fills my screen instead of sitting in a small fixed window.

## Context

- The game runs in Godot's default window (1152×648 pin, VISUAL_UX_BIBLE §6); no display mode
  handling exists (`project.godot` sets no window flags; grep-verified 2026-12-26).
- The camera fit is already viewport-driven (`Boot._Process` → `ViewMath.FitCamera(gridPx, vp)`),
  and picking uses the same fit (`ViewMath.TileFromScreen`) — so a mode switch must re-run the
  deferred fit, not just resize the window (BIBLE §1: ortho Size is full viewport height).
- HiDPI/Retina: macOS content-scale means viewport pixels ≠ window points; the golden fit pins
  (Size 1045.985 @ 1152×648) are viewport-space — verify the fit + picking survive a Retina
  fullscreen switch (mechanical test on the pure fit math + GUI evidence).
- M7-006 owns the title gate; the display option row (fullscreen toggle / windowed modes) lives
  there — this story supplies the modes + F11 toggle + the fit re-verification.
- Golden evidence contract (BIBLE §9) is 1152×648; fullscreen evidence is additive
  (`PROGRESS/shared/M7-007/evidence/` at the host display resolution).

## Acceptance criteria (draft — refined in step 1)

- [ ] Display modes: borderless fullscreen (default for "fullscreen" on macOS/Windows),
      windowed (resizable), and fullscreen-exclusive fallback where the host demands it —
      recorded choice in worklog; F11 toggles fullscreen/windowed at runtime.
- [ ] Title options row (M7-006 kit): fullscreen checkbox/toggle + windowed-resize affordance;
      setting persists for the session (user:// settings file optional — record choice).
- [ ] Fit re-runs on mode switch/resize: deferred-fit flag re-arms (`_fitPending` pattern),
      camera Size/Position recomputed from the new viewport; picking (`TileFromScreen`) stays
      correct after switch — headless pure test on `ViewMath.FitCamera`/`TileFromScreen` round
      trip at two viewports (1152×648 + a 16:9 fullscreen viewport).
- [ ] HiDPI: GUI evidence on the Retina host shows the grid filling the screen with no letterbox
      collapse, no clipped north half (the M3a-003 far-plane trap), correct pick under the cursor.
- [ ] HUD scales or pins sanely at fullscreen (layout constants are view-only per VIS-005;
      record whether HUD anchors to viewport corners or keeps the 1152×648 box).
- [ ] Golden evidence: fullscreen wave-combat PNG + windowed PNG in
      `PROGRESS/shared/M7-007/evidence/`; CI godot-boot job stays green in windowed default.
- [ ] `dotnet build BLOOMFALL.sln` + all three test suites green.

## Constraints / notes

- Sim untouched; display state never enters RunState (checkpoint/replay unaffected).
- Godot 4.8 API names compile-verified in-story (BIBLE §8 gotcha table pattern).
- Coordinate VIS-005 (HUD kit anchors) and M3a-008 (hint line position at fullscreen).