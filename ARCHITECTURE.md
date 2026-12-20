# BLOOMFALL — Technical Architecture Plan

**Stack:** Godot 4.x (.NET build), C#, 2.5D presentation over a 2D/2.5D grid simulation, JSON/CSV data files.
**Companion docs:** `BLOOMFALL_GDD.md` (v1.3) is the source of truth for all numbers; section refs (§) below point into it. Where this doc resolves a GDD contradiction, it says so inline.

---

## 1. Guiding Principles

1. **Headless simulation core.** All game rules (combat, economy, fertility, mutation, grafting, waves) live in a plain C# class library with **zero Godot dependencies**. The Godot project is a thin renderer/input shell over it.
   - Why: the GDD demands a verifiable economy spreadsheet (§15), deterministic seeded runs for the weekly challenge (§11), a player-paced tending phase (§4), and headless auto-play for balance testing. All of these fall out naturally from a pure sim.
2. **Data-driven content.** Every number in the GDD (frames, organs, 45 grafts, enemies, waves, dreams, tools, fertility curve) is a JSON/CSV file under `data/`. The sim loads the same files the game loads, so tests validate shipped data, not a copy.
3. **Determinism.** Fixed simulation tick, seeded per-run RNG, no Godot API in rule code. Same seed + same inputs → same run. This is what makes the weekly mutation challenge (§11) and replay/balance sims possible.
4. **Fixed Root Nodes, dynamic branches.** Pathing only ever changes via branch grow/prune and Maw blocking — organism mutation never breaks the flow field (§15 risk). The flow field is recomputed on change; it's a BFS over ~1–2k tiles, effectively free.
5. **Readability is a rendering requirement.** Fertility is a giant visible meter (§15), cravings/At-Risk icons are first-class view states (§C.7), the soil literally changes color. The sim exposes every hidden state (At Risk, mutation window timer, craving kind, stolen-Sap gauge) so the view can never be forced to hide it.
6. **MVP scope is architectural, not just content.** Build the full system shapes (5 frames, 45 grafts, 4 Feral archetypes, 5 maps) but ship only the §15 slice. Nothing in the architecture is MVP-only; content gates via data.

---

## 2. Solution Layout

```
towers/
  BLOOMFALL.sln
  BLOOMFALL_GDD.md
  ARCHITECTURE.md
  data/                          # canonical content — git-tracked, spreadsheet-editable
    frames.json                  # §6 frame table
    organs.json                  # §6 organ defs (base organs)
    hybrids.json                 # Appendix A: all 45 combos + wild-graft rules (A.8)
    enemies.json                 # §10 roster + §6.1 sample drop table
    ferals.json                  # C.2 archetypes, C.3 bleed numbers, C.8 caps
    tools.json                   # §9 seven tools, cooldowns, attunement rules
    fertility.json               # §7.1 bands → growth multipliers
    mood.json                    # §3.13 Tree Mood bands → organism modifiers
    maps/heartwood.json          # grid size, Root Nodes, Vents, Heartwood, branch lattice, lanes
    waves/heartwood.json         # Appendix B wave table + rewards + dream triggers
    dreams/heartwood.json        # Appendix B dream script (3 dreams, option effects)
  src/
    Bloomfall.Sim/               # net8.0 classlib — NO Godot references
      Core/        Sim.cs, TickClock.cs, RunPhase.cs, Rng.cs, EventBus.cs, Vec2i.cs, RunState.cs
      Grid/        MapGrid.cs, RootNode.cs, BranchLattice.cs, Vent.cs, Heartwood.cs
      Pathing/     FlowField.cs, MovementArchetypes.cs
      Entities/    Organism.cs, Enemy.cs, CorpsePile.cs, RotTile.cs, Projectile.cs, Feral.cs
      Combat/      DamagePipeline.cs, Statuses.cs, Targeting.cs, DpsCalculator.cs
      Economy/     SapWallet.cs, CompostWallet.cs, FertilityMeter.cs, CorpseDecaySystem.cs
      Growth/      GrowthSystem.cs, CravingSystem.cs, SpontaneousMutation.cs
      Mutation/    FeralTriggerSystem.cs, ContagionSystem.cs, FeralResolution.cs
      Grafting/    GraftTable.cs, WildGraftRoll.cs, SampleRack.cs, CodexLog.cs
      Waves/       WaveDirector.cs, SeasonSchedule.cs, SpawnQueue.cs, DreamEvent.cs, RunModifiers.cs
      Boss/        Soloist.cs (copy mechanic, escorts, echo waves)
      Tools/       ToolBelt.cs, Tool.cs, Attunement.cs
      Run.cs                    # aggregate root: wires all systems, owns the tick
    Bloomfall.Game/              # Godot 4.x project (ProjectReference → Bloomfall.Sim)
      project.godot
      Scenes/      Boot.tscn, MainMenu.tscn, Run.tscn, Grove.tscn, HUD.tscn,
                   GraftBench.tscn, DreamModal.tscn, Codex.tscn
      View/        GridRenderer.cs, OrganismView.cs, EnemyView.cs, CorpsePileView.cs,
                   RotTileView.cs, ProjectileView.cs, Fx/, ViewSync.cs
      Audio/       AudioDirector.cs, DroneStems/
      Ui/          FertilityMeter.cs, ToolBelt.cs, SampleRack.cs, WavePreview.cs, FeralChips.cs
      Input/       InputMapper.cs, GameCommand.cs
      Persistence/ SaveSystem.cs, GroveSave.cs
  tests/
    Bloomfall.Sim.Tests/         # xunit — pure sim tests, no Godot
  tools/
    BalanceExport/               # §15 deliverable: dumps economy numbers to CSV
    SyncData/                    # copies data/ into Bloomfall.Game/res for export
```

