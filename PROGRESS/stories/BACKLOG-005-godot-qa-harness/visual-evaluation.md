---
story-key: BACKLOG-005-godot-qa-harness
step: 6c
subject: PROGRESS/stories/BACKLOG-005-godot-qa-harness/test-report.md + PROGRESS/stories/BACKLOG-005-godot-qa-harness/ux-spec.md
subject-revision: ff62309 + f30af72c + ed481d34
produced-at: 2026-12-26 21:40
---

# Visual Evaluation: BACKLOG-005-godot-qa-harness (final re-grade, loop 2 of 2)

Supersedes the prior grades (REVISE produced-at 2026-12-26 18:45 and the 20:40
loop-1 re-grade). Scope note unchanged: QA-harness story — the four GUI goldens
are graded against the ux-spec §9-state on-screen checklists and bible §9
(state legibility, freeze contract, capture pins), not full art polish;
palette/tint/juice maturity beyond the checklists is VIS-* territory (noted,
not demanded). Headless PNGs (TC-06/TC-07a) are plumbing proofs per the
ux-spec Risk-1 split. Loop-2 dispatch scope: verify the single loop-1 payload
defect (DreamModal option-label clip/fusion) is resolved on the two re-captured
modal goldens; carried MINORs remain notes.

## Defect-resolution table

| # | Defect (origin grade) | Resolution on loop-2 build | Verdict |
|---|---|---|---|
| 1 | DreamModal option labels clip mid-word and fuse into one run-on string: "Plant something that hatsFeed the roots what falls." — Option A amputated at its 188 px button edge, zero gutter, one fused baseline (loop-1 20:40 payload; ux-spec modal-open checklist "option buttons legible at 1152×648") | **Resolved.** Both loop-2 re-captured goldens (modal-open tick=738, rot tick=718) show two distinct, fully legible option rows: Option A "Plant something that hates silence." complete and centered inside its own 388 px button (text x 442–709 within button x 382–770 per 6b loop-2 PIL forensics), Option B "Feed the roots what falls." on its own row (x 480–671), separated by a dark bark gutter (y≈366–372). No mid-word amputation, no fusion — contrast prior-loop1/golden-modal-open.png, where both options sit on one baseline as "…that hatsFeed the roots what falls." Source pin `RevisionLayoutPinTests.DreamModal_Ready_ExplicitCenteredLayout` extended to the stacked 388×36 layout, 2/2 green (TC-14). | Resolved |
| 2 | wave-combat: no combat juice (F1 placed no organism) + tick-60 spawn clump (18:45 defect 2) | Resolved in loop-1: revised F1 (tick 258) dump-pins 2 mid-lane cinderlings + 1 thorn bulb + 1 projectile in flight (TC-08); loop-2 re-verified the dump byte-identical. MINOR carry: the two cinderlings sit on vertically adjacent tiles (12,5/12,6) and still fuse into one brown clump at the squint; the in-flight tracer is not discernible in-frame (occluded). | Juice resolved; clump MINOR carry (axis 2) |
| 3 | Event-log `vent_north: …` strikethrough artifact — soil-band seam + diagonal stripe cutting the zero-size preview line (18:45 defect 3) | Resolved in loop-1 (Hud.cs explicit sizes + preview panel moved to (120,272)); re-confirmed in the loop-2 modal frames — preview lines sit below the seam and right of the stripe in all four goldens. | Resolved |
| B1 | BUG-01 missing-`--qa-script` NRE flood (6b-filed, MINOR) | Fixed-verified loop-1 (`BUG-01-reverify.log`) and spot-checked again loop-2 (`BUG-01-loop2-recheck.log`: clean `qa-script error: cannot read …` + exit 1, zero NREs). No capture-legibility impact. | Resolved |

## Verdict: APPROVED

## Evidence graded

| File | §9 state / role | Capture pin (test-report.md) | Grade input |
|---|---|---|---|
| `PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/golden-modal-open.png` | modal-open (GUI golden, 1152×648) | **RE-CAPTURED loop 2** — tick=738 phase=Tending; same-run dump PendingDreamId='ash_snow' | Axes 1–3 (primary) |
| `…/evidence/golden-high-fertility-rot.png` | high-fertility-rot (GUI golden, 1152×648) | **RE-CAPTURED loop 2** — tick=718 phase=Tending; DEVIATION fertility 0.56 | Axes 1–3 (primary) |
| `…/evidence/golden-wave-combat.png` | wave-combat (GUI golden, 1152×648) | Carried from loop-1 (code path unchanged; loop-2 dump re-verified byte-identical: tick 258 Combat, 2 enemies, 1 organism, 1 projectile) | Axes 1–3 (carry) |
| `…/evidence/golden-tending-hud.png` | tending-hud (GUI golden, 1152×648) | Carried from loop-1 (tick 309 Tending; dump byte-identical) | Axes 1–3 (carry) |
| `…/evidence/prior-loop1/golden-modal-open.png` | loop-1 before-frame (defect reference) | tick=738, fused single-baseline option row | Before/after reference |
| `…/evidence/TC-06.png`, `…/TC-07a.png` | headless plumbing proof (64×64 Risk-1 fallback) | valid PNG + capture line + exit 124 | Plumbing only, not pixel-graded |

