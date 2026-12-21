# Knowledge Base

Append-only, dated entries. Reusable learnings from stories: decisions made,
gotchas hit, patterns established. Never rewrite history — append corrections.

Entry format (per SDLC-IMPROVEMENTS-PLAN WP-5):

```markdown
## <YYYY-MM-DD> — <story-key> — <topic>
verified-on: <YYYY-MM-DD>          # last time the claim was re-checked against the repo
supersedes: <entry header or —>    # optional; for corrections
<what was learned, 1–3 sentences>
```

- `verified-on` is mandatory for new entries; the orchestrator flags entries
  older than the current story's start date as "check before relying".
- `storyboard report` counts stale entries (no `verified-on`, or not re-verified
  within 10 stories) — cheap rot detection, no extra process.