`Bloomfall.Game.csproj` gets `<ProjectReference Include="../Bloomfall.Sim/Bloomfall.Sim.csproj" />` — standard Godot 4 C# multi-project setup.

---

## 3. Simulation Core

### 3.1 Tick & phase state machine (§4)

```
RunPhase: Scouting → Combat → Tending → Combat → ... → Victory | Defeat
```

- **Fixed 60 Hz tick** (`dt = 1/60`), accumulator in `_Process`; render interpolates between ticks.
- **Combat:** sim steps. Sap trickle (1/8s, §7), corpse decay timers (45s piles, 90s rot threshold, §7.1), combat, spawns, tool cooldowns all advance.
- **Tending:** sim **frozen** — player-paced per §4 ("pauses until Ready"). "Frozen" means precisely: **zero tick advancement** — no time-based system moves (sap trickle, pile decay/age, rot thresholds, status durations, tool cooldowns). Corpses only age and rot *within* combat waves. `GameCommand`s apply **immediately to run state in deterministic input order**; boundary resolution reads that state. Growth-stage advancement and mutation-window resolution happen at the combat↔tending boundary.
- **Scouting:** wave preview (composition, vents, season effects) — read-only state the HUD renders.

**Phase action matrix (which `GameCommand`s are legal where):**

| Action | Scouting | Combat | Tending |
|---|---|---|---|
| Plant organism (Sap) | ✗ | ✓ | ✓ |
| Feed organism (Compost) | ✗ | ✓ | ✓ |
| Grow/prune branch (Sap) | ✗ | ✓ | ✓ |
| Bench graft (Compost) | ✗ | ✗ | ✓ |
| Field graft (Graft Knife, 1/wave) | ✗ | ✓ | ✓ |
| Tools (cooldowns tick only in Combat) | ✗ | ✓ | ✓ |
| Dream choice (when scheduled) | ✗ | ✗ | ✓ |
| Ready | ✗ | ✗ | ✓ |
- **Boundary rules (deterministic):**
  - Wave start: contagion marking (C.5), At-Risk flags set, vent spawn queues armed.
  - Wave end: At-Risk organisms open mutation windows (C.1), Ferals resolve, season-turn check (piles surviving a turn → Rot tiles, §4/§7.1), dream event fires if scheduled (Appendix B).

### 3.2 Grid & map model (§5)

