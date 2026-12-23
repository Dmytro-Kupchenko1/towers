# Knowledge Base

Append-only, dated entries. Reusable learnings from stories: decisions made,
gotchas hit, patterns established. Never rewrite history — append corrections.

Entry format (per SDLC-IMPROVEMENTS-PLAN WP-5):

```markdown
## <YYYY-MM-DD> — <story-key> — <topic>
verified-on: <YYYY-MM-DD>          # last time the claim was re-checked against the repo
systems: <comma-separated touchpoint tags>   # e.g. sim/tending, game/views, data/waves
supersedes: <entry header or —>    # optional; for corrections
<what was learned, 1–3 sentences>
```

- `verified-on` is mandatory for new entries; the orchestrator flags entries
  older than the current story's start date as "check before relying".
- `systems:` tags name the story's touchpoints (sim system folders, game
  folders, `data/` files). The orchestrator filters entries by tag when
  building a story's `brief.md` and dispatch prompts, and agents grep by tag —
  nobody reads the whole corpus. Use tags matching `src/Bloomfall.Sim/<System>/`,
  `src/Bloomfall.Game/`, or `data/` names.
- `storyboard report` counts stale entries (no `verified-on`, or not re-verified
  within 10 stories) — cheap rot detection, no extra process.
