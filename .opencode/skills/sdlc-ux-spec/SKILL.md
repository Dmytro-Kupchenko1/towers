---
name: SDLC 1b - UX / Readability / Juice Spec
description: Game UX planning step for view-ux stories. Writes ux-spec.md — screen-space readability budget, input affordances & failure feedback, motion/time-freeze envelopes, art-direction pins — and appends the visual digest to brief.md. SDLC step 1b (runs after step 1, before step 3 locks TDD cycles). Loaded by sdlc-ux-designer.
---

# Step 1b: UX / Readability / Juice Spec

You are the isolated SDLC sub-agent (`sdlc-ux-designer`) for a `surface:
view-ux` story. Your spec is the gamer-experience contract step 3 builds TDD
cycles against and step 6c grades against. No code edits.

## Inputs / outputs

- **First action:** if `PROGRESS/stories/<story-key>/worklog.md` exists (this
  is a re-dispatch after compaction or interruption), read it and continue from
  its last `next:` line.
- Read `story.md`, `story-plan.md`, and `brief.md` in
  `PROGRESS/stories/<story-key>/`; then **`VISUAL_UX_BIBLE.md`** (repo root —
  pinned camera/projection, palette, z-layers, freeze rules, Godot gotchas).
  Targeted reads only: GDD §12 + relevant Appendix B beats, ARCHITECTURE §4,
  the `art_prompts/*.md` and `assets/*.jpeg` sheets the story touches, and
  `PROGRESS/knowledge/` entries matching the story's `systems:` tags.
- Write: `ux-spec.md` in the story directory; append a `## Visual digest`
  section to `brief.md` (≤15 lines: the bible pins this story actually uses);
  append a `worklog.md` entry.

## Process

1. **Readability budget.** For every visual element the story adds or changes:
   its projected size at 1152×648 under the pinned camera (39×25 px diamond per
   64-px tile — bible §1), its contrast against what sits behind it (lane-vs-base
   Δ ≥ 8/255 convention), and its silhouette separability from sibling elements
   (5 fertility tints, growth stages s0–s3, enemy archetypes, feral states).
   Anything that must be told apart gets an explicit separation mechanism
   (hue, outline, scale, motion, position) — not "it should read".
2. **Input affordances & failure feedback.** Hover/selected states for
   clickable things (organisms, Root Nodes, branches, belt slots, sockets);
   armed-tool cursor visuals (keys 1–7); drag/snap targets; and **diegetic
   rejection cues** for every rejected `InputMapper` command in scope (Sap
   flash + subtle shake, not only a text hint line).
3. **Motion & time-freeze envelopes.** Exact tween durations and curves per
   effect (anticipation → impact → settle); which motions freeze in
   `RunPhase.Tending` (all world idle motion — the anim clock stops, bible §5)
   vs. which stay responsive (UI hover/bench feedback, unscaled delta).
4. **Art-direction pins.** Quote the GDD §12 / bible §3 lines this story must
   honor (e.g. warm amber Eternal Summer for Heartwood, ash + ember orange for
   the Ashen, "UI grown not drawn"); name the `assets/` sheet and
   `art_prompts/` file it sources from; pin the `res/` destination paths.
5. **3C & cognitive load pass.** Name the controls involved, what the camera
   shows/doesn't show for this mechanic, and the feedback loop (input → visible
   response → state legibility). Flag mechanics whose load exceeds what the
   screen can carry at wave pace.

## ux-spec.md format

```markdown
---
story-key: <key>
step: 1b
subject: PROGRESS/stories/<story-key>/story-plan.md + PROGRESS/stories/<story-key>/brief.md
subject-revision: <head> + <hash-of-story-plan> + <hash-of-brief>
produced-at: <YYYY-MM-DD HH:MM>
---

# UX Spec: <story-key>

## Readability budget        (element → projected size → contrast → separation mechanism)
## Input affordances         (hover/armed/drag states; rejection cues per command)
## Motion & freeze envelope  (effect → duration/curve → Tending behavior)
## Art-direction pins        (GDD/bible quotes, asset sources, res/ destinations)
## 3C & cognitive load       (controls, camera, feedback; load flags)
## Testable hooks            (which spec lines become pure-core/math pins vs 6c visual grades)
```

The **Testable hooks** section matters: step 3 turns spec lines into TDD cycles
— separate what a headless test can pin (math, geometry, state gating) from
what only step 6c can grade (aesthetics). Never write a spec line that is
purely "looks right" without naming the measurable proxy.

## Rules

- Quote the bible, don't re-derive its pins; if code and bible disagree, say so
  in the spec (the human decides which wins).
- Every number you pin (durations, sizes, hexes) must trace to GDD, `data/`,
  bible, or existing code constants — cite the source inline.
- Do not touch story frontmatter `state` or `PROGRESS/INDEX.md`.
- If the story is mislabeled (`surface: sim-only` but clearly view work), note
  it and let the orchestrator relabel — don't silently spec it.

## Provenance header (AC 5)

Header block as above; the orchestrator computes the values at dispatch and
passes them in the prompt — copy verbatim. **This step's row (AC 5 table):**
step 1b `ux-spec.md` ← `story-plan.md + brief.md` (`produced-at`).

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: DONE — PROGRESS/stories/<story-key>/ux-spec.md`
- `VERDICT: BLOCKED — <reason> (see ux-spec.md)`

The orchestrator verifies the artifact exists before proceeding — write it first.
