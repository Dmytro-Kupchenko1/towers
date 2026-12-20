---
name: SDLC Helper - Escalate to Human
description: Helper skill. Stop the pipeline on uncertainty and produce a concise escalation report for the human with the blocking question and recommended options.
---

# Helper: Escalate to Human (orchestrator-only)

Escalation is centralized: **only the orchestrator escalates**. Pipeline steps and
their sub-agents never contact the human directly — they report blockers back to the
orchestrator (e.g. `NEEDS_HUMAN` / `BLOCKED` verdicts), and the orchestrator decides
whether to run this helper.

Run it whenever the pipeline is uncertain, blocked, or a decision exceeds AI authority:
gate failed twice, contradictory docs, scope ambiguity, destructive/irreversible action
needed, missing tooling/auth, or any conflict with AGENTS.md hard boundaries.

## Process

1. Write `ESCALATION.md` in `PROGRESS/stories/<story-key>/`:

```markdown
# Escalation: <story-key>
## When / which step
<pipeline step and date>
## Situation
<what was being done, 2-3 sentences>
## What was tried
<attempts, verdicts, artifact references>
## Blocking question
<one concrete question the human must answer>
## Options considered
- Option A: <pros/cons>
- Option B: <pros/cons>
## Recommendation
<your suggested option and why>
## Artifact paths
<relevant files under PROGRESS/stories/<story-key>/ and branch name>
```

2. Report to the orchestrator/user in this compact form:

```
ESCALATION — <story-key> @ step <n>
Question: <blocking question>
Recommendation: <option>
Details: PROGRESS/stories/<story-key>/ESCALATION.md
```

## Rules

- Escalate early rather than guessing on anything irreversible (force-push, branch
  deletion, data migrations, doc contradictions in CONSISTENCY_AUDIT.md).
- Never loop forever: if a gate returned REVISE twice, escalate immediately.
- After the human answers, resume the pipeline at the step that was blocked.
  The orchestrator sets story `state: blocked` while escalated and restores the
  pre-escalation state when resuming.

## Final line (verdict contract)

Your last reply line must be exactly one of:

- `VERDICT: ESCALATED — <story-key>`
- `VERDICT: RESUMED — resuming at step <n>`
