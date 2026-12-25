---
story-key: VIS-001-sprite-cutout-pass
step: 2
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/story.md + PROGRESS/stories/VIS-001-sprite-cutout-pass/story-plan.md
subject-revision: 0f50201 + 944578fe + 84ebaeb4
evaluated-at: 2026-12-25 16:10
---

# Story Evaluation: VIS-001-sprite-cutout-pass

## Verdict: APPROVED

## Checklist results

1. **Completeness — PASS.** `story.md` carries context (2026-12-25 audit, shipped-state evidence, consumers, style target), draft ACs, and constraints; `story-plan.md` restates the story with a verified current-state audit, refines to 7 machine-oriented ACs, and supplies scope in/out, touchpoints, dependencies, 6 risks, and a concrete test strategy. Nothing material is missing.

2. **Testability — PASS.** ACs 1–5 are machine-checkable: per-sheet pixel probes (corner alpha, bbox-inside-cell, row-count variation, center-x ±6 px / bottom-anchor ±8 px, boundary-darkness outline probe, under-silhouette shadow-band probe), sha256 double-run idempotency for AC 4, and a pure-C# headless PNG-decode test in `tests/Bloomfall.Game.Tests` for AC 5. AC 6 is an explicit manual check with pinned log lines (`Boot.cs:271–272` emits exactly "Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2" and "Bloomfall sprite QA — plant (11,8) ok=True") plus screenshot evidence; AC 7 is build + both test suites. Verified the pinned QA hook exists and matches the plan's description (7 enemies at vents (12,0)/(23,8), bulb at (11,8), fed 10+10 → s2, LeakDamage 0).

3. **GDD alignment — PASS.** No game numbers change (`data/` untouched, sim untouched); GDD §Art "painterly, high-contrast" is honored via the no-re-authorship constraint, and the outline-vs-rim-light allowance (Risk 2) correctly handles dark-gray Ashen enemies on gray-ash backgrounds. `CONSISTENCY_AUDIT.md` has no sprite/view entries (grep-verified), so no known-contradiction risk.

4. **Architecture alignment — PASS.** Touchpoints respect boundaries: `src/Bloomfall.Sim` untouched (net8.0, zero Godot); `data/` untouched; the view contract is unchanged — verified `ViewMath.SpriteQuadOffset = (0, 48, 0)` (`ViewMath.cs:91`), `SpriteRegistry.PathFor` exists, and `SpriteTextures.Get` null-guard/fallback is intact. The tool convention (python3 + Pillow only, no ImageMagick) matches `tools/sprite_cut/cut.py`'s own header, and the new test follows the existing pure-C# IHDR-pin convention in `SpriteCoverageTests` (27-count / 96×96 pins confirmed present). The plan correctly closes ARCHITECTURE §9 open question 2 via the billboard route (M1 budget, line 292).

5. **Scope — PASS.** One task: extend `cut.py`'s trim/normalize stage (cutout + outline + shadow + bottom-center anchoring), regenerate the 27 committed outputs, add one test file beside `SpriteCoverageTests`, capture QA evidence. Full lane is justified by the story frontmatter (touches >2 source files). No hidden mega-feature: corpse-pile/projectile sprites and `siege_bellow` are explicitly out of scope.

6. **Determinism — PASS.** `cut.py` is RNG-free (sorted REGIONS, deterministic Pillow ops); AC 4 pins idempotency as run-to-run byte identity via the tool's own sha256 output. No `System.Random` anywhere in the plan. Risk 5 correctly scopes Pillow-version drift (double-run check is the pin, not committed hashes).

## Notes for implementer

- The current-state audit is consistent with `cut.py`'s mechanics: `trim_background` uses BG_TOL = 28 against the corner pixel `(2,2)`, and `normalize()` center-anchors into a 96×96 cell with PAD = 4 — so a failed trim on textured backgrounds yields exactly the observed "transparent corners, solid opaque rectangle, constant per-row count" cards. The rewrite should replace trim+normalize, keeping the REGIONS table and the sha256 printout.
- AC 2's bottom-anchor interacts with the baked shadow (Risk 4): decide the shadow-band geometry in the step 3 impl plan and make the AC 2 probe tolerate it explicitly (silhouette bottom within 8 px of cell bottom *or* shadow rows below it).
- Full-bleed sheets (Risk 3: bloom_s2/s3, bulb_s2/s3, maw_s3, spire_s3 with bbox touching x1 = 92) need per-sheet post-cut verification that the flood-fill doesn't clip roots/limbs; the adaptive-tolerance fallback path must be exercised there first.
- Keep `SpriteCoverageTests` green unchanged — the new cutout test should sit beside it and reuse the `DiskPathFor`/`SpriteRegistry.PathFor` walk rather than duplicating path logic.
- Step 6b must follow the stale-assembly checklist (SyncData → build → editor restart) per AGENTS.md; the brief's screencapture note (System Events window-bounds, not JXA CGWindowList) is host-specific and should be honored.