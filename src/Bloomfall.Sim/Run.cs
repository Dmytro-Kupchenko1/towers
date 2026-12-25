using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grafting;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Tools;
using Bloomfall.Sim.Waves;
using SimCore = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim;

/// <summary>
/// Aggregate root: wires all systems, owns the tick (ARCHITECTURE §2).
/// M0-002 wiring: golden map (data/maps/heartwood.json), Cinderling stats
/// (data/enemies.json), wave-1 spawn queue (data/waves/heartwood.json).
/// </summary>
public sealed class Run
{
    public SimCore Sim { get; }

    /// <summary>The run's seed (M3-003: carried in the checkpoint envelope so
    /// restore can reconstruct the run with identical RNG derivation).</summary>
    public int Seed { get; }

    /// <summary>The data root the run loaded from (M3-003: checkpoint capture
    /// reads the map id from here).</summary>
    public string DataDir { get; }

    public Run(int seed, string? dataRoot = null)
    {
        // Explicit data root wins (Boot passes res://res/data — ARCHITECTURE
        // §2); otherwise the repo-root walk for tests/editor. M0-003 (AC 5).
        string dataDir = dataRoot ?? Path.Combine(FindRepoRoot(), "data");
        Seed = seed;
        DataDir = dataDir;

        // Map: fail fast, wrapped into the loader's exception contract
        // (evaluator note 7) for missing file / missing keys.
        string mapPath = Path.Combine(dataDir, "maps", "heartwood.json");
        MapGrid grid;
        try
        {
            grid = MapGridLoader.Load(mapPath);
        }
        catch (FileNotFoundException e)
        {
            throw new MapLoadException(mapPath, "map", "map_file_missing", e.Message);
        }
        catch (KeyNotFoundException e)
        {
            throw new MapLoadException(mapPath, "map", "map_key_missing", e.Message);
        }

        SimCore sim = new SimCore(seed, grid);

        // Enemy stats: cinderling is mandatory in M0; other types join as
        // their data gains hp/leak_damage/speed_tiles_per_sec.
        string enemiesPath = Path.Combine(dataDir, "enemies.json");
        var stats = new Dictionary<string, EnemyStats>();
        using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(enemiesPath)))
        {
            foreach (JsonElement entry in doc.RootElement.GetProperty("enemies").EnumerateArray())
            {
                string id = entry.GetProperty("id").GetString()!;
                if (!entry.TryGetProperty("hp", out _)
                    || !entry.TryGetProperty("leak_damage", out _)
                    || !entry.TryGetProperty("speed_tiles_per_sec", out _))
                    continue; // stats not defined yet for this type
                // M1-003: movement archetype (data key `movement`, default
                // "ground" when absent — cinderling/ash_moth/burrower carry it).
                string movement = entry.TryGetProperty("movement", out JsonElement movementElement)
                    && movementElement.ValueKind == JsonValueKind.String
                        ? movementElement.GetString()!
                        : "ground";
                // M2-003: corruptor walk-poison flag (data `soil_poison`,
                // default false — additive trailing optional).
                bool soilPoison = entry.TryGetProperty("soil_poison", out JsonElement poisonElement)
                    && poisonElement.ValueKind == JsonValueKind.True;
                // M3-004 Cycle 1 (AC 1): armor — optional, fail-fast on
                // present-but-non-integer (husk pins 3 via $comment_m3_004_tuning).
                int armor = 0;
                if (entry.TryGetProperty("armor", out JsonElement armorElement))
                {
                    if (armorElement.ValueKind != JsonValueKind.Number
                        || !armorElement.TryGetInt32(out armor))
                        throw new MapLoadException(enemiesPath, "armor", "enemy_armor_invalid",
                            $"{enemiesPath}: [enemy_armor_invalid] armor — '{id}' armor must be an integer");
                }
                // M3-004 Cycle 1: spore_thief organ-steal flag (data
                // `steals_slotted_organ`, default false — same pattern as
                // `soil_poison`).
                bool stealsSlottedOrgan = entry.TryGetProperty("steals_slotted_organ", out JsonElement stealElement)
                    && stealElement.ValueKind == JsonValueKind.True;
                // M3-004 Cycle 1: §6.1 sample pair (data
                // `primary_sample`/`secondary_sample`, optional — soloist
                // carries `sample_rule` instead until M6).
                string primarySample = entry.TryGetProperty("primary_sample", out JsonElement primaryElement)
                    && primaryElement.ValueKind == JsonValueKind.String
                        ? primaryElement.GetString()!
                        : "";
                string secondarySample = entry.TryGetProperty("secondary_sample", out JsonElement secondaryElement)
                    && secondaryElement.ValueKind == JsonValueKind.String
                        ? secondaryElement.GetString()!
                        : "";
                // M3a-004 Cycle 1 (AC 2): boss flag (data `boss`, default
                // false — same pattern as `soil_poison`; soloist pins true).
                bool isBoss = entry.TryGetProperty("boss", out JsonElement bossElement)
                    && bossElement.ValueKind == JsonValueKind.True;
                // M3a-004 Cycle 1: death payout ints (data `death_compost` /
                // `corpse_members`, default 0 — fail-fast on present-but-
                // non-integer, same pattern as `armor`).
                int deathCompost = 0;
                if (entry.TryGetProperty("death_compost", out JsonElement compostElement))
                {
                    if (compostElement.ValueKind != JsonValueKind.Number
                        || !compostElement.TryGetInt32(out deathCompost))
                        throw new MapLoadException(enemiesPath, "death_compost", "enemy_death_compost_invalid",
                            $"{enemiesPath}: [enemy_death_compost_invalid] death_compost — '{id}' death_compost must be an integer");
                }
                int corpseMembers = 0;
                if (entry.TryGetProperty("corpse_members", out JsonElement membersElement))
                {
                    if (membersElement.ValueKind != JsonValueKind.Number
                        || !membersElement.TryGetInt32(out corpseMembers))
                        throw new MapLoadException(enemiesPath, "corpse_members", "enemy_corpse_members_invalid",
                            $"{enemiesPath}: [enemy_corpse_members_invalid] corpse_members — '{id}' corpse_members must be an integer");
                }
                stats[id] = new EnemyStats(
                    entry.GetProperty("hp").GetInt32(),
                    entry.GetProperty("leak_damage").GetInt32(),
                    entry.GetProperty("speed_tiles_per_sec").GetSingle(),
                    movement,
                    soilPoison,
                    armor,
                    stealsSlottedOrgan,
                    primarySample,
                    secondarySample,
                    isBoss,
                    deathCompost,
                    corpseMembers);
            }

            // M3-004 Cycle 1 (AC 6 config): the §6.1 sample-drop rules block
            // is required (fail-fast like the rest of the loader) — repeat-kill
            // secondary chance, rack cap, overflow compost, run-start rack.
            if (!doc.RootElement.TryGetProperty("sample_drops", out JsonElement drops))
                throw new MapLoadException(enemiesPath, "sample_drops", "sample_drops_missing",
                    $"{enemiesPath}: [sample_drops_missing] sample_drops — required §6.1 block " +
                    "(repeat_kill_secondary_chance, rack_cap, overflow_converts_to_compost, run_start_rack)");
            double repeatKillSecondaryChance = drops.GetProperty("repeat_kill_secondary_chance").GetDouble();
            int rackCap = drops.GetProperty("rack_cap").GetInt32();
            int overflowCompost = drops.GetProperty("overflow_converts_to_compost").GetInt32();
            sim.SampleDropRules = new SampleDropRules(repeatKillSecondaryChance, rackCap, overflowCompost);
            foreach (JsonElement startItem in drops.GetProperty("run_start_rack").EnumerateArray())
                sim.State.Samples.Items.Add(startItem.GetString()!);
        }
        if (!stats.ContainsKey("cinderling"))
            throw new MapLoadException(enemiesPath, "cinderling", "enemy_stats_missing",
                $"{enemiesPath}: [enemy_stats_missing] cinderling — requires hp, leak_damage, speed_tiles_per_sec");
        sim.EnemyStats = stats;

        // Wave script (M2-003 Cycle 6, AC 6): every wave carrying a
        // composition becomes a WaveDefinition. Legacy single-`vent` shape
        // (wave 1, M0-002) → one queue, dues i × spawn_interval_ticks;
        // `vent_groups` shape (waves 2–4) → per-group queue with dues
        // start_due + i × spawn_interval_ticks. Vent id → tile via
        // vent_id_unknown fail-fast. Sap-only waves (5–11) stay reward-table
        // entries — not in the script (wave 4 terminality, AC 6).
        string wavesPath = Path.Combine(dataDir, "waves", "heartwood.json");
        using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(wavesPath)))
        {
            JsonElement waves = doc.RootElement.GetProperty("waves");

            var definitions = new List<WaveDefinition>();
            foreach (JsonElement wave in waves.EnumerateArray())
            {
                bool hasVentGroups = wave.TryGetProperty("vent_groups", out JsonElement groups);
                bool hasComposition = wave.TryGetProperty("composition", out _);
                if (!hasVentGroups && !hasComposition)
                    continue; // sap-only placeholder wave (5–11): reward table only

                int waveNumber = wave.GetProperty("wave").GetInt32();
                bool pressure = wave.TryGetProperty("pressure", out JsonElement pressureElement)
                    && pressureElement.ValueKind == JsonValueKind.True;
                // M3-002 AC 4 (GDD Dreams table): data `dream` flag (waves
                // 2/6/10) — optional key, default false (same pattern as
                // `pressure`).
                bool dream = wave.TryGetProperty("dream", out JsonElement dreamElement)
                    && dreamElement.ValueKind == JsonValueKind.True;
                int sapReward = wave.TryGetProperty("sap_reward", out JsonElement rewardElement)
                    ? rewardElement.GetInt32()
                    : 0;

                var queues = new List<SpawnQueue>();
                if (hasVentGroups)
                {
                    foreach (JsonElement group in groups.EnumerateArray())
                    {
                        string ventId = group.GetProperty("vent").GetString()!;
                        Vent vent = grid.Vents.FirstOrDefault(v => v.Id == ventId)
                            ?? throw new MapLoadException(wavesPath, "vent", "vent_id_unknown",
                                $"{wavesPath}: [vent_id_unknown] vent — unknown vent id '{ventId}'");
                        int startDue = group.GetProperty("start_due").GetInt32();
                        int interval = group.GetProperty("spawn_interval_ticks").GetInt32();

                        var entries = new List<SpawnEntry>();
                        foreach (JsonElement comp in group.GetProperty("composition").EnumerateArray())
                        {
                            string enemyId = comp.GetProperty("enemy").GetString()!;
                            int count = comp.GetProperty("count").GetInt32();
                            for (int i = 0; i < count; i++)
                                entries.Add(new SpawnEntry(enemyId, startDue + i * interval));
                        }
                        queues.Add(new SpawnQueue(vent.Tile, entries, ventId));
                    }
                }
                else
                {
                    // Legacy single-vent shape (wave 1): dues 0-indexed
                    // i × spawn_interval_ticks (0/30/…/150 → ticks 1/30/…/150).
                    string ventId = wave.GetProperty("vent").GetString()!;
                    Vent vent = grid.Vents.FirstOrDefault(v => v.Id == ventId)
                        ?? throw new MapLoadException(wavesPath, "vent", "vent_id_unknown",
                            $"{wavesPath}: [vent_id_unknown] vent — unknown vent id '{ventId}'");
                    int interval = wave.GetProperty("spawn_interval_ticks").GetInt32();

                    var entries = new List<SpawnEntry>();
                    foreach (JsonElement comp in wave.GetProperty("composition").EnumerateArray())
                    {
                        string enemyId = comp.GetProperty("enemy").GetString()!;
                        int count = comp.GetProperty("count").GetInt32();
                        for (int i = 0; i < count; i++)
                            entries.Add(new SpawnEntry(enemyId, i * interval));
                    }
                    queues.Add(new SpawnQueue(vent.Tile, entries, ventId));
                }

                definitions.Add(new WaveDefinition(waveNumber, pressure, sapReward, queues, dream));
            }
            sim.Script = new WaveScript(definitions);

            // M3-002 AC 5: the director seam — Run wires the director from the
            // run's seeded Rng (ARCHITECTURE §3.14 named-stream seam; no draws
            // in M3-002). The script owns the table; the director owns arming.
            sim.Director = new WaveDirector(sim.Script, sim.Rng, sim);

            // M2-003 Cycle 6: the director activates wave 1 at construction —
            // WaveActiveSinceTick defaults to 0, so due-0 releases on tick 1
            // (M0-002 convention preserved) and the HUD shows Wave: 1 from
            // the first frame. Wave completion/advance then lives in Sim.Step.
            sim.State.Wave = 1;

            // M1-001 AC-5: wave → sap_reward table (wave 1 = +30 … wave 11 = +90).
            var rewards = new Dictionary<int, int>();
            foreach (JsonElement wave in waves.EnumerateArray())
            {
                if (wave.TryGetProperty("sap_reward", out JsonElement reward))
                    rewards[wave.GetProperty("wave").GetInt32()] = reward.GetInt32();
            }
            sim.WaveSapRewards = rewards;

            // M3-002 AC 8: soft-lock guard config (map-scoped, data-only params
            // — no C# constants). Fail-fast on missing keys like the rest of
            // the loader.
            if (doc.RootElement.TryGetProperty("soft_lock_guard", out JsonElement guard))
            {
                sim.SoftLockGuard = new SoftLockGuard(
                    guard.GetProperty("sap_per_burst").GetInt32(),
                    guard.GetProperty("period_ticks").GetInt32(),
                    guard.GetProperty("cap").GetString()!);
            }
        }

        // M3-002 AC 9: season schedule (ARCHITECTURE §3.10) — the map's
        // `seasons` bias. Heartwood is "fixed" → Eternal Summer, no turns;
        // optional key, default "fixed". Query-only in M3-002 (no RunState).
        using (JsonDocument mapDoc = JsonDocument.Parse(File.ReadAllText(mapPath)))
        {
            string seasonBias = mapDoc.RootElement.TryGetProperty("seasons", out JsonElement seasonsElement)
                && seasonsElement.ValueKind == JsonValueKind.String
                    ? seasonsElement.GetString()!
                    : "fixed";
            sim.Seasons = new SeasonSchedule(seasonBias);
        }

        // Economy (M1-001): fertility.json loads last (additive — keeps the
        // per-file exception pins in RunDataRootTests intact). Trickle rate +
        // Appendix B starting state; missing keys fail fast (AC-10).
        string fertilityPath = Path.Combine(dataDir, "fertility.json");
        EconomyConfig economy = EconomyConfig.Load(fertilityPath);
        sim.SapTricklePerSecond = economy.SapTricklePerSecond;
        sim.State.Sap.Amount = economy.StartingSap;
        sim.State.Fertility.Value = economy.StartingFertility;
        // M2-001: corpse pile decay config (45 s decay / 90 s rot / sickle
        // harvest) + Maw eating stub — load order unchanged (map → enemies →
        // waves → fertility).
        sim.CorpsePile = economy.CorpsePile;
        sim.Maw = economy.Maw;
        // M2-003 Cycle 4 (AC 4): rot bloom threshold — strictly-above trigger
        // for the corpse-pile → corpse-source rot conversion.
        sim.RotBloomThreshold = economy.RotBloomThreshold;
        // M2-002 C10 (R-7): fertility bands drive the live fire-time growth
        // multiplier (DMG + RATE) — config-side only, never on RunState.
        sim.FertilityBands = economy.FertilityBands;
        // M2-002 C8: feeding config (compost_per_growth_stage + over-feed
        // latch threshold) — validated last inside EconomyConfig.Load so the
        // existing fail-fast pins fire first.
        sim.Feeding = economy.Feeding;
        // Compost stays 0 — wallet default (Appendix B; no data key).

        // Catalogs (M1-002): frames.json + organs.json load after fertility —
        // order pinned map → enemies → waves → fertility → frames → organs, so
        // the per-file exception pins (RunDataRootTests, EconomyTests) stay
        // intact. Raw FileNotFoundException on missing files (per-file contract).
        sim.Frames = FrameCatalog.Load(Path.Combine(dataDir, "frames.json"));
        sim.Organs = OrganCatalog.Load(Path.Combine(dataDir, "organs.json"));

        // M2-002: tool belt (GDD §8/§9, data/tools.json) loads LAST — order
        // pinned map → enemies → waves → fertility → frames → organs → tools,
        // so the RunDataRootTests/EconomyTests partial-root pins (which never
        // reach tools.json) stay intact. Belt cooldowns start at 0 (all tools
        // ready — AC-1); the attunement block + mvp_hero are read by
        // Attunement (C3).
        string toolsPath = Path.Combine(dataDir, "tools.json");
        sim.Tools = ToolCatalog.Load(toolsPath);
        foreach (ToolDef tool in sim.Tools.Tools)
            sim.State.ToolCooldowns[tool.Id] = 0;

        // M3-005 D9: the dream catalog (data/dreams/heartwood.json) loads
        // LAST — order pinned map → enemies → waves → fertility → frames →
        // organs → tools → dreams, so the RunDataRootTests/EconomyTests
        // partial-root pins (which never reach the late files) stay intact.
        // Deviation (cycle-1 GREEN, pinned by EconomyTests.Run_TrickleRate_
        // ReadsFromData + ToolBeltTests): their temp roots carry every file
        // through tools.json but no dreams/ dir, so the catalog is OPTIONAL at
        // the Run wiring level — missing file → sim.Dreams stays null (same
        // seam as Script/Director on hand-built Sims). DreamScript.Load itself
        // keeps the fail-fast missing-file contract (DreamTests pin).
        string dreamsPath = Path.Combine(dataDir, "dreams", "heartwood.json");
        sim.Dreams = File.Exists(dreamsPath) ? DreamScript.Load(dreamsPath) : null;

        // M3-005 D5 (AC 6): the codex stub — Sim-level transient (NOT
        // RunState), memory-only by default (SavePath injectable; meta-Grove
        // persistence lands M4-003/M7). Wired unconditionally: ChooseDream
        // records one lore entry per resolved dream.
        sim.Codex = new CodexLog();

        Sim = sim;
    }

    /// <summary>Walk up from the test/run base directory to the repo root
    /// (BLOOMFALL.sln). Godot exports copy data via tools/SyncData → res/data
    /// and own their path resolution (M0-003).</summary>
    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName
            ?? throw new FileNotFoundException("repo root (BLOOMFALL.sln) not found", AppContext.BaseDirectory);
    }
}