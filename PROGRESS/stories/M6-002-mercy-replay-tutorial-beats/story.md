---
story-key: M6-002-mercy-replay-tutorial-beats
state: todo
depends-on: [M3-003-runstate-snapshot-restore, M6-001-soloist-boss-copy-escorts]
---

# User Story: Mercy refight + win condition + tutorial beats

## Story

As a player, I want a first-loss mercy (refight wave 11 with +20 Sap from the
checkpoint), win = Seeds ×3 on Soloist kill, and five scripted tutorial beats, so the
run has its full arc and onboards new players.

## Context

- GDD §15 (mercy: wave-11 refight +20 Sap; win = Seeds ×3), §4 (tutorial beats:
  plant/kill/harvest/feed/dream). ARCHITECTURE §3.14 (snapshot), §8 M6.
- Current state: snapshot/restore exists (M3-003); Soloist exists (M6-001).

## Acceptance criteria (draft — refined in step 1)

- [ ] First-loss mercy: on Sap Level 0 defeat, offer refight of wave 11 from the
  wave-11 checkpoint snapshot with +20 Sap; second loss = run over.
- [ ] Win condition: Soloist death → Seeds ×3 granted (meta currency), run-complete
  state.
- [ ] Tutorial beats: 5 scripted prompts (plant, kill, harvest, feed, dream) fired by
  run events; each telegraphs the associated Feral trigger or graft flow.
- [ ] Mercy snapshot restore is bit-identical (verified via M3-003 hash test).
- [ ] Tests: mercy flow end-to-end (defeat → refight → win/loss); Seeds payout; beat
  firing order.

## Constraints / notes

- Mercy is once per run (first loss only).
- Tutorial beats are data-driven (strings/timing in `data/`), not hardcoded.