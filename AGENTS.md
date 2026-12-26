# AGENTS.md

BLOOMFALL: a Godot 4.8 (.NET/C#) tower-defense game over a headless deterministic sim.
Early scaffold stage — M0 is done (golden map load, flow-field march, Godot grid view);
most later sim systems are still TODO stubs.

## Commands

- Build everything: `dotnet build BLOOMFALL.sln` (works with .NET 10 SDK on macOS; no Godot editor needed for the build).
- Tests: `dotnet test tests/Bloomfall.Sim.Tests` and `dotnet test tests/Bloomfall.Game.Tests` (xunit). Single test: add `--filter`.
- Godot **4.8.stable.mono is installed**: `/Applications/Godot_mono.app/Contents/MacOS/Godot`.
  - Headless smoke run: `cd src/Bloomfall.Game && /Applications/Godot_mono.app/Contents/MacOS/Godot --headless .` (boot, `_Draw`, and sim progress all execute; kill after a few seconds).
  - GUI run: same without `--headless`. Run SyncData first, and **restart the editor (or Build → Reload Current Project) after any `dotnet build`** — a stale in-memory assembly runs old sim code.
  - **Stale-assembly checklist (standing item, AC 3):** SyncData → `dotnet build` →
    restart/reload the Godot editor (or Build → Reload Current Project) → run —
    a stale in-memory assembly is the #1 cause of false GUI verdicts. Echoed in
    `sdlc-implement` (step 5), `sdlc-manual-test` (step 6b), and `sdlc-review` (step 7) skills.
  - Node2D/scene-tree code crashes headless xunit; keep testable logic in pure cores (see `ViewMath`/`ViewPool` pattern).

## Project layout & hard boundaries

- `src/Bloomfall.Sim` — **net8.0, zero Godot dependencies** (ARCHITECTURE.md §1). Never add Godot references or Godot API calls to rule code. Tests and headless tooling depend on this.
- `src/Bloomfall.Game` — Godot.NET.Sdk 4.8 project, **intentionally net10.0** (GodotSharp requirement). Thin renderer/input shell; `Scenes/Boot.cs` is the entrypoint (constructs `Run`, drives `Sim.Advance` from `_Process`).
- `data/` — canonical content JSON (frames, organs, hybrids, enemies, ferals, tools, fertility, mood, maps/waves/dreams). All game numbers live here, not in C#.
- `tools/SyncData` — `dotnet run --project tools/SyncData` copies `data/` → `src/Bloomfall.Game/res/data`; run before any Godot export build.
- `tools/BalanceExport` — stub for the §15 economy CSV deliverable.
- `.godot/` is gitignored; don't commit editor cache.

## Docs hierarchy (they are the spec)

- `BLOOMFALL_GDD.md` (v1.3) is the source of truth for **all game numbers**. `§` references in other docs point into the GDD.
- `ARCHITECTURE.md` is the technical plan: solution layout (§2), sim contracts (§3), milestone plan M0–M7 (§8).
- `CONSISTENCY_AUDIT.md` records resolved doc contradictions (e.g. Leacher drain 2/s, Feral HP ×2, Lantern 2-tile radius). When docs seem to conflict, check its resolution table before changing anything.
- `VISUAL_UX_BIBLE.md` is the pinned view-layer source of truth (camera/projection math, palettes, z-layers, Tending-freeze rules, Godot 4.8 gotchas). View/UX stories quote ~15 relevant lines into `brief.md`; if code and the bible disagree, code wins and the bible gets updated (same rule as `CONSISTENCY_AUDIT.md`).

## Sim contracts (easy to break)

- **Determinism:** seeded `Rng` with named per-system streams (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`); no unseeded `System.Random` in sim; rule code uses only `+ − × ÷ sqrt` and table lookups — no transcendentals. Same seed + inputs → identical state.
- Fixed 60 Hz tick via `TickClock`; views interpolate with `Alpha`. During Tending phase the sim does not advance.
- `RunState` must stay fully serializable (mercy checkpoint / replay depend on it).

## Conventions

- New gameplay systems go in `Bloomfall.Sim/<System>/` folders per ARCHITECTURE §2, wired from `Run.cs`; data loads from `data/` JSON so tests validate shipped data.
- Follow the milestone plan (§8) for what to build next; MVP scope is architectural — full system shapes, content gated via data.