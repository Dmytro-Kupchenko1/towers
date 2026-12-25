using Bloomfall.Sim.Boss;
using Bloomfall.Sim.Combat;
using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grafting;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Pathing;
using Bloomfall.Sim.Tools;
using Bloomfall.Sim.Waves;

namespace Bloomfall.Sim.Core;

/// <summary>
/// Simulation core. Fixed 60 Hz tick, seeded RNG, zero Godot dependencies
/// (ARCHITECTURE §1, §3). The Godot project is a thin renderer/input shell.
/// </summary>
public sealed class Sim
{
    private readonly TickClock _clock = new();
    private readonly Rng _rng;

    public RunState State { get; set; }
    public MapGrid Grid { get; }

    /// <summary>BFS flow field from the Heartwood (ARCHITECTURE §3.3). Empty default map → no Heartwood, field stays sentinel.</summary>
    public FlowField Field { get; }

    /// <summary>
    /// Wave script (M2-003 Cycle 6, AC 6): per-wave spawn definitions driven
    /// with <see cref="RunState.WaveActiveSinceTick"/>-relative dues. Null →
    /// no spawns (mirrors the old `Spawns = null`); Run wires it from
    /// data/waves/heartwood.json, tests build one-wave scripts inline.
    /// </summary>
    public WaveScript? Script { get; set; }

    /// <summary>
    /// The wave director (M3-002 AC 5): arming semantics over <see cref="Script"/>
    /// wired from the run's seeded Rng by Run.cs. Null on hand-built test Sims.
    /// </summary>
    public WaveDirector? Director { get; set; }

    /// <summary>
    /// The dream catalog (M3-005 D9): dream definitions loaded from
    /// data/dreams/heartwood.json, wired by Run.cs (loads LAST, after tools).
    /// Null on hand-built test Sims, like <see cref="Script"/>/<see cref="Director"/>.
    /// </summary>
    public DreamScript? Dreams { get; set; }

    /// <summary>
    /// The dream codex stub (M3-005 D5, AC 6): one lore entry per resolved
    /// dream, recorded by <see cref="ChooseDream"/>. Sim-level transient —
    /// NOT RunState; Run wires it (injectable save path, null default =
    /// memory only). Null on hand-built test Sims, like
    /// <see cref="Dreams"/>/<see cref="Script"/>/<see cref="Director"/>.
    /// </summary>
    public CodexLog? Codex { get; set; }

    /// <summary>Transient dream-trigger events (M3-002 AC 4, GDD Dreams table):
    /// appended by step (5b) when a `dream: true` scripted wave completes (waves
    /// 2/6/10 on Heartwood), once per wave behind the reward one-shot gate.
    /// Sim-level, NOT RunState (story-plan Touchpoints: persistence lands with
    /// the dream-content systems / M3-003).</summary>
    public List<DreamEvent> DreamEvents { get; } = new();

    /// <summary>
    /// Soft-lock guard config (M3-002 AC 8, GDD Appendix B): +5 Sap per 600
    /// ticks when in Combat with an empty wallet and no organisms, capped per
    /// wave at the armed wave's sap_reward (data/waves/heartwood.json
    /// `soft_lock_guard`). Run wires it; null → guard inert (empty default Sim).
    /// </summary>
    public SoftLockGuard? SoftLockGuard { get; set; }

    /// <summary>The run's seeded RNG (M3-002: WaveDirector seam, ARCHITECTURE
    /// §3.14). Read-only accessor for Run wiring.</summary>
    public Rng Rng => _rng;

    /// <summary>The five named §3.14 streams (M3-003, impl-plan pinned
    /// decision 8), derived from the run seed. Wired from day one, captured
    /// in the checkpoint envelope from day one — unused until the stochastic
    /// systems (M3-004+) draw from them.</summary>
    public RngStreams Streams { get; }

    /// <summary>Cumulative guard drip for the armed wave (M3-002 AC 8 cap
    /// bookkeeping): transient Sim state, NOT RunState (plan Cycle 7: survives
    /// checkpoints from M3-003). Reset on Ready (wave arm).</summary>
    private int _guardDripThisWave;

    // M3-004 Cycle 3: movement archetype dispatch — cached static instances,
    // no per-tick allocation. Unknown movement strings march as ground.
    private static readonly GroundMovement GroundArchetype = new();
    private static readonly FlyingMovement FlyingArchetype = new();
    private static readonly BurrowerMovement BurrowerArchetype = new();
    // M3a-004 Cycle 1: soloist boss dispatch (beeline, ignores Blocked).
    private static readonly BossMovement BossArchetype = new();

    private static IMovementArchetype MovementFor(string archetype) => archetype switch
    {
        "flying" => FlyingArchetype,
        "burrower" => BurrowerArchetype,
        "boss" => BossArchetype,
        _ => GroundArchetype,
    };

    /// <summary>
    /// M3-004 Cycle 5 (AC 5, impl-plan pinned decision 7): spore-thief flee
    /// step — the reverse flow field. Steps to the highest finite-distance
    /// neighbor (ties break to <see cref="Vec2i.Orthogonals"/> order, strict
    /// comparison keeps the first); with no finite neighbor, beelines away
    /// from the Heartwood (axis rule, sign flipped). Integer math only.
    /// </summary>
    private Vec2i FleeStep(Enemy enemy, Vec2i heartwood)
    {
        Vec2i best = Vec2i.Zero;
        int bestDistance = FlowField.Unreachable;
        bool found = false;
        foreach (Vec2i direction in Vec2i.Orthogonals)
        {
            Vec2i next = enemy.Tile + direction;
            int d = Field.Distance(next);
            if (d == FlowField.Unreachable)
                continue;
            if (!found || d > bestDistance) // strict > → Orthogonals-order ties
            {
                found = true;
                bestDistance = d;
                best = next;
            }
        }
        if (found)
            return best;

        // No finite neighbor → beeline away (axis rule, sign flipped).
        Vec2i delta = enemy.Tile - heartwood;
        if (delta == Vec2i.Zero)
            return enemy.Tile;
        if (Math.Abs(delta.X) >= Math.Abs(delta.Y))
            return enemy.Tile + new Vec2i(delta.X >= 0 ? 1 : -1, 0);
        return enemy.Tile + new Vec2i(0, delta.Y >= 0 ? 1 : -1);
    }

    /// <summary>Season schedule (M3-002 AC 9, ARCHITECTURE §3.10): the map's
    /// `seasons` bias from data/maps/heartwood.json ("fixed" → Eternal Summer,
    /// no turns). Run wires it; null on empty default Sim. Query-only in
    /// M3-002 — no RunState field (season state lands with the season systems).</summary>
    public SeasonSchedule? Seasons { get; set; }

    /// <summary>Per-enemy-type stats (`data/enemies.json`); Run wires it, tests set it inline.</summary>
    public IReadOnlyDictionary<string, EnemyStats> EnemyStats { get; set; } =
        new Dictionary<string, EnemyStats>();

    /// <summary>
    /// §6.1 sample-drop rules (M3-004 Cycle 1, data/enemies.json
    /// `sample_drops`): repeat-kill secondary chance, rack cap, overflow
    /// compost. Run wires it; empty default (chance 0) → repeat kills never
    /// draw (mirrors <see cref="CorpsePileConfig.Empty"/>).
    /// </summary>
    public SampleDropRules SampleDropRules { get; set; } = SampleDropRules.Empty;

    /// <summary>
    /// Sap trickle rate in Sap per second, from data/fertility.json
    /// `sap_trickle_seconds` (M1-001: 0.125 Sap/s ≡ 1 Sap per 8 s, GDD §7).
    /// 0 → no trickle (empty default Sim). Run wires it; tests set it inline.
    /// </summary>
    public double SapTricklePerSecond { get; set; }

    /// <summary>
    /// Corpse pile config (M2-001, GDD §7.1): decay at 45 s pays
    /// decay_banks_compost Compost + decay_fertility_gain Fertility one-shot;
    /// rot conversion at 90 s. Run wires it from data/fertility.json; empty
    /// default (DecaySeconds 0) → the decay step no-ops (mirrors
    /// SapTricklePerSecond = 0).
    /// </summary>
    public CorpsePileConfig CorpsePile { get; set; } = CorpsePileConfig.Empty;

    /// <summary>
    /// Rot bloom threshold (M2-003 Cycle 4, GDD §7 line 142): while Fertility
    /// is strictly above this value, every corpse pile converts to corpse-source
    /// rot (one-shot latch, <see cref="RunState.FirstRotBloomFired"/>). Run
    /// wires it from data/fertility.json `rot_bloom_threshold`; empty default
    /// Sim never blooms (PositiveInfinity — mirrors the DecaySeconds-0 no-op).
    /// </summary>
    public double RotBloomThreshold { get; set; } = double.PositiveInfinity;

    /// <summary>
    /// Maw eating config (M2-001, GDD §7.1 / AC 7): the Maw eats corpse piles
    /// and rot tiles within Chebyshev eat_radius_tiles, paying
    /// decay_banks_compost × eat_decay_rate_multiplier Compost and
    /// eat_fertility_gain Fertility per target. Run wires it from
    /// data/fertility.json; empty default (radius 0) eats nothing.
    /// </summary>
    public MawConfig Maw { get; set; } = MawConfig.Empty;

