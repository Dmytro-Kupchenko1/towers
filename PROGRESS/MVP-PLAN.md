# BLOOMFALL MVP Plan — Scope, Story Breakdown, Sequencing

**Author:** game-dev architect (orchestrator) · **Date:** 2026-12-20
**Spec baseline:** GDD v1.3 (`9f802a8`), ARCHITECTURE v1.3, CONSISTENCY_AUDIT complete.
**Code baseline:** M0 skeleton — sln, Boot, TickClock, Rng, RunState (wallets), CI, ArchitectureTests. Build green, 11 tests. `Sim.Step`, `FlowField`, `WaveDirector`, `Organism` are stubs; `data/` is half-skeleton.

---

## 0. How to read this

- §1 defines **what MVP is** (and isn't) — arbiter for scope disputes is GDD §15 + the audit's verified-consistent ledger.
- §3 is the **story breakdown**: 27 stories, keys per `PROGRESS/README.md` convention. Each has a `PROGRESS/stories/<key>/story.md` intake (state `todo`); step 1 refines acceptance criteria into `story-plan.md`.
- §4 is the **sequencing plan** (parallel waves + critical path).
- Milestone definitions/exit criteria: ARCHITECTURE §8 (unchanged; this plan splits them into stories, doesn't renumber).

---

## 1. MVP scope definition

### 1.1 In scope (GDD §15, Appendix B, ARCH §1.6/§8)

| Area | MVP content |
|---|---|
| Map | **The Heartwood** only: 24×16 flat grid, one ring of 8 Root Nodes, 2 lanes, 2 vents (North/East), Heartwood 100 Sap Level, Fertility starts 20%, **Eternal Summer** (fixed season — no season turns). |
| Hero | **Maren** only (attuned: Sickle, Prune Shears, −30% cd / +50% effect). Full **seven-tool belt** carried from wave 1 (§8/§9). Sickle/Shears/Graft Knife/Lantern are tutorial-critical; Wheelbarrow/Rain Calling (hazard-clear on fixed-season maps)/Seed Cache implemented but secondary. |
| Frames | **Bulb, Stalk, Maw** in play. Bloom/Spire data-ready (Spire surfaces via rot-feed C.4; Bloom post-MVP). |
| Organs | All **9** (Thorn, Lash, Spit, Hum, Leech, Lure, Beacon, Rootlock, Eye). |
| Grafts | **12 MVP grafts** (A.7) playable via bench + Graft Knife field graft. Full **45-combo table + wild-graft rules** data-ready (A.8); A.9 DPS guardrail suite enforces caps in CI. |
| Enemies | **Cinderling, Husk, Ash Moth, Burrower, Corruptor, Spore Thief** + **Soloist** boss. §6.1 sample drop table (first-kill guaranteed primary, 25% secondary). |
| Run | **12 waves**, rewards +30→+90 Sap, pressure waves **4/8/10**, 3 scripted dreams (after waves 2/6/10), first-loss mercy (wave-11 refight +20 Sap), soft-lock guard (+5 Sap/10s). |
| Economy | Full §7.1 numbers: Sap trickle 1/8s combat-only; corpse piles (45s decay → 8 Compost +4% Fertility; Sickle 12 + age-prorated Fertility; 90s/turn → Rot tile; Maw 1.5× no Fertility); feeding 10/stage, over-feed >40/tending; fertility bands ×1.0/×1.25/×1.5/×2.0; Leech conversion capped 8 Sap/wave/hybrid; Heartwood regen +1/15s ≤60% Fertility (tuning target). |
| Ferals | **Gnasher + Leacher** archetypes (HP ×2, no stages). Live triggers: **toxic soil, over-feed, contagion, nightmare guard** (C7 resolution). Resolutions: kill / Shears / Lantern revert / rot-feed 30 Compost (Fertility <60%, ~40% success → wild Spire hybrid). Cap 3 (Dream B → 4), brood merge. |
| Phases | Scouting → Combat → Tending (frozen sim, player-paced Ready) with the ARCH §3.1 action matrix and boundary rules. |
| Determinism | Seeded named RNG streams (`drops`, `wild-graft`, `rot-feed`, `nightmare-target`, `contagion`); same seed + commands → identical state hash; RunState fully serializable; wave-11 mercy snapshot bit-identical restore. |
| Tooling deliverables | **BalanceExport CSVs** (§15 economy spreadsheet: corpse→Compost yields, trickle, growth multipliers, leak damage, feeding costs) generated from live sim data; **headless auto-play bot** completing 12 Heartwood waves. |

### 1.2 Out of scope (explicitly deferred)

- **Maps:** Fogmire Roots, Glass Wastes, Ashen Fields, The Crown (z-axis verticality).
- **Heroes:** Old Bram, Isha, Twin Seeds (post-MVP; three heroes by 1.0).
- **Enemies:** Siege Bellow / knockback roar (audit M9).
- **Ferals:** Bloomwreck, Sporetyrant (data-ready); ancient-corruption trigger and wild-graft Feral Sprout spawn (later maps — audit C7).
- **Modes:** The Long Night, weekly mutation challenge, Grove sharing/leaderboards (post-1.0).
- **Seasons:** turning mechanics exist in the director (turns at 4/8 for other maps) but Heartwood is fixed-season; the season-turn rot lesson lands with Fogmire post-MVP.
- **Companions:** stub in meta-save only.
- **Full 45-graft playthrough / discovered-hybrid completionism:** table data-ready, only 12 in the slice.

### 1.3 Architectural scope rule (ARCH §1.6)

MVP is **architectural, not just content**: build the full system shapes (5 frames, 45 grafts, 4 Feral archetypes, 5 maps' data slots, season schedule, z-ready grid) — ship only the §15 slice. Nothing in the architecture is MVP-only; content gates via `data/`.

---

## 2. Milestone exit criteria (ARCHITECTURE §8 — unchanged)

| # | Milestone | Exit criterion |
|---|---|---|
| M0 | Skeleton → march | You can watch a wave march and lose HP |
| M1 | Plant & kill | Wave 1 playable end-to-end with production sprites |
| M2 | Fertility gamble | The core tension loop exists (wave 4 playable) |
| M3 | Run structure | Full 12-wave Heartwood run loop |
| M3b | Enemies & dreams | Full Heartwood roster + dream script live |
| M4 | Grafting | Signature mechanic live |
| M5 | Ferals | Rot has teeth and a payout |
| M6 | Boss & endings | Complete vertical slice |
| M7 | Meta & polish | **MVP ships** |

---

## 3. Story breakdown (27 stories)

Keys: `<milestone>-<NNN>-<slug>`; M3b stories carry M3 keys (key regex is `M[0-7]`), sequenced after M3-003.

| Key | Title | Milestone | Depends on |
|---|---|---|---|
| M0-001-data-driven-map-load | heartwood.json → MapGrid (root nodes, vents, Heartwood, lattice) + validation | M0 | — |
| M0-002-flow-field-enemy-march | BFS flow field, Ground movement, Cinderlings vent→Heartwood, leak damage, Sap Level, defeat | M0 | M0-001 |
| M0-003-godot-grid-view | GridRenderer + ViewSync: tiles, vents, nodes, marching enemies, Sap Level HUD | M0 | M0-002 |
| M1-001-sap-compost-wallets | SapWallet/CompostWallet/FertilityMeter, trickle 1/8s combat-only, wave rewards, §7.1 constants from data | M1 | M0-002 |
| M1-002-plant-organisms-root-nodes | Root Node occupancy, plant Bulb+Thorn for Sap, frames/organs data, phase action matrix | M1 | M1-001 |
| M1-003-projectiles-corpse-piles | Targeting, pooled projectiles, DamagePipeline, Thorn ~12 DPS, death → corpse pile formation | M1 | M1-002 |
| M1-004-wave-one-playable-loop | Wave-1 loop E2E + organism/enemy/pile views + sprite-sheet cut pass (Bulb/Stalk/Maw, Cinderling/Husk) | M1 | M1-003, M0-003 |
| M2-001-corpse-decay-fertility | CorpseDecaySystem: 45s decay (+8 Compost/+4% Fert), 90s→Rot tile, rot-tile 10s poison timer, fertility bands | M2 | M1-003 |
| M2-002-sickle-feeding-growth | ToolBelt (7 slots, combat-only cooldowns, Maren attunement), Sickle + Shears, feeding 10/stage, growth stages × band multipliers | M2 | M2-001, M1-002 |
| M2-003-corruptor-rot-wave-four | Corruptor walk-poison (pure rot), rot bloom >60%, waves 2–4 playable | M2 | M2-001, M0-002 |
| M3-001-phase-state-machine | Scouting/Combat/Tending, frozen tending, Ready, action matrix, boundary rules, wave preview | M3 | M2-002 |
| M3-002-wave-director-twelve-waves | waves/heartwood.json populated (12 waves, vents, pressure 4/8/10, rewards, dream triggers), spawn queues, Eternal Summer, soft-lock guard | M3 | M3-001 |
| M3-003-runstate-snapshot-restore | Full RunState serialization (entities + RNG stream positions), wave-11 snapshot, bit-identical restore test | M3 | M3-002 |
| M3-004-enemy-roster-behaviors | Husk armor, Ash Moth flying bezier, Burrower tunnel-past-first-line, Spore Thief slotted-organ steal → sample + drop on kill | M3b | M3-002 |
| M3-005-dream-framework-three-dreams | DreamEvent from dreams/heartwood.json, 3 dreams × 2 options as RunModifiers, DreamModal scene | M3b | M3-002 |
| M4-001-graft-table-dps-guardrails | hybrids.json all 45 combos + wild rules, GraftTable pair lookup, 60/30/10 seeded wild roll, DpsCalculator, A.9 suite (16/22/24, ≤8 Sap/wave, crit cap +100%) | M4 | M1-003 |
| M4-002-sample-rack-bench-grafts | SampleRack cap 6 + overflow, §6.1 drops, run-start Thorn+Lure, bench grafts (12 MVP grafts), Graft Knife field graft 1/wave, wave-3 Spit force-unlock | M4 | M4-001, M3-004, M2-002 |
| M4-003-bench-codex-socket-ui | GraftBench scene (drag → combo preview via DpsCalculator), Codex stub (meta-save), socket UI | M4 | M4-002 |
| M5-001-feral-triggers-gnasher-leacher | Triggers: toxic soil + over-feed; one-tending-phase mutation window; Gnasher/Leacher (HP ×2); C.3 bleed (Leacher 2/s capped at wave reward, 1/s near Root Nodes); kill refund 50% + organs; Shears 100% | M5 | M2-002, M3-001 |
| M5-002-contagion-lantern-revert | Contagion C.5 (At-Risk 2 tiles, Lantern blocks), wave-end windows; Lantern tool + revert C.4 (one full wave → normal Ancient); rot-feed 30 Compost → wild Spire hybrid ~40% (Fertility <60%) | M5 | M5-001 |
| M5-003-nightmare-guard-brood-cap | Nightmare guard (>80% full wave → rot-geyser Feral, kill vents −15% Fert + 15 Compost); cap 3 (Dream B → 4, 4th → +10% Fert); brood merge 1.6× HP | M5 | M5-001, M3-005 |
| M6-001-soloist-boss-copy-escorts | Soloist 300 HP, ignores branches, immune knockback; copy highest-DPS organ @100/60/20% (prefers live Feral organ, C.6); escort squads @60/20%; wave-10 echoes (mini-Ferals if Fert >70%); death → 60 Compost + 3 Seeds + 2 missing organs | M6 | M3-004, M4-001, M5-002 |
| M6-002-mercy-replay-tutorial-beats | First-loss mercy (refight wave 11 +20 Sap via snapshot); win = Seeds ×3; 5 scripted tutorial beats (plant/kill/harvest/feed/dream) | M6 | M3-003, M6-001 |
| M7-001-grove-save-tree-memory | user://saves/grove.json (Seeds, seed pool, Codex, win count); Tree memory: per-map branch-lattice overlay between runs; companions stub | M7 | M6-002 |
| M7-002-menus-hud-complete | MainMenu + Maren run setup; full HUD: giant Fertility meter, tool belt cooldowns, sample rack, Feral chips, mood indicator, scouting preview | M7 | M6-002 |
| M7-003-tree-mood-audio-director | mood.json bands (ordered/disjoint per audit C12) → sim-side RATE/growth modifiers; AudioDirector mood drone + tape-hiss by Sap Level | M7 | M2-002 |
| M7-004-balance-export-autoplay-tools | BalanceExport CSVs (§15 deliverable); headless auto-play bot completes 12 waves; Wheelbarrow/Rain Calling/Seed Cache finished; playtest tuning | M7 | M6-002 |

**Total: 27 stories** (M0×3, M1×4, M2×3, M3/M3b×5, M4×3, M5×3, M6×2, M7×4).

---

## 4. Sequencing plan

### 4.1 Parallel waves

| Wave | Stories | Gate to start |
|---|---|---|
| 1 | M0-001 → M0-002 → M0-003 (chain) | now |
| 2 | M1-001 → M1-002 → M1-003 → M1-004 | M0-002 done (M1-004 also needs M0-003) |
| 3 | M2-001 → {M2-002 ∥ M2-003}; **M4-001 starts early** (data+tests only) | M1-003 done |
| 4 | M3-001 → M3-002 → {M3-003 ∥ M3-004 ∥ M3-005} | M2-002 done |
| 5 | M4-002 → M4-003 | M3-004 + M4-001 done |
| 6 | M5-001 → {M5-002 ∥ M5-003} | M3-001 done (M5-003 also needs M3-005) |
| 7 | M6-001 → M6-002 | M5-002 + M4-001 + M3-004 done |
| 8 | {M7-001 ∥ M7-002 ∥ M7-003 ∥ M7-004} | M6-002 done (M7-003 may start after M2-002) |

### 4.2 Critical path (13 deep)

```
M0-001 → M0-002 → M1-001 → M1-002 → M1-003 → M2-001 → M2-002
        → M3-001 → M5-001 → M5-002 → M6-001 → M6-002 → M7-004
```

Everything else is slack/parallel capacity. If throughput is the constraint, the highest-leverage parallel pulls are M4-001 (early, wave 3) and M7-003 (early, after M2-002).

### 4.3 Per-story pipeline

Each story runs the existing SDLC pipeline (`.opencode/SDLC.md`): step 1 story plan → step 2 gate → step 3 TDD impl plan → step 4 gate → step 5 implement → step 6 review/PR. All stories are sim-first: xunit coverage lands with the code, `data/` changes are validated by the data-integrity suite.

---

## 5. Cross-cutting contracts (every story)

1. **TDD:** failing test first; sim logic verified headless (`dotnet test`), Godot code build-verified only (no editor here).
2. **Data-driven:** every number in `data/`; sim validates schema + referential integrity at load (fail fast, ARCH §9).
3. **Determinism:** stochastic systems draw from named `Rng` streams; no `System.Random`; rule code only `+ − × ÷ sqrt` + table lookups.
4. **Boundaries:** `Bloomfall.Sim` = net8.0, zero Godot (ArchitectureTests guard); views are read-only projections; UI mutates state only via `GameCommand`s.
5. **RunState serializable** always (mercy checkpoint depends on it).
6. **Phase discipline:** tending = zero tick advancement; cooldowns tick only in Combat.

---

## 6. Risks

| Risk | Mitigation |
|---|---|
| Grafting combinatorial balance | 45-combo table hand-authored first; A.9 suite in CI (M4-001); wild grafts flavor-only |
| Fertility readability | Sim exposes all hidden state; giant soil tint + meter are rendering requirements (M2/M7 stories) |
| 2.5D art pipeline (concept JPEGs ≠ sprites) | Sprite-sheet cut pass budgeted in **M1-004**, not deferred to polish |
| Data drift | One canonical `data/`, SyncData tool, tests load shipped files |
| Complexity load on player | Tutorial beats serialize the four live Feral triggers + one graft flow (M6-002); everything telegraphed |
| Scope creep | §1.2 out-of-scope list is the arbiter; post-MVP order fixed in ARCH §8 |
| Throughput (27 stories) | SDLC pipeline + parallel waves §4.1; critical path tracked |

---

## 7. MVP Definition of Done

- [ ] Heartwood 12-wave run playable end-to-end in Godot (Maren, full tool belt, dreams, Soloist, win = Seeds).
- [ ] All four tutorial Feral triggers live; Gnasher + Leacher with bleed/revert/rot-feed/brood/cap.
- [ ] 12 MVP grafts via bench + field graft; 45-combo table + wild rolls data-ready; A.9 suite green.
- [ ] §7.1 economy exact in tests; BalanceExport CSVs generated from live sim.
- [ ] Determinism: same seed + same bot input → identical state hash over two full runs; wave-11 mercy snapshot restores bit-identical.
- [ ] Headless auto-play bot completes 12 waves; CI green.
- [ ] Grove save + Tree memory persist between runs; menus + full HUD shipped.