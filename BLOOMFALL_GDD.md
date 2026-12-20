# BLOOMFALL
**A living-tower defense game — Full Design Specification v1.0**

---

## 1. Elevator Pitch

You are the last **Gardener** defending the **Worldbark** — a colossal, slowly dying tree at the center of a blighted world. Unlike tower defense games where you place static turrets, here **your towers are alive**: they grow, mutate, feed, rot, and can be grafted together into new hybrid species. Every enemy that dies becomes compost that feeds your garden — but let the soil grow too rich, and it turns toxic.

> *"The tree doesn't fight. The tree becomes whatever the fight demands."*

**Genre:** Organic tower defense / base-building hybrid with roguelite runs
**Platforms:** PC (Steam), Switch 2, tablet
**Session length:** 25–40 min runs, persistent meta-progression
**Players:** Single-player + async "Grove sharing" (friends see your garden, leave seedlings)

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

**Between waves (tending phase, ~30s):**
- Prune branches to reshape enemy paths.
- Graft harvested organs into hybrids.
- Answer the Tree's dream (small narrative choice with mechanical payoff).

**Run arc:** 12 waves across one **Season** (Summer → Autumn → Frost = escalating modifiers). Win → the Grove persists; you unlock seeds, tools, and lore for the meta-grove.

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
| **Maw** | Melee/aura | 2 | Blocks a tile, eats corpses directly |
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
Kill a unique enemy → it drops an **Organ Sample**. At the Grafting Bench, combine any two harvested organs:
- Most combos produce a known hybrid (e.g., Thorn+Hum = **Shrieker**: piercing sonic spikes).
- Some combos produce **discovered hybrids** — one-per-run surprises logged in your Codex. ~60 hand-authored combos, plus "wild grafts" with random results for the desperate.

**Growth:** Organisms planted as seeds. Between waves they grow stages (Sprout → Juvenile → Mature → Ancient). Ancient organisms can *spontaneously mutate* based on what they've been killing — a Leech that's been drinking blood from armored Husks might sprout acid. Mutation is telegraphed by the organism's "craving" icon.

**Rot:** Over-fed organisms (excess Compost) or organisms standing on toxic soil mutate *downward* into Feral versions — powerful but they attack your own branches and steal Sap until killed or pruned.

---

## 7. Economy: Sap, Compost, and Fertility

| Resource | Source | Use |
|---|---|---|
| **Sap** | Heartwood trickle, Leech organs, wave rewards | Planting, branching, pruning |
| **Compost** | Enemy corpses decay into soil | Feeding organisms, grafting, Spire frames |
| **Fertility** (map state) | Accumulates from composting | Multiplies organism growth speed |

**The Fertility gamble:** Fertility 0–60% is safe and boosts growth. Above 60%, **Rot blooms** — toxic patches appear under corpses, killing organisms standing on them and attracting Feral mutations. Players must actively harvest (shovel tool), compost into Maws, or let it ride for a big growth payoff. This single meter drives every macro decision of a run.

---

## 8. Characters

### The Gardener (player avatar — 4 selectable heroes)
| Hero | Toolset | Identity |
|---|---|---|
| **Maren, the Pruner** | Sickle (AoE clear), Shears (instant prune/graft) | Combat-generalist; shapes paths mid-fight |
| **Old Bram** | Lantern (light = slow+reveal), Wheelbarrow (drag corpses) | Economy/tank player; manipulates fertility directly |
| **Isha the Grafted** | Whip-vine (pull enemies), Graft Knife (field-graft, no bench) | Mutation specialist; builds hybrids in real time |
| **The Twin Seeds** | Two tiny bodies, split control | Hard mode; runs two micro-lanes at once |

Heroes level via meta-Grove, not runs. They have no stats beyond tool cooldowns — the organisms are the power, the Gardener is the hands.

### The Worldbark (semi-character)
Speaks only in **dreams** between waves — short, impressionistic vignettes ("I dreamt of ash falling like snow. Plant something that hates silence."). Choices in dreams give run modifiers: boons, curses, or Codex lore. The tree's "voice" shifts as Sap drops — from poetry to fragments.