    /// <summary>
    /// Wave number → Sap reward, from data/waves/heartwood.json `sap_reward`
    /// (M1-001: wave 1 = +30 … wave 11 = +90, GDD Appendix B). Run wires it.
    /// </summary>
    public IReadOnlyDictionary<int, int> WaveSapRewards { get; set; } =
        new Dictionary<int, int>();

    /// <summary>
    /// Frame catalog from data/frames.json (M1-002, GDD §6). Run wires it;
    /// empty default → every frame id is unknown (planting rejects).
    /// </summary>
    public FrameCatalog Frames { get; set; } = new();

    /// <summary>
    /// Organ catalog from data/organs.json (M1-002, GDD §6). Run wires it;
    /// empty default → every organ id is unknown (planting rejects).
    /// </summary>
    public OrganCatalog Organs { get; set; } = new();

    /// <summary>
    /// Tool catalog from data/tools.json (M2-002, GDD §8/§9). Run wires it;
    /// empty default → the belt has no tools. Belt cooldown state lives on
    /// <see cref="RunState.ToolCooldowns"/>.
    /// </summary>
    public ToolCatalog Tools { get; set; } = new();

    /// <summary>
    /// MVP hero attunement (M2-002 C3, GDD §8, R-4) — the attuned set and
    /// multipliers come from data/tools.json via <see cref="ToolCatalog"/>;
    /// null on an empty/unwired catalog.
    /// </summary>
    public Bloomfall.Sim.Tools.Attunement? Attunement => Tools.Attunement;

    /// <summary>
    /// Fertility bands from data/fertility.json (M2-002 C10, GDD §8, R-7):
    /// the growth multiplier is looked up LIVE at fire time from
    /// <see cref="RunState.Fertility"/> and scales projectile DMG and organ
    /// RATE. Run wires it from EconomyConfig.FertilityBands; empty default →
    /// no bands → ×1.0 (last-band fallback never applies to an empty list).
    /// </summary>
    public IReadOnlyList<Bloomfall.Sim.Economy.FertilityBand> FertilityBands { get; set; }
        = Array.Empty<Bloomfall.Sim.Economy.FertilityBand>();

    /// <summary>
    /// Feeding config from data/fertility.json `feeding` (M2-002 C8, GDD §8):
    /// compost cost per GrowthStage + the over-feed latch threshold. Run wires
    /// it; empty default (cost 0) makes feeding a no-op spend.
    /// </summary>
    public FeedingConfig Feeding { get; set; } = FeedingConfig.Empty;

    private int _nextEnemyId;
    private int _nextProjectileId;
    private double _trickleAccum;

    /// <summary>Id counter exposure for checkpoint capture (M3-003, impl-plan
    /// pinned decision 7): divergence would shift all subsequent enemy/
    /// projectile ids.</summary>
    public int NextEnemyId => _nextEnemyId;
    public int NextProjectileId => _nextProjectileId;

    /// <summary>Fractional Sap trickle accumulator exposure (checkpoint
    /// capture — gates integer Sap grants).</summary>
    public double TrickleAccum => _trickleAccum;

    /// <summary>Cumulative guard drip exposure (checkpoint capture — the
    /// M3-002 AC 8 cap bookkeeping that "survives checkpoints from M3-003").</summary>
    public int GuardDripThisWave => _guardDripThisWave;

    /// <summary>Projectile free-list pool ids (checkpoint capture — id
    /// continuity of pooled instances is observable: CombatTests pins pooled
    /// reuse keeps Id 1 instead of allocating Id 2). The pool instances are
    /// shells whose fields are overwritten at fire time.</summary>
    public IReadOnlyList<int> ProjectilePoolIds =>
        _projectilePool.ConvertAll(p => p.Id);

    /// <summary>
    /// Checkpoint rehydration seam (M3-003, impl-plan pinned decision 10):
    /// assigns the Sim-owned transient state (tick via the clock, id counters,
    /// trickle accumulator, guard drip) and rebuilds the projectile free-list
    /// pool as id shells. Called by <see cref="RunCheckpoint.Restore"/> on the
    /// freshly constructed Run.
    /// </summary>
    public void ApplyTransientState(long tick, int nextEnemyId, int nextProjectileId,
        double trickleAccum, int guardDripThisWave, IReadOnlyList<int> projectilePoolIds)
    {
        _clock.SetTick(tick);
        _nextEnemyId = nextEnemyId;
        _nextProjectileId = nextProjectileId;
        _trickleAccum = trickleAccum;
        _guardDripThisWave = guardDripThisWave;
        _projectilePool.Clear();
        foreach (int id in projectilePoolIds)
            _projectilePool.Add(new Projectile { Id = id });
    }

    /// <summary>
    /// Projectile free-list pool (M1-003, ARCHITECTURE §3.4): Sim-side only,
    /// never serialized (impl-plan Risk 9). Fire takes from the pool and
    /// allocates only when empty; resolution returns the instance.
    /// </summary>
    private readonly List<Projectile> _projectilePool = new();

    public RunPhase Phase => State.Phase;
    public long Tick => _clock.Tick;
    public float Alpha => _clock.Alpha;

    /// <summary>
    /// Grant the Sap reward for a wave (M1-001 AC-5): adds the table-driven
    /// `sap_reward` from data/waves/heartwood.json into the Sap wallet.
    /// Unknown wave → no-op (full 12-wave director lands in M3-002). Never
    /// touches SapLevel (§7 naming rule, AC-7).
    /// </summary>
    public void GrantWaveReward(int wave)
    {
        if (WaveSapRewards.TryGetValue(wave, out int reward))
            State.Sap.Grant(reward);
    }

    /// <summary>
    /// M3-001 (AC 1, Cycle 3): the Scouting → Combat seam. The Run ctor arms
    /// wave 1 (Wave = 1, WaveActiveSinceTick = 0 — due-0 releases on tick 1,
    /// M0-002 convention); BeginWave only flips the phase. Idempotent while
    /// already in Combat.
    /// </summary>
    public void BeginWave()
    {
        State.Phase = RunPhase.Combat;
    }

    /// <summary>
    /// M3-001 (AC 2, Cycle 2): the Tending → Combat seam — the player-paced
    /// resume. Arms the next wave now: Wave++ and re-anchors the spawn dues to
    /// the current (frozen) tick, so the next Combat tick releases due-0 (the
    /// spawn block runs before the completion check, so the anchor tick itself
    /// spawns nothing). Works for sap-only waves 5–11 too — they are not in
    /// the script; the step-5b sap gate governs their completion. Internal
    /// seam: the phase gate lives on <see cref="ReadyCommand"/>.
    /// </summary>
    public void Ready()
    {
        State.Wave++;
        State.WaveActiveSinceTick = Tick;
        State.Phase = RunPhase.Combat;
        _guardDripThisWave = 0; // M3-002 AC 8: guard cap resets per wave arm
    }

    /// <summary>
    /// M3-001 (Cycle 4, story-plan command matrix): the Ready command seam.
    /// Legal in Tending only — Scouting (BeginWave owns the kickoff), Combat
    /// (already fighting), Victory and Defeat reject PhaseIllegal. M3-005 (D1):
    /// a pending dream blocks the seam (DreamPending) until ChooseDream
    /// resolves it. The internal <see cref="Ready()"/> stays ungated — every
    /// existing harness drives waves through it directly.
    /// </summary>
    public ReadyOutcome ReadyCommand(GameCommandReady cmd)
    {
        if (State.Phase != RunPhase.Tending)
            return new ReadyOutcome(false, ReadyRejection.PhaseIllegal,
                $"Ready illegal in phase {State.Phase} (Tending only)");
        if (State.PendingDreamId != "")
            return new ReadyOutcome(false, ReadyRejection.DreamPending,
                $"dream '{State.PendingDreamId}' is pending — choose an option before resuming");
        Ready();
        return new ReadyOutcome(true, ReadyRejection.None, null);
    }

    /// <summary>
    /// M3-005 (AC 3, D7): the ChooseDream command seam — resolve the pending
    /// dream by picking one of its options. Deterministic first-failure
    /// validation order: (1) Tending only → PhaseIllegal; (2) no pending →
    /// AlreadyChosen if the dream was chosen before, else NoPendingDream;
    /// (3) dream id != pending → UnknownDream; (4) option not among the
    /// pending dream's options → UnknownOption. Success (D7 step 5): record
    /// <c>DreamChoices[dreamId] = optionId</c> and clear the pending id, then
    /// apply the chosen option's effects in data order (D11, Cycle 3 —
    /// <see cref="ApplyDreamEffects"/>), then record the codex lore entry
    /// (D5, Cycle 4 — lore = dream text + option text).
    /// </summary>
    public DreamOutcome ChooseDream(GameCommandChooseDream cmd)
    {
        if (State.Phase != RunPhase.Tending)
            return new DreamOutcome(false, DreamRejection.PhaseIllegal,
                $"ChooseDream illegal in phase {State.Phase} (Tending only)");
        if (State.PendingDreamId == "")
            return State.DreamChoices.ContainsKey(cmd.DreamId)
                ? new DreamOutcome(false, DreamRejection.AlreadyChosen,
                    $"dream '{cmd.DreamId}' was already chosen")
                : new DreamOutcome(false, DreamRejection.NoPendingDream,
                    "no dream is pending");
        if (cmd.DreamId != State.PendingDreamId)
            return new DreamOutcome(false, DreamRejection.UnknownDream,
                $"dream '{cmd.DreamId}' is not the pending dream '{State.PendingDreamId}'");

        DreamDefinition? pending = null;
        if (Dreams is not null)
        {
            foreach (DreamDefinition dream in Dreams.Dreams)
            {
                if (dream.Id == cmd.DreamId)
                {
                    pending = dream;
                    break;
                }
            }
        }
        if (pending is null)
            return new DreamOutcome(false, DreamRejection.UnknownDream,
                $"dream '{cmd.DreamId}' has no catalog definition");

        DreamOption? chosen = null;
        foreach (DreamOption option in pending.Options)
        {
            if (option.Id == cmd.OptionId)
            {
                chosen = option;
                break;
            }
        }
        if (chosen is null)
            return new DreamOutcome(false, DreamRejection.UnknownOption,
                $"option '{cmd.OptionId}' is not an option of dream '{cmd.DreamId}'");

        State.DreamChoices[cmd.DreamId] = cmd.OptionId; // D7 step 5
        State.PendingDreamId = "";                      // D7 step 5: clears pending
        ApplyDreamEffects(chosen);                      // D11 (Cycle 3)
        // AC 6 (D5): one codex entry per resolved dream — lore = dream text
        // + option text. Codex is null on hand-built test Sims (same seam as
        // Dreams/Script/Director) → skip.
        Codex?.Record(cmd.DreamId, cmd.OptionId, $"{pending.Text} {chosen.Text}");
        return new DreamOutcome(true, DreamRejection.None, null);
    }

