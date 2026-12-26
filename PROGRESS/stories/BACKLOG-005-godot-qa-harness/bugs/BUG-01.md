# BUG-01: `--qa-script` file-not-found → infinite `_Process` NRE flood, no quit

- Severity: MINOR
- Test case: TC-01 (found en route; the four pinned parse-error scripts all pass)
- Repro: branch `sdlc/BACKLOG-005-godot-qa-harness` @ ff62309 (working tree),
  headless run with a nonexistent script path:
  ```bash
  cd src/Bloomfall.Game
  /Applications/Godot_mono.app/Contents/MacOS/Godot --headless . -- \
    --qa-script /nonexistent/script.txt 2>&1 | tee /tmp/flood.log
  # engine never quits; watchdog kill after 10 s → exit 143/124
  ```
- Expected: a hard error with a non-zero exit (spirit of AC 1's
  "hard error … non-zero exit" for unusable scripts): log the missing-file
  condition and `Quit(1)`, like the parse-error path.
- Actual: `Boot._Ready` (Boot.cs:107) wraps only `QaScriptError` in its catch —
  `File.ReadAllText`'s `DirectoryNotFoundException`/`FileNotFoundException`
  escapes `_Ready`, Godot logs it and keeps the scene alive. `_run` stays
  null, so `_Process` hits a `NullReferenceException` at Boot.cs:525
  (`_fitPending` block dereferences `_run.Sim.Grid`) **every frame forever** —
  a 4.7 MB NRE-flood log in 10 s, engine never exits, exit code 143 (watchdog
  SIGTERM) instead of a clean non-zero quit.
- Evidence: `PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/TC-01-ioflood.log`
  (full 21 788-line flood run), `BUG-01-nre-flood.log` (trimmed excerpt:
  DirectoryNotFoundException at Boot.cs:107 + repeating Boot.cs:525 NRE).
- Suggested fix (for step 5, not applied here): broaden the catch at
  Boot.cs:105-115 to `Exception` (or add an `IOException` branch) — log
  `qa-script error: cannot read <path>: <msg>` + `GetTree().Quit(1)`.
## Status: FIXED-VERIFIED (step 6b re-run, loop 1)

Revision loop 1 (R1-4) broadened Boot.cs's script-read catch to `Exception`
(`qa-script error: cannot read <path>: <msg>` + `Quit(1)`) and added an
`if (_run is null) return;` guard in `_Process`. Re-verified headless:
missing-script path logs a single clean error line, exits 1, zero NREs
(evidence: `PROGRESS/shared/BACKLOG-005-godot-qa-harness/evidence/BUG-01-reverify.log`;
prior flood evidence archived to `evidence/prior/`). Source pin
`QaBootHookTests.QaScriptMissingFile_CaughtAndQuits` green (Game.Tests 205/205).
