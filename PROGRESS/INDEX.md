# Story Index

Mirrors `state` from each story's `story.md` frontmatter. The orchestrator updates
this table at every state change. Keep in sync with `PROGRESS/stories/*/story.md`.

| Story key | Title | State | Depends on | Branch | PR |
|-----------|-------|-------|------------|--------|----|
| BACKLOG-001-sdlc-p0-hardening | SDLC P0 hardening (verdict contract, status, CI, arch guards) | done | — | sdlc/BACKLOG-001-sdlc-p0-hardening | landed via main, branch empty (closed 2026-12-20) |
| BACKLOG-002-sdlc-p1-agents-fastlane | SDLC P1 (least-privilege agents, fast lane, knowledge read-back) | done | — | — | landed via main, branch never created (closed 2026-12-20) |
| BACKLOG-003-sdlc-ci-storyboard-hardening | SDLC hardening phase 1 — CI coverage, Godot boot job, StoryBoard tool | in progress | — | sdlc/BACKLOG-003-sdlc-ci-storyboard-hardening | — |
| M0-001-data-driven-map-load | Data-driven map load — heartwood.json → MapGrid | done | — | sdlc/M0-001-data-driven-map-load | https://github.com/Dmytro-Kupchenko1/towers/pull/1 (merged) |
| M0-002-flow-field-enemy-march | Flow field + enemy march — watch a wave walk and lose HP | done | M0-001 | sdlc/M0-002-flow-field-enemy-march | https://github.com/Dmytro-Kupchenko1/towers/pull/2 (merged) |
| M0-003-godot-grid-view | Godot grid view — see the march | done | M0-002 | sdlc/M0-003-godot-grid-view | https://github.com/Dmytro-Kupchenko1/towers/pull/3 (merged) |
| M1-001-sap-compost-wallets | Sap/Compost wallets + trickle | todo | M0-002 | — | — |
| M1-002-plant-organisms-root-nodes | Plant organisms on Root Nodes | todo | M1-001 | — | — |
| M1-003-projectiles-corpse-piles | Combat — Thorn fires, enemies die, corpses pile | todo | M1-002 | — | — |
| M1-004-wave-one-playable-loop | Wave 1 playable end-to-end with production sprites | todo | M1-003, M0-003 | — | — |
| M2-001-corpse-decay-fertility | Corpse decay → Compost + Fertility | todo | M1-003 | — | — |
| M2-002-sickle-feeding-growth | Tool belt + Sickle/Shears + feeding growth | todo | M2-001, M1-002 | — | — |
| M2-003-corruptor-rot-wave-four | Corruptor + rot bloom — waves 2–4 playable | todo | M2-001, M0-002 | — | — |
| M3-001-phase-state-machine | Phase state machine — Scouting → Combat → Tending | todo | M2-002 | — | — |
| M3-002-wave-director-twelve-waves | Wave director — full 12-wave Heartwood table | todo | M3-001 | — | — |
| M3-003-runstate-snapshot-restore | RunState snapshot/restore — bit-identical checkpoints | todo | M3-002 | — | — |
| M3-004-enemy-roster-behaviors | Enemy roster — Husk, Ash Moth, Burrower, Spore Thief + drops | todo | M3-002 | — | — |
| M3-005-dream-framework-three-dreams | Dream framework — 3 Heartwood dreams | todo | M3-002 | — | — |
| M4-001-graft-table-dps-guardrails | Graft table — 45 combos, wild rules, DPS guardrails | todo | M1-003 | — | — |
| M4-002-sample-rack-bench-grafts | Sample rack + bench grafts — signature mechanic live | todo | M4-001, M3-004, M2-002 | — | — |
| M4-003-bench-codex-socket-ui | Graft bench + Codex + socket UI | todo | M4-002 | — | — |
| M5-001-feral-triggers-gnasher-leacher | Feral triggers + Gnasher/Leacher | todo | M2-002, M3-001 | — | — |
| M5-002-contagion-lantern-revert | Contagion + Lantern revert + rot-feed wild hybrid | todo | M5-001 | — | — |
| M5-003-nightmare-guard-brood-cap | Nightmare guard + brood merge | todo | M5-001, M3-005 | — | — |
| M6-001-soloist-boss-copy-escorts | Soloist boss — copy, escorts, echoes, payout | todo | M3-004, M4-001, M5-002 | — | — |
| M6-002-mercy-replay-tutorial-beats | Mercy refight + win condition + tutorial beats | todo | M3-003, M6-001 | — | — |
| M7-001-grove-save-tree-memory | Grove save + Tree memory between runs | todo | M6-002 | — | — |
| M7-002-menus-hud-complete | Menus + complete HUD | todo | M6-002 | — | — |
| M7-003-tree-mood-audio-director | Tree mood system + audio director | todo | M2-002 | — | — |
| M7-004-balance-export-autoplay-tools | BalanceExport CSVs + headless auto-play bot | todo | M6-002 | — | — |