### Companion creatures (meta-unlocks)
Small persistent critters in the Grove that passively help: a **Dung Beetle** (auto-composts one corpse/wave), a **Wren** (scouts next wave's composition), a **Blight Hound** (sniffes out hidden Vents). Collectible, not combat units.

### Antagonist: The Ashen Choir
The Blight isn't mindless — it *sings*. Boss enemies are "Soloists": blighted organisms the Choir has grafted from **your own discarded corpses**. Late-run bosses literally use your failed hybrids against you. Narrative hook: the Choir is the tree's first Gardener, centuries dead, who decided the tree should be mercy-killed.

---

## 9. Tools (Gardener Actives)

Active abilities on cooldown, upgraded in the meta-Grove:

- **Sickle** — instant AoE harvest of corpses in radius (converts to Compost, clears rot risk).
- **Prune Shears** — cut a branch or organism instantly, refunding 50%.
- **Graft Knife** — field-graft two organs without the bench (one combo per wave).
- **Lantern** — placed light: slows, reveals, prevents Feral mutation in radius.
- **Wheelbarrow** — drag a corpse anywhere (set up fertility bombs or feed a Maw).
- **Rain Calling** — one-time season modifier override (summer downpour ends a drought wave).
- **Seed Cache** — bank one organism seed to skip its next-wave cost.

---

## 10. Enemies (The Ashen)

| Enemy | Behavior | Counter-play |
|---|---|---|
| **Cinderling** | Fast swarm, leaves small corpse piles | AoE, Lash organisms |
| **Husk** | Slow armored tank | Acid (Spit), crit (Eye) |
| **Ash Moth** | Flying, ignores branches | Hum/Stalk (anti-air only) |
| **Burrower** | Tunnels past first organism line | Eye + Rootlock |
| **Corruptor** | Poisons soil tiles as it walks — attacks your *economy* | Kill at range; Lantern zones |
| **Spore Thief** | Steals an Organ Sample from a Mature organism and flees | Chokepoints, Lure |
| **Siege Bellow** | Sonic roar that knockbacks organisms one tile | Branch mazes to absorb knockback |
| **Soloist (boss)** | Uses a graft of your own killed organisms; adapts mid-fight by copying your strongest organ | Spread damage; don't let one organism dominate |

**Decay system:** corpses don't vanish. Enemies that die near each other form **corpse piles** that slowly rot into fertility — or, if ignored through a season turn, into Feral mutations. The battlefield's memory is a core tactical layer.

---

## 11. Levels & Campaign Structure

Runs are **Seasons** on different maps of the Worldbark. Each map has 3 biome-flavored act zones and a boss wave.

| Map | Biome | Season | Signature hazard |
|---|---|---|---|
| **The Heartwood** (tutorial) | Inner trunk, warm amber | Eternal Summer | None — teaches grafting |
| **Fogmire Roots** | Swamp, low visibility | Perpetual Autumn | Fog hides Burrowers; corpses rot fast |
| **The Glass Wastes** | Frozen silica desert | Frost | Organisms freeze dormant between waves unless fed; ice branches shatter paths |
| **The Ashen Fields** | Scorched open plain | False Summer | Drought: no natural compost; Maws essential |
| **The Crown** (final) | The tree's canopy, vertical map | All seasons cycling | Enemies climb *down* from above; vertical pathing; the Choir's full Soloist set |

**Wave design:** 12 waves/run. Waves 4, 8, 11 are "pressure waves" (Corruptors/Spore Thieves target your economy, not your HP). Wave 12 is the Soloist.

**Endless mode — "The Long Night":** seasons stop turning, night never ends, fertility starts at 80% and rises. Leaderboards per map.

**Weekly mutation challenge:** seeded run where all players get the same wild-graft table and a custom Choir rule.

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

No power creep beyond unlock variety: meta unlocks *options*, not raw stats.

---

## 15. MVP Scope & Risks

**MVP (vertical slice):** Heartwood map, 1 hero (Maren), 3 Frames / 9 Organs / 12 hand-authored grafts, 6 enemy types, 12-wave run, Sap/Compost/Fertility loop, 1 Soloist boss.

**Top risks:**
- *Grafting combinatorial balance* → hand-author the hybrid table first; wild grafts are flavor, not balance-critical.
- *Fertility readability* → must be a giant visible soil-color meter, not a hidden number.
- *Path-maze + organic mutation overlap* → keep Root Nodes fixed so mutation never breaks pathing.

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
| Lash+Lash | **Flailcap** | 22 DMG, 0.8 RATE, RNG 1 | 360° sweep, hits all adjacent ground | 15 |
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
| Thorn+Lash | **Sawtooth** | 18 DMG, 1.0 RATE, RNG 1 | Melee sweep reaching 2 tiles deep, ground only | 16 |
| Thorn+Spit | **Bleacher** | 10 DMG, 1.0 RATE, RNG 5 | Arrow coats target: DoT 4/s ×3s | 18 |
| Thorn+Hum | **Shrieker** | 12 DMG, 1.2 RATE, RNG 5 | Sonic spike pierces the whole line; hits air | 20 |
| Thorn+Leech | **Siphonthorn** | 9 DMG, 1.0 RATE, RNG 4 | Converts 30% of damage dealt to Sap | 18 |
| Thorn+Lure | **Baitbriar** | 11 DMG, 1.0 RATE, RNG 5 | Only shoots taunted enemies; +25% DMG vs taunted | 15 |
| Thorn+Beacon | **Volleybud** | 13 DMG, 0.9 RATE, RNG 5 | Rate scales +0.1 per adjacent buffing organism (max +0.3) | 16 |
| Thorn+Rootlock | **Skewerpod** | 12 DMG, 1.0 RATE, RNG 4 | Every 4th hit roots target 0.8s | 17 |
| Thorn+Eye | **Seekerthorn** | 15 DMG, 0.8 RATE, RNG 6 | Always crits (+50%) vs marked; RNG +1 vs marked | 18 |

### A.3 Cross grafts — Lash with everything

| Combo | Hybrid | Stats | Special | Graft Cost |
|---|---|---|---|---|
| Lash+Spit | **Causticclaw** | 16 DMG, 0.9 RATE, RNG 1 | Sweep coats all hit: DoT 5/s ×4s | 17 |
| Lash+Hum | **Bellydrum** | 14 DMG, 1.0 RATE, RNG 1.5 (radius) | Shockwave hits air; 0.6s stun | 18 |
| Lash+Leech | **Mawgrip** | 15 DMG, 0.9 RATE, RNG 1 | Converts 40% of damage dealt to Sap | 17 |
| Lash+Lure | **Provoclash** | 16 DMG, 1.0 RATE, RNG 1 | 20 DMG and 1.1 RATE vs taunted enemies | 15 |
| Lash+Beacon | **Rallyfang** | 17 DMG, 0.9 RATE, RNG 1 | Adjacent melee organisms +20% attack speed | 16 |
| Lash+Rootlock | **Tripwire** | 15 DMG, 0.9 RATE, RNG 1 | Sweep knocks ground enemies down: rooted 1s | 17 |
| Lash+Eye | **Hunter's Lash** | 18 DMG, 0.9 RATE, RNG 1 | +50% DMG vs marked | 17 |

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

- No hybrid may exceed 16 raw DPS; utility is the ceiling, not damage.
- Sap-conversion hybrids (Siphonthorn, Bloodgourd, Bloodpool, Mawgrip, Hemoforge, Vineyard line) capped at 8 Sap/wave each to prevent infinite economies.
- Mark/crit stacking: crit bonuses from multiple sources add, capped at +100% total.
- Soloist bosses copy the player's single highest-DPS organ, never a full hybrid — keeps boss fights readable.

---

## Appendix B — Heartwood Tutorial: Wave-by-Wave Design

**Map:** The Heartwood — inner trunk, warm amber light, one ring of 8 Root Nodes around the trunk, two open ground lanes converging on the Heartwood. Two Vents (North and East). Eternal Summer: no season modifiers, no hazards.
**Hero:** Maren (Sickle, Prune Shears).
**MVP content:** Frames Bulb/Stalk/Maw; organs Thorn, Lash, Spit, Hum, Leech, Lure, Beacon, Rootlock, Eye; the 12 MVP grafts; enemies Cinderling, Husk, Ash Moth, Burrower, Corruptor, Spore Thief + Soloist boss.
**Run length:** ~25 minutes. Wave length: 60–90s combat + 30s tending phase.
**Starting state:** 120 Sap, 0 Compost, Heartwood 100 Sap Level, Fertility 20%.

### Tutorial beats (before Wave 1)

Interactive, no text dumps — each beat is one action:
1. **Plant:** place a Bulb+Thorn on a Root Node (free pre-grown seed). → learns planting.
2. **Kill:** first 3 Cinderlings die → corpse pile forms. Prompt: *"Death feeds the soil."* → learns corpses = Compost.
3. **Feed:** spend 10 Compost to grow the Bulb to Juvenile. → learns feeding/growth.
4. **Harvest:** use Sickle on the corpse pile. Fertility ticks 20%→35%. → learns the fertility meter exists (no rot yet).
5. **Dream:** first Tree dream fires after Wave 2 (see below), not before — teaches by occurrence, not lecture.

### Wave table

| # | Wave | Composition | Vents | Teach / Pressure | Sap economy target |
|---|---|---|---|---|---|
| 1 | **First Ash** | 6 Cinderlings | North | Planting, single-target damage | +30 Sap wave reward |
| 2 | **Two Throats** | 8 Cinderlings, 2 split spawns | N+E | Both vents active; pruning a branch to merge lanes | +35 |
| 3 | **Shells** | 4 Husks, 6 Cinderlings | N | Armor intro → Spit organ unlocked in seed pool; grafting bench tutorial | +40 |
| 4 | **The Tinkerer** *(pressure)* | 3 Corruptors, 8 Cinderlings | E | Corruptors poison soil tiles — first attack on the *economy*. Fertility crosses 60%: first Rot bloom. Sickle becomes mandatory | +45 |
| 5 | **Wings** | 10 Ash Moths, 4 Cinderlings | N+E | Air intro → only Stalk/Hum-family can hit air; frame variety matters | +50 |
| 6 | **Dream of Silence** | 8 Husks, 6 Cinderlings | N | Post-wave dream event (see Dreams). Burrower preview: tunnel mounds appear at map edge | +55 |
| 7 | **Undergrowth** | 5 Burrowers, 6 Cinderlings, 2 Husks | E | Burrowers tunnel past the first line → Eye/Rootlock or Rear-node coverage lesson | +60 |
| 8 | **The Thief** *(pressure)* | 4 Spore Thieves, 8 Cinderlings, 3 Husks | N+E | Spore Thieves steal an Organ Sample from a Mature organism and flee → chokepoint/Lure lesson; first forced graft decision under fire | +65 |
| 9 | **Chorus Builds** | 12 Cinderlings, 6 Husks, 4 Ash Moths | N+E | Full-lane assault; rewards the maze the player has built; Beacon/Spire-precursor compost shower | +70 |
| 10 | **The Choir Warms Up** | 6 Corruptors, 5 Burrowers, 8 Ash Moths | N+E | Economy harassment maxed; Fertility management or death by rot; Soloist preview: Choir sings the player's Wave 9 kills back at them as echoes (weak copies) | +80 |
| 11 | **Breath Before** *(pressure)* | 10 Husks, 8 Cinderlings, 5 Ash Moths, 2 Corruptors | N+E | Everything at once, no boss yet; Sickle + Lantern cooldown discipline; last tending phase is long (60s) | +90 |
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
| 10 | *"I dreamt I was afraid. Do you remember that?"* | Heartwood +15 Sap Level | Soloist starts at 40% HP but drops 5 Seeds |

### Failure & recovery design

- **Soft-lock guard:** if the player has no Sap and no organisms mid-wave, the Heartwood drips +5 Sap/10s ("the tree lends you its blood") — never a dead state.
- **Rot death spiral guard:** Fertility >80% for a full wave triggers the Tree's nightmare: one random organism Feral-mutates immediately, giving the player a killable target to break the spiral.
- **First-loss mercy:** losing to the Soloist the first time re-fights from Wave 11 with +20 starting Sap (die once, learn the boss, keep the run).

### Tuning targets

- Wave 1–3 leak tolerance: 0–2 leaks. Wave 4+: every leak hurts (Corruptor soil poison compounds).
- Average organism count at wave end: W3 = 2, W6 = 4, W9 = 6, W12 = 7 + 1 graft hybrid.
- Compost income should force exactly one meaningful spend-per-wave decision (feed vs. graft vs. bank-for-rot) — if players bank everything, lower wave Compost rewards; if they always overspend, raise them.
- Total tutorial grafts performed by a competent player: 3–4 (bench + one field graft via Isha-style wildcard dropped as a wave-8 reward seed).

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
| **Lantern absence** | An organism within 2 tiles of a Feral for 20s without Lantern coverage has 25%/wave chance to *catch* Feral (see C.5). | Feral is contagious — the only way it spreads. |

**Mutation window:** once triggered, the organism has **one tending phase** to be saved (Lantern placed adjacent, or moved/harvested). If the window passes, it Ferals at wave start. This makes Feral a *warning*, never a surprise.

### C.2 Feral archetypes

A Feral's flavor is determined by its dominant organ at mutation time:

| Archetype | From dominant organ | Stats | Behavior |
|---|---|---|---|
| **Gnasher** | Thorn, Lash, Spit | 20 DMG, 1.1 RATE, RNG 2; HP ×1.5 | Charges the nearest **branch**, hacks it down (branch HP 100), then attacks organisms |
| **Leacher** | Leech, Eye | 14 DMG/s drain, RNG 3 | Saps **Sap at 4/sec** from the Heartwood trickle and any Blood-organ income; hides behind enemies, drains from range |
| **Bloomwreck** | Beacon, Bloom, Hum | 12 DMG pulse, RNG 2 radius | Corrupts soil in a 2-tile radius as it walks (+8% Fertility per 10s); *buffs other Ferals +20%* |
| **Sporetyrant** | Rootlock, Lure, Maw | 18 DMG, 0.9 RATE, RNG 1; HP ×2 | Roots your organisms 1.5s every 5s; eats corpse piles whole (denies you Compost) |

All Ferals: **HP = 2× their pre-mutation value**, no growth stages, cannot be fed or pruned-into-hybrids (Shears kill them for 100% refund instead).

### C.3 The Sap bleed (why Ferals hurt)

Ferals don't just damage — they **steal the economy**:
- Leachers drain 4 Sap/sec from the trunk trickle while alive.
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

A Feral within 2 tiles of a non-Feral organism for 20s: 25% chance per wave that the neighbor begins its own mutation window. Lantern coverage blocks contagion in radius. This is the *only* spread vector — Ferals never spawn from nothing except the triggers in C.1.

### C.6 Choir synergy (boss hook)

The Soloist's copy mechanic prefers Ferals: if any Feral is alive at boss spawn, the First Gardener copies the **Feral archetype's** signature organ instead of the player's best — punishing sloppy rot management with a harder boss. Echo waves in wave 10 also spawn as mini-Ferals (half HP, no contagion) when Fertility >70%.

### C.7 Readability & juice

- **Pre-mutation tell:** craving icon (organ-shaped) grays out and pulses; organism emits a low sub-bass hum (audio cue tied to the tree's drone going minor).
- **Mutation moment:** 2-second animation — bark cracks, ash veins spread, the organism *screams* silently (the Choir's silence pillar applies), soil under it turns purple-black.
- **Feral identity:** desaturated body + ember-orange veins (the Ashen accent color), visible stolen-Sap gauge floating above it.
- **UI:** Feral count in the top bar; each Feral gets a portrait chip with its archetype icon and time-until-contagion check.

### C.8 Edge cases & guardrails

- **Feral on a Root Node:** it blocks the node until killed/pruned; planting elsewhere is always possible (never fully soft-lock).
- **Two Ferals of same archetype:** they merge into a **Brood** (1.6× HP, both organ drops) — rewards ignoring the problem with a bigger payout for solving it.
- **Feral + Spore Thief:** a Thief that steals from a Feral steals *both* its organs and its archetype — the Thief becomes a Feral-hybrid courier; killing it drops everything.
- **Cap:** max 3 Ferals active per map (4th trigger converts to immediate Fertility +10% instead) — prevents unkillable swarms.
- **Dream interaction:** the "Do you remember that?" dream (Appendix B) Option B doubles Soloist seed payout *and* raises Feral cap to 4 — the curse option for players who want the full rot economy.

### C.9 Tuning targets

- Competent player encounters **2–4 Ferals per run**; careless players 6+.
- Feral kill should net positive Sap (refund + organs) but negative tempo (combat attention diverted from the wave).
- Lantern revert should feel like a skill play, not a default — its cooldown (90s) is longer than a tending phase.
- Rot-feed gamble succeeds ~40% of the time; the 60% failure spawns a Brood, not a wipe.