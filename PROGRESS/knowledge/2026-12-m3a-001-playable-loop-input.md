# Knowledge: M3a-001-playable-loop-input

## 2026-12-24 — M3a-001-playable-loop-input — pure InputMapper seam for full input wiring
verified-on: 2026-12-24
systems: game/input, game/scenes, game/hud, tests/game
The whole action matrix (Ready, belt hotkeys 1–7, feed, harvest, prune, frame cycle,
click precedence) lives in a zero-Godot-types `InputMapper` that emits the sim's
existing `GameCommand*` records; `Boot.cs` is the only Godot-side wiring
(`_UnhandledInput` → mapper → `Sim.*`). This keeps 22 xunit tests runnable without
Node2D and preserves the "view never mutates sim state except through commands" rule.
Frame cycling order comes from `frames.json` array order — `FrameCatalog.All` is
unordered, so never derive order from it. Phase/cooldown gating stays entirely
sim-side: the mapper has zero client-side gating and rejections surface the sim's
own detail strings via the HUD hint line.

## 2026-12-24 — M3a-001-playable-loop-input — `--scripted-loop` headless full-loop smoke gate
verified-on: 2026-12-24
systems: game/scenes, ci
An `OS.GetCmdlineUserArgs()` hook in Boot.cs proves the playable loop end-to-end
headless: plant at a fixed tile → fixed-delta fast-forward to Tending under a tick
budget → Ready through the real mapper path → pinned `Bloomfall scripted loop —
wave 2 active` log line, grepped by the CI `godot-boot` job. Determinism: advance by
fixed delta with a tick budget, poll sim state, never wall clock; macOS has no
`timeout`, so local runs use background-kill caps.

## 2026-12-24 — M3a-001-playable-loop-input — StoryBoard key regex rejected M3a-* keys
verified-on: 2026-12-24
systems: tools/storyboard, tests/tool
`tests/Bloomfall.Tool.Tests/IndexGeneratorTests.cs` carried a stale key regex
(`^(M[0-7]|BACKLOG)-…`) missing the optional letter suffix documented in
`PROGRESS/README.md` and used by `tools/StoryBoard/SetCommand.cs` — every `M3a-*`
story failed `BoardStore_LiveRepo_LoadsAtLeastThirtyStoriesWithValidKeys` on main.
Fixed in 4165256 (M3a-001 addendum): keep the test regex aligned with
`SetCommand.cs` when the story-key format changes.