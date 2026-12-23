---
story-key: M3-005-dream-framework-three-dreams
step: 2
subject: PROGRESS/stories/M3-005-dream-framework-three-dreams/story.md + PROGRESS/stories/M3-005-dream-framework-three-dreams/story-plan.md
subject-revision: 7d73de1 + abeb4195 + fea8f1ad
evaluated-at: 2026-12-23 23:45
---

# Story Evaluation: M3-005-dream-framework-three-dreams

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** story.md carries story/context/AC/constraints; story-plan.md
   adds restatement, 9 refined ACs, scope in/out, touchpoints, dependencies, 6 risks,
   and a test strategy. All sections present.
2. **Testability — PASS.** Every AC maps to a test or explicit mechanical check: AC 1/4
   (data pins + per-option effect pins in DreamTests), AC 2 (trigger→pending wiring for
   waves 2/6/10), AC 3 (phase gating + unknown-id + double-choice rejections), AC 5
   (feral cap queryable, pinned 4 vs default 3), AC 6 (Codex stub + checkpoint
   round-trip), AC 7 (identical state hash, Rng positions unchanged), AC 8 (dotnet build
   + headless Godot boot), AC 9 enumerates the test surface.
3. **GDD alignment — PASS.** Appendix B (GDD lines 449–457) verified verbatim against
   plan AC 1: Dream A +20 Sap / grow +1 stage faster / Fertility starts +10%; Dream B
   reveal Wave 7+ / first Spore Thief wave +2 Organ Samples; Dream C Heartwood +15 Sap
   Level / Enraged Soloist 40% start HP, rewrite every 10% HP (4 vs 3), 5 Seeds.
   §10 dream interaction (line 544) ties Feral cap 3→4 to the wave-10 dream's Option B;
   CONSISTENCY_AUDIT resolves both contested numbers ("Dream-10 Option B → 5 Seeds",
   line 89; "Feral cap 3 (4 under Dream B curse)", line 90) and ARCHITECTURE §3.11
   (line 195) agrees ("dream B → 5"). Plan pins 5 Seeds + cap 4 per the audit, not the
   raw §10 "doubles" (3→6) reading — correct. GDD line 183 (boons/curses/Codex lore),
   line 283 (§15 "3 scripted dreams"), line 422 (first dream after Wave 2) all align.
4. **Architecture alignment — PASS.** §2 layout confirmed (ARCHITECTURE lines 49–50:
   `Waves/… DreamEvent.cs, RunModifiers.cs`; line 57: `Scenes/… DreamModal.tscn`;
   line 49: `Grafting/… CodexLog.cs`). §3.1 phase matrix row "Dream choice (when
   scheduled): Scouting ✗ / Combat ✗ / Tending ✓" (line 98) matches AC 3; boundary rule
   "dream event fires if scheduled" (line 102) matches AC 2. §3.10 line 186
   ("modifiers are objects the sim queries — not hardcoded branches") is mirrored in
   AC 4. §5 line 255 (RunState includes dream choices; grove.json meta-save) matches
   AC 6. §9 line 271 (dream effect ids exist in RunModifiers) matches AC 9 data
   validation. DreamModal.tscn stays in Bloomfall.Game (build-verify only), Sim stays
   net8.0/zero-Godot; all dream numbers live in `data/dreams/heartwood.json`.
5. **Scope — PASS.** One task-sized story: populate one JSON stub, one new modifier
   object, one command, pending-dream state, one loader, a minimal Codex stub, one
   scene, tests. Future-system consumption (Feral cap → M5-001, Enraged Soloist →
   M6-001, Spore Thief drop wiring → M3-004 rules), real Codex UI (M4-003/M7), other
   maps, and modal polish are explicitly Out. No hidden mega-feature; risk 6 (meta-save
   scope creep) is acknowledged with a pin-file-shape-in-step-3 hedge.
6. **Determinism — PASS.** AC 7: no RNG in dreams; same command sequence → identical
   state hash. M3-002's emission is already "pure list append, no RNG" (Sim.cs:990–995);
   the test strategy pins Rng positions unchanged across a dream choice. No unseeded
   `System.Random`; no transcendentals introduced.

## Step-1 open questions — verified