## Axis 1 — Art direction & lighting: PASS

- Warm-amber Heartwood environment honored in all four goldens: warm khaki/amber
  background and fog wash, olive-warm ground, no cool-gray fog regression
  (bible §3 VIS-003 pins). Frames read as Eternal-Summer Heartwood, not a
  default cool-lit scene.
- No default Godot gray chrome in the world layer; ground kinds hue-distinguishable.
- MINOR (VIS-owned, carried, unchanged): overall saturation below GDD §12's
  "almost too-alive" target; fertility band tint not distinguishable in-frame
  (band 1 ×1,25 and band 2 ×1,5 read the same olive; bible §3 pins
  #6e7a30/#5c4a1e at α=0.5). Pre-existing GridRenderer/HudModel maturity —
  exposure, not blame; the harness's job (reach the state, pin the dump) is done.
- rot golden consistency: fertility meter reads "Fertility: 0,56 (band 2, ×1,5)"
  matching the TC-11 dump (0.5599… < 0.6, Risk-5 DEVIATION logged loudly);
  band-3+ tint + rot decal remain unreachable by construction —
  deviation-sanctioned per plan Risk-5 / ux-spec, same as prior grades.

## Axis 2 — Squint / silhouette: PASS (with MINOR carries)

- wave-combat (carry): ≥1 enemy on a lane at the 39×25 px diamond — thorn bulb on
  a root-node tile with a cinderling column directly above it, silhouettes
  beating the lane-vs-base floor (Δ ≥ 8/255). MINOR carry: the two mid-lane
  cinderlings fuse into one brown clump at squint; the dump-pinned projectile
  tracer is not discernible in-frame. Per ux-spec's bounded-jitter contract the
  juice item is dump-pinned, so this is a visibility note, not a checklist failure.
- tending-hud (carry): PASS clean — zero combat sprites, world frozen per the
  Tending freeze (bible §5; capture log pins phase=Tending), HUD stats +
  fertility meter + 7-slot belt fully legible, preview panel clear of the seam.
- modal-open / rot (loop-2 re-captures): preview panel clean; fertility meters
  legible and dump-consistent (0,28 band 1 / 0,56 band 2); modal panel centered
  over the field (screen center ≈ (576,324)), not hugging any HUD line; dream
  text legible; both option rows distinct at squint.

## Axis 3 — UI craft & hierarchy: PASS

- **Modal (the loop-1 FAIL payload, now resolved):** centered bark-panel kit with
  backing plate; dream text "I dreamt of ash falling like snow." legible on one
  line at the panel top; the two options render as two distinct, fully legible,
  centered rows — "Plant something that hates silence." (Option A, slightly
  lighter button-fill band) and "Feed the roots what falls." (Option B) — with a
  dark bark gutter between them. The dream-choice affordance now presents as two
  separable choices, as the ux-spec modal-open checklist demands. No HUD
  collision (panel x 366–786 vs HUD zone x<300, belt at bottom, fertility meter
  at top). No zero-size nested Controls (bible §6 trap swept).
- HUD: wallet labels + hint explicitly sized and legible in all four frames;
  preview panel (Wave/Sap/vent lines) clear of the soil-band seam everywhere
  (defect 3 resolved); HUD stat block white-on-tan legible; 7-slot belt aligned
  in all four (flat gray-brown placeholder chrome is M0/VIS-owned, noted not
  demanded).
- MINOR carry (polish, not a checklist failure): the button-box fill is still
  near-identical to the bark backing on Option B's row (6b loop-2 note;
  Option A's band reads slightly lighter). Separability currently relies on the
  gutter + the text rows themselves. Suggested future polish (VIS-owned): a
  distinct seed-pod StyleBox fill/outline per bible §6 so the boxes read as
  buttons even before the text.

## Defects for step 5

None — the single loop-1 payload defect is resolved on the re-captured frames;
no new MAJOR defects. MINOR notes carried (no loop burn required, VIS/harness-
optional):

- wave-combat: adjacent-tile cinderling clump fuses at squint; in-frame tracer
  not discernible (dump-pinned juice per the bounded-jitter contract).
- DreamModal Option B button-box fill ≈ bark backing — seed-pod button styling
  is VIS polish beyond this story's checklist.
- Fertility band tint indistinguishable in-frame (band 1 vs band 2 read the same
  olive) — VIS-owned GridRenderer/HudModel maturity.

## Taste calls escalated

None. Every grading call is grounded in the ux-spec §9-state checklists, bible
§3/§5/§6/§9 pins, the plan's Risk-5 deviation contract, or the dream-option
strings in `data/dreams/heartwood.json`; no pure-taste question was blocking.

VERDICT: APPROVED