    /// <summary>
    /// M3-005 (AC 4, D11): apply the chosen dream option's effects in data
    /// order. Immediate mutations (D11): <c>sap_grant</c> → <c>State.Sap.Grant</c>
    /// (wallet only, never SapLevel); <c>fertility_start_shift</c> →
    /// <c>State.Fertility.Add</c> (clamped 0–1) + <c>RunModifiers.FertilityStartShift</c>;
    /// <c>sap_level_bonus</c> → <c>State.SapLevel</c> + <c>RunModifiers.HeartwoodSapLevelBonus</c>.
    /// The rest are modifier-only (D4 queryable catalog); any soloist effect
    /// sets <c>RunModifiers.EnragedSoloist</c>. Pure arithmetic/table lookup —
    /// no RNG, no transcendentals (ARCHITECTURE §1).
    /// </summary>
    private void ApplyDreamEffects(DreamOption option)
    {
        foreach (DreamEffect effect in option.Effects)
        {
            switch (effect.Type)
            {
                case "sap_grant":
                    State.Sap.Grant((int)effect.Value);
                    break;
                case "growth_stage_bonus":
                    RunModifiers.GrowthStageBonus = (int)effect.Value;
                    break;
                case "fertility_start_shift":
                    State.Fertility.Add(effect.Value);
                    RunModifiers.FertilityStartShift = effect.Value;
                    break;
                case "reveal_wave_7_plus":
                    RunModifiers.RevealWave7PlusCompositions = true;
                    break;
                case "spore_thief_extra_samples":
                    RunModifiers.SporeThiefExtraSamples = (int)effect.Value;
                    break;
                case "sap_level_bonus":
                    State.SapLevel += (int)effect.Value;
                    RunModifiers.HeartwoodSapLevelBonus += (int)effect.Value;
                    break;
                case "soloist_start_hp_fraction":
                    RunModifiers.SoloistStartHpFraction = effect.Value;
                    RunModifiers.EnragedSoloist = true;
                    break;
                case "soloist_rewrite_count":
                    RunModifiers.SoloistRewriteCount = (int)effect.Value;
                    RunModifiers.EnragedSoloist = true;
                    break;
                case "soloist_seed_payout":
                    RunModifiers.SoloistSeedPayout = (int)effect.Value;
                    RunModifiers.EnragedSoloist = true;
                    break;
                case "feral_cap":
                    RunModifiers.FeralCap = (int)effect.Value;
                    break;
                default:
                    throw new InvalidOperationException(
                        $"unknown dream effect type '{effect.Type}' (option '{option.Id}')");
            }
        }
    }

    /// <summary>
    /// M3-001 (AC 9, Cycle 7): the pure Ready preview — the wave the next
    /// BeginWave()/Ready() will arm. Scouting previews the armed wave 1;
    /// Tending previews Wave + 1 (Ready increments). Scripted waves group the
    /// pending spawn entries by vent (composition counts, pressure flag);
    /// sap-only waves 5–11 have no vent composition (empty vents, no failure).
    /// Pure lookup — no mutation, no RNG draw (§3.14).
    /// </summary>
    public WavePreview PreviewNextWave()
    {
        int next = State.Phase == RunPhase.Tending ? State.Wave + 1 : State.Wave;
        int reward = WaveSapRewards.TryGetValue(next, out int r) ? r : 0;

        if (Script is not null && Script.TryGetActive(next, out WaveDefinition wave))
        {
            var vents = new List<VentPreview>();
            var compositions = new Dictionary<string, List<(string EnemyId, int Count)>>();
            foreach (SpawnQueue queue in wave.Queues)
            {
                if (!compositions.TryGetValue(queue.VentId, out List<(string EnemyId, int Count)> comp))
                {
                    comp = new List<(string EnemyId, int Count)>();
                    compositions[queue.VentId] = comp;
                    vents.Add(new VentPreview(queue.VentId, comp));
                }
                foreach (SpawnEntry entry in queue.PendingEntries)
                {
                    int idx = comp.FindIndex(c => c.EnemyId == entry.EnemyId);
                    if (idx >= 0)
                        comp[idx] = (entry.EnemyId, comp[idx].Count + 1);
                    else
                        comp.Add((entry.EnemyId, 1));
                }
            }
            return new WavePreview(next, reward, wave.Pressure, vents);
        }

        return new WavePreview(next, reward, false, Array.Empty<VentPreview>());
    }

    /// <summary>
    /// Plant an organism on a Root Node (M1-002, GDD §6). Applies immediately
    /// to <see cref="State"/> (ARCHITECTURE §3.1) — no queue, no deferred
    /// tick. Validation order is pinned for a deterministic first-failure
    /// reason: phase → frame → organs → root node → occupancy → sockets →
    /// sap cost. The sap sufficiency check precedes spending because
    /// <c>SapWallet.Spend</c> clamps at 0 — an unchecked spend would
    /// partially drain (AC 6 no-partial-spend). No RNG drawn anywhere in
    /// this path (§3.14).
    /// </summary>
    public PlantOutcome PlantOrganism(GameCommandPlantOrganism cmd)
    {
        // (1) Phase gate: Combat/Tending only (Scouting/Victory/Defeat reject).
        if (State.Phase != RunPhase.Combat && State.Phase != RunPhase.Tending)
            return new PlantOutcome(false, PlantRejection.PhaseIllegal,
                $"planting is illegal in phase '{State.Phase}' (Combat or Tending only)");

        // (2) Frame must exist in the catalog.
        FrameDef? frame = Frames.Find(cmd.FrameId);
        if (frame is null)
            return new PlantOutcome(false, PlantRejection.UnknownFrame,
                $"unknown frame id '{cmd.FrameId}' (data/frames.json)");

        // (3) Every organ id must exist in the catalog.
        foreach (string organId in cmd.OrganIds)
        {
            if (Organs.Find(organId) is null)
                return new PlantOutcome(false, PlantRejection.UnknownOrgan,
                    $"unknown organ id '{organId}' (data/organs.json)");
        }

        // (4) Tile must be a Root Node (list-scan; 8 nodes in the golden map,
        // plan Risk 8 — no occupancy dictionary).
        bool isRootNode = false;
        foreach (RootNode node in Grid.RootNodes)
        {
            if (node.Tile == cmd.Node)
            {
                isRootNode = true;
                break;
            }
        }
        if (!isRootNode)
            return new PlantOutcome(false, PlantRejection.NotRootNode,
                $"tile ({cmd.Node.X}, {cmd.Node.Y}) is not a Root Node");

        // (5) No existing organism on the tile (list-scan).
        foreach (Organism existing in State.Organisms)
        {
            if (existing.Tile == cmd.Node)
                return new PlantOutcome(false, PlantRejection.Occupied,
                    $"tile ({cmd.Node.X}, {cmd.Node.Y}) already has an organism");
        }

        // (6) Socket cap: organ count ≤ frame sockets (per-frame data, not a
        // Bulb constant — plan Cycle 5).
        if (cmd.OrganIds.Length > frame.Sockets)
            return new PlantOutcome(false, PlantRejection.TooManyOrgans,
                $"frame '{cmd.FrameId}' has {frame.Sockets} sockets, got {cmd.OrganIds.Length} organs");

        // (7) Sap sufficiency — checked BEFORE spending (no partial spend).
        if (State.Sap.Amount < frame.SapCost)
            return new PlantOutcome(false, PlantRejection.InsufficientSap,
                $"need {frame.SapCost} Sap, wallet has {State.Sap.Amount}");

        State.Sap.Spend(frame.SapCost);

        // Charged cooldown (impl-plan pin 4): start at the full period
        // (1/RATE) per slotted organ so the first shot fires on the first
        // eligible tick. Multiple projectile organs → the longest period wins;
        // no rate-carrying organ → 0 (fires immediately when a target appears).
        double cooldown = 0;
        foreach (string organId in cmd.OrganIds)
        {
            OrganDef? def = Organs.Find(organId);
            if (def?.Rate is > 0)
                cooldown = Math.Max(cooldown, 1.0 / def.Rate.Value);
        }

        State.Organisms.Add(new Organism
        {
            FrameId = cmd.FrameId,
            OrganSlots = cmd.OrganIds.ToArray(),
            Tile = cmd.Node,
            GrowthStage = 0,
            FedCompost = 0,
            IsFeral = false,
            Cooldown = cooldown,
        });
        return new PlantOutcome(true, PlantRejection.None, null);
    }