- **Risk 1 (Ready-with-pending-dream):** GDD is silent; the plan's pin (block Ready
  until the pending dream is resolved, no silent default) is sound — it forces the
  choice ("teaches by occurrence"), is deterministic, and Tending is player-paced
  (§3.1: frozen sim, "pauses until Ready"), so there is no timeout hazard. The
  auto-pick-Option-A alternative would be a silent default. Endorsed; step 3 pins it.
- **Risk 2 ("Fertility starts +10%" mid-run):** the dream fires after wave 2, so
  "starts" cannot mean run-start Fertility (20%, GDD line 413). The plan's
  baseline-shift interpretation with mechanics (baseline shift vs. immediate +10
  points) decided in step 3 with a pinned test is the right level of hedging; AC 4
  already pins `fertility_start_shift = +10%` as a queryable modifier.
- **Risk 4 (checkpoint envelope):** verified `RunCheckpoint.cs` directly. Restore has a
  strict schema-version equality gate (line 216: only `CurrentSchemaVersion = 1`
  accepted), but the envelope embeds `RunState` wholesale (line 177) through
  System.Text.Json — missing JSON fields deserialize to property defaults, so an
  additive dream-state field rides v1 cleanly. CheckpointTests pin round-trip equality
  and hash format, not literal hash values, so M3-003 tests do not break. The envelope
  doc comment (lines 90–91) explicitly anticipates "later dream-content state (M3-005)".
  The plan's conditional recommendation is sound; verification supports **keep v1**.
  Step 3 still pins it, as the plan says.
- **Wave-8 pin verified:** `data/waves/heartwood.json` carries spore_thief only on wave
  8 ("The Thief", 4 Spore Thieves) — plan AC 4's "first Spore Thief wave = wave 8" is
  correct, and wave data already has `dream: true` on waves 2/6/10 (read-only per plan).
- **M3-002 pins exist:** `WaveDataTests.DreamTriggers_Waves2610` (line 250) and
  `WaveDirectorTests.DreamEvents_OnlyAfterWaves2610` (line 181) confirmed; the plan's
  regression-filter command targets the right test.

## Notes for implementer

1. **Naming correction vs. story.md draft:** story.md draft AC 1 says "Dream B's Feral
   cap 3→4". The plan correctly attributes the cap raise to the wave-10 dream (plan's
   "Dream C") Option B per GDD §10 line 544. CONSISTENCY_AUDIT line 90's "Dream B
   curse" means Option B of the wave-10 dream, not the wave-6 dream. Follow the plan's
   Dream A/B/C = waves 2/6/10 labeling.
2. **5 Seeds, not 6:** §10's "doubles Soloist seed payout" (3→6) is superseded by
   Appendix B ("drops 5 Seeds") as resolved in CONSISTENCY_AUDIT line 89 and
   ARCHITECTURE §3.11 line 195. Do not "fix" the pin to 6.
3. **Standard Soloist rewrites = 3** at 100/60/20% HP (GDD line 444); Enraged = every
   10% HP lost → 4 rewrites (40%→0%). Both numbers are in plan AC 4; keep them distinct
   in tests (default 3 vs. enraged 4).
4. **RunState property count:** the brief's knowledge entry says "17 RunState
   properties"; RunState.cs currently exposes 19 settable properties. Behaviorally
   irrelevant — `Capture` embeds `sim.State` wholesale, so new dream fields are captured
   automatically; no RunCheckpoint.cs code change is expected beyond a doc comment.
5. **Codex lore reconciliation:** GDD line 183 lists "boons, curses, or Codex lore"
   while Appendix B has only boon/curse columns. The plan's reading (each choice
   records a Codex lore entry alongside its mechanical effect, AC 6) is a sound
   reconciliation; keep the stub minimal per Risk 6.
6. **Godot smoke hygiene (AC 8):** run `dotnet run --project tools/SyncData` before the
   headless boot (AGENTS.md stale-assembly checklist; brief's verification commands
   already carry this). macOS has no `timeout` — use `cmd & pid=$!; sleep 5; kill $pid`.
7. **Command convention:** `GameCommandChooseDream` should follow the existing
   record-struct + rejection-enum + outcome-struct pattern in `GameCommand.cs`
   (PlantRejection/ToolRejection/FeedRejection precedent) with a deterministic
   first-failure reason order (phase → unknown dream → unknown option → already-chosen).

VERDICT: APPROVED — PROGRESS/stories/M3-005-dream-framework-three-dreams/story-evaluation.md