# BLOOMFALL Consistency Audit — v1.2 → v1.3

> **Status:** complete. All Critical/Major/Minor findings resolved in commits `68c427c` (v1.2 batch) and `9f802a8` (v1.3 batch). This document is the baseline record: what was found, how each item was resolved, what was verified as already consistent, and what remains an open tuning target.
>
> **Scope:** `BLOOMFALL_GDD.md` (v1.2 at audit time), `ARCHITECTURE.md` (v1.2 state), `art_prompts/*.md`. Docs-only stage — no code, no `data/` folder yet.
> **Method:** full read of both docs; every number, rule, and cross-reference traced to its other occurrences; MVP scope anchors (§15) used as the arbiter where docs disagreed.

---

## Severity legend

- **Critical** — two sections state contradictory rules; a builder following one would break the other.
- **Major** — a rule is undefined, orphaned, or unteachable as written; blocks implementation or the tutorial's core lesson.
- **Minor** — copy/wording/scope mismatch; confusing but not rule-breaking.

---

## Findings & resolutions

### Critical

| # | Finding | Sections | Resolution | Fixed in |
|---|---|---|---|---|
| C1 | **Leacher drain contradiction:** C.2 table says 4 Sap/s drain, C.3 says 2/s. | C.2 ↔ C.3 | 2/s wins (matches C.3's cap-at-wave-reward math); C.2 table corrected. | v1.2 |
| C2 | **Feral HP contradiction:** C.2 rows carry mixed ×1.5/×2 multipliers while the blanket rule says all Ferals are HP ×2. | C.2 internal + blanket rule | Blanket ×2 is canonical; every C.2 row now shows HP ×2 explicitly. | v1.2 (rule), v1.3 (table rows Leacher/Bloomwreck made explicit) |
| C3 | **Tutorial beats unbankable:** beat order has the player *feed* (10 Compost) before any harvest exists — starting state is 0 Compost. | Appendix B beats ↔ §7.1 | Beats reordered: beat 3 = Harvest (fresh pile, ~15s into 45s decay → age-prorated +1% Fertility, 20%→21%), beat 4 = Feed funded by that harvest. The corpse → Compost → growth loop lands in two beats. | v1.3 |
| C4 | **Sickle Fertility rule undefined/contradictory:** pile decay gives +4% Fertility; Sickle harvest was written as "+0%" with no rule for how much Fertility a harvested pile still contributes. | §7.1 ↔ ARCHITECTURE §3.6 | Explicit age-proration rule: contribution = (age / 45s) × 4%, capped +4%. Fresh harvest ≈ +0% ("nutrients extracted dry"); near-expiry pile yields nearly full +4%. Harvesting always trades the pile's future Fertility for banked Compost now. | v1.3 |
| C5 | **A.9 guardrail violations:** nine hybrids exceed the stated caps (raw single-target ≤16 DPS, conditional spike ≤22, effective ≤24 vs the 12-ground-enemy reference wave). | A.9 table ↔ A.9 rule | Retunes applied (see table below); reference-wave assumptions made explicit in the rule text. | v1.3 |
| C6 | **MVP hero count:** §8 presents the 4-hero roster as shipping; §15 says MVP is Maren only. | §8 ↔ §15 | §8 Twin Seeds row and tool model now state: MVP ships Maren only, three heroes by 1.0. | v1.3 |
| C7 | **Feral trigger set:** §15 says toxic soil + over-feed are the only live tutorial triggers; Appendix B's wave script (Contaminated soil wave 4, nightmare guard wave 10, contagion wave 8+) and ARCHITECTURE M5 need four. | §15 ↔ Appendix B ↔ ARCHITECTURE M5 | Canonical set: **toxic soil, over-feed, contagion, nightmare guard** are live in the tutorial; ancient corruption and wild-graft Ferals arrive on later maps. All three docs aligned. | v1.3 |
| C8 | **Cooldown cap ambiguity:** "capped at −50% total" is meaningless when attunement alone is −30% — unclear whether meta stacks on top or inside. | §8 ↔ §9 ↔ §14 ↔ ARCHITECTURE §3.12 | Formula stated everywhere: **−30% attunement + up to −20% Grove trim = −50% combined cap** (additive; meta alone never exceeds −20%). | v1.3 |
| C9 | **Spore Thief steal target:** §10/Appendix B say "steals an Organ Sample"; §6/C.8 mechanic is about slotted organs converting to bench samples. | §10 ↔ §6/C.8 ↔ Appendix B wave 8 | Thief steals a **slotted organ** from a Mature organism; it converts to a bench sample on the rack and drops on Thief kill. Appendix B wave 8 row aligned. | v1.2 (rule), v1.3 (Appendix B copy) |
| C10 | **Lantern radius:** save/revert radius written as 1 tile in one place, 2 tiles in another. | C.1 ↔ C.4 ↔ C.5 | 2 tiles unified everywhere. | v1.2 |
| C11 | **Long Night guard timing:** "Nightmare guard live from wave 1" contradicts Fertility starting *at* 80% (guard needs >80% for a full wave). | §11 ↔ C.1 | Fertility starts at 80%, +2%/wave capped 100%; guard crosses into armed territory at wave 1's tick and is armed **from wave 2** every wave. Maw consumption is the only reliable sink (guard kills vent −15% each). | v1.3 |
| C12 | **Tree Mood bands overlap:** old ARCHITECTURE state machine has Afraid (<70%) swallowing Dormant (<30%), and Wary's "Fertility 20–60%" clause collides with Thriving's 40–60% band. | ARCHITECTURE §3.13 | Bands rewritten **ordered and disjoint**, first-match-wins: Dormant (Sap <30%) → Afraid (30–69%) → Thriving (Sap ≥70% AND Fertility 40–60%) → Wary (otherwise). Season folds in post-MVP. | v1.3 |

### Major

| # | Finding | Sections | Resolution | Fixed in |
|---|---|---|---|---|
| M1 | **Pressure-wave identity:** §11 and Appendix B flagged waves 4/8/11, but wave 10's composition (6 Corruptors, Burrowers, Ash Moths — pure economy harassment) is the actual pressure peak, and C.6's echo-wave hook is written at wave 10. | §11 ↔ Appendix B ↔ C.6 ↔ ARCHITECTURE §3.10 | Pressure waves are **4, 8, 10**. Wave 11 ("Breath Before") is the pre-boss general assault, unflagged. All three docs aligned. | v1.3 |
| M2 | **Corruptor poison economy ambiguity:** unclear whether Corruptor soil poison yields Compost or Fertility like corpses do. | §10 ↔ §7.1 | Corruptor poison = **pure Rot**: no Compost, no Fertility tick — a hazard, not a resource. | v1.3 |
| M3 | **Wave-2 "2 split spawns" undefined:** the wave table references split spawns with no definition. | Appendix B ↔ §10 | Defined: 2 split-spawn **pairs** — 2 Cinderlings spawning simultaneously from opposite vents, converging mid-map (plus 6 single Cinderlings). | v1.3 |
| M4 | **Wave-3 Spit unlock vs §14:** seed pool is meta-gated (plant Seeds between runs), but the tutorial force-unlocks Spit mid-run. | Appendix B ↔ §14 | Marked as a **scripted tutorial exception** to §14's meta-gated pool — the bench lesson needs the material. | v1.3 |
| M5 | **Isha in the tutorial:** tuning targets reference an "Isha-style wildcard" for the wave-8 field graft, but Isha is post-MVP and MVP is Maren-only. | Appendix B ↔ §8/§15 | Rewritten: field graft via the **Graft Knife** — the full seven-tool belt is carried from wave 1 (§8/§9); Isha herself is a post-MVP hero. | v1.3 |
| M6 | **Orphan hybrid name:** "Vineyard line" appears in the Sap-conversion cap list but no such hybrid exists in A.9. | A.9 | → **Vambaro** (the actual Lash+Leech-family Sap converter in the table). | v1.3 |
| M7 | **Soloist copy scope:** §10 says "copies your strongest organ" with no guardrail link; Appendix B/A.9 require a single organ, never a full hybrid. | §10 ↔ A.9 ↔ Appendix B | §10 wording aligned: copies your **single highest-DPS organ (A.9 — never a full hybrid)**. | v1.3 |
| M8 | **Rain Calling on fixed-season maps:** the tool overrides season modifiers, but the Heartwood tutorial has a fixed season (Eternal Summer) — the tool would be dead there. | §9 ↔ Appendix B | Scope note added: on fixed-season maps, Rain Calling clears **one active hazard effect for the wave** instead. | v1.3 |
| M9 | **M3b behavior list:** ARCHITECTURE milestone lists knockback as one of the 6 MVP enemy behaviors, but Siege Bellow (the knockback enemy) is not in the MVP roster. | ARCHITECTURE M3b ↔ §15 | M3b behaviors = **fast swarm, armored, air, burrow, steal, poison**; Siege Bellow's knockback roar is post-MVP. | v1.3 |
| M10 | **Season-turn boundaries:** ARCHITECTURE said turns at waves 4/8/12; a 12-wave run with a turn at 12 is meaningless (run ends), and §4/§11 define two turns. | ARCHITECTURE §3.10 ↔ §4/§11 | Turns at waves **4 and 8**; The Crown (post-MVP) loops the season schedule instead. | v1.3 |
| M11 | **Lantern cooldown rationale:** C.9 compared cooldowns to tending-phase length, but tending is frozen for cooldowns (ARCHITECTURE §3.12) — the comparison is meaningless. | C.9 ↔ ARCHITECTURE §3.12 | Rationale restated for combat-only ticking: a 90s cooldown ≈ 1–2 combat waves, so Lantern revert is a deliberate tempo investment. | v1.2 |

### Minor

| # | Finding | Sections | Resolution | Fixed in |
|---|---|---|---|---|
| N1 | **Worldbark art prompt shows 3 mood states** (Thriving/Afraid/Dormant); the system has 4. | art_prompts/05 ↔ ARCHITECTURE §3.13 | Prompt updated to four states, ordered worst→best, with **Wary** as the neutral baseline. | v1.3 |
| N2 | **First Gardener art prompt silhouette** ("tall gaunt humanoid tree-thing") contradicts Appendix B's "blighted **Bulb-frame** Soloist". | art_prompts/06 ↔ Appendix B | Prompt reconciled: squat, bulbous Bulb-frame body, low to the ground like a swollen seed pod; cloak dragged low. | v1.3 |
| N3 | **C.2 table doesn't show the blanket HP ×2 on every row** (only Gnasher/Sporetyrant did). | C.2 | All four rows now display HP ×2 explicitly. | v1.3 |

---

## A.9 retune ledger (C5 detail)

Guardrails: raw single-target DPS ≤ **16**; conditional spike ≤ **22**; effective DPS ≤ **24** vs the reference wave (12 ground enemies, 2 lanes). Reference-wave assumptions (made explicit in v1.3): a pierce/radius hit averages 1.7 enemies (**+0.7 extra targets/hit**); a melee sweep (RNG 1) averages 1.5 (**+0.5 extra/swing**). Calibration cases: Brambspitter 14 + 0.7×14 = **23.8**; Acidgill 7.2 + 9 + 5.0 = **21.2**.

| Hybrid | Before | After | Raw DPS | Check |
|---|---|---|---|---|
| Flailcap (Lash+Lash) | 20 / 0.8 | **17 / 0.8** | 13.6 | ✓ ≤16 |
| Sawtooth (Thorn+Lash) | 18 / 1.0 | **14 / 1.0** | 14.0 | ✓ ≤16 |
| Shrieker (Thorn+Hum) | 12 / 1.2 | **11 / 1.2** | 13.2 | ✓ ≤16 |
| Causticclaw (Lash+Spit) | 16 / 0.9 | **14 / 0.9** | 12.6 | ✓ ≤16 |
| Bellydrum (Lash+Hum) | 14 / 1.0 | **13 / 1.0** | 13.0 | ✓ ≤16 |
| Mawgrip (Lash+Leech) | 15 / 0.9 | **14 / 0.9** | 12.6 | ✓ ≤16 |
| Provoclash (Lash+Lure) | 16 / 1.0 (20/1.1 vs taunt) | **15 / 1.0 (19 / 1.1 vs taunt)** | 15.0 | ✓ ≤16; conditional 19×1.1 = 20.9 ≤22 |
| Tripwire (Lash+Rootlock) | 15 / 0.9 | **14 / 0.9** | 12.6 | ✓ ≤16 |
| Hunter's Lash (Lash+Eye) | 17 / 0.9 | **16 / 0.9** | 14.4 | ✓ ≤16; marked spike 14.4×1.5 = 21.6 ≤22 |

---

## Verified-consistent ledger (checked, no change needed)

These numbers appear in multiple places and were traced to confirm agreement — do not re-flag without a real contradiction:

- **45 graft combos** (9 organs choose-2 + frame math) — §6 ↔ A-tables ↔ §15.
- **Sap trickle 7–11/wave** — §7 ↔ §7.1 economy targets.
- **Wave rewards +30 → +90** — §7 ↔ Appendix B wave table (wave 1 = +30, wave 11 = +90).
- **Corpse pile yields:** decay 8 Compost / +4% Fertility; Sickle 12; Maw 1.5× decay rate, no Fertility — §7.1 ↔ ARCHITECTURE §3.6.
- **Boss payout:** 300 HP, collapse → 60 Compost + 3 Seeds; Dream-10 Option B → 5 Seeds — §10 ↔ Appendix B ↔ ARCHITECTURE §3.11.
- **Feral cap 3** (4 under Dream B curse) — C-appendix ↔ Appendix B dream table.
- **Sample rack cap 6** — §6 ↔ HUD spec (ARCHITECTURE).
- **Starting state:** 120 Sap, 0 Compost, Heartwood 100 Sap Level, Fertility 20% — Appendix B ↔ §7.
- **MVP roster:** 1 hero (Maren), Frames Bulb/Stalk/Maw, 9 organs / 12 grafts, 6 enemies + Soloist, 3 dreams, Gnasher+Leacher Ferals — §15 ↔ Appendix B ↔ ARCHITECTURE milestones.

---

## Open items (deliberately deferred — not inconsistencies)

1. **Mood band numbers** (−20%/−10%/+10% RATE etc.) are shipped defaults, tuning targets — ARCHITECTURE §3.13 says so explicitly.
2. **Reference-wave assumptions** (+0.7 pierce/radius, +0.5 sweep) are RNG-1 estimates; the economy spreadsheet (MVP deliverable, §15) must validate them against real wave sims.
3. **Long Night leaderboards** — post-1.0 by design (§11).
4. **Season folding into mood bands** — post-MVP (map-bias tint), noted in §3.13.
5. **Siege Bellow / knockback** — post-MVP enemy (M3b note).
6. **Isha, Old Bram, Twin Seeds** — post-MVP heroes (§8/§15); Twin Seeds additionally gated on split-control UI feasibility.

---

## Baseline for future passes

- Current source of truth: **GDD v1.3** (`9f802a8`), ARCHITECTURE header refs v1.3.
- When either doc changes a number in the verified-consistent ledger above, re-trace every occurrence — the ledger is the regression list.
- Any new hybrid must be checked against the A.9 triple cap (16 / 22 / 24) using the stated reference-wave assumptions before it enters a table.
- Any new Feral trigger must be assigned to a map: tutorial (the four live triggers) or later maps.