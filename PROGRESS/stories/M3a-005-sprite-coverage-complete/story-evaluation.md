---
story-key: M3a-005-sprite-coverage-complete
step: 2
subject: PROGRESS/stories/M3a-005-sprite-coverage-complete/story.md + PROGRESS/stories/M3a-005-sprite-coverage-complete/story-plan.md
subject-revision: c0e08ca + 5a17c00b + ed7dc537
evaluated-at: 2026-12-25 09:43
---

# Story Evaluation: M3a-005-sprite-coverage-complete

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/AC/constraints; story-plan.md restates, pins D1–D8, gives 6 ACs, explicit scope in/out, touchpoints, dependency pins (M3a-003 done), 7 risks with mitigations, and a test strategy. Every worklog flag (D4, D8) is addressed here.
2. **Testability — PASS.** Each AC maps to a check: AC1/AC2 → disk-existence + 96×96 pins in new `SpriteCoverageTests` (RepoRoot-walk pattern); AC3 → source-text pins (ViewNodeBindingTests pattern) + step-6b GUI smoke; AC4 → data-driven integrity test over canonical `data/` JSON; AC5 → screenshot + log evidence under `PROGRESS/shared/…`; AC6 → build/test/headless-boot/deterministic-cut gates. No untestable ACs.
3. **GDD alignment — PASS.** Growth stages s0–s3 = Sprout→Ancient (GDD §6 line 126; `FeedOrganism` cap 3); feeding 10 Compost/stage verified at `data/fertility.json` line 26 (`compost_per_growth_stage: 10`); §10 roster matches the 7 wave-reachable ids; §15 MVP wording ("3 Frames / 6 enemies + Soloist") is reconciled by D3's data-driven superset (see below). N2 soloist conflict handled by D8 (see below). No numeric contradictions.
4. **Architecture alignment — PASS.** `Bloomfall.Sim` untouched (view/assets/tools story); numbers stay in `data/` (feed cost read from fertility.json, not hardcoded); ARCH §4.1 "sprite/scale stage swaps" is exactly what AC 3 wires; ARCH §9 art-pipeline risk is the budgeted pass; M3a-003 pins (YBillboard `FixedY`, `PixelSize` = world-units-per-texel, `SpriteQuadOffset (0,48,0)`, guarded `SpriteTextures`) are carried into the plan's touchpoints. QA hook seeds state directly — sanctioned test-hook exception per M3-004/M3a-004 probe precedent, and it goes through real `GameCommandFeedOrganism` for the growth step.
5. **Scope — PASS.** 22 new PNGs (20 frames − 3 existing s0 + 5 enemies), cut.py SHEETS/REGIONS extension, SpriteTextures fallback, OrganismViewNode/ViewSyncNode re-pick, one Boot QA hook, new/extended Game tests. One task-sized; no hidden mega-features (corpse piles, projectiles, organ-graft variants, feral sprites, phase swaps explicitly out).
6. **Determinism — N-A.** No new sim RNG or rule code; `--sprite-qa` seeds a fixed enemy set with a deterministic feed sequence; cut.py determinism is enforced by the double-run sha256 gate (AC 6).

## Pinned-decision rulings

