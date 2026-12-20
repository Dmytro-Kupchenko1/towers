# BLOOMFALL
**A living-tower defense game — Full Design Specification v1.3**

> **v1.3 changelog:** consistency audit pass. MVP hero count aligned (§8↔§15: the vertical slice runs Maren; three heroes ship by 1.0). Tutorial Feral trigger set aligned (§15↔Appendix B↔ARCHITECTURE M5: toxic soil, over-feed, contagion, and the nightmare guard are all live in the tutorial; ancient corruption and wild grafts arrive later). Sickle harvest gets an explicit age-proration Fertility rule (§7.1) and tutorial beats 3/4 reordered so feeding is bankable. A.9 guardrail violations fixed — Sawtooth, Hunter's Lash, Shrieker, Flailcap, Bellydrum, Causticclaw, Mawgrip, Provoclash, Tripwire retuned; reference-wave target assumptions made explicit (A.9). Orphan "Vineyard line" → **Vambaro** (A.9). Cooldown cap stated as a formula (§8/§14: combined −50%, meta alone ≤ −20%). Rain Calling scope note (§9). Pressure-wave flag moved to wave 10 (§11↔Appendix B). Wave-2 split spawns defined; wave-3 Spit unlock marked as a scripted tutorial exception (§B). C.2 table shows HP ×2 on every row. Long Night sink/guard timing clarified (§11). Corruptor poison = pure Rot, no Fertility gain (§10). Soloist copy wording aligned to A.9/Appendix B (§10).
>
> **v1.2 changelog:** resolved Leacher drain contradiction (C.2's 4/s → 2/s, matching C.3); Feral blanket HP ×2 rule is canonical (C.2 table aligned); Lantern save/revert radius unified to 2 tiles (C.1/C.4); Spore Thief steals a *slotted organ* that converts to a bench sample (§10/C.8); C.9 Lantern-cooldown rationale restated for combat-only cooldown ticking (tending is frozen).
>
> **v1.1 changelog:** resolved the season-structure contradiction (§4/§11); added the Organ Sample drop table (§6); defined economy numbers — Sap trickle, corpse/fertility model, growth curve (§7.1); clarified Sap vs. Sap Level (§7); hero tool-attunement model (§8/§9); enemy stat + leak-damage block (§10); balance guardrail fixes — Flailcap, Hunter's Lash, effective-DPS rule (A.1/A.3/A.9); deterministic Feral contagion (C.1/C.5/C.7); Nightmare spiral-breaker mechanism (Appendix B); Dream 10 Option B rebalance; MVP scope calls (§15).

---

## 1. Elevator Pitch

You are the last **Gardener** defending the **Worldbark** — a colossal, slowly dying tree at the center of a blighted world. Unlike tower defense games where you place static turrets, here **your towers are alive**: they grow, mutate, feed, rot, and can be grafted together into new hybrid species. Every enemy that dies becomes compost that feeds your garden — but let the soil grow too rich, and it turns toxic.

> *"The tree doesn't fight. The tree becomes whatever the fight demands."*

**Genre:** Organic tower defense / base-building hybrid with roguelite runs
**Platforms:** PC (Steam), Switch 2, tablet
**Session length:** 25–40 min runs, persistent meta-progression
**Players:** Single-player + async "Grove sharing" (friends see your garden, leave seedlings) — **post-1.0 feature**, not in MVP

---

## 2. Design Pillars

1. **Nothing is static.** Towers grow, enemies decay, seasons turn. The battlefield is a living system, not a grid.
2. **Grafting over shopping.** You don't buy turret #17. You combine organs and watch emergent hybrids appear.
3. **Risk is baked into the economy.** Fertility is power *and* poison. Every resource you bank is a future rot risk.
4. **The tree is a character.** It speaks in dreams, remembers how you shaped it, and physically reacts to your play.
5. **Readable chaos.** Mutation is wild, but the UI always shows what an organism *wants* to become.

---

## 3. Setting & World

The world is a dying forest-planet. Blight ("the Ashen") leaks from **Vents** at the map edges and marches toward the Worldbark's **Heartwood** — the tree's core. If the Heartwood's Sap Level hits zero, the run ends.

Tone: melancholy but hopeful. Ghibli-meets-Decay. Ruins are overgrown, not destroyed. The tree is ancient, gentle, and slowly afraid.

---

## 4. Core Gameplay Loop

**Minute-to-minute (combat wave):**
1. Scout the wave preview (enemy types, vents opening, season effects).
2. Spend **Sap** (currency) to plant organisms on **Root Nodes** (fixed build spots).
3. Spend **Compost** (from enemy corpses) to feed, prune, or graft organisms mid-wave.
4. Use Gardener tools (active abilities) at critical moments.
5. Survive the wave. Corpses pile up → soil fertility rises → decide: harvest now or risk rot?

**Between waves (tending phase, ~30s baseline):**
- Prune branches to reshape enemy paths.
- Graft harvested organs into hybrids.
- Answer the Tree's dream (small narrative choice with mechanical payoff).
- **Pacing rule:** the tending timer pauses until the player presses "Ready." The deepest decisions of the game (graft, feed, prune) live here, so the phase is player-paced — 30s is the target rhythm, not a hard clock.

**Run arc:** 12 waves across one **Season cycle**: waves 1–4 **Summer**, 5–8 **Autumn**, 9–12 **Frost** — each turn escalates modifiers and changes corpse behavior (piles surviving a season turn become Rot tiles, §7.1/§10). Maps bias the cycle (§11). Win → the Grove persists; you unlock seeds, tools, and lore for the meta-grove.

**Loss:** The Heartwood falls, but **Seeds survive** — meta-currency that unlocks permanent grove upgrades (roguelite layer).

---

## 5. The Living Tower: The Worldbark itself

The tree is both your base and your map:

- **Heartwood Core:** has Sap Level (HP). Regenerates slowly if you keep soil healthy.
- **Branch Nodes:** dynamic path-building. You spend Sap to *grow* branches (walls that redirect enemy pathfinding — classic maze TD) or *prune* them (open lanes for your kill-corridors).
- **Root Nodes:** fixed organic build platforms (~20–30 per map), arranged in rings around the trunk.
- **The Tree moods:** Sap Level, Soil Fertility, and Season combine into a visible "Tree Mood" (Thriving / Wary / Afraid / Dormant). Mood passively buffs or debuffs all organisms — a global risk meter the player steers.

**Unique feature — The Tree Remembers:** shapes you build persist between runs in the meta-Grove. A branch maze you carved in run 1 is still there in run 5, slowly healing blight scars.

---

## 6. Organisms (Your "Towers")

Organisms are built from **Frames + Organs**. A Frame is the body (determines footprint, cost, growth speed). Organs are modular parts slotted into 2–3 sockets.

### Frames
| Frame | Role | Sockets | Notes |
|---|---|---|---|
| **Bulb** | Standard | 2 | Cheap, fast-growing baseline |
| **Stalk** | Long-range | 3 | Fragile, tall, hits air units |
| **Maw** | Melee/aura | 2 | The only frame plantable on open lane tiles. Blocks the tile (enemies reroute; placement validation never fully seals a lane) and eats corpse piles/rot tiles within 1 tile at 1.5× decay Compost rate. The primary fertility sink. |
| **Bloom** | Support | 3 | No attack; buffs neighbors |
| **Spire** | Elite | 4 | Late-run only; costs Compost to plant |

### Organs (the mutation vocabulary)
- **Thorn** — physical projectile damage
- **Lash** — melee sweep, hits ground adjacent
- **Spit** — acid, armor-melting DoT
- **Hum** — sonic pulse, hits flying + stuns
- **Leech** — drains HP from enemies, converts to Sap
- **Lure** — taunts/slows enemies (path control)
- **Beacon** — buffs attack speed of adjacent organisms
- **Rootlock** — anchors ground enemies in place briefly
- **Eye** — reveals camo/burrowed enemies, +crit vs marked

### Grafting (the signature mechanic)
Kill a unique enemy → it drops an **Organ Sample**. At the Grafting Bench, combine any two harvested samples:
- Most combos produce a known hybrid (e.g., Thorn+Hum = **Shrieker**: piercing sonic spikes). The hand-authored table has **45 combos** (Appendix A).
- Some combos produce **discovered hybrids** — one-per-run surprises logged in your Codex, plus "wild grafts" with random results for the desperate (A.8).

**Organ Samples (where grafting material comes from):**
- The bench consumes **Organ Samples**, not seed-pool organs. Planted organisms use seed-pool base organs; samples are harvested from the Ashen and exist only for grafting.
- **First kill of each enemy type per run** drops a guaranteed sample of that type's primary organ (drop table below).
- **Repeat kills:** 25% chance to drop the enemy's secondary organ.
- **Run start:** the bench rack holds two free samples (**Thorn, Lure**) so grafting is possible before the first unique kill.
- **Sample rack cap: 6.** Overflow converts to 5 Compost each. Samples are lost on run end.

#### 6.1 Organ Sample drops (enemy → organ)

| Enemy | Primary sample | Secondary sample |
|---|---|---|
| Cinderling | Thorn | Lash |
| Husk | Spit | Rootlock |
| Ash Moth | Hum | Lure |
| Burrower | Rootlock | Eye |
| Corruptor | Spit | Leech |
| Spore Thief | Lure | Beacon |
| Siege Bellow | Hum | Leech |
| Soloist (boss) | Any two table organs the player is missing | — |

**Growth:** Organisms planted as seeds. Between waves they grow stages (Sprout → Juvenile → Mature → Ancient). Ancient organisms can *spontaneously mutate* based on what they've been killing — a Leech that's been drinking blood from armored Husks might sprout acid. Mutation is telegraphed by the organism's "craving" icon.

**Rot:** Over-fed organisms (excess Compost) or organisms standing on toxic soil mutate *downward* into Feral versions — powerful but they attack your own branches and steal Sap until killed or pruned.

---

## 7. Economy: Sap, Compost, and Fertility

| Resource | Source | Use |
|---|---|---|
| **Sap** | Heartwood trickle, Leech organs, wave rewards | Planting, branching, pruning |
| **Compost** | Enemy corpses decay into soil | Feeding organisms, grafting, Spire frames |
| **Fertility** (map state) | Accumulates from composting | Multiplies organism growth speed |

**Sap vs. Sap Level (naming):** *Sap Level* is the Heartwood's structural blood — its HP pool, damaged by leaks (§10), healed by healthy soil. *Sap* is spendable currency drawn from the Heartwood: a passive **trickle of 1 Sap per 8s during combat** (~7–11 Sap per wave), plus wave rewards and Leech conversion. Spending Sap never damages the Heartwood; the two pools share a name and a theme, nothing else.

**The Fertility gamble:** Fertility 0–60% is safe and boosts growth. Above 60%, **Rot blooms** — toxic patches appear under corpses, killing organisms standing on them and attracting Feral mutations. Players must actively harvest (Sickle), compost into Maws, or let it ride for a big growth payoff. This single meter drives every macro decision of a run.

### 7.1 Economy numbers (v1.1)

**Corpses, decay, harvest.** Enemies that die within 1 tile of 2+ others form a **corpse pile** (45s decay timer):
- **Left to decay:** banks 8 Compost and adds **+4% Fertility** per pile. Death feeds everything.
- **Sickle harvest:** banks **12 Compost** and clears the pile. Its Fertility contribution is **prorated by pile age**: (age / 45s) × 4%, capped at +4% — a fresh harvest yields ~+0% ("nutrients extracted dry"), a pile near decay expiry yields nearly the full +4%. Harvesting always trades the pile's future Fertility for banked Compost now.
- **Pile surviving a season turn or 90s+ alive:** becomes a **Rot tile** — toxic, triggers C.1 poisoning; Sickle clears it for 12 Compost.
- **Maw:** eats piles/rot tiles within 1 tile at 1.5× decay Compost rate, no Fertility gain.

**Growth multiplier curve (the ride-high payoff):**

| Fertility | Growth speed | Risk state |
|---|---|---|
| 0–20% | ×1.0 | Safe |
| 20–40% | ×1.25 | Safe |
| 40–60% | ×1.5 | Safe — optimal banking band |
| 60–80% | **×2.0** | Rot tiles bloom; Feral triggers armed |
| 80%+ | ×2.0 | Nightmare guard active (C.1); rot everywhere |

Riding 60–80% doubles growth — that is the gamble's prize. Rot is the price.

**Feeding:** 10 Compost per growth stage (Sprout → Juvenile → Mature → Ancient). Over-feeding trigger: >40 Compost in one tending phase (C.1).

**Wave rewards:** +30 Sap (wave 1) rising to +90 (wave 11), per Appendix B.

---

## 8. Characters

### The Gardener (player avatar — 4 selectable heroes)
| Hero | Attuned tools | Identity |
|---|---|---|
| **Maren, the Pruner** | Sickle, Prune Shears | Combat-generalist; shapes paths mid-fight |
| **Old Bram** | Lantern, Wheelbarrow | Economy/tank player; manipulates fertility directly |
| **Isha the Grafted** | Graft Knife, Seed Cache | Mutation specialist; builds hybrids in real time |
| **The Twin Seeds** | Two tiny bodies, split control | Hard mode; runs two micro-lanes at once — **post-launch** (split-control UI on tablet/Switch 2 is a major ask; the MVP ships Maren only, three heroes by 1.0 — §15) |

**Tool model (resolves §8 vs §9):** every Gardener carries the **full seven-tool belt** (§9) — corpse harvest (Sickle) and rot response are never hero-gated. Each hero is *attuned* to two tools: attuned tools run **−30% cooldown and +50% effect**. Heroes level via meta-Grove, not runs; leveling only trims attuned cooldowns: **−30% attunement + up to −20% Grove trim = −50% combined cap** (§14). The organisms are the power, the Gardener is the hands.

### The Worldbark (semi-character)
Speaks only in **dreams** between waves — short, impressionistic vignettes ("I dreamt of ash falling like snow. Plant something that hates silence."). Choices in dreams give run modifiers: boons, curses, or Codex lore. The tree's "voice" shifts as Sap drops — from poetry to fragments.

### Companion creatures (meta-unlocks)
Small persistent critters in the Grove that passively help: a **Dung Beetle** (auto-composts one corpse/wave), a **Wren** (scouts next wave's composition), a **Blight Hound** (sniffes out hidden Vents). Collectible, not combat units.

### Antagonist: The Ashen Choir
The Blight isn't mindless — it *sings*. Boss enemies are "Soloists": blighted organisms the Choir has grafted from **your own discarded corpses**. Late-run bosses literally use your failed hybrids against you. Narrative hook: the Choir is the tree's first Gardener, centuries dead, who decided the tree should be mercy-killed.

---

## 9. Tools (Gardener Actives)

Active abilities on cooldown — **every Gardener carries all seven** (§8). Each hero is attuned to two (§8); attuned copies run −30% cooldown and +50% effect. Meta-Grove upgrades trim attuned cooldowns further (bounded — see §14):

- **Sickle** — instant AoE harvest of corpses in radius (converts to Compost, clears rot risk).
- **Prune Shears** — cut a branch or organism instantly, refunding 50%.
- **Graft Knife** — field-graft two organs without the bench (one combo per wave).
- **Lantern** — placed light: slows, reveals, prevents Feral mutation in radius.
- **Wheelbarrow** — drag a corpse anywhere (set up fertility bombs or feed a Maw).
- **Rain Calling** — one-time season modifier override (summer downpour ends a drought wave). Fixed-season maps (the Heartwood tutorial) have no season to override — there it clears one active hazard effect for the wave instead.
- **Seed Cache** — bank one organism seed to skip its next-wave cost.

---

## 10. Enemies (The Ashen)

| Enemy | HP | Speed | Leak dmg | Behavior | Counter-play |
|---|---|---|---|---|---|
| **Cinderling** | 20 | Fast | 2 | Fast swarm, leaves small corpse piles | AoE, Lash organisms |
| **Husk** | 90 (armored) | Slow | 6 | Slow armored tank | Acid (Spit), crit (Eye) |
| **Ash Moth** | 25 | Fast | 3 | Flying, ignores branches | Hum/Stalk (anti-air only) |
| **Burrower** | 40 | Medium | 4 | Tunnels past first organism line | Eye + Rootlock |
| **Corruptor** | 50 | Slow | 3 | Poisons soil tiles as it walks (rot without corpses: no Compost, no Fertility — pure hazard) — attacks your *economy* | Kill at range; Lantern zones |
| **Spore Thief** | 30 | Very fast | 2 | Steals a slotted organ from a Mature organism (converts to a bench sample; dropped on kill) and flees | Chokepoints, Lure |
| **Siege Bellow** | 120 | Slow | 5 | Sonic roar that knockbacks organisms one tile | Branch mazes to absorb knockback |
| **Soloist (boss)** | 300 | Slow | 25 | Uses a graft of your own killed organisms; adapts mid-fight by copying your single highest-DPS **organ** (A.9 — never a full hybrid) | Spread damage; don't let one organism dominate |

**Leak rule:** an enemy that reaches the Heartwood deals its leak damage to Sap Level and is consumed (vanishes into the bark). Heartwood starts at 100 Sap Level. Reference scale: one Bulb+Thorn (~12 DPS) kills a Cinderling in ~2s.

**Decay system:** corpses don't vanish. Enemies that die near each other form **corpse piles** that slowly rot into fertility and Compost (§7.1) — or, if ignored through a season turn or 90s+ alive, into Rot tiles and Feral mutations. The battlefield's memory is a core tactical layer: **your maze is your compost map** — branch shapes decide where enemies die, where piles form, and where rot will bloom.

---

## 11. Levels & Campaign Structure

Runs are **Seasons** on different maps of the Worldbark. Each map has 3 biome-flavored act zones and a boss wave.

Maps bias the standard season cycle (§4: waves 1–4 Summer, 5–8 Autumn, 9–12 Frost):

| Map | Biome | Season bias | Signature hazard |
|---|---|---|---|
| **The Heartwood** (tutorial) | Inner trunk, warm amber | **Eternal Summer** — fixed, no season turns (tutorial exception; the turning lesson begins at Fogmire) | None — teaches grafting |
| **Fogmire Roots** | Swamp, low visibility | **Autumn-dominant** — autumn lingers | Fog hides Burrowers; corpses rot fast |
| **The Glass Wastes** | Frozen silica desert | **Frost-locked** — frost hits at wave 4; thaw is brief | Organisms freeze dormant between waves unless fed; ice branches shatter paths |
| **The Ashen Fields** | Scorched open plain | **False Summer** — summer never breaks; drought until wave 9 | Drought: no natural compost; Maws essential |
| **The Crown** (final) | The tree's canopy, vertical map | **Full cycle, then loop** — waves 9–12 restart at Summer | Enemies climb *down* from above; vertical pathing; the Choir's full Soloist set |

**Wave design:** 12 waves/run. Waves 4, 8, 10 are "pressure waves" (Corruptors/Spore Thieves target your economy, not your HP). Wave 12 is the Soloist.

**Endless mode — "The Long Night":** seasons stop turning, night never ends. Fertility starts at 80% and rises +2%/wave, **capped at 100%** — from wave 2 the >80% Nightmare guard (C.1) is armed every wave, so Long Night is Feral chaos by design. Maw consumption is the only reliable fertility sink (nightmare-guard vents bleed −15% each, C.1); without Maws the map drowns in rot. Leaderboards per map — **post-1.0**.

**Weekly mutation challenge:** seeded run where all players get the same wild-graft table and a custom Choir rule — **post-1.0 live-ops surface.**

---

## 12. Style & Audio Direction

**Art:** Painterly, high-contrast. The tree and organisms are warm, saturated, almost too-alive; the Ashen is desaturated gray-ash with a single accent color (ember orange). Organisms visibly *breathe* — idle animation is respiration, not bobbing. UI is grown, not drawn: buttons are seed pods, menus are bark panels.

**Audio:** The tree hums a low drone that changes key with Tree Mood. Music: cello, woodwind, prepared piano — organic instruments that literally decay (tape hiss increases as Sap drops). Enemy waves are silent except for the Choir's singing — silence makes the Blight terrifying.

**VFX:** Growth is the star juice: everything sprouts, unfurls, wilts. Death animations turn enemies into visible compost piles, reinforcing the economy loop visually.

---

## 13. Unique Features Summary (the pitch bullets)

1. **Grafting instead of a turret roster** — emergent hybrids from enemy DNA, with discovery Codex.
2. **Fertility/Rot gamble** — your wealth is also your countdown; the core tension engine.
3. **Corpses persist and mutate** — the battlefield remembers; ignored death becomes your next enemy (Ferals).
4. **The tree as living map + character** — branch growing/pruning for path control, dreams as narrative-modifier events, persistent meta-Grove.
5. **Bosses made of your own failures** — the Choir rebuilds your discarded hybrids against you.
6. **Seasons as run structure** — Summer/Autumn/Frost modifiers give runs an arc and a clock.

---

## 14. Meta-Progression (The Grove)

Between runs, a small persistent grove around the Worldbark:
- Plant harvested **Seeds** (from wins) to grow permanent organism varieties into your seed pool.
- Upgrade Gardener tools (cooldowns, new tool slots).
- Companions settle in if given the right dream-choices.
- The Grove visually heals as your win count rises — the world's hope meter, your trophy.

Power creep is *bounded*: meta unlocks add options (seed-pool variety, hero attunements, companion slots) and convenience — tool cooldown trims add up to **−20%** on attuned tools (−30% attunement + −20% trim = **−50% combined cap**, §8). No raw stat sticks, no damage multipliers from the Grove.

---

## 15. MVP Scope & Risks

**MVP (vertical slice):** Heartwood map, 1 hero (Maren), 3 Frames / 9 Organs / 12 hand-authored grafts (§6.1 drop table included), 6 enemy types, 12-wave run, Sap/Compost/Fertility loop with §7.1 numbers, 1 Soloist boss, **3 scripted dreams**, and **Ferals — Gnasher + Leacher archetypes only** (rot without Ferals is just tile damage; Ferals are the emotional payoff of the pillar). Toxic soil, over-feeding, contagion, and the nightmare guard are the live Feral triggers in the tutorial (ARCHITECTURE M5); ancient corruption and wild-graft Ferals unlock on later maps.

**MVP deliverables also include:** one economy spreadsheet (corpse→Compost yields, trickle rate, growth multipliers, leak damage, feeding costs) — §7.1's tuning targets are unverifiable without it.

**Top risks:**
- *Grafting combinatorial balance* → hand-author the hybrid table first; wild grafts are flavor, not balance-critical.
- *Fertility readability* → must be a giant visible soil-color meter, not a hidden number.
- *Path-maze + organic mutation overlap* → keep Root Nodes fixed so mutation never breaks pathing.
- *Complexity load* → a mid-run player tracks fertility, rot tiles, corpse piles, contagion, mutation windows, cravings, samples, and conversion caps. Serialize: the tutorial map teaches the tutorial trigger set (toxic soil, over-feed, contagion, nightmare guard) and one graft flow; ancient corruption and wild grafts arrive on later maps.

---

## 16. Appendix A — The Graft Table (v1)

### Stat conventions

- **DMG** — damage per hit. **RATE** — attacks per second. **RNG** — range in tiles.
- **DoT** — damage over time, per second, for its duration. Stacks marked (×n).
- **Marked** — status applied by Eye-family hybrids; consumers get bonus damage vs marked.
- **Taunted** — status applied by Lure-family hybrids; enemies forced to attack/approach the taunter.
- **Rooted** — status applied by Rootlock-family hybrids; ground enemies cannot move.
- Baseline: a bare Bulb frame with one Thorn organ ≈ 12 DMG at 1.0 RATE ≈ 12 DPS for 40 Sap. Hybrids trade raw DPS for utility; a hybrid at ~10–14 DPS with a strong secondary effect is the target power band.
- **Graft Cost** — Compost paid at the bench. Organs harvested from enemies are free material; cost is the bench's labor.
- Frame sockets: Bulb 2, Stalk 3, Maw 2, Bloom 3, Spire 4. A grafted hybrid occupies **one socket** (it replaces a single organ slot) — Spire frames can therefore run two hybrids plus two raw organs.

### A.1 Double grafts — same organ twice ("Concentrates")

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Thorn+Thorn | **Brambspitter** | 14 DMG, 1.0 RATE, RNG 5 | Shot pierces up to 3 enemies in a line | 15 |
| Lash+Lash | **Flailcap** | 17 DMG, 0.8 RATE, RNG 1 | 360° sweep, hits all adjacent ground | 15 |
| Spit+Spit | **Acidgill** | 8 DMG, 0.9 RATE, RNG 4 | Coats target: DoT 6/s ×4s, stacks ×3 | 18 |
| Hum+Hum | **Dronebell** | 6 DMG, 1.2 RATE, RNG 2 (radius) | Pulse hits air; 0.5s stun on every 3rd pulse | 16 |
| Leech+Leech | **Bloodgourd** | 10 DMG/s drain, RNG 3 | Converts 50% of drained HP to Sap | 20 |
| Lure+Lure | **Honeyvoice** | — (no attack), RNG 4 | Taunts all ground enemies in radius; slowed 40% while taunted | 14 |
| Beacon+Beacon | **Sunstand** | — (no attack) | Adjacent organisms +35% attack speed | 18 |
| Rootlock+Rootlock | **Anchorroot** | — (no attack) | Roots ground enemies 1.5s every 5s, radius 2 | 16 |
| Eye+Eye | **Watchorchid** | 5 DMG, 0.5 RATE, RNG 6 | Reveals camo/burrowed; marks targets; +30% crit vs marked (all sources) | 16 |

### A.2 Cross grafts — Thorn with everything

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Thorn+Lash | **Sawtooth** | 14 DMG, 1.0 RATE, RNG 1 | Melee sweep reaching 2 tiles deep, ground only | 16 |
| Thorn+Spit | **Bleacher** | 10 DMG, 1.0 RATE, RNG 5 | Arrow coats target: DoT 4/s ×3s | 18 |
| Thorn+Hum | **Shrieker** | 11 DMG, 1.2 RATE, RNG 5 | Sonic spike pierces the whole line; hits air | 20 |
| Thorn+Leech | **Siphonthorn** | 9 DMG, 1.0 RATE, RNG 4 | Converts 30% of damage dealt to Sap | 18 |
| Thorn+Lure | **Baitbriar** | 11 DMG, 1.0 RATE, RNG 5 | Only shoots taunted enemies; +25% DMG vs taunted | 15 |
| Thorn+Beacon | **Volleybud** | 13 DMG, 0.9 RATE, RNG 5 | Rate scales +0.1 per adjacent buffing organism (max +0.3) | 16 |
| Thorn+Rootlock | **Skewerpod** | 12 DMG, 1.0 RATE, RNG 4 | Every 4th hit roots target 0.8s | 17 |
| Thorn+Eye | **Seekerthorn** | 15 DMG, 0.8 RATE, RNG 6 | Always crits (+50%) vs marked; RNG +1 vs marked | 18 |

### A.3 Cross grafts — Lash with everything

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Lash+Spit | **Causticclaw** | 14 DMG, 0.9 RATE, RNG 1 | Sweep coats all hit: DoT 5/s ×4s | 17 |
| Lash+Hum | **Bellydrum** | 13 DMG, 1.0 RATE, RNG 1.5 (radius) | Shockwave hits air; 0.6s stun | 18 |
| Lash+Leech | **Mawgrip** | 14 DMG, 0.9 RATE, RNG 1 | Converts 40% of damage dealt to Sap | 17 |
| Lash+Lure | **Provoclash** | 15 DMG, 1.0 RATE, RNG 1 | 19 DMG and 1.1 RATE vs taunted enemies | 15 |
| Lash+Beacon | **Rallyfang** | 17 DMG, 0.9 RATE, RNG 1 | Adjacent melee organisms +20% attack speed | 16 |
| Lash+Rootlock | **Tripwire** | 14 DMG, 0.9 RATE, RNG 1 | Sweep knocks ground enemies down: rooted 1s | 17 |
| Lash+Eye | **Hunter's Lash** | 16 DMG, 0.9 RATE, RNG 1 | +50% DMG vs marked | 17 |

### A.4 Cross grafts — Spit with everything

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Spit+Hum | **Hissingmaw** | 7 DMG, 1.0 RATE, RNG 2 (radius) | Acid cloud pulse; DoT 4/s ×3s in cloud; hits air | 18 |
| Spit+Leech | **Digestivegland** | 8 DMG, 0.8 RATE, RNG 3 | DoT 4/s ×4s; converts 25% of DoT ticks to Compost | 18 |
| Spit+Lure | **Attractspore** | — (gas), RNG 3 | Gas cloud: slows 30%, DoT 3/s, persists 6s after target leaves | 16 |
| Spit+Beacon | **Corrosivechorus** | 8 DMG, 0.9 RATE, RNG 4 | DoT duration +2s on targets standing in a buffed tile | 17 |
| Spit+Rootlock | **Tarvein** | — (pool), RNG 2 | Leaves acid pool 3s: enemies inside rooted while standing | 17 |
| Spit+Eye | **Bleachspotter** | 8 DMG, 0.9 RATE, RNG 5 | Marks targets; +40% DoT damage vs marked | 17 |

### A.5 Cross grafts — Hum with everything

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Hum+Leech | **Vambaro** | 8 DMG/s drain, RNG 2 (radius) | Sonic drain hits air; converts 30% to Sap | 19 |
| Hum+Lure | **Dirgebell** | 5 DMG, 0.8 RATE, RNG 3 (radius) | Sonic taunt radius 4 (hits air); slowed 30% | 16 |
| Hum+Beacon | **Choirstand** | — (no attack) | Adjacent +25% attack speed and +1 tile RNG | 17 |
| Hum+Rootlock | **Stonesong** | 6 DMG, 0.6 RATE, RNG 2 (radius) | Pulse roots ground 1s every 6s; hits air | 17 |
| Hum+Eye | **Resonanceeye** | 6 DMG, 1.0 RATE, RNG 3 (radius) | Marks everything in pulse radius; +25% crit vs marked (all sources) | 17 |

### A.6 Cross grafts — the utility core (Leech / Lure / Beacon / Rootlock / Eye)

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Leech+Lure | **Bloodpool** | 12 DMG/s drain, RNG 3 | Drains only taunted enemies; converts 60% to Sap | 18 |
| Leech+Beacon | **Hemoforge** | 10 DMG/s drain, RNG 3 | Sap conversion 50%→70% while standing in a buffed tile | 18 |
| Leech+Rootlock | **Butcherroot** | 14 DMG/s drain, RNG 2 | +50% drain rate vs rooted enemies | 17 |
| Leech+Eye | **Veinmarker** | 10 DMG/s drain, RNG 4 | +50% drain vs marked | 17 |
| Lure+Beacon | **Fairground** | — (no attack), RNG 5 | Taunt radius 5; adjacent organisms +15% attack speed | 16 |
| Lure+Rootlock | **Gluevine** | — (no attack), RNG 3 | Roots 2s every 6s; taunted enemies slowed 50% | 17 |
| Lure+Eye | **Decoyeye** | 4 DMG, 0.5 RATE, RNG 5 | Taunted enemies are automatically marked; +30% crit vs them | 16 |
| Beacon+Rootlock | **Irongrove** | — (no attack) | Adjacent +20% attack speed; self roots 1s when an enemy enters RNG 2 | 16 |
| Beacon+Eye | **Spotlightbloom** | — (no attack), RNG 4 | Marks all enemies in radius; adjacent organisms +20% crit vs marked | 17 |
| Rootlock+Eye | **Trapflower** | 8 DMG, 0.7 RATE, RNG 4 | Roots 1.2s and marks; +40% crit vs rooted (all sources) | 18 |

### A.7 MVP subset (12 grafts for the vertical slice)

Brambspitter, Shrieker, Acidgill, Dronebell, Bloodgourd, Honeyvoice, Sunstand, Anchorroot, Watchorchid, Bleacher, Mawgrip, Trapflower.

### A.8 Wild graft rules (off-table combos)

Any pair not in the table rolls on the **Wild Table**:
- 60% — "Runt": hybrid with averaged stats of both parents, −20% DPS, unique name generated from parent names. Flavor, not power.
- 30% — "Volatile": one parent effect doubled, other parent's effect triggers on every 5th hit. Occasionally strong; logged in Codex as a discovery.
- 10% — "Feral Sprout": hybrid spawns Feral immediately (see §6 Rot). Killing it drops both parent organs back. High variance, high drama.

Wild grafts cost 25 Compost (bench labor premium) and are the only way to find "off-table" discovered hybrids — the Codex completionist's hook.

### A.9 Balance guardrails

- No hybrid may exceed **16 raw single-target DPS** (base stats, unconditional). Conditional spikes (vs taunted/marked/rooted) are exempt but budgeted: a conditional hybrid's spiked DPS may reach 22.
- **Effective DPS rule (the swarm tax):** the game is swarm-heavy, so pierce/AoE/radius/DoT hybrids are capped at **24 effective DPS** against the reference wave (12 ground enemies). Effective DPS = raw DPS + 50% of sustained DoT + (expected extra targets hit × DMG × RATE). **Reference-wave assumptions (v1.3, explicit):** 12 ground enemies streaming along 2 lanes; a pierce/radius hit averages 1.7 enemies in its path (**+0.7 extra targets per hit**); a melee sweep (RNG 1) averages 1.5 (**+0.5 extra per swing**). Brambspitter (pierce 3: 14 + 0.7×14 = 23.8) and Acidgill (stacking DoT: 7.2 + 9 + 5.0 = 21.2) are the calibration cases.
- Utility is the ceiling, not damage.
- Sap-conversion hybrids (Siphonthorn, Bloodgourd, **Vambaro**, Mawgrip, Bloodpool, Hemoforge) capped at 8 Sap/wave each to prevent infinite economies.
- Mark/crit stacking: crit bonuses from multiple sources add, capped at +100% total.
- Soloist bosses copy the player's single highest-DPS organ, never a full hybrid — keeps boss fights readable.

---

## Appendix B — Heartwood Tutorial: Wave-by-Wave Design

**Map:** The Heartwood — inner trunk, warm amber light, one ring of 8 Root Nodes around the trunk, two open ground lanes converging on the Heartwood. Two Vents (North and East). Eternal Summer: no season modifiers, no hazards. **Tutorial exception to §4:** the Heartwood's season is fixed; the season-turn lesson (piles surviving a turn becoming Rot tiles) is taught on Fogmire Roots.
**Hero:** Maren (Sickle, Prune Shears).
**MVP content:** Frames Bulb/Stalk/Maw; organs Thorn, Lash, Spit, Hum, Leech, Lure, Beacon, Rootlock, Eye; the 12 MVP grafts; enemies Cinderling, Husk, Ash Moth, Burrower, Corruptor, Spore Thief + Soloist boss.
**Run length:** ~25 minutes. Wave length: 60–90s combat + 30s tending phase.
**Starting state:** 120 Sap, 0 Compost, Heartwood 100 Sap Level, Fertility 20%.

### Tutorial beats (before Wave 1)

Interactive, no text dumps — each beat is one action:
1. **Plant:** place a Bulb+Thorn on a Root Node (free pre-grown seed). → learns planting.
2. **Kill:** first 3 Cinderlings die → corpse pile forms. Prompt: *"Death feeds the soil."* → learns corpses = Compost.
3. **Harvest:** use Sickle on the corpse pile — banks 12 Compost. The pile is still fresh (~15s into its 45s decay), so its age-prorated Fertility only ticks +1% (20%→21%, §7.1 proration). → learns the fertility meter exists, and that harvesting trades nearly all of the pile's future Fertility for 12 Compost now. No rot yet.
4. **Feed:** spend 10 Compost from that harvest to grow the Bulb to Juvenile. → learns feeding/growth; the harvest just funded it — corpse → Compost → growth, the core loop in two beats.
5. **Dream:** first Tree dream fires after Wave 2 (see below), not before — teaches by occurrence, not lecture.

### Wave table

| # | Wave | Composition | Vents | Teach / Pressure | Sap economy target |
|---|---|---|---|---|---|
| 1 | **First Ash** | 6 Cinderlings | North | Planting, single-target damage | +30 Sap wave reward |
| 2 | **Two Throats** | 6 Cinderlings + 2 split-spawn pairs (2 Cinderlings spawning simultaneously from opposite vents, converging mid-map) | N+E | Both vents active; pruning a branch to merge lanes | +35 |
| 3 | **Shells** | 4 Husks, 6 Cinderlings | N | Armor intro → Spit organ unlocked in seed pool *(scripted tutorial exception to §14's meta-gated pool — the tutorial force-unlocks Spit mid-run so the bench lesson has material)*; grafting bench tutorial | +40 |
| 4 | **The Tinkerer** *(pressure)* | 3 Corruptors, 8 Cinderlings | E | Corruptors poison soil tiles — first attack on the *economy*. Fertility crosses 60%: first Rot bloom. Sickle becomes mandatory | +45 |
| 5 | **Wings** | 10 Ash Moths, 4 Cinderlings | N+E | Air intro → only Stalk/Hum-family can hit air; frame variety matters | +50 |
| 6 | **Dream of Silence** | 8 Husks, 6 Cinderlings | N | Post-wave dream event (see Dreams). Burrower preview: tunnel mounds appear at map edge | +55 |
| 7 | **Undergrowth** | 5 Burrowers, 6 Cinderlings, 2 Husks | E | Burrowers tunnel past the first line → Eye/Rootlock or Rear-node coverage lesson | +60 |
| 8 | **The Thief** *(pressure)* | 4 Spore Thieves, 8 Cinderlings, 3 Husks | N+E | Spore Thieves steal a **slotted organ** from a Mature organism (it converts to a bench sample, C.8/§10) and flee → chokepoint/Lure lesson; first forced graft decision under fire | +65 |
| 9 | **Chorus Builds** | 12 Cinderlings, 6 Husks, 4 Ash Moths | N+E | Full-lane assault; rewards the maze the player has built; Beacon/Spire-precursor compost shower | +70 |
| 10 | **The Choir Warms Up** *(pressure)* | 6 Corruptors, 5 Burrowers, 8 Ash Moths | N+E | Economy harassment maxed; Fertility management or death by rot; Soloist preview: Choir sings the player's Wave 9 kills back at them as echoes (weak copies) | +80 |
| 11 | **Breath Before** | 10 Husks, 8 Cinderlings, 5 Ash Moths, 2 Corruptors | N+E | Everything at once, no boss yet; Sickle + Lantern cooldown discipline; last tending phase is long (60s) | +90 |
| 12 | **The Soloist: First Gardener** | Boss + 2 escort waves of 8 Cinderlings each | N+E | Boss fight (below) | win = Seeds ×3 |

### Boss — "The First Gardener" (Soloist)

- **Body:** a blighted Bulb-frame Soloist that walks the lane slowly, 300 HP, immune to knockback.
- **Copy mechanic:** at 100%, 60%, 20% HP it sings and *rewrites one organ* — it copies the player's single highest-DPS organ and fires it (per guardrail A.9, one organ, not a full hybrid). Visual: it sprouts a gray version of the player's organ on its body.
- **Escort waves:** two Cinderling squads spawn at 60% and 20% so the player can't just burst the boss.
- **Arena:** boss ignores branches (walks through ash-covered wood) — branch mazes don't soft-lock it; Root Nodes near the trunk are the kill zone.
- **Win:** Soloist collapses into a giant corpse pile → auto-composts into 60 Compost + 3 Seeds. The Tree's first full sentence in dreams: *"You kept me. Why?"* — series hook.

### Dreams (tutorial map script)

Three dreams fire, each a two-option choice:

| After wave | Dream | Option A (boons) | Option B (curse + payoff) |
|---|---|---|---|
| 2 | *"I dreamt of ash falling like snow."* | +20 Sap now | All organisms grow +1 stage faster, but Fertility starts +10% |
| 6 | *"I dreamt of a voice singing my name backwards."* | Reveal all Wave 7+ compositions | First Spore Thief wave drops 2 extra Organ Samples |
| 10 | *"I dreamt I was afraid. Do you remember that?"* | Heartwood +15 Sap Level | **Enraged Soloist:** starts at 40% HP but rewrites an organ every 10% HP lost (4 rewrites vs. the standard 3), drops 5 Seeds |

### Failure & recovery design

- **Soft-lock guard:** if the player has no Sap and no organisms mid-wave, the Heartwood drips +5 Sap/10s ("the tree lends you its blood") — never a dead state.
- **Rot death spiral guard:** Fertility >80% for a full wave triggers the Tree's nightmare: one random organism Feral-mutates immediately, marked with a **Rot-geyser** icon. Killing that Feral vents the soil: **−15% Fertility and 15 Compost dumped at its feet** — the spiral breaker is mechanical, not flavor.
- **First-loss mercy:** losing to the Soloist the first time re-fights from Wave 11 with +20 starting Sap (die once, learn the boss, keep the run).

### Tuning targets

- Wave 1–3 leak tolerance: 0–2 leaks. Wave 4+: every leak hurts (Corruptor soil poison compounds).
- Average organism count at wave end: W3 = 2, W6 = 4, W9 = 6, W12 = 7 + 1 graft hybrid.
- Compost income should force exactly one meaningful spend-per-wave decision (feed vs. graft vs. bank-for-rot) — if players bank everything, lower wave Compost rewards; if they always overspend, raise them.
- Total tutorial grafts performed by a competent player: 3–4 (bench + one field graft via the **Graft Knife** — the full seven-tool belt is carried from wave 1, §8/§9; Isha herself is a post-MVP hero).

---

## Appendix C — The Feral Mutation System (v1)

Ferals are organisms that mutated *downward*: powerful, hungry, and no longer on the player's side. They are the punishment for ignored rot — and a resource for players who know how to farm them.

### C.1 Trigger conditions

| Trigger | Rule | Notes |
|---|---|---|
| **Toxic soil** | An organism standing on a Rot tile (Fertility >60% zones) for 10 consecutive seconds begins mutating. | Primary trigger. Telegraph: craving icon turns gray, organism shakes. |
| **Over-feeding** | Fed with >40 Compost in a single tending phase, or fed 3 waves in a row without harvesting. | The "greedy garden" punishment. |
| **Ancient corruption** | An Ancient-stage organism that has killed 3+ Corruptors or stood in Rot twice. | Late-run drift; prevents any organism from being safe forever. |
| **Nightmare guard** | Fertility >80% for a full wave → one random organism Feral-mutates immediately (spiral breaker, Appendix B). | The system forces a decision instead of letting rot silently win. |
| **Wild graft failure** | 10% roll on the Wild Table → hybrid spawns Feral instantly. | High-variance drama; killing it refunds both parent organs. |
| **Lantern absence** | An organism within 2 tiles of a Feral at wave start is marked **At Risk** — deterministic, no hidden rolls (see C.5). | Feral is contagious — the only way it spreads. |

**Mutation window:** once triggered, the organism has **one tending phase** to be saved (Lantern placed within 2 tiles, or moved/harvested). If the window passes, it Ferals at wave start. This makes Feral a *warning*, never a surprise.

### C.2 Feral archetypes

A Feral's flavor is determined by its dominant organ at mutation time:

| Archetype | From dominant organ | Stats | Behavior |
|---|---|---|---|
| **Gnasher** | Thorn, Lash, Spit | 20 DMG, 1.1 RATE, RNG 2; HP ×2 | Charges the nearest **branch**, hacks it down (branch HP 100), then attacks organisms |
| **Leacher** | Leech, Eye | 14 DMG/s drain, RNG 3; HP ×2 | Saps **Sap at 2/sec** from the Heartwood trickle and any Blood-organ income; hides behind enemies, drains from range |
| **Bloomwreck** | Beacon, Bloom, Hum | 12 DMG pulse, RNG 2 radius; HP ×2 | Corrupts soil in a 2-tile radius as it walks (+8% Fertility per 10s); *buffs other Ferals +20%* |
| **Sporetyrant** | Rootlock, Lure, Maw | 18 DMG, 0.9 RATE, RNG 1; HP ×2 | Roots your organisms 1.5s every 5s; eats corpse piles whole (denies you Compost) |

All Ferals: **HP = 2× their pre-mutation value**, no growth stages, cannot be fed or pruned-into-hybrids (Shears kill them for 100% refund instead).

### C.3 The Sap bleed (why Ferals hurt)

Ferals don't just damage — they **steal the economy**:
- Leachers drain **2 Sap/sec** from the Heartwood trickle and any Blood-organ income while alive — capped at the wave's Sap reward. A Leacher can eat your wave income, never your banked stock.
- All Ferals passively drain 1 Sap/sec each while within 3 tiles of any Root Node.
- Killing a Feral refunds **50% of the Sap it stole** (the tree reclaims its blood) + drops its organs as free graft material.

This makes Ferals a ticking clock with a visible payout — kill them fast, get paid.

### C.4 Resolution methods

| Method | Effect | Cost |
|---|---|---|
| **Kill it** | Standard damage; drops organs + 50% stolen Sap refund | Combat risk |
| **Prune Shears (Maren)** | Instant kill, 100% Sap refund, no organ drop | Tool cooldown |
| **Lantern lockdown** | Placing a Lantern within 2 tiles for one full wave *reverts* it to a normal organism at Ancient stage, craving icon reset | Lantern cooldown; the "clean" solve |
| **Rot-feed** | Feed it 30 Compost in one tending phase → it mutates *upward* into a random Spire-frame hybrid (wild, uncontrollable, but yours) | Gamble; only works if Fertility <60% |
| **Let it run** | It keeps bleeding and corrupting until killed | The death-spiral path |

### C.5 Contagion

**Deterministic contagion (v1.1):** at wave start, every non-Feral organism within 2 tiles of a Feral is marked **At Risk** (craving icon flickers gray-orange — visible, no hidden rolls). At wave *end*, each At-Risk organism opens its own mutation window (C.1's one-tending-phase save rule applies). Lantern coverage blocks contagion in radius. This is the *only* spread vector — Ferals never spawn from nothing except the triggers in C.1.

### C.6 Choir synergy (boss hook)

The Soloist's copy mechanic prefers Ferals: if any Feral is alive at boss spawn, the First Gardener copies the **Feral archetype's** signature organ instead of the player's best — punishing sloppy rot management with a harder boss. Echo waves in wave 10 also spawn as mini-Ferals (half HP, no contagion) when Fertility >70%.

### C.7 Readability & juice

- **Pre-mutation tell:** craving icon (organ-shaped) grays out and pulses; organism emits a low sub-bass hum (audio cue tied to the tree's drone going minor).
- **Mutation moment:** 2-second animation — bark cracks, ash veins spread, the organism *screams* silently (the Choir's silence pillar applies), soil under it turns purple-black.
- **Feral identity:** desaturated body + ember-orange veins (the Ashen accent color), visible stolen-Sap gauge floating above it.
- **UI:** Feral count in the top bar; each Feral gets a portrait chip with its archetype icon; At-Risk organisms display the flickering craving icon and an "contagion resolves at wave end" tooltip.

### C.8 Edge cases & guardrails

- **Feral on a Root Node:** it blocks the node until killed/pruned; planting elsewhere is always possible (never fully soft-lock).
- **Two Ferals of same archetype:** they merge into a **Brood** (1.6× HP, both organ drops) — rewards ignoring the problem with a bigger payout for solving it.
- **Feral + Spore Thief:** a Thief that steals from a Feral steals *both* its organs and its archetype — the Thief becomes a Feral-hybrid courier; killing it drops everything.
- **Cap:** max 3 Ferals active per map (4th trigger converts to immediate Fertility +10% instead) — prevents unkillable swarms.
- **Dream interaction:** the "Do you remember that?" dream (Appendix B) Option B doubles Soloist seed payout *and* raises Feral cap to 4 — the curse option for players who want the full rot economy.

### C.9 Tuning targets

- Competent player encounters **2–4 Ferals per run**; careless players 6+.
- Feral kill should net positive Sap (refund + organs) but negative tempo (combat attention diverted from the wave).
- Lantern revert should feel like a skill play, not a default — its cooldown (90s of combat time) spans roughly one to two waves, since cooldowns only tick during combat (tending is frozen).
- Rot-feed gamble succeeds ~40% of the time; the 60% failure spawns a Brood, not a wipe.