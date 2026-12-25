---
story-key: VIS-001-sprite-cutout-pass
step: 6a
subject: PROGRESS/stories/VIS-001-sprite-cutout-pass/story-plan.md + PROGRESS/stories/VIS-001-sprite-cutout-pass/impl-report.md
subject-revision: 0f50201 + 84ebaeb4 + e7c4b2c2 + 68d7f50b
produced-at: 2026-12-25 16:19
---

# Manual Test Plan: VIS-001-sprite-cutout-pass

Sprite cutout pass: `tools/sprite_cut/cut.py` rewritten (edge flood-fill cutout +
adaptive tolerance, bottom-center anchoring with content bottom row pinned to 90,
2 px dark outline via MaxFilter(5), baked contact shadow with blur-tail floor) and
all 27 sheets regenerated (`res/sprites/enemies/*.png` ×7, `res/sprites/frames/*_s*.png`
×20). New `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (pure-C# PNG RGBA decode,
5 AC 1–3 probes). `src/Bloomfall.Sim` and `data/` untouched; view math unchanged.
Step 5 left all work **uncommitted** on the branch — QA verifies the dirty tree as-is
(step 7 owns commits). Deviations carried from impl-report: stalk_s0/stalk_s3 chroma
fallback (sanctioned per AC 4), alpha binarization in normalize, shadow blur-tail floor
(alpha < 20 → 0).

## Environment contract

- **Branch:** `sdlc/VIS-001-sprite-cutout-pass` (off main @ `0f50201`), **dirty working
  tree** (verified 2026-12-25 16:19): `tools/sprite_cut/cut.py` modified, 27 sprite
  PNGs modified, `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` untracked, PROGRESS
  artifacts modified. Do NOT commit, stash, or clean; run against the tree as-is.
  **Never `git checkout` the sprite PNGs** — HEAD holds the old solid-card sheets; a
  checkout would destroy the story output (TC-04 recovery note).
- **Stale-assembly checklist (before any Godot run):**
  1. `dotnet run --project tools/SyncData`
  2. `dotnet build BLOOMFALL.sln`
  3. For editor runs: restart/reload the Godot editor (Build → Reload Current Project).
     For CLI runs a fresh Godot process loads the fresh Debug assembly (no reload needed).
- **Godot binary:** `/Applications/Godot_mono.app/Contents/MacOS/Godot` (4.8.stable.mono).
- **Seeds:** the sim boots seeded by default (`Bloomfall boot — run seeded` log line);
  the `--sprite-qa` hook is itself seeded and deterministic — 7 enemy types
  (cinderling, husk, ash_moth, burrower, corruptor, spore_thief, soloist) at vents
  (12,0)/(23,8) with `Progress = (i%4)*0.5`, `SpeedTilesPerSec = 0.5`, `LeakDamage = 0`,
  bulb planted at (11,8) and fed ×2 (fertility.json 10+10 → s2). Record the seed/boot
  line from each run log in the evidence.
- **Host quirks (M3a-007 / m3-005 knowledge):** macOS has no `timeout(1)` — run Godot
  in background + SIGTERM kill after ~8–9 s (exit **143 expected**); the shell reaps
  nohup'd children when the command exits non-zero — keep launch → bounds → capture →
  kill in ONE exit-0 command; `screencapture -R` takes POINTS (÷2 Retina); window is
  576×356 pt, titlebar = 64 px → content crop rows 64..712 → **1152×648** PNG; find
  window bounds via System Events (NOT JXA CGWindowList — fails on this host); use
  `caffeinate` to keep the display awake mid-session.
- **Harness:** BACKLOG-005 (`--qa-script`/`--qa-screenshot`/state dump) not landed —
  cases use current tooling: `dotnet test` filters, headless smoke log greps, the
  `--sprite-qa` hook + `screencapture`, PIL pixel probes (Python port of ViewMath from
  M3a-007 step-5 evidence `depth-pass-wave1.pil.log`), `shasum`/`python3` + Pillow 11.3.0.
- **Evidence dir:** `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/` (story-key dir
  per PROGRESS/README convention and dispatch). **Mapping note:** the story text says
  `PROGRESS/shared/VIS-001/evidence/` — the story-key directory is the canonical location;
  step 6b records this mapping in test-report.md.

## Test cases

| ID | AC | Mode | Preconditions | Steps | Expected (mechanical) | Evidence |
|----|----|------|---------------|-------|-----------------------|----------|
| TC-01 | AC 1 (true alpha cutout, all 27) | headless | build green | `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SpriteCutoutTests.All27Sheets_CornersTransparent_And_Silhouette_NotCard` | Exit 0, **1/1 passed**; probe asserts over all 27 sheets: four corner pixel alphas == 0 exactly; opaque (alpha ≥ 128) bbox strictly inside the cell (min_x ≥ 1, min_y ≥ 1, max_x ≤ 94, max_y ≤ 94); ≥ 2 distinct per-row opaque counts across opaque rows AND topmost opaque row count < widest row count (silhouette, not solid card). Negative/boundary: the format pin `All27Sheets_PngRgba8_NonInterlaced` (run inside TC-05's full filter) throws loudly with the filename on bit depth ≠ 8 / color type ≠ 6 / interlace ≠ 0 | `TC-01.log` |
| TC-02 | AC 2 (bottom-center anchoring) | headless | build green | `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SpriteCutoutTests.All27Sheets_Anchored_BottomCenter` | Exit 0, **1/1 passed**; per sheet: bbox center-x = (min_x+max_x)/2 within **42–54** (±6 of cell center 48); opaque bottom row (max y, alpha ≥ 128) **≥ 88** — pinned geometry: content bottom row 90, outline ring extends to 92; baked shadow (alpha peak 110 < 128) is excluded from the opaque bbox by design, so no special case. Boundary: bloom_s3 was the red pin pre-story (opaque bottom 74 < 88) — must be ≥ 88 now | `TC-02.log` |
| TC-03 | AC 3 (outline + baked contact shadow) | headless | build green | `dotnet test tests/Bloomfall.Game.Tests --filter "FullyQualifiedName~SpriteCutoutTests.All27Sheets_DarkOutline_BoundaryDarkerThanInterior\|FullyQualifiedName~SpriteCutoutTests.All27Sheets_BakedContactShadow_BelowBottom"` | Exit 0, **2/2 passed**. Outline: boundary (alpha ≥ 128 with a 4-neighbor alpha < 128) non-empty; integer-fixed-point luminance mean L(boundary) ≤ mean L(interior) − **25** (ring fill (16,14,20), L ≈ 15; passes on the gray-ash family too — no rim-light fallback was needed). Shadow: there exists a row r in (opaque_bottom, 96) with ≥ 3 px of alpha ∈ **[20, 200]** and luminance ≤ **110** — pinned to rows 93–95 for full-height sheets; blur-tail floor (alpha < 20 → 0 after GaussianBlur) keeps the exact corner-alpha-0 pin of TC-01 green | `TC-03.log` |
| TC-04 | AC 4 (repeatable, idempotent pipeline) | headless | python3 + Pillow present (11.3.0); `assets/*.jpeg` concept sheets present | (1) `shasum -a 256` the 27 sheets on disk → snapshot `TC-04.pre.sha`; (2) run `python3 tools/sprite_cut/cut.py`, capture its sha256 listing → run 1; (3) run it again → run 2; (4) compare. Also: `grep -c "chroma fallback" PROGRESS/stories/VIS-001-sprite-cutout-pass/worklog.md` and confirm the worklog names **stalk_s0 + stalk_s3** | All of: (a) run-1 sha listing == run-2 sha listing — all 27 pairs byte-identical (idempotency pin, run-to-run; Pillow drift acceptable per Risk 5); (b) both listings match the pre-run disk snapshot — the dirty tree's sheets ARE the tool's own output; (c) worklog grep ≥ 1 and names the two sanctioned chroma-fallback sheets (AC 4 requires per-sheet fallback recording). Boundary: if (a) or (b) diverges, FAIL and record the sha diff — do NOT `git checkout` the sprites (HEAD holds the old cards) | `TC-04.pre.sha` + `TC-04.log` |
| TC-05 | AC 5 (headless tests green) + AC 7 (build + suites green) | headless | dirty tree as-is | Full gate sweep: `dotnet build BLOOMFALL.sln`; `dotnet test tests/Bloomfall.Sim.Tests`; `dotnet test tests/Bloomfall.Game.Tests`; `dotnet test tests/Bloomfall.Tool.Tests`; `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SpriteCutoutTests`; `dotnet test tests/Bloomfall.Game.Tests --filter FullyQualifiedName~SpriteCoverageTests` | Build: **0 Errors**. Each suite exits 0 with **Failed: 0** (expected counts at step 5: Sim 309 / Game 134 / Tool 58 — record actual; the criterion is Failed == 0, not the count). `SpriteCutoutTests` filter: **5/5 passed** (all five AC 1–3 probes incl. the format pin). `SpriteCoverageTests` filter: green, untouched (27-file count + 96×96 IHDR pins still hold) | `TC-05.log` |
| TC-06 | AC 6 (GUI `--sprite-qa` screenshot, no rectangular gray borders) | gui | stale-assembly checklist done; display available (best-effort: if no display, record the reason — headless equivalents TC-01/02/03 still stand) | M3a-007 TC-06 recipe: `caffeinate` + launch `Godot --path src/Bloomfall.Game -- --sprite-qa` in background; wait ~9 s (tick ≈ 540; enemies march at 0.5 tiles/s → ≈ 4.5 tiles from their vents); find window bounds via System Events (NOT JXA CGWindowList); `screencapture -x -R<points>`; crop titlebar rows 64..712 → **1152×648** PNG; kill Godot (exit 143 expected). Then PIL probes (Python port of ViewMath): project tile centers for vent (12,0), vent (23,8) + march offset, and bulb (11,8); probe **8 sprite windows** (~480×480 px centered on each projected spawn/march position; the bulb window is exact — bulb is static). Sprite mask := pixels differing from the base-top albedo band sampled in-window by ≥ 8/255 on any channel (M3a-007 contrast pin) | All of: (a) run log fires `Bloomfall sprite QA — seeded 7 enemy types, bulb fed to s2` AND `Bloomfall sprite QA — plant (11,8) ok=True` verbatim, and 0 canaries (`SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`); (b) PNG is exactly **1152×648**; (c) sprite presence: each of the 8 windows contains ≥ **200** mask px (every seeded enemy + the fed bulb renders, no edge-on degeneracy); (d) silhouette-not-card at screen scale (AC 1 signature): per-window sprite-mask row counts vary — ≥ 2 distinct per-row counts AND topmost mask row count < max count (old card = constant per-row count, e.g. cinderling 85 px on every row); record the per-window row-count vectors; (e) no rectangular gray border: per-window mask-bbox fill ratio (mask px / bbox area) ≤ **0.75** (old solid cards ≈ 0.81+: cinderling 85×88 of 96²; step-5 measured the new full-bleed sheets at 0.59–0.61); record the measured fill per window; (f) outline ring renders: ≥ **10** mask px with luminance ≤ 40 per window (ring (16,14,20), L ≈ 15, opaque over ground lum ≈ 85–107 — inside the mask it is distinguishable from the dark bg (11,13,22) because it sits on ground) | `TC-06.png` (+ `TC-06.log` run log, `TC-06.pil.log` probes) |
| TC-07 | Regression (diff scope / boundaries) | headless | dirty tree as-is | `git diff --stat -- src/Bloomfall.Sim data`; `git status --porcelain` and classify every entry | `git diff --stat -- src/Bloomfall.Sim data` prints **nothing** (sim core + data untouched — hard boundary). Porcelain entries fall in the allowed set ONLY: `tools/sprite_cut/cut.py` (M), `src/Bloomfall.Game/res/sprites/**` 27 PNGs (M), `tests/Bloomfall.Game.Tests/SpriteCutoutTests.cs` (??), PROGRESS/** artifacts (M); no `.import` files, no `src/*.cs`, no `data/*.json` — anything else FAILs | `TC-07.log` |
| TC-08 | Regression (Godot boot + import of the 27 new PNGs) | headless | stale-assembly checklist (SyncData + build) | Background-run `cd src/Bloomfall.Game && Godot --headless .`, SIGTERM at 8 s (exit 143 expected — the engine keeps running until the kill); grep the log | Log contains `Bloomfall boot — run seeded` AND ≥ 1 `Bloomfall sim tick` line; canary count (`SCRIPT ERROR` / `Invalid set index` / `null instance` / `Cannot instantiate C# script`) == **0** — proves the regenerated sheets import and the view layer binds without engine errors (blast radius: `res/sprites/**` under `src/Bloomfall.Game`; `.import` files unchanged, Godot reimports by content hash) | `TC-08.log` |

### Notes per case

- **TC-01** boundary: corner alpha is `== 0` exactly (the blur-tail floor deviation
  exists precisely to keep this pin green on bloom/spire sheets); the strictly-inside
  bbox pin uses the step-4 geometry fix (content bottom row 90 → ring rows 1..92,
  inside 1..94).
- **TC-02** boundary: the ±6 center-x tolerance absorbs the asymmetric-silhouette
  cases the alpha-binarization deviation fixed (stalk_s3 center-x was 38 pre-fix).
- **TC-03** boundary: the −25 luminance margin is the mechanical form of "dark outline
  reads against both warm organisms and gray-ash enemies" (GDD §Art, Risk 2); a
  rim-light fallback would need a recorded per-sheet exception — none was used.
- **TC-04** boundary: idempotency is run-to-run byte identity, NOT against committed
  hashes (Risk 5: Pillow upgrade could shift output; the double-run check is the pin).
  The pre-run disk snapshot is the recovery reference — never `git checkout` the sprites.
- **TC-05** boundary: `SpriteCoverageTests` staying green is the AC 5 "existing pins
  unchanged" half; the new file alone is not enough.
- **TC-06** boundary: enemy march position at capture time is ≈ 4.5 tiles from the vent
  (0.5 tiles/s × 9 s); the ~480×480 px windows absorb the drift plus sprite size
  (96 world units ≈ 106 screen px at the M3a-007 ortho fit). If a window's mask is
  empty, re-project with the actual tick count from the log before declaring failure.
  The 7 enemies spawn in two overlapping vent clusters (4 at (12,0), 3 at (23,8),
  0.5-tile spacing) — the window probes cover the cluster, and AC 6's "any of the 7"
  is satisfied by (c)+(d)+(e) holding across the cluster windows plus the bulb window.
- **TC-07** covers the diff's blast radius from impl-report's files-changed list:
  cut.py rewrite (only reachable via TC-04 re-run), 27 regenerated PNGs (TC-08 import,
  TC-06 render), new test file (TC-05). Sim/data empty-diff is the hard boundary gate.
- **TC-08** is the step-5 smoke gate re-run at QA time — it is the only case that
  proves the new PNGs pass Godot's importer (xunit never loads them through Godot).

## Coverage map

| AC | Cases | Coverage note |
|----|-------|---------------|
| AC 1 true alpha cutout | TC-01, TC-06(d) | Full — 27-sheet pixel probe + screen-scale row-count-variation proof |
| AC 2 bottom-center anchoring | TC-02, TC-06(c) | Full — headless pins (center-x ±6, bottom ≥ 88) + GUI presence proof |
| AC 3 outline + baked shadow | TC-03, TC-06(f) | Full — headless luminance-margin + shadow-band probes; GUI outline-ring visibility |
| AC 4 repeatable pipeline | TC-04 | Full — double-run sha256 identity + disk-snapshot match + fallback recording grep |
| AC 5 headless integrity tests | TC-01/02/03 (the 5 tests), TC-05 (SpriteCoverageTests green) | Full — test file exists, is green, and existing pins untouched |
| AC 6 QA screenshot evidence | TC-06 | Full — capture + 6 mechanical sub-checks (log lines, size, presence, silhouette, fill ratio, outline ring) |
| AC 7 build + suites green | TC-05 | Full — local gates; CI `godot-boot` deferred to the step-7 PR (CI is authoritative) |
| Regression | TC-07, TC-08 | Diff-scope boundary + Godot import/boot smoke |

No AC is left uncovered. The only non-mechanical residue is the aesthetic judgment of
the painterly cutouts (impl-report open issue — esp. the two chroma-fallback stalk
sheets and the gray-ash enemies); TC-06 decomposes AC 6 into mechanical pixel checks,
and the remaining eyeball pass belongs to step 7's review, not to a mechanical gate.

## Out of scope

- Aesthetic quality judgment of the cutout art (chroma-fallback stalk sheets, gray-ash
  family readability) — mechanical proxies only (TC-03 margin, TC-06 fill/outline).
- Audio, performance/frame-time, memory.
- CI `godot-boot` workflow (runs on the step-7 PR; CI is authoritative).
- Editor-interactive play (QA runs are scripted: headless smoke + `--sprite-qa` hook).
- `siege_bellow` (pinned no-sprite exception — no concept art; excluded from the
  27-sheet walk by the tests themselves).
- Corpse-pile/projectile sprites (no sheets exist for those).
- `.import` files / mipmap changes (unchanged by the story; TC-07 pins that).
- `Bloomfall.Sim` behavior beyond the empty-diff gate (view-only story; sim regression
  belongs to its own suites, which TC-05 runs anyway).
- Pillow version drift (Risk 5): idempotency is run-to-run only, not against committed
  hashes.