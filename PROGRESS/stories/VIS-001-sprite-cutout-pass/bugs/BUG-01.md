# BUG-01: ventE enemy cluster + bulb (11,8) render invisible whenever Ground_Lane is drawn; ventN sprites bottom-clipped

- Severity: MAJOR
- Test case: TC-06 sub-check (f) (AC 6 — GUI `--sprite-qa` screenshot; degrades
  AC 3's GUI half and AC 6's "every seeded enemy renders" proof)
- Repro: branch `sdlc/VIS-001-sprite-cutout-pass`, HEAD `0f50201` + uncommitted
  story diff (dirty tree as-is). Stale-assembly checklist done (SyncData →
  `dotnet build BLOOMFALL.sln` 0W/0E). GUI run via temporary forensic scene
  `tc06_dump.tscn` (Node3D root instantiating Boot.tscn, `-- --sprite-qa`,
  viewport `get_texture().get_image()` captures at elapsed ≈ 6.9–8.0 s →
  est_tick ≈ 414–474; GUI runs at ~5 fps so est_tick = elapsed×60). Layer-hiding
  matrix run by toggling `visible` on `Ground_Lane` (15 BoxMesh instances,
  64×16×64, top face y=0) and the SoilTint quad (y=+2, alpha 0.5).
- Expected (mechanical, test-plan TC-06): every seeded enemy + the fed bulb
  renders in its projected window; (f) ≥ 10 mask px with luminance ≤ 40 (the
  (16,14,20) ring, L ≈ 15) per window.
- Actual — occlusion matrix (ring = strict L≤40 neutral px in the ±38 px window):

  | SoilTint | Ground_Lane | ventE husk/spore_thief/burrower (world ≈ (1184–1251, 48, 544)) | bulb (11,8) | ventN column |
  |---|---|---|---|---|
  | present | present | **invisible** (ring 0; tick402–408, v5-baseline, v6_baseline) | invisible (ring 0) | partial (cinderling ring 501, corruptor ring 7) |
  | hidden | present | **invisible** (ring 0; tick456_notint) | invisible | partial |
  | present | hidden | visible but tint-washed (v6_nolane_only: husk body (162,134,111), strict ring 0) | ring 4 | visible |
  | hidden | hidden | **full** (tick474_notint_nolane: husk+spore ring 783, burrower 563) | ring 638 | full (cinderling 1156) |

  - `Ground_Lane` is the necessary occluder: hiding ONLY the lanes reveals
    ventE (v6_nolane_only) and the bulb; hiding ONLY the tint reveals nothing;
    pushing the lane boxes down 40 world units (v5-lanes_down40) reveals nothing;
    lifting ALL QA sprites to global y=248 (v7_y200) still leaves ventE hidden
    over lane tiles while ventN sprites at the same height render (cinderling
    ring 4724). Teleporting the ventE sprites onto the ventN column screen
    region (v7_ventN_region, x=800, z staggered 200–440): husk at z=440 still
    ring 0 while cinderling/ash_moth/soloist/corruptor render (190–435) —
    position/depth dependent, not texture dependent.
  - The raw pixel dumps confirm: with lanes+tint present the ventE region is
    pure ground palette ((111,85,56) base-top, (102,65,34) shadow lane,
    (123,93,61) lane) — zero sprite pixels; with both layers hidden the full
    sprites appear on the lane-less (69,81,67) background.
  - Everything upstream of the renderer is verified correct (`TC-06.scene-dump.log`):
    all 13 ViewSync children present, enemy textures non-null (SpriteTextures
    miss is silent but zero warnings fired), global sprite positions exact
    (husk (1251.339,48,544), burrower (1187.339,48,544), cinderling
    (800,48,252.66)), screen positions match the ViewMath projection formula
    to ≤ 0.1 px, sprite local AABB (96,96,96) at local (0,48,0).
  - Secondary: ventN sprites render through both layers but are bottom-clipped
    ~8 px below the formula's bottom edge (cinderling ring 509→430→1156 as the
    occluders are removed) — the lane batch also eats the sprite's lower rows.
  - Run-dependent discrepancy: the real-display screencapture `TC-06.png`
    (M3a-007 recipe) shows the same defect — bulb region x=533..595 y=293..334
    is pure ground palette, 0 bulb pixels; whole-image tan (husk body) px = 6.
- Root cause (suspect, not confirmed in QA): the extruded Ground_Lane
  MultiMesh box batch swallows the Sprite3D billboards that sit above it —
  depth-sort/frustum interaction specific to the z≈544 lane row and the bulb
  tile (11,8). Analog of the documented degenerate-MultiMesh-AABB frustum-culling
  trap in `GridRenderer.cs` (the fat CustomAabb comment). Depth ray math says
  the sprite center (y=48) is in front of both the lane top (y=0) and the tint
  quad (y=2), so opaque-vs-translucent sort or per-instance culling is the
  leading suspect. QA verified, did not fix (step 6b contract).
- Fix direction (step 7 / follow-up): render-order the QA/billboard sprites
  above the ground MultiMesh (e.g. `render_priority` / `AlwaysOnTop`-style sort
  on the sprite layer, or split ground into a lower pass), then re-run the
  TC-06 matrix; confirm ventN bottom-clipping resolves with the same change.
- Evidence:
  - `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/TC-06.png` (real screencapture, defect visible)
  - `.../TC-06.gui-tick402..408.png` (baseline GUI dumps, ventE invisible)
  - `.../TC-06.gui-tick456_notint.png` (tint hidden only — still invisible)
  - `.../TC-06.gui-tick474_notint_nolane.png` (both hidden — full render)
  - `.../TC-06.v5-baseline/lift40/lanes_down40.png` + `TC-06.v5.log`
  - `.../TC-06.v6_baseline.png` / `TC-06.v6_nolane_only.png` + `TC-06.v6.log`
  - `.../TC-06.v7_y200.png` / `TC-06.v7_ventN_region.png` + `TC-06.v7.log`
  - `.../TC-06.scene-dump.log` (scene-tree/texture/position verification)
  - `.../TC-06.log`, `.../TC-06.pil.log` (hook lines, window probes)

## Resolution (QA re-run, 2026-12-25 20:26) — FIXED, VERIFIED

- Fix (step 5, QA-FAIL loop 1): `src/Bloomfall.Game/View/ViewSyncNode.cs` — shared
  `ViewSpriteMaterial` (`StandardMaterial3D { AlbedoTexture, Transparency = Alpha,
  RenderPriority = 10 }`) bound via `MaterialOverride` on both Sprite3D sites
  (EnemyViewNode._Ready, OrganismViewNode.ApplySprite). Transparency=Alpha moves
  the quads to the transparent pass (drawn after the opaque ground batches,
  per-fragment depth test) → ventE renders over the lane boxes; RenderPriority=10
  additionally sorts sprites after the SoilTint quad (see BUG-02).
- Verification (TC-06R, GUI `--sprite-qa` capture at elapsed 7.50 s, est_tick ≈ 450):
  all 8 windows pass; ventE cluster masks 1394–1420 px with strict L≤40 rings
  758–771 px (was invisible, ring 0); bulb (11,8) mask 3287, ring 561 (was ring 0);
  ventN cinderling mask 2944 (was 1855 bottom-clipped), ring 749.
  Evidence: `PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence/TC-06R.png`,
  `TC-06R.log`, `TC-06R.pil.log`.
- Status: CLOSED — fixed-verified in QA re-run 2026-12-25.