- `MapGrid`: integer tile grid from map JSON (Heartwood MVP: small, one ring of 8 Root Nodes, two lanes, 2 vents).
- **Root Nodes:** fixed build platforms — organism occupancy map.
- **Branch Lattice:** candidate wall segments between tiles. Growing a branch (Sap cost) adds a wall; pruning (Sickle/Shears, §9) removes it. This is the maze-TD wall set.
- **Vents:** spawn points; which vents open is per-wave data (Appendix B).
- **Heartwood:** owns Sap Level (HP, §7/§10), the Sap wallet trickle source, and the flow-field goal.
- **The Crown (post-MVP):** `MapGrid` supports an optional z-axis with climb-link edges; flow field runs on the graph. MVP Heartwood is flat — design for z, implement flat.

### 3.3 Pathfinding — flow fields (§5, §10)

- One BFS distance field from Heartwood over walkable tiles, recomputed when the obstacle set changes (branch grown/pruned, Maw planted/pruned/knocked). Obstacles = branch walls + Maw tiles.
- **Unreachable-tile policy:** if a lane gets fully sealed (branch walls + Maws), BFS distance is unreachable for affected tiles; those enemies ignore remaining walls and beeline straight to Heartwood. Walls redirect, they never freeze an enemy.
- Enemies follow the gradient with light local steering; no per-enemy A*.
- **Movement archetypes:**
  - `Ground`: follows flow field; reroutes around Maws (GDD §6 Maw).
  - `Flying` (Ash Moth): ignores grid, direct bezier to Heartwood.
  - `Burrower`: tunnels — ignores organism/branch blocking, resurfaces after passing the first organism line (§10).
  - `Boss` (Soloist): ignores branches entirely (Appendix B arena rule).
- **Leak rule (§10):** enemy reaching Heartwood deals its leak damage to Sap Level, is consumed. Sap Level 0 → run ends.

### 3.4 Entities

Plain C# classes, pooled where hot. The view layer keeps `Dictionary<Entity, Node>` and syncs transforms each frame.