    /// <summary>
    /// Sickle harvest seam (M2-001, GDD §7.1 / AC 4; M1-004's InputMapper will
    /// emit <see cref="GameCommandHarvestCorpsePile"/>). Applies immediately to
    /// <see cref="State"/> (ARCHITECTURE §3.1). First-failure order pinned,
    /// mirroring <see cref="PlantOrganism"/> (evaluator note 2): phase →
    /// target. A Fresh/Decaying pile at the tile pays sickle_banks_compost
    /// Compost + age-prorated Fertility (sickle_fertility_prorated_by_age,
    /// capped at sickle_fertility_cap — C4); a rot tile pays
    /// sickle_banks_compost Compost and +0 Fertility (§7.1 line 149). No RNG.
    /// </summary>
    public HarvestOutcome HarvestCorpsePile(Vec2i tile)
    {
        // (1) Phase gate: Combat/Tending only (Scouting/Victory/Defeat reject)
        // — mirrors PlantOrganism's gate exactly.
        if (State.Phase != RunPhase.Combat && State.Phase != RunPhase.Tending)
            return new HarvestOutcome(false, HarvestRejection.PhaseIllegal,
                $"harvest is illegal in phase '{State.Phase}' (Combat or Tending only)");

        // (2a) Corpse pile at the tile (Fresh or Decaying) — first match in
        // list order wins; proration C4.
        for (int i = 0; i < State.CorpsePiles.Count; i++)
        {
            CorpsePile pile = State.CorpsePiles[i];
            if (pile.Tile != tile)
                continue;

            State.CorpsePiles.RemoveAt(i);
            State.Compost.Grant(CorpsePile.SickleBanksCompost);
            if (CorpsePile.SickleFertilityProratedByAge)
            {
                double prorated = (pile.AgeSeconds / CorpsePile.DecaySeconds) * CorpsePile.DecayFertilityGain;
                State.Fertility.Add(Math.Min(prorated, CorpsePile.SickleFertilityCap));
            }
            return new HarvestOutcome(true, HarvestRejection.None, null);
        }

        // (2b) Rot tile at the tile — M2-003 (AC 3): source-dependent payout.
        // "corpse" (default, incl. bloomed rot): 12 Compost, no Fertility
        // (risk #2 pin: rot has no pile age, so no proration). "corruptor"
        // (walk-poison trail): pure hazard (§10) — cleared for nothing.
        for (int i = 0; i < State.RotTiles.Count; i++)
        {
            if (State.RotTiles[i].Tile != tile)
                continue;

            RotTile rot = State.RotTiles[i];
            State.RotTiles.RemoveAt(i);
            if (rot.Source != "corruptor")
                State.Compost.Grant(CorpsePile.SickleBanksCompost);
            return new HarvestOutcome(true, HarvestRejection.None, null);
        }

        return new HarvestOutcome(false, HarvestRejection.NothingToHarvest,
            $"nothing to harvest at ({tile.X}, {tile.Y}) — no corpse pile or rot tile");
    }

    /// <summary>
    /// Tool belt use seam (M2-002, GDD §8/§9): first-failure order pinned —
    /// phase → catalog lookup → (cooldown gate, C5) → tool behavior.
    /// Sickle (AC-4): harvests every Fresh/Decaying corpse pile within
    /// <c>ToolDef.Radius</c> (Chebyshev, data-driven — D-3) of the target tile,
    /// reusing the M2-001 per-pile harvest math — Compost
    /// <c>sickle_banks_compost × attunement effect</c> (R-2: 12 → 18 attuned),
    /// Fertility age-prorated and UNSCALED. The other six tools are live
    /// stubs (prune_shears keeps its typed seam, C6; behaviors land M4/M5/M7);
    /// every successful use spends cooldown (base × attunement multiplier).
    /// </summary>
    public ToolOutcome UseTool(GameCommandUseTool cmd)
    {
        // (1) Phase gate: Combat/Tending only (Scouting/Victory/Defeat reject)
        // — mirrors HarvestCorpsePile's gate exactly.
        if (State.Phase != RunPhase.Combat && State.Phase != RunPhase.Tending)
            return new ToolOutcome(false, ToolRejection.PhaseIllegal,
                $"tool use is illegal in phase '{State.Phase}' (Combat or Tending only)");

        // (2) Catalog lookup — unknown id fails fast.
        Bloomfall.Sim.Tools.ToolDef? tool = Tools.Find(cmd.ToolId);
        if (tool is null)
            return new ToolOutcome(false, ToolRejection.UnknownTool,
                $"unknown tool '{cmd.ToolId}'");

        // (3) Cooldown gate (AC-5): any nonzero belt cooldown rejects BEFORE
        // behavior; the belt only ticks down in Combat (C2), so a frozen
        // Tending cooldown keeps rejecting.
        if (State.ToolCooldowns[tool.Id] > 0)
            return new ToolOutcome(false, ToolRejection.ToolOnCooldown,
                $"tool '{tool.Id}' is on cooldown ({State.ToolCooldowns[tool.Id]:F2}s remaining)");

        // (4) Tool behavior. C4 landed sickle; the remaining stubs (C6/C7)
        // extend this switch.
        string detail;
        switch (tool.Id)
        {
            case "sickle":
                int harvested = SickleHarvest(cmd.Tile, tool);
                detail = $"sickle harvested {harvested} corpse pile(s)";
                break;
            default:
                detail = $"tool '{tool.Id}' fired — behavior lands M4/M5/M7";
                break;
        }

        // Cooldown spend on every successful use: base × attunement multiplier
        // (R-1/R-4; C5 pins the gate).
        State.ToolCooldowns[tool.Id] = Attunement?.CooldownFor(tool) ?? tool.CooldownSeconds;
        return new ToolOutcome(true, ToolRejection.None, detail);
    }

    /// <summary>
    /// Sickle AoE harvest (AC-4): reuses the M2-001 per-pile harvest math (no
    /// second harvest rule) — every Fresh/Decaying pile within
    /// <c>tool.Radius</c> (Chebyshev) pays
    /// <c>(int)(sickle_banks_compost × attunement effect)</c> Compost (R-2)
    /// and <c>min(age/decay_seconds × decay_fertility_gain,
    /// sickle_fertility_cap)</c> Fertility (unscaled). Returns piles harvested.
    /// </summary>
    private int SickleHarvest(Vec2i tile, Bloomfall.Sim.Tools.ToolDef tool)
    {
        int radius = tool.Radius ?? 0; // catalog requires radius for sickle (C1).
        double effect = Attunement?.EffectFor(tool) ?? 1.0;
        int harvested = 0;

        for (int i = 0; i < State.CorpsePiles.Count; i++)
        {
            CorpsePile pile = State.CorpsePiles[i];
            if (pile.State == CorpsePileState.RotTile)
                continue;
            if (Vec2i.ChebyshevDistance(pile.Tile, tile) > radius)
                continue;

            State.CorpsePiles.RemoveAt(i);
            i--;
            State.Compost.Grant((int)(CorpsePile.SickleBanksCompost * effect));
            if (CorpsePile.SickleFertilityProratedByAge)
            {
                double prorated = (pile.AgeSeconds / CorpsePile.DecaySeconds) * CorpsePile.DecayFertilityGain;
                State.Fertility.Add(Math.Min(prorated, CorpsePile.SickleFertilityCap));
            }
            harvested++;
        }

        return harvested;
    }

    /// <summary>
    /// Prune Shears seam (M2-002 C6, GDD §9): a live stub — spends the
    /// attuned prune_shears cooldown (15 × 0.7 = 10.5, R-1/R-4) and reports ok
    /// naming M5-001 as the behavior landing point (instant branch/organism
    /// cut + 50%/100% Compost refund). No organism state change, no refund
    /// here. First-failure order pinned: phase → organism existence →
    /// cooldown spend.
    /// </summary>
    public PruneOutcome PruneOrganism(GameCommandPruneOrganism cmd)
    {
        // (1) Phase gate: Combat/Tending only — mirrors UseTool's gate.
        if (State.Phase != RunPhase.Combat && State.Phase != RunPhase.Tending)
            return new PruneOutcome(false, PruneRejection.PhaseIllegal,
                $"prune is illegal in phase '{State.Phase}' (Combat or Tending only)");

        // (2) Organism existence — first match in list order.
        Organism? organism = null;
        foreach (Organism o in State.Organisms)
        {
            if (o.Tile == cmd.Tile)
            {
                organism = o;
                break;
            }
        }
        if (organism is null)
            return new PruneOutcome(false, PruneRejection.NoOrganism,
                $"no organism at ({cmd.Tile.X}, {cmd.Tile.Y})");

        // (3) Spend the prune_shears cooldown (base × attunement multiplier).
        Bloomfall.Sim.Tools.ToolDef? shears = Tools.Find("prune_shears");
        if (shears is not null)
            State.ToolCooldowns["prune_shears"] =
                Attunement?.CooldownFor(shears) ?? shears.CooldownSeconds;

        return new PruneOutcome(true, PruneRejection.None,
            "prune shears stub — behavior (instant cut + 50%/100% Compost refund) lands M5-001");
    }