- **D1 (extend cut.py): APPROVED.** Verified current cut.py: 2 sheets (`Organism_Frames.jpeg`, `The_Ashen_Basic_Roster.jpeg`), 5-entry REGIONS (bulb/stalk/maw s0, cinderling, husk), Pillow-only, committed region table, sha256 printout. Extending it is the natural deterministic production path; a new manual tool would duplicate the M1-004 pipeline. M1-004 Risk-2 lesson (generous boxes + trim, tighten after eyeballing) is correctly carried.
- **D2 (stem convention): APPROVED.** Verified `SpriteRegistry.PathForFrame` emits `frames/<id>_s<stage>.png` and `PathForEnemy` emits unsuffixed `enemies/<id>.png` — the plan's layout is exactly what the registry already emits; no registry change needed.
- **D3 (5 frames × s0–s3 = 20, superset of the story's 12): APPROVED, right-sized.** Verified: `data/frames.json` carries 5 frames (bulb, stalk, maw, bloom, spire); `Boot.cs` AC-3 comment cycles the selected frame bulb→stalk→maw→bloom→spire in frames.json order; `Sim.PlantOrganism` (Sim.cs line 540) accepts any catalog frame. Since `F` can plant any of the 5 and AC 4 walks frames.json, 5×4 coverage is the correct target — a 12-sheet cut would leave bloom/spire rendering the placeholder in a normal run, contradicting the story's "nothing renders as a fallback" intent. Marginal cost is 8 extra PNGs from sheet columns that already exist; GDD §15's "3 Frames" is MVP-floor wording, and the canonical data catalog governs.
- **D4 (siege_bellow pinned exception): APPROVED — exception defensible, AC refinement already made.** Verified: `data/enemies.json` has 8 ids; `data/waves/heartwood.json` waves 1–12 spawn only cinderling, husk, corruptor, ash_moth, burrower, spore_thief, soloist — siege_bellow appears in no wave; ARCHITECTURE §8 M3b line 295 explicitly says "Siege Bellow's knockback roar is post-MVP"; no siege_bellow figure exists in `assets/` (roster bottom row is the 6 MVP bodies). The plan's AC 4 already refines the story's "every enemy id" wording to "every enemy id except the pinned exception {siege_bellow}" with a pinned comment — that is the correct resolution, not a silent gap. When M3b makes it spawnable, the exception list shrinks naturally.
- **D5 (s0 fallback + warn; stage re-pick): APPROVED.** Verified both claims: `SpriteTextures.Get` caches per (kind,id,stage) and returns null on miss with no fallback today; `OrganismViewNode` picks its sprite only in `_Ready`, and `ViewSyncNode.SyncViews` sets `GrowthStage` only at node creation — so stage swaps are genuinely unrenderable today, which is the story's core defect. The plan's cache-poisoning caveat (fallback must not overwrite the s{stage} cache entry) is a sharp catch and must be kept.
- **D6 (PNGs in res/sprites, .import committed): APPROVED.** Verified existing sprites commit `.import` files alongside PNGs, and SyncData's territory is `data/` → `res/data` only (AGENTS.md). Risk 4 (committed-vs-generated import drift) is already flagged for step 7.
- **D7 (`--sprite-qa` hook): APPROVED.** Verified the `--scripted-loop` precedent at Boot.cs line 205 (`OS.GetCmdlineUserArgs().Contains(...)`); mirroring it is the sanctioned pattern. The exact seeding seam (vent spawn path vs direct `State.Enemies`, Compost grant mechanics) is correctly deferred to step 3 (plan Risk 5).
- **D8 (soloist sheet over N2): APPROVED with note.** CONSISTENCY_AUDIT N2 reconciled the *prompt* to a "squat, bulbous Bulb-frame" Soloist, but `assets/Soloist_Combat_Phases.jpeg` (verified present) is the canonical source art the story mandates cutting from; the sheet shows a tall scythe warrior. Sheet-governs is defensible for an art pipeline (the readable-silhouette bar at 64 px governs, not the prompt reconciliation). Note: this is a real doc-vs-art divergence — record the resolution in `PROGRESS/knowledge/` (and optionally a CONSISTENCY_AUDIT follow-up row) so M6-001 phase swaps don't re-litigate it. Not blocking.

## Notes for implementer

- Keep the cache-poisoning rule from D5: the s0 fallback result for key (frame, sN) must be cached under its own key, not overwrite the s{stage} entry semantics; a missing s0 itself still falls through to the placeholder quad path.
- AC 3's "no magenta placeholder in a normal run" is satisfied by the guarded `SpriteTextures` load + placeholder quad (M0-003 bug-1 trap); don't regress the placeholder-quad-draws path.
- `cut.py` region boxes: M1-004 Risk 2 materialized as row-2 neighbor bleed — after the first cut, eyeball the contact sheet before committing; the step-6b montage review is the readability gate.
- Suite-count bookkeeping: Game.Tests is 107/107 today; record raw vs probe-excluded counts if QA probes are used (M3a-004 deviation pattern).
- Stale-assembly checklist (AGENTS.md AC 3) applies to the step-6b GUI run: SyncData → build → fresh assembly/binary launch.