- **Organism:** frame (Bulb/Stalk/Maw/Bloom/Spire — sockets per §6), organ slots (base organs or grafted hybrids), growth stage (Sprout→Juvenile→Mature→Ancient), fed-compost counter (over-feeding trigger C.1), kill-history ledger (drives cravings/spontaneous mutation and Soloist "strongest organ" copy), Feral state, Lantern coverage flag.
- **Enemy:** §10 stats + behaviors (Corruptor soil-poison trail, Spore Thief organ-steal + flee, Siege Bellow knockback roar). **Spore Thief resolution (GDD §6/§10 ambiguity):** the Thief steals a *slotted organ* from a Mature organism — it converts to a bench sample on the rack, and is dropped by the Thief on kill (consistent with C.8's Feral-courier case).
- **CorpsePile:** position, member count, age timer. Formed when a death lands within 1 tile of 2+ existing deaths (§7.1). States: Fresh → Decaying → RotTile (90s+ or survives season turn).
- **RotTile:** toxic tile; organisms standing **10 consecutive seconds** begin Feral trigger (C.1) — stepping off and back on resets the counter; Corruptor poison creates them directly.
- **Projectile:** pooled, straight/pierce/arc per organ.

### 3.5 Combat & statuses

- `DamagePipeline`: armor reduction (Husk), DoT coating (stacks ×3, Acidgill), crit (Marked bonus, **additive, capped +100%** per A.9), Leech/Sap conversion (**capped 8 Sap/wave per hybrid**, A.9).
- `Statuses`: Marked, Taunted, Rooted, Stunned, Slowed, Coated(DoT), KnockedBack (one tile, Siege Bellow / Tripwire).
- `Targeting` per organ: ground/air eligibility (Stalk/Hum-family anti-air), taunt-priority (Baitbriar only shoots taunted), mark-consumers (+crit vs marked).
- `DpsCalculator`: implements A.9 Effective DPS = raw + 50% sustained DoT + (expected extra targets × DMG × RATE) against the reference wave (12 ground enemies). Used by tests **and** the in-game Codex/bench tooltip ("what this organism wants to become", pillar 5).

### 3.6 Economy (§7, §7.1)

- **SapWallet:** trickle 1/8s during combat only; wave rewards (+30→+90, Appendix B); Leech conversion; Leacher bleed (2/s from trickle + blood income, **capped at the wave's Sap reward**, C.3); soft-lock guard (+5 Sap/10s when player has no Sap and no organisms, Appendix B). Spending Sap never touches Sap Level (§7 naming rule).
- **CompostWallet:** pile decay 8/pile (+4% Fertility, age-prorated per GDD §7.1 v1.3: the Fertility tick scales with pile age, (age/45s) × 4%, capped +4% — a freshly killed pile harvested immediately contributes ≈ +0%), Sickle harvest 12, Maw eats at 1.5× decay rate (no Fertility), boss collapse 60, Feral kill dumps 15 (nightmare guard) / refunds organs.
- **FertilityMeter:** 0–100. Bands → growth multipliers (×1.0/×1.25/×1.5/×2.0, §7.1). >60%: Rot blooms under corpses; >80% for a full wave: nightmare guard fires (C.1). Long Night starts at 80% and climbs +2%/wave (§11) — same meter, different init.
- **Feeding:** 10 Compost per stage; >40 Compost in one tending phase = over-feeding trigger (C.1).
- **Heartwood regen (GDD §5):** during Combat, +1 Sap Level per 15s while Fertility ≤60%, capped at max (100). Frozen during tending like everything else. Proposed default — tuning target.

### 3.7 Growth & spontaneous mutation (§6)

- Growth advances at tending boundaries: fed stages (Compost) + passive progress × fertility multiplier.
- **Cravings:** at Ancient stage, kill-history ledger decides a spontaneous mutation (e.g., Leech that killed armored Husks → acid). Telegraphed by craving icon — sim exposes `CravingKind` + `MutationCountdown` so the view always shows it (pillar 5).

### 3.8 Grafting (§6, Appendix A)

- `GraftTable`: loads `hybrids.json` — 45 authored combos keyed by unordered organ pair; each entry: hybrid stats, special-effect id, Compost cost.
- Resolution: pair found → authored hybrid. Pair not found → **Wild Table roll** (A.8): 60% Runt / 30% Volatile / 10% Feral Sprout, seeded RNG, Codex-logged.
- `SampleRack`: cap 6, overflow → 5 Compost each; first-kill-of-type guaranteed primary sample, repeat kills 25% secondary (§6.1); run start seeds rack with Thorn+Lure; lost on run end.
- Bench consumes **samples**, not seed-pool organs (§6 rule). Field graft via Graft Knife: one per wave (§9).
- `CodexLog`: discoveries persisted to meta-save (§14).

### 3.9 Feral system (Appendix C) — the most stateful subsystem

**State machine per organism:**

```
Healthy → Triggered (craving grays, shake, sub-bass cue)
        → [save window: one tending phase — Lantern within 2 tiles / moved / harvested]
        → AtWaveEnd: Feral(archetype) | reverted
Healthy → AtRisk (contagion mark, C.5) → window at wave end → Feral | saved
```

- **Triggers (C.1), all deterministic:** toxic soil (10 consecutive seconds on Rot tile), over-feeding (>40 Compost/tending or 3 waves unharvested), ancient corruption (Ancient + 3 Corruptor kills or 2 Rot stands), nightmare guard (>80% a full wave → random organism, rot-geyser; killing it vents −15% Fertility + 15 Compost), wild-graft 10% roll, contagion (At-Risk within 2 tiles at wave start, Lantern blocks radius).
- **Archetypes (C.2):** flavor = dominant organ at mutation. MVP: Gnasher + Leacher only; Bloomwreck/Sporetyrant data-ready. All Ferals: HP ×2 pre-mutation value (resolves the GDD C.2 table's ×1.5/×2 vs. blanket ×2 contradiction — blanket ×2 wins; GDD fixed in v1.2), no stages, Shears kill for 100% refund.
- **Sap bleed (C.3):** Leacher 2/s (capped at wave reward; resolves the GDD C.2 "4/s" vs. C.3 "2/s" contradiction — 2/s wins, GDD fixed in v1.2); any Feral within 3 tiles of a Root Node drains 1/s; kill refunds 50% stolen + drops organs.
- **Resolutions (C.4):** kill / Shears / Lantern revert (one full wave within 2 tiles → back to normal Ancient) / rot-feed 30 Compost (**only while Fertility <60%**, C.4) → wild Spire hybrid (~40% success, C.9) / let it run.
- **Guardrails (C.8):** cap 3 active (dream B → 4; 4th trigger → +10% Fertility instead); same-archetype pair merges into **Brood** (1.6× HP, both drops); Feral-on-Root-Node blocks node but never fully soft-locks; Feral+Spore Thief courier case.
- **Choir synergy (C.6):** Soloist prefers Feral archetype organ when any Feral alive; wave-10 echoes spawn as mini-Ferals (half HP, no contagion) when Fertility >70%.

### 3.10 Wave director & seasons (§4, §11, Appendix B)

- `WaveDirector`: data-driven wave list (composition, vents, pressure flag, dream triggers, escort/echo rules). Season schedule from map bias: Heartwood = Eternal Summer (fixed), others per §11 table.
- Season turn at waves 4 and 8 boundaries (map-dependent): modifiers escalate, surviving piles → Rot tiles. (The Crown, post-MVP, loops the season schedule instead of a fixed 4/8 turn.)
- Pressure waves (4, 8, 10): economy-targeting compositions (GDD §11/Appendix B).
- `DreamEvent`: after-wave script (Appendix B) → two-option modal; options apply `RunModifiers` (boons/curses: growth+, Fertility start+, composition reveal, extra samples, Sap Level+, Enraged Soloist params, Feral cap+). Modifiers are objects the sim queries — not hardcoded branches.
- **First-loss mercy:** losing to the Soloist once re-fights from wave 11 with +20 Sap (Appendix B) — a full `RunState` snapshot (§5) is written at the wave-11 boundary; restore is bit-identical.
- **Endless "The Long Night"** (§11, post-1.0): same director, season schedule = none, Fertility init 80% +2%/wave, **capped at 100%**. The >80% nightmare guard (C.1) is armed **from wave 2** (Fertility crosses 80% at wave 1's +2% tick), so the guard fires every wave by design; Maw consumption is the only reliable Fertility sink (guard kills vent −15% each).

### 3.11 Soloist boss (Appendix B)

- 300 HP, walks lane, ignores branches, immune to knockback.
- **Copy mechanic:** at 100/60/20% HP (Enraged: every 10% → 4 rewrites) copies the player's single highest-DPS **organ** (A.9 rule — never a full hybrid); prefers a live Feral's archetype organ (C.6). Sim tracks `PlayerHighestDpsOrgan` + `FeralArchetypeOrgan` for the boss to read.
- Escort squads of 8 Cinderlings at 60%/20%.
- Death → giant corpse pile → auto-compost 60 Compost + 3 Seeds (dream B → 5) + drops any two table organs the player is missing (GDD §6.1).

### 3.12 Tools (§8, §9)

- `ToolBelt`: all seven tools always carried; per-hero attunement set (−30% cooldown, +50% effect); meta trims are bounded separately: **−30% attunement + up to −20% Grove trim = −50% combined cap** (GDD §8/§14 v1.3 formula — additive, meta alone never exceeds −20%).
- Each tool = cooldown + targeting mode + effect: Sickle (AoE harvest at cursor), Shears (cut branch/organism/Feral, 50%/100% refund), Graft Knife (field graft, 1/wave), Lantern (placed zone: slow/reveal/block Feral), Wheelbarrow (drag corpse), Rain Calling (season modifier override), Seed Cache (bank a seed's next cost).
- Cooldowns tick only during Combat (tending is frozen — tools are wave-tempo resources). Consequence (resolves GDD C.9's "longer than a tending phase" comparison, which is meaningless under frozen tending): a 90s cooldown ≈ 1–2 combat waves, so Lantern revert is a deliberate tempo investment, never free every wave.

### 3.13 Tree Mood (§5)

`TreeMood` is a sim-owned system — Mood is **mechanical**, not just audio garnish (GDD §5: mood "passively buffs or debuffs all organisms — a global risk meter the player steers").

- Mood = pure deterministic function of (Sap Level %, Fertility, Season); exposed for the HUD and read by `AudioDirector` (§4.2).
- Proposed default state machine (data-driven via `data/mood.json`, tunable). Bands are **ordered and disjoint** — evaluate top-down, first match wins (v1.3: the old Wary/Afraid/Dormant definitions overlapped):
  - **Dormant** — Sap Level <30% → −20% attack RATE and −25% growth speed.
  - **Afraid** — Sap Level 30–69% → all organisms −10% attack RATE.
  - **Thriving** — Sap Level ≥70% AND Fertility in the 40–60% band → all organisms +10% attack RATE.
  - **Wary** — otherwise (Sap Level ≥70% with Fertility outside the 40–60% band) → no modifier.
  - Season folds into the bands post-MVP (map-bias tint); MVP mood is a pure function of (Sap Level, Fertility).
- Modifiers apply sim-side in `DamagePipeline` (RATE) and `GrowthSystem` (growth speed); audio only reads the state. Exact bands/numbers are a tuning target — ship defaults, not hardcoded constants.

### 3.14 Deterministic RNG & determinism contract

- `Rng` = seeded xoshiro/PCG per run, split into **named streams** derived from the run seed (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`) so one system's draw count can't shift another's randomness — keeps balance sims and weekly challenges stable across content changes.
- Every stochastic system (25% secondary drops, wild-graft rolls, rot-feed 40%, nightmare-guard target pick) draws from its stream. No `System.Random` unseeded anywhere in sim.
- **Determinism contract:** same seed + same build + same `GameCommand` sequence → identical final state hash. Sim rule code uses only `+ − × ÷ sqrt` and table lookups — no transcendentals, no platform-dependent float paths. MVP contract is same-platform; cross-platform (Switch 2/tablet) verification is a pre-1.0 gate for the weekly challenge (§11).

---

## 4. Presentation Layer (Godot, 2.5D)

### 4.1 Scene & rendering

- Godot 4.x, 3D scene at an angled orthographic-ish camera (2.5D): flat tile grid rendered via `MultiMesh`/instanced quads with the painterly tile art; entities as billboard sprites or 3D cutouts from the `assets/` concept sheets (needs a sprite-sheet cut pass — see §9 open questions).
- `ViewSync`: one node per sim entity, transform interpolated per frame; pooled views for projectiles/enemies/corpses.
- **Soil is the star visual (§15 readability):** fertility drives a full-map soil tint + per-tile rot decals; corpse piles are visible mesh/sprite stacks that visibly rot (pillar: "Growth is the star juice", §12).
- Organism growth = sprite/scale stage swaps with sprout/unfurl/wilt VFX (GPUParticles: spores, ash, ember-orange Feral veins).
- Feral identity per C.7: desaturated body, ember veins, floating stolen-Sap gauge, craving icon states (gray pulse = triggered, flicker gray-orange = At Risk).

### 4.2 Audio director (§12)

- `AudioDirector` autoload: tree drone stem whose **key/mode shifts with Tree Mood** (Thriving/Wary/Afraid/Dormant); tape-hiss layer mixed by Sap Level (music literally decays); enemy waves silent except Choir singing stems; Feral pre-mutation sub-bass cue tied to the drone going minor (C.7).
- Mood = pure function of (Sap Level, Fertility, Season) — sim exposes it (§3.13), audio just reads it; the mechanical organism buffs/debuffs are sim-side, not audio-side.

### 4.3 UI (grown-not-drawn, §12)

- HUD: Sap, Compost, **giant Fertility meter**, Sap Level, wave preview/scouting, tool belt (7 slots + cooldowns), sample rack (6 slots), Feral chips + count (C.7), Tree Mood indicator.
- Scenes: GraftBench (sample drag → combo preview via `DpsCalculator` + hybrid table), DreamModal (two-option, impressionistic text), Codex (discovered hybrids, persistent).
- UI kit from `art_prompts/17_ui_kit.md` — seed-pod buttons, bark panels.

### 4.4 Input abstraction

`InputMapper` produces `GameCommand`s (cursor world pos, tool select, plant/prune/feed/graft/ready). Mouse+hotkeys 1–7 for MVP; the command layer is the seam for tablet/Switch 2 (and Twin Seeds split-control, post-launch, §8).

---

## 5. Persistence (§5, §14)

- `user://saves/grove.json` — meta-save: Seeds, seed-pool unlocks, tool cooldown trims, companions, Codex discoveries, win count / grove-health visual state, and **Tree memory**: per-map branch-lattice shapes persist between runs (§5 "The Tree Remembers") — the map JSON is a template, the save overlays player-shaped walls.
- `user://saves/settings.json` — audio/video/keybinds.
- **`RunState` is a fully serializable aggregate** — grid + branch lattice, all entities (organisms, enemies, piles, rot tiles, projectiles), wallets, Fertility, Feral state machines, dream choices, season state, and **RNG stream positions**. The wave-11 mercy checkpoint (§3.10) is a versioned JSON snapshot of it; restore is bit-identical. Runs are otherwise ephemeral in-memory. Grove sharing / leaderboards (post-1.0) get a separate server-side schema.

---

## 6. Testing & Balance Tooling (§15 deliverables)

`tests/Bloomfall.Sim.Tests` (xunit, no Godot needed):

| Suite | What it proves |
|---|---|
| GraftTable | All 45 combos resolve with correct stats/costs; unordered-pair keying; wild roll distribution ≈ 60/30/10 under seed |
| DpsGuardrails (A.9) | Every hybrid ≤16 raw DPS; ≤24 effective vs reference wave (12 ground); conditional spikes ≤22; Sap conversion ≤8/wave; crit cap +100% |
| Economy | Trickle yields 7–11 Sap/wave; pile yields (8 decay / 12 harvest / Maw 1.5×); feeding 10/stage; leak damage table; wave rewards +30→+90 |
| Fertility | Band→multiplier mapping; >60% rot bloom; >80% nightmare guard fires exactly once per wave |
| Contagion (C.5) | Same seed + same board → identical At-Risk set and Feral outcomes; Lantern blocks radius; cap/brood/merge rules |
| Determinism | Same seed + same bot input → identical final state hash across two full 12-wave runs; wave-11 mercy snapshot restores bit-identical |
| Data integrity | All `data/` files load with schema validation; referential integrity (every wave enemy exists in `enemies.json`, every drop-table organ in `organs.json`, 45 hybrid pair coverage, dream effect ids exist in `RunModifiers`) |
| Run flow | Soft-lock guard triggers; first-loss mercy resumes at wave 11 with +20 Sap; boss escort/copy thresholds |
| Headless auto-play | Naive bot completes 12 Heartwood waves — smoke test + balance telemetry |

`tools/BalanceExport` → CSVs: corpse→Compost yields, trickle rate, growth multipliers, leak damage, feeding costs = **the §15 economy spreadsheet deliverable**, regenerated from live sim data so it can never drift.

---

## 7. Performance Notes

- Sim is trivially cheap: ≤ a few hundred entities, BFS flow field over ~1–2k tiles on change only. No jobs/multithreading needed.
- Godot side: pooled views, MultiMesh for ground, no per-frame string lookups or allocations in `ViewSync`; enemies move via sim transforms (no CharacterBody3D physics).
- 60 Hz fixed tick with interpolation keeps logic deterministic regardless of render FPS.

---

## 8. Milestone Plan

| # | Milestone | GDD coverage | Exit criterion |
|---|---|---|---|
| M0 | Project skeleton: sln, Godot project + Sim lib ref, CI (build + xunit + data-integrity checks), grid render, flow field, Cinderlings walk North vent → Heartwood, leak damage, Sap Level | §5, §10 | You can watch a wave march and lose HP |
| M1 | Plant & kill: Root Node placement, Bulb+Thorn, projectiles, corpse piles, Sap/Compost wallets, wave-1 loop, **sprite-sheet cut pass for Bulb/Stalk/Maw + Cinderling/Husk (§9 art risk — budgeted here, not M7)** | §6, §7 | Wave 1 playable end-to-end with production sprites |
| M2 | Fertility gamble: meter, rot tiles, Sickle, feeding + growth stages, band multipliers, Corruptor soil poison | §7.1, wave 4 | The core tension loop exists |
| M3 | Run structure: WaveDirector, tending phase (frozen sim + Ready + action matrix), vents, Eternal Summer, wave rewards, soft-lock guard, RunState snapshot/restore | §4, Appendix B | Full 12-wave Heartwood run loop |
| M3b | Enemies & dreams: all 6 MVP enemy behaviors (fast swarm, armored, air, burrow, steal, poison — Siege Bellow's knockback roar is post-MVP), dream framework + 3 dreams | §4, Appendix B | Full Heartwood roster + dream script live |
| M4 | Grafting: sample rack + drop table, bench scene, 12 MVP grafts (A.7), Graft Knife field graft, Codex stub, socket UI | §6, A.7 | Signature mechanic live |
| M5 | Ferals: trigger set (toxic soil, over-feed, contagion, nightmare guard), Gnasher + Leacher, sap bleed, Lantern revert, brood/cap | Appendix C | Rot has teeth and a payout |
| M6 | Boss & endings: Soloist copy + escorts + wave-10 echoes, win = Seeds, first-loss mercy, 5 tutorial beats | Appendix B | Complete vertical slice |
| M7 | Meta & polish: grove save + Tree memory, menus, companions stub, AudioDirector (mood drone/hiss), juice pass, BalanceExport CSVs, playtest tuning | §14, §12 | MVP ships |

**Post-MVP content order** (all data-driven, no architecture changes): Fogmire Roots (season-turn lesson, §11) → full 45-graft table + wild grafts → Bloomwreck/Sporetyrant → Glass Wastes → Ashen Fields → The Crown (z-axis grid) → Old Bram/Isha heroes → Twin Seeds → Long Night → weekly challenges → Grove sharing.

---

## 9. GDD Risks → Architectural Mitigations (§15)

| GDD risk | Mitigation in this architecture |
|---|---|
| Grafting combinatorial balance | Hand-authored `hybrids.json` first; A.9 DPS suite runs in CI; wild grafts are flavor-only (A.8) |
| Fertility readability | Sim exposes every hidden state; giant soil tint + meter are rendering requirements, not polish |
| Path-maze + mutation overlap | Root Nodes fixed; only branches/Maws touch the flow field; mutation never invalidates pathing |
| Complexity load | Phase-frozen tending + deterministic telegraphs (craving icons, At-Risk marks) + tutorial serialization via data |
| Economy unverifiable without spreadsheet | `BalanceExport` CSVs + xunit economy suite generated from the same JSON the game reads |

**Architecture-specific risks:**
- *2.5D art pipeline:* concept JPEGs are not sprites. Need a cut/rig pass (sprite sheets per frame×stage×organ, or 3D cutouts). Budget it in M1, not M7.
- *Sim/view desync:* single source of truth = sim; views are read-only projections. Never let UI mutate sim state directly except through `GameCommand`s.
- *Data drift:* one canonical `data/` folder, sync script into the Godot project, tests load the same files; the sim validates every data file at load time (schema + referential integrity) so malformed content fails fast with a clear error instead of corrupting a run.

---

## 10. Open Questions

1. **Tile resolution & camera angle** for 2.5D (e.g., 64px tiles at 60° pitch?) — decides sprite scale and the Crown's verticality readability.
2. **Art pipeline:** billboard sprites vs. 3D cutouts vs. hand-drawn 2D-over-3D planes. Concept sheets exist (`assets/`); production sheets don't.
3. **Music implementation:** stem-based adaptive audio (recommended, matches §12) needs a composer early — the drone/mood system is a core pillar, not garnish.
4. **Switch 2 / tablet input:** command abstraction is in place from M0; actual layout work is post-MVP.
5. **Grove sharing backend** (post-1.0): out of scope until 1.0, but the save schema should keep run/grove blobs separable for sync.