    /// <summary>
    /// Feed Compost to the organism at <paramref name="cmd.Tile"/> (M2-002
    /// C8, GDD §8): stages = min(floor(Amount / Feeding.CompostPerGrowthStage),
    /// 3 − GrowthStage) — the uniform Ancient cap (R-3), stage advancement is
    /// immediate (R-5). Sufficiency is checked BEFORE the spend (the wallet
    /// clamps at balance): InsufficientCompost never partially spends.
    /// First-failure order pinned (Feed_Rejections): phase → organism
    /// existence → feral → stage cap → Compost sufficiency. The over-feed
    /// latch (C11, R-6) trips when CompostFedThisPhase is STRICTLY GREATER
    /// than the data threshold after the spend. No RNG.
    /// </summary>
    public FeedOutcome FeedOrganism(GameCommandFeedOrganism cmd)
    {
        // (1) Phase gate — Combat AND Tending are legal (planting precedent).
        if (State.Phase != RunPhase.Combat && State.Phase != RunPhase.Tending)
            return new FeedOutcome(false, FeedRejection.PhaseIllegal,
                $"feeding is illegal in phase '{State.Phase}' (Combat or Tending only)");

        // (2) Organism existence — first match in list order (prune precedent).
        Organism? organism = null;
        foreach (Organism o in State.Organisms)
        {
            if (o.Tile == cmd.Tile)
            {
                organism = o;
                break;
            }
        }
        if (organism is null)
            return new FeedOutcome(false, FeedRejection.NoOrganism,
                $"no organism at ({cmd.Tile.X}, {cmd.Tile.Y})");

        // (3) Feral organisms are not fed (feral feeding behavior lands M2-003).
        if (organism.IsFeral)
            return new FeedOutcome(false, FeedRejection.IsFeral,
                $"organism at ({organism.Tile.X}, {organism.Tile.Y}) is feral");

        // (4) Stage math: floor(amount / per-stage cost), capped at Ancient 3.
        int stagesWanted = (int)(cmd.Amount / Feeding.CompostPerGrowthStage);
        if (stagesWanted <= 0)
        {
            // Sub-cost amount: zero stages, zero spend, ok (floor math).
            return new FeedOutcome(true, FeedRejection.None, null);
        }

        int stages = Math.Min(stagesWanted, 3 - organism.GrowthStage);
        if (stages <= 0)
            return new FeedOutcome(false, FeedRejection.StageCapReached,
                $"organism at ({organism.Tile.X}, {organism.Tile.Y}) is already at the Ancient cap (stage 3)");

        // (5) Compost sufficiency — checked BEFORE the spend (PlantOrganism
        // step-7 precedent; CompostWallet.Spend clamps at balance).
        int spend = (int)(Feeding.CompostPerGrowthStage * stages);
        if (State.Compost.Amount < spend)
            return new FeedOutcome(false, FeedRejection.InsufficientCompost,
                $"need {spend} Compost, wallet holds {State.Compost.Amount}");

        // Apply: stages advance immediately (R-5), exact spend (no partial),
        // FedCompost accumulates per organism, phase counter feeds the latch.
        organism.GrowthStage += stages;
        State.Compost.Spend(spend);
        organism.FedCompost += spend;
        State.CompostFedThisPhase += spend;

        // Over-feed latch (C11, R-6): strictly greater than the data threshold;
        // monotonic within the phase (cleared only by ResetOverfeedCounter).
        if (State.CompostFedThisPhase > Feeding.OverfeedTriggerCompostPerTendingPhase)
            State.OverfeedTriggered = true;

        return new FeedOutcome(true, FeedRejection.None, null);
    }

    /// <summary>
    /// Over-feed reset seam (M2-002 C11, R-6/D-2): clears the phase counter
    /// AND the latch. M3-001 owns the phase-transition wiring that calls this;
    /// the seam is public so tests and the eventual transition share one
    /// entry point.
    /// </summary>
    public void ResetOverfeedCounter()
    {
        State.CompostFedThisPhase = 0;
        State.OverfeedTriggered = false;
    }

    /// <summary>
    /// Maw eating stub seam (M2-001, GDD §7.1 / AC 7): no Maw enemy/frame
    /// exists yet (frames land M6) — this is the seam the Maw will drive.
    /// Eats every corpse pile and rot tile within Chebyshev
    /// <c>Maw.EatRadiusTiles</c> of <paramref name="position"/> (list-scan,
    /// pinned metric), granting
    /// <c>(int)(CorpsePile.DecayBanksCompost × Maw.EatDecayRateMultiplier)</c>
    /// Compost and <c>Maw.EatFertilityGain</c> Fertility per eaten target.
    /// Terrain only — organisms are never eaten. Deterministic list order,
    /// no RNG. Returns the number of targets eaten.
    /// </summary>
    public int MawEat(Vec2i position)
    {
        int payout = (int)(CorpsePile.DecayBanksCompost * Maw.EatDecayRateMultiplier);
        int eaten = 0;

        for (int i = 0; i < State.CorpsePiles.Count; i++)
        {
            CorpsePile pile = State.CorpsePiles[i];
            if (Vec2i.ChebyshevDistance(pile.Tile, position) > Maw.EatRadiusTiles)
                continue;

            State.CorpsePiles.RemoveAt(i);
            i--;
            State.Compost.Grant(payout);
            State.Fertility.Add(Maw.EatFertilityGain);
            eaten++;
        }

        for (int i = 0; i < State.RotTiles.Count; i++)
        {
            RotTile rot = State.RotTiles[i];
            if (Vec2i.ChebyshevDistance(rot.Tile, position) > Maw.EatRadiusTiles)
                continue;

            State.RotTiles.RemoveAt(i);
            i--;
            State.Compost.Grant(payout);
            State.Fertility.Add(Maw.EatFertilityGain);
            eaten++;
        }

        return eaten;
    }

    public Sim(int seed, MapGrid? grid = null)
    {
        _rng = new Rng(seed);
        Streams = new RngStreams(seed);
        Grid = grid ?? new MapGrid();
        State = new RunState();
        if (Grid.Heartwood is not null)
        {
            State.SapLevel = Grid.Heartwood.SapLevel;
            Field = new FlowField(Grid);
            Field.Recompute();
        }
        else
        {
            Field = new FlowField(Grid);
        }
    }

    /// <summary>
    /// Advance real time. Steps the sim in fixed ticks; the view interpolates
    /// with <see cref="Alpha"/>. M3-001 (AC 2/4): the clock only runs during
    /// Combat — Scouting/Tending/Victory/Defeat freeze it entirely (the delta
    /// is NOT consumed, so Tick stays pinned and Ready re-anchors cleanly).
    /// </summary>
    public void Advance(float deltaSeconds)
    {
        if (State.Phase != RunPhase.Combat)
            return;
        int steps = _clock.Consume(deltaSeconds);
        for (int i = 0; i < steps; i++)
            Step();
    }

