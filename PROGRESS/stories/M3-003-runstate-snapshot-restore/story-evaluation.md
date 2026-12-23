---
story-key: M3-003-runstate-snapshot-restore
step: 2
subject: story.md + story-plan.md
subject-revision: 8e50fbf + 80134c49 + 563538bd
evaluated-at: 2026-12-23 14:50
---

# Story Evaluation: M3-003-runstate-snapshot-restore

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** Story, restated story, 8 acceptance criteria, scope
   in/out, touchpoints, dependencies, 6 risks/open questions, and a suggested
   test strategy are all present. Dependency ordering verified:
   `M3-002-wave-director-twelve-waves` is `state: done` (frontmatter read).

2. **Testability — PASS.** Every AC maps to an explicit test: AC 1 field-by-field
   mutate→restore equality; AC 2 byte-identical re-serialize + bogus
   `schema_version` throws; AC 3 N-draw identity across all five named streams;
   AC 4 hash equality on round-trip + inequality after single-field mutation;
   AC 5 wave-11 full round-trip with tick-by-tick hash window; AC 6 dual-run
   comparison (restored vs. never-paused) with projectiles in flight; AC 7 API
   callable from a test without internals; AC 8 build + existing
   ArchitectureTests guard. All tests are sim-level in
   `tests/Bloomfall.Sim.Tests` (xunit, no Godot) — runnable per AGENTS.md.

3. **GDD alignment — PASS.** The plan correctly re-points story.md's "GDD §15"
   reference: GDD §15 is "MVP Scope & Risks" (line 281); the first-loss mercy
   rule lives in Appendix B (line 463: re-fight from Wave 11 with +20 Sap) and
   ARCHITECTURE §3.10 (line 187). Wave 11 "Breath Before" composition matches
   the GDD wave table (line 438). +20 Sap application is explicitly deferred to
   M6-002; no new economy numbers introduced (§7.1 corpse-pile numbers carried
   unchanged). CONSISTENCY_AUDIT.md has no RunState/mercy/serialization entries
   (grep-verified) — no resolved contradictions apply.

4. **Architecture alignment — PASS.** ARCHITECTURE §5 (line 255) fixes the
   format: "the wave-11 mercy checkpoint (§3.10) is a versioned JSON snapshot
   of it; restore is bit-identical" — the plan's AC 2 correctly resolves the
   story's open "JSON or binary" question to JSON per the documented choice.
   §3.14's five named streams (`drops`, `wild-graft`, `rot-feed`,
   `nightmare-target`, `contagion`) are adopted verbatim; §8 M3 lists
   "RunState snapshot/restore" as an explicit deliverable; §6's determinism
   suite row is seeded by this story's tests. Code touchpoints verified against
   source: `RunState` is a 17-property POCO aggregate (Plan AC 1 enumerates all
   of them); `Rng` has private `_s0.._s3` with no state export/import and no
   named streams yet (WaveDirector holds the single Rng — matches Risk 3);
   `Sim.Tick` is already public; `MapGrid` is get-only/loader-built with
   `bool[,] Blocked` (matches Risk 1 option (a) precondition).

5. **Scope — PASS.** One coherent task: snapshot/restore of an existing
   aggregate + checkpoint API + state hash. The largest new element (the
   named-stream container) is small and explicitly scoped as "introduce now,
   streams start unused" (Risk 3). Out-of-scope list is well-bounded (mercy
   logic, replay UI, save-file plumbing, feral/dream/season state, cross-platform
   floats, BalanceExport). No hidden mega-features.

6. **Determinism — PASS.** All randomness via seeded named streams derived from
   the run seed; no unseeded `System.Random`; Risk 3 pins the split derivation
   in a test; AC 2 calls out exact System.Text.Json float round-trip; restore
   path (Risk 5) prefers a fresh `Run` to avoid torn state. Consistent with the
   §3.14 determinism contract.

### Draft-AC coverage (story.md → story-plan.md)

| story.md draft AC | Plan coverage |
|---|---|
| Wallets, fertility, phase, wave index | AC 1 (`Sap`/`Compost` wallets, `Fertility`, `Phase`, `Wave`) |
| Entities (organisms + enemies + piles + rot) | AC 1 (adds `Projectiles` beyond the draft list) |
| Grid obstacles | AC 1 (Blocked bitmap + map identity; Risk 1 fallback (b)) |
| All named RNG stream positions | AC 3 (five §3.14 streams) |
| Serialize/deserialize, pick format + document in knowledge/ | AC 2 (JSON per §5) + Scope (knowledge entry) |
| Wave-11 checkpoint: hash before save == after restore | AC 4 (state hash) + AC 5 (bit-identical round-trip) |
| Round-trip hash equality | AC 4 |
| Restore mid-combat with active projectiles | AC 6 (dual-run tick equality) |
| RNG next-draw identity | AC 3 |
| No Godot types in serialized graph | AC 8 |
| Design checkpoint API for M6-002 | AC 7 (+20 Sap application deferred to M6-002) |

All draft ACs are covered; none dropped.

## Notes for implementer

1. **Field count label is off by one:** the plan says `RunState` has "16 fields
   today"; it actually exposes 17 public properties. AC 1's enumeration is
   complete and authoritative — implement against AC 1, not the "16" label.
2. **`Sim.DreamEvents` is unlisted transient state:** Risk 2 enumerates Sim-owned
   transient state (Tick, Director/SpawnQueue, flow fields, EventBus sinks) but
   omits `Sim.DreamEvents` (M3-002 AC 4, transient UI queue for waves 2/6/10),
   and the Sim.cs comment says dream persistence "lands with the dream-content
   systems / M3-003". Step 3 should pin whether pending dream events belong in
   the snapshot envelope or are explicitly out (they are consumed/transient at
   the wave-11 boundary, so omission is defensible — but decide and document).
3. **`Sim.Tick` is already public** (`public long Tick => _clock.Tick`), so the
   "expose tick" scope item is nearly free; the real work is RNG-stream exposure
   and Director/SpawnQueue rehydration on restore (Risks 2/5).
4. **AC 6 fixture:** verify the M1-003 pinned combat geometry (Thorn firing at a
   marching Cinderling) exists as a reusable test fixture; if not, build it as
   part of the red cycle.
5. **Wave-11 boundary semantics:** confirm against M3-002's director arming that
   "wave 11 armed" lands with the spawn queue idle (between waves), so the
   derive-vs-snapshot decision in Risk 2 has a clean baseline for AC 5.