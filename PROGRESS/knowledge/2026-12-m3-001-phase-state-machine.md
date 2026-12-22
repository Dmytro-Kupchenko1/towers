# 2026-12 — M3-001-phase-state-machine: night-shift step-5 infra failures

Story: M3-001-phase-state-machine (full lane, night-shift).

Learnings:

1. **Sub-agent infra cancellations ≠ gate failures.** Three step-5 implementer
   children died with zero progress (provider ECONNREFUSED / spin loops with
   empty message content and no tool calls). The red phase survived on disk
   (`PhaseStateMachineTests.cs`, uncompiling) — always check disk state before
   re-dispatching; the resumed prompt must state exactly what exists.
2. **Foreman handoff works.** When child sessions are unreliable, the night-shift
   foreman can run a step directly in the main worktree. Orchestrator then: abort
   its own children (follow-up "STOP, reply ABORTED"), verify artifacts on
   arrival, continue from the next step. No worktree conflicts if children are
   aborted before the handoff session writes.
3. **Step-5 recovery prompt pattern that worked:** list verbatim disk state
   (file, line count, compile status), order "write implementation files
   FIRST, build/test after", and forbid spinning ("if a tool call fails, change
   approach, don't repeat the identical call").
4. **TickClock epsilon:** float division jitter (e.g. 29f/60f landing ~1.8e-7
   short of a boundary) needs a 1e-6 tolerance in the accumulator or anchor+N
   tick pins fail. Now pinned by PhaseStateMachineTests.
5. **macOS has no `timeout`** (BACKLOG-004 standing workaround): use
   `cmd & pid=$!; sleep N; kill $pid` for wall-clock-capped Godot smoke runs.