    private void Step()
    {
        // Pinned step order (impl-plan, M1-003): defeat check → spawn → move →
        // combat → leak → defeat → trickle. Combat = cooldown tick → fire →
        // projectile travel/hit → deaths → pile update; deaths resolve BEFORE
        // leak (a killed enemy never leaks).
        // M3-001 (AC 2/4): Combat-only — Scouting/Tending/Victory/Defeat freeze
        // the whole step (Advance already gates the clock; this pin makes the
        // seam explicit for direct Step callers and same-tick parks).
        if (State.Phase != RunPhase.Combat)
            return;

        // Empty default map (no Heartwood): everything no-ops, keeping the
        // baseline SimTests green.
        Heartwood? heartwood = Grid.Heartwood;
        if (heartwood is null)
            return;

        // (2) Spawn due queue entries at each queue's vent tile, Progress = 0.
        // M2-003 Cycle 6: dues are relative to the active wave's activation
        // tick (WaveActiveSinceTick) — wave 1 activates at tick 0 (default),
        // so due 0 still releases on tick 1 (M0-002 convention preserved).
        if (Script is not null && Script.TryGetActive(State.Wave, out WaveDefinition activeWave))
        {
            foreach (SpawnQueue queue in activeWave.Queues)
            {
                foreach (SpawnEntry entry in queue.ReleaseDue(Tick - State.WaveActiveSinceTick))
                {
                    if (!EnemyStats.TryGetValue(entry.EnemyId, out EnemyStats stats))
                        continue; // unknown type: Run wiring fails fast; runtime-safe skip
                    State.Enemies.Add(new Enemy
                    {
                        Id = ++_nextEnemyId,
                        TypeId = entry.EnemyId,
                        // M3a-004 Cycle 2 (AC 6, pinned decision 6): Enraged
                        // soloist (SoloistStartHpFraction > 0) spawns at the
                        // fraction HP (0.4 × 300 = 120); fraction 0 (standard,
                        // Risk-7 reading) spawns at full stats.Hp.
                        Hp = stats.IsBoss && RunModifiers.SoloistStartHpFraction > 0
                            ? Soloist.StartHp(stats.Hp, State.Modifiers)
                            : stats.Hp,
                        LeakDamage = stats.LeakDamage,
                        SpeedTilesPerSec = stats.SpeedTilesPerSec,
                        Movement = stats.Movement,
                        Armor = stats.Armor, // M3-004 Cycle 2: husk armor pin
                        IsBoss = stats.IsBoss, // M3a-004 Cycle 2: boss threshold slot keys off this
                        Tile = queue.VentTile,
                        Progress = 0f,
                    });
                }
            }
        }

        // (3) Movement: progress accumulates per tick; cross whole tiles toward
        // the Heartwood via the enemy's movement archetype (M3-004 Cycle 3:
        // per-enemy dispatch — ground → gradient/beeline, flying → straight
        // line ignoring Blocked, burrower → tunnel until the first organism
        // line; unknown types march as ground).
        foreach (Enemy enemy in State.Enemies)
        {
            enemy.Progress += enemy.SpeedTilesPerSec * TickClock.Dt;
            IMovementArchetype movement = MovementFor(enemy.Movement);
            while (enemy.Progress >= 1.0f)
            {
                enemy.Progress -= 1.0f;
                // M3-004 Cycle 5 (AC 5): a fleeing spore thief steps on the
                // reverse flow-field rule instead of its archetype.
                enemy.Tile = enemy.Fleeing
                    ? FleeStep(enemy, heartwood.Tile)
                    : movement.NextTile(enemy, Field, heartwood.Tile);
                // M2-003 Cycle 3 (AC 2): corruptor walk-poison — soil_poison
                // types lay corruptor-source rot on each tile they cross into.
                // Idempotent (no duplicate on an already-rot tile); no wallet
                // effect, no timer constant (tile-transition trigger, AC 2).
                if (EnemyStats.TryGetValue(enemy.TypeId, out EnemyStats stats)
                    && stats.SoilPoison)
                {
                    bool alreadyRot = false;
                    foreach (RotTile rot in State.RotTiles)
                        if (rot.Tile == enemy.Tile)
                        {
                            alreadyRot = true;
                            break;
                        }
                    if (!alreadyRot)
                        State.RotTiles.Add(new RotTile { Tile = enemy.Tile, Source = "corruptor" });
                }

                // M3-004 Cycle 4 (AC 4): burrower first-organism-line latch —
                // on entering a tile occupied by an organism (list-scan;
                // organisms don't touch MapGrid.Blocked), flip PassedFirstLine
                // so the burrower surfaces onto the flow-field gradient from
                // the next transition on. Idempotent (latch stays true).
                if (enemy.Movement == "burrower" && !enemy.PassedFirstLine)
                {
                    foreach (Organism organism in State.Organisms)
                        if (organism.Tile == enemy.Tile)
                        {
                            enemy.PassedFirstLine = true;
                            break;
                        }
                }

                // M3-004 Cycle 5 (AC 5): spore-thief flee clear — once the
                // flee step has moved strictly beyond the steal tile's
                // distance, Fleeing clears and the normal march resumes from
                // the next transition.
                if (enemy.Fleeing
                    && Field.Distance(enemy.Tile) > Field.Distance(enemy.FleeFromTile))
                    enemy.Fleeing = false;

                // M3-004 Cycle 5 (AC 5): spore-thief steal — entering a tile
                // with a Mature (GrowthStage >= 2) organism that carries
                // slotted organs takes the FIRST slot-order organ; the thief
                // then flees from that tile. Juvenile/Sprout and empty-slot
                // organisms are untouched.
                if (enemy.CarriedSample is null && !enemy.Fleeing
                    && EnemyStats.TryGetValue(enemy.TypeId, out EnemyStats thiefStats)
                    && thiefStats.StealsSlottedOrgan)
                {
                    foreach (Organism organism in State.Organisms)
                    {
                        if (organism.Tile != enemy.Tile || organism.GrowthStage < 2
                            || organism.OrganSlots.Length == 0)
                            continue;
                        enemy.CarriedSample = organism.OrganSlots[0];
                        organism.OrganSlots = organism.OrganSlots[1..]; // rebuild without slot 0
                        enemy.Fleeing = true;
                        enemy.FleeFromTile = enemy.Tile;
                        break;
                    }
                }
            }
        }

        // (4) Combat (M1-003, ARCHITECTURE §3.5): cooldown tick → fire →
        // projectile travel/hit → deaths → pile update. Runs every tick like
        // movement/leak (no phase gate); deaths resolve before leak below.
        CombatStep();

        // (4b) Corpse decay (M2-001, GDD §7.1): piles aged by CombatStep (c)
        // check the 45 s decay-threshold crossing → one-shot Compost/Fertility
        // grant (Fresh → Decaying latch). Pinned slot: after CombatStep (piles
        // aged + new deaths recorded), before leak resolution. No phase gate —
        // the Defeat-only early return above covers it (Combat-only freeze is
        // M3-001, impl-plan Risk #8). Pure arithmetic, no RNG (§3.14).
        CorpseDecaySystem.Step(State, CorpsePile, RotBloomThreshold);

        // (5) Leak resolution: enemies on the Heartwood tile deal LeakDamage
        // (clamped at 0) and are consumed.
        for (int i = State.Enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = State.Enemies[i];
            if (enemy.Tile == heartwood.Tile)
            {
                State.SapLevel = Math.Max(0, State.SapLevel - enemy.LeakDamage);
                State.Enemies.RemoveAt(i);
            }
        }

        // (5b) Wave completion → park Tending (M3-001 Cycle 2/5, AC 4/5): pinned
        // after leak resolution — the active definition exists AND all its queues
        // are exhausted AND no enemies remain AND the wave was never rewarded →
        // grant the data-driven sap reward exactly once, reset the over-feed
        // counter on Tending entry (AC 7), and PARK (Phase = Tending). The next
        // wave arms only on Ready() (Wave++ + re-anchor). Wave 4 is terminal via
        // the table-driven `HasWave(wave + 1)` shape — the park happens regardless
        // of the next wave; nothing advances past the table end on its own (waves
        // 5–11 are sap-only, not in the script). Pure arithmetic + list scans,
        // no RNG (§3.14).
        if (State.Wave > State.LastRewardedWave)
        {
            if (Script is not null
                && Script.TryGetActive(State.Wave, out WaveDefinition completingWave)
                && State.Enemies.Count == 0)
            {
                bool allQueuesExhausted = true;
                foreach (SpawnQueue queue in completingWave.Queues)
                    if (!queue.IsExhausted)
                    {
                        allQueuesExhausted = false;
                        break;
                    }

                if (allQueuesExhausted)
                {
                    GrantWaveReward(State.Wave);
                    State.LastRewardedWave = State.Wave;
                    ResetOverfeedCounter(); // AC 7: reset on Tending entry
                    // M3-002 AC 4 (GDD Dreams table): a `dream: true` wave
                    // emits its DreamEvent once, behind the same one-shot gate,
                    // before the park (waves 2/6/10 on Heartwood). Pure list
                    // append, no RNG (§3.14).
                    if (completingWave.Dream)
                        DreamEvents.Add(new DreamEvent(State.Wave));
                    // M3-005 D10: consume the dream catalog into the pending
                    // dream right after the DreamEvent emission — once-per-wave
                    // is guaranteed by the Wave > LastRewardedWave gate above.
                    // Dreams may be null on hand-built Sims (same seam as
                    // Script/Director) → skip. Pure lookup, no RNG (§3.14).
                    if (Dreams is not null
                        && Dreams.TryGetAfterWave(State.Wave, out DreamDefinition pendingDream))
                        State.PendingDreamId = pendingDream.Id;
                    // M3-002 AC 6: table-driven terminality — the last scripted
                    // wave (no wave + 1 in the table) lands Victory instead of
                    // the Tending park. GrantWaveReward is a safe no-op for
                    // wave 12 (absent from WaveSapRewards). Over-feed counter
                    // already reset above (mirrors Tending entry, plan Risk 7).
                    State.Phase = Script.HasWave(State.Wave + 1)
                        ? RunPhase.Tending
                        : RunPhase.Victory;
                }
            }
            else if (Script is not null
                     && !Script.HasWave(State.Wave)
                     && WaveSapRewards.TryGetValue(State.Wave, out int sapOnlyReward)
                     && State.SapLevel >= sapOnlyReward)
            {
                // Sap-only waves 5–11 (AC 3): no spawn schedule — completion is
                // the sap gate `SapLevel >= sap_reward`, evaluated every Combat
                // tick while the wave is armed and unrewarded. On completion the
                // reward heals SapLevel AND banks into the wallet (granted once),
                // the over-feed counter resets on Tending entry, and the wave
                // parks Tending (Ready arms the next sap-only wave). The gate is
                // inert while parked — the frozen clock never re-evaluates it.
                State.SapLevel += sapOnlyReward;
                GrantWaveReward(State.Wave);
                State.LastRewardedWave = State.Wave;
                ResetOverfeedCounter();
                State.Phase = RunPhase.Tending;
            }
        }

        // (6) Defeat transition.
        if (State.SapLevel <= 0)
            State.Phase = RunPhase.Defeat;

        // (7) Sap trickle (M1-001, §3.1/§7): combat-only, data-driven rate
        // (data/fertility.json `sap_trickle_seconds` = Sap per second; 0.125 ≡
        // 1 Sap per 8 s, GDD §7). Fractional double accumulator emits integer
        // Sap when it crosses 1.0 — pure arithmetic (+ × ÷), no RNG (§3.14).
        // Strict Combat gate (never "not Tending"; decision 2). Sits after the
        // heartwood-null early return: trickle is drawn from the Heartwood.
        if (State.Phase == RunPhase.Combat && SapTricklePerSecond > 0)
        {
            _trickleAccum += SapTricklePerSecond * TickClock.Dt;
            while (_trickleAccum >= 1.0)
            {
                _trickleAccum -= 1.0;
                State.Sap.Grant(1);
            }
        }

        // (7b) Soft-lock guard (M3-002 AC 8, GDD Appendix B): Combat-only,
        // wallet empty AND no planted organisms AND the armed wave carries a
        // sap_reward → drip sap_per_burst every period_ticks ticks (relative
        // to the wave arm anchor), capped per wave at the wave's sap_reward
        // (ARCHITECTURE C.3 anchor; counter resets on Ready). Wave 12 (no
        // sap_reward) and parked phases are inert. Integer tick arithmetic
        // only, no RNG (§3.14). Pinned slot: after the trickle.
        if (State.Phase == RunPhase.Combat && SoftLockGuard is not null
            && State.Sap.Amount == 0 && State.Organisms.Count == 0
            && WaveSapRewards.TryGetValue(State.Wave, out int guardCap)
            && _guardDripThisWave < guardCap)
        {
            long sinceArm = Tick - State.WaveActiveSinceTick;
            if (sinceArm > 0 && sinceArm % SoftLockGuard.PeriodTicks == 0)
            {
                State.Sap.Grant(SoftLockGuard.SapPerBurst);
                _guardDripThisWave += SoftLockGuard.SapPerBurst;
            }
        }

        // (8) Tool belt cooldown tick (M2-002, GDD §8/§9, R-1): strict Combat
        // gate — Tending/Scouting freeze the belt (zero tick advancement,
        // ARCHITECTURE §3.1). Every nonzero entry counts down by
        // TickClock.Dt, clamped at 0. Pinned slot: after CombatStep, next to
        // the trickle gate (replaces the M1-003 TODO). Pure arithmetic, no
        // RNG (§3.14).
        if (State.Phase == RunPhase.Combat)
        {
            foreach (string id in State.ToolCooldowns.Keys.ToArray())
            {
                double cooldown = State.ToolCooldowns[id];
                if (cooldown > 0)
                    State.ToolCooldowns[id] = Math.Max(0, cooldown - TickClock.Dt);
            }
        }
    }

    /// <summary>
    /// First slotted organ that carries the M1-003 projectile combat keys
    /// (`rng` + `projectile_speed` in data/organs.json — Thorn only for now).
    /// Null when the organism has no projectile organ.
    /// </summary>
    private OrganDef? FindProjectileOrgan(Organism organism)
    {
        foreach (string organId in organism.OrganSlots)
        {
            OrganDef? def = Organs.Find(organId);
            if (def?.Rng is not null && def.ProjectileSpeed is not null)
                return def;
        }
        return null;
    }

    /// <summary>
    /// One combat tick (M1-003, pinned order): cooldown tick → fire →
    /// projectile travel/hit → deaths → pile update. No RNG anywhere (§3.14):
    /// targeting ties break by Id, deaths resolve in Id order.
    /// </summary>
    private void CombatStep()
    {
        // (a) Cooldown tick → fire. Charged convention (impl-plan pin 4):
        // planted organisms start fully charged (1/RATE), fire on the first
        // eligible tick, reset to 0, then count up by Dt per tick while a
        // target is eligible. No eligible target → cooldown untouched (stays
        // at the full period). Epsilon absorbs the ~2e-7 float drift of the
        // 60×(1/60) sum against the exact 1.0 period.
        // M2-002 C10 (R-7): the fertility band multiplier is looked up LIVE
        // at fire time (State.Fertility.GrowthMultiplier, first-match-wins
        // over data bands) and scales BOTH organ RATE (→ fire period) and
        // projectile DMG. Planted Cooldown stays the baseline full period —
        // every band multiplier ≥ 1.0 keeps period ≤ baseline, so the
        // "fires on the first eligible tick" contract is preserved.
        foreach (Organism organism in State.Organisms)
        {
            OrganDef? organ = FindProjectileOrgan(organism);
            if (organ is null)
                continue;

            Enemy? target = Targeting.SelectTarget(organism.Tile, organ.Rng!.Value,
                State.Enemies,
                e => EnemyStats.TryGetValue(e.TypeId, out EnemyStats s) ? s : new EnemyStats(0, 0, 0f),
                organ.HitsAir); // M3-004 Cycle 7 (AC 7): data-driven air eligibility
            if (target is null)
                continue;

            double bandMultiplier = State.Fertility.GrowthMultiplier(FertilityBands);
            double effectiveRate = (organ.Rate ?? 0) * bandMultiplier;
            double period = effectiveRate > 0 ? 1.0 / effectiveRate : 1.0;
            if (organism.Cooldown >= period - 1e-6)
            {
                FireProjectile(organism, organ, target, bandMultiplier);
                organism.Cooldown = 0;
            }
            else
            {
                organism.Cooldown += TickClock.Dt;
            }
        }

        // (b) Projectile travel + arrival (M1-003, AC 3): each combat tick
        // advances Travelled += speed × Dt; arrival when Travelled ≥ the
        // CURRENT Chebyshev distance to the target's tile (re-evaluated each
        // tick, so a marching target shortens its own flight). Fizzle (pin 6):
        // target dead (Hp ≤ 0) or gone on arrival → no damage, released to the
        // pool. Iterating backwards keeps removals stable.
        for (int i = State.Projectiles.Count - 1; i >= 0; i--)
        {
            Projectile projectile = State.Projectiles[i];
            projectile.Travelled += projectile.Speed * TickClock.Dt;

            if (projectile.TargetEnemyId == 0)
            {
                // M3a-004 Cycle 2 (AC 5): soloist copy shot — travels toward
                // TargetOrganTile and FIZZLES on arrival (Travelled ≥ the
                // Chebyshev distance): organisms have no HP (GDD C.1), so no
                // damage is applied anywhere; released to the pool.
                if (projectile.Travelled >= Vec2i.ChebyshevDistance(
                        projectile.OriginTile, projectile.TargetOrganTile))
                {
                    State.Projectiles.RemoveAt(i);
                    _projectilePool.Add(projectile);
                }
                continue;
            }

            Enemy? target = FindEnemyById(projectile.TargetEnemyId);
            bool arrived = target is null
                || projectile.Travelled >= Vec2i.ChebyshevDistance(projectile.OriginTile, target.Tile);
            if (!arrived)
                continue;

            if (target is not null && target.Hp > 0)
            {
                // Cycle 4: all hits route through Combat/DamagePipeline.Apply
                // (12 DMG clamp-0). Dead enemies are removed by the Id-order
                // death sweep below (cycle 5), BEFORE the leak step — a killed
                // enemy never leaks.
                DamagePipeline.Apply(projectile.Dmg, target);
            }

            State.Projectiles.RemoveAt(i);
            _projectilePool.Add(projectile);
        }

        // (b2) M3a-004 Cycle 2 (ACs 3/6, pinned decision 6): soloist boss
        // rewrite thresholds. Pinned slot: AFTER projectile travel/hit (b),
        // BEFORE pile aging (c)/death sweep (d) — the spawn step runs before
        // CombatStep in the same Step, so the 100% threshold fires on the
        // spawn tick. Fire loop starts at RewritesFired: a burst crossing
        // multiple thresholds fires every crossed one exactly once, in
        // threshold order; each fire re-scans the highest-DPS organ (mid-
        // fight adaptation, A.9) and launches one copy projectile. ZERO RNG
        // (threshold order + scan order are the tie-breaks), integer math.
        foreach (Enemy enemy in State.Enemies)
        {
            if (!enemy.IsBoss)
                continue;
            if (!EnemyStats.TryGetValue(enemy.TypeId, out EnemyStats stats))
                continue; // unknown type: runtime-safe skip (mirrors spawn block)

            RunModifiers mods = State.Modifiers;
            int[] thresholds = Soloist.ThresholdHpPoints(stats.Hp, mods);
            int count = Math.Min(RunModifiers.SoloistRewriteCount, thresholds.Length);
            int i = enemy.RewritesFired;
            while (i < count && enemy.Hp <= thresholds[i])
            {
                string? organId = Soloist.HighestDpsOrganId(State.Organisms, Organs);
                enemy.CopiedOrganId = organId;
                OrganDef? organ = organId is null ? null : Organs.Find(organId);
                // No organisms → the shot targets the soloist's own tile
                // (distance 0 → arrives next tick, fizzles — decision 5/7).
                Vec2i targetTile = Soloist.NearestOrganismTile(enemy.Tile, State.Organisms)
                    ?? enemy.Tile;
                FireSoloistCopy(enemy.Tile, organ, targetTile);
                enemy.RewritesFired = ++i;
            }
        }

        // (c) Pile update (aging): piles that existed before this tick's
        // deaths age += Dt. Piles formed/merged this tick start at AgeSeconds
        // 0 and only begin aging the next tick (CorpsePileTests pins).
        foreach (CorpsePile pile in State.CorpsePiles)
            pile.AgeSeconds += TickClock.Dt;

        // (d) Deaths: resolve in Id order (determinism pin, no RNG) — remove
        // from the march list and record the corpse pile at the death tile.
        List<Enemy> dead = State.Enemies
            .Where(e => e.Hp <= 0)
            .OrderBy(e => e.Id)
            .ToList();
        foreach (Enemy enemy in dead)
        {
            State.Enemies.Remove(enemy);
            // M3a-004 Cycle 3 (AC 8, pinned decision 10): per-dead-enemy
            // EnemyStats lookup. DeathCompost > 0 pays State.Compost.Grant
            // BEFORE ResolveDrops (soloist +60); CorpseMembers ≥ 3 direct-
            // seeds a giant pile { Tile, Members = CorpseMembers, AgeSeconds 0 }
            // (evaluator note 1 — bypasses the Members-1 solo record; the
            // pile is formed in step (d), after the step (c) aging pass, so it
            // begins aging the next tick); otherwise RecordCorpseDeath(tile)
            // unchanged — zero regression for the other six enemy types.
            // Unknown type → null stats → solo path (runtime-safe, mirrors the
            // spawn/b2 skips).
            EnemyStats.TryGetValue(enemy.TypeId, out EnemyStats stats);
            if (stats is not null && stats.DeathCompost > 0)
                State.Compost.Grant(stats.DeathCompost);
            if (stats is not null && stats.CorpseMembers >= 3)
                State.CorpsePiles.Add(new CorpsePile
                { Tile = enemy.Tile, Members = stats.CorpseMembers, AgeSeconds = 0 });
            else
                RecordCorpseDeath(enemy.Tile);
            // M3-004 Cycle 6 (AC 6, GDD §6.1): sample drops resolve per dead
            // enemy inside the Id-order sweep — no tick-order change (spawn →
            // move → combat → leak → defeat → trickle).
            ResolveDrops(enemy);
        }
    }

    /// <summary>
    /// M3-004 Cycle 6 (AC 6, GDD §6.1): resolve an enemy's sample drops.
    /// (1) A carried thief sample lands on the rack (guaranteed, subject to
    /// cap rules — pinned decision C9); (2) the first kill of a type records
    /// the type id and guarantees its primary sample with NO draw (skip when
    /// the type is unknown or the primary is empty — mirrors the spawn-block
    /// skip); (3) repeat kills draw the `drops` stream EXACTLY ONCE at
    /// <see cref="SampleDropRules.RepeatKillSecondaryChance"/> and land the
    /// secondary sample on a hit. Called from the Id-order death sweep right
    /// after <see cref="RecordCorpseDeath"/>; public so DropTests drives it
    /// directly.
    /// </summary>
    public void ResolveDrops(Enemy enemy)
    {
        if (enemy.CarriedSample is not null)
            AddSample(enemy.CarriedSample);

        EnemyStats.TryGetValue(enemy.TypeId, out EnemyStats stats);
        if (!State.FirstKilledTypes.Contains(enemy.TypeId))
        {
            State.FirstKilledTypes.Add(enemy.TypeId);
            if (stats is not null && stats.PrimarySample.Length > 0)
                AddSample(stats.PrimarySample);
        }
        else if (SampleDropRules.RepeatKillSecondaryChance > 0
            && Streams.Get("drops").Chance(SampleDropRules.RepeatKillSecondaryChance)
            && stats is not null && stats.SecondarySample.Length > 0)
        {
            AddSample(stats.SecondarySample);
        }
    }

    /// <summary>
    /// M3-004 Cycle 6 (AC 6): rack insertion under the `sample_drops` rules —
    /// room under <see cref="SampleDropRules.RackCap"/> → add in acquisition
    /// order; at cap → the sample converts to
    /// <see cref="SampleDropRules.OverflowCompost"/> Compost instead.
    /// </summary>
    private void AddSample(string organId)
    {
        if (State.Samples.Items.Count < SampleDropRules.RackCap)
            State.Samples.Items.Add(organId);
        else
            State.Compost.Grant(SampleDropRules.OverflowCompost);
    }

    /// <summary>
    /// Corpse-pile record/merge (M1-003 AC 6, GDD §7.1): a death records a
    /// solo entry (Members 1, Age 0) at the death tile. All entries within
    /// Chebyshev ≤ 1 of the trigger tile (the single pinned metric) merge into
    /// ONE pile at the triggering death's tile once the members-inclusive
    /// count reaches ≥ 3; members are summed. Age: joining a formed pile
    /// (Members ≥ 3) keeps its formation clock (never reset by joins — the
    /// oldest formed age wins); young merges start the timer (the new solo's
    /// age 0 is the earliest formation).
    /// </summary>
    private void RecordCorpseDeath(Vec2i tile)
    {
        var solo = new CorpsePile { Tile = tile, Members = 1, AgeSeconds = 0 };
        List<CorpsePile> adjacent = State.CorpsePiles
            .Where(p => Vec2i.ChebyshevDistance(p.Tile, tile) <= 1)
            .ToList();

        int totalMembers = solo.Members + adjacent.Sum(p => p.Members);
        if (totalMembers < 3)
        {
            State.CorpsePiles.Add(solo);
            return;
        }

        State.CorpsePiles.RemoveAll(p => adjacent.Contains(p));
        List<CorpsePile> formed = adjacent.Where(p => p.Members >= 3).ToList();
        double age = formed.Count > 0
            ? formed.Max(p => p.AgeSeconds) // formation clock survives the join
            : 0; // young merge: timer starts at the triggering death
        State.CorpsePiles.Add(new CorpsePile
        {
            Tile = tile,
            Members = totalMembers,
            AgeSeconds = age,
        });
    }

    /// <summary>First enemy with the given Id, or null (gone/fizzled targets).</summary>
    private Enemy? FindEnemyById(int id)
    {
        foreach (Enemy enemy in State.Enemies)
        {
            if (enemy.Id == id)
                return enemy;
        }
        return null;
    }

    /// <summary>
    /// Launch a projectile from the organism's tile toward the target: takes a
    /// pooled instance (allocates only when the free list is empty) and adds it
    /// to <see cref="RunState.Projectiles"/>. Id is assigned once at fresh
    /// allocation and kept across reuse (impl-plan Cycle 3 pin).
    /// M2-002 C10 (R-7): Dmg is scaled by the live fertility band multiplier
    /// computed in CombatStep (one lookup per organism per tick, passed down).
    /// </summary>
    private void FireProjectile(Organism organism, OrganDef organ, Enemy target, double bandMultiplier)
    {
        Projectile projectile;
        if (_projectilePool.Count > 0)
        {
            int index = _projectilePool.Count - 1;
            projectile = _projectilePool[index];
            _projectilePool.RemoveAt(index);
        }
        else
        {
            projectile = new Projectile { Id = ++_nextProjectileId };
        }

        projectile.TargetEnemyId = target.Id;
        projectile.Dmg = (int)((organ.Dmg ?? 0) * bandMultiplier);
        projectile.Travelled = 0;
        projectile.Speed = organ.ProjectileSpeed!.Value;
        projectile.OriginTile = organism.Tile;
        State.Projectiles.Add(projectile);
    }

    /// <summary>
    /// M3a-004 Cycle 2 (AC 5, pinned decision 9): launch a soloist copy shot —
    /// same pool/Id pattern as <see cref="FireProjectile"/>, but the
    /// <see cref="Projectile.TargetEnemyId"/> == 0 sentinel (enemy Ids start
    /// at 1) marks it as a copy: it travels toward <paramref name="organTile"/>
    /// and fizzles on arrival (organisms have no HP, GDD C.1). Dmg is the RAW
    /// organ dmg (no fertility band scaling — the copy mirrors the organ's
    /// printed stats, Thorn Dmg 12 not the fertility-scaled value); Speed is
    /// the organ's projectile_speed (Thorn 10). Null organ (no organisms at
    /// fire time) → Dmg 0, Speed 0, target tile = the soloist's own tile.
    /// </summary>
    private void FireSoloistCopy(Vec2i originTile, OrganDef? organ, Vec2i organTile)
    {
        Projectile projectile;
        if (_projectilePool.Count > 0)
        {
            int index = _projectilePool.Count - 1;
            projectile = _projectilePool[index];
            _projectilePool.RemoveAt(index);
        }
        else
        {
            projectile = new Projectile { Id = ++_nextProjectileId };
        }

        projectile.TargetEnemyId = 0; // copy-shot sentinel
        projectile.Dmg = organ?.Dmg ?? 0; // raw — no fertility scaling (decision 9)
        projectile.Travelled = 0;
        projectile.Speed = organ?.ProjectileSpeed ?? 0;
        projectile.OriginTile = originTile;
        projectile.TargetOrganTile = organTile;
        State.Projectiles.Add(projectile);
    }
}

/// <summary>
/// §6.1 sample-drop rules (M3-004 Cycle 1, data/enemies.json `sample_drops`):
/// the repeat-kill secondary-sample chance, the rack cap, and the compost paid
/// when a sample overflows a full rack. Empty default (chance 0) → repeat
/// kills never draw (mirrors <see cref="CorpsePileConfig.Empty"/>).
/// </summary>
public sealed record SampleDropRules(double RepeatKillSecondaryChance, int RackCap, int OverflowCompost)
{
    public static readonly SampleDropRules Empty = new(0, 0, 0);
}