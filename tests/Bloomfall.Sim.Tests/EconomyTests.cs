using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-001-sap-compost-wallets: SapWallet / CompostWallet / FertilityMeter,
/// EconomyConfig loader (data/fertility.json), Run wiring (Appendix B starting
/// state + wave rewards from data/waves/heartwood.json), and the combat-gated
/// sap trickle in Sim.Step.
/// </summary>
public class EconomyTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Float-exact tick driving (copied from RunDataRootTests, M0-003 pin).</summary>
    private static void AdvanceTicks(Bloomfall.Sim.Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            run.Sim.Advance(TickClock.Dt);
    }

    /// <summary>M3-001 auto-Ready harness sugar: a completed wave parks Tending
    /// (sim frozen); the harness presses Ready the same tick so the next wave
    /// arms immediately and Combat trickle keeps accruing without a gap.
    /// M3-002: waves ≥ 5 are scripted with a leak drain (38–97/wave) that
    /// would defeat a leak-only run, so the harness heals SapLevel to 100 on
    /// every arm of wave ≥ 5 (the guard drip stays inert — the wallet never
    /// hits 0).</summary>
    private static void AdvanceTicksAutoReady(Bloomfall.Sim.Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            run.Sim.Advance(TickClock.Dt);
            if (run.Sim.State.Phase == RunPhase.Tending)
            {
                run.Sim.Ready();
                if (run.Sim.State.Wave >= 5)
                    run.Sim.State.SapLevel = 100;
            }
        }
    }

    /// <summary>Temp data root seeded with maps + enemies + waves (+ optional fertility.json rewrite).</summary>
    private static string MakeTempDataRoot(string? fertilityOverrideJson = null)
    {
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-economy-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "enemies.json"),
            Path.Combine(root, "enemies.json"));
        File.Copy(Path.Combine(GoldenDataDir, "waves", "heartwood.json"),
            Path.Combine(root, "waves", "heartwood.json"));
        if (fertilityOverrideJson is not null)
            File.WriteAllText(Path.Combine(root, "fertility.json"), fertilityOverrideJson);
        else
            File.Copy(Path.Combine(GoldenDataDir, "fertility.json"),
                Path.Combine(root, "fertility.json"));
        // M1-002 (impl-plan Cycle 3, pinned deviation): fail-fast Run wiring
        // means every temp data root must carry the catalog files too.
        File.Copy(Path.Combine(GoldenDataDir, "frames.json"),
            Path.Combine(root, "frames.json"));
        File.Copy(Path.Combine(GoldenDataDir, "organs.json"),
            Path.Combine(root, "organs.json"));
        // M2-002 (impl-plan Cycle 1): the tool belt loads last in Run — every
        // temp data root must carry tools.json too (M1-002 knowledge #1).
        File.Copy(Path.Combine(GoldenDataDir, "tools.json"),
            Path.Combine(root, "tools.json"));
        return root;
    }

    // ---------- Cycle 1: wallet/meter types + RunState shape ----------

    [Fact]
    public void SapWallet_SpendBelowBalance_ClampsToZero()
    {
        // AC-6: floor at 0 — overspend spends only the available balance.
        var wallet = new SapWallet();
        wallet.Grant(120);
        Assert.Equal(120, wallet.Amount);
        int spent = wallet.Spend(200);
        Assert.Equal(120, spent);
        Assert.Equal(0, wallet.Amount);
    }

    [Fact]
    public void CompostWallet_SpendBelowBalance_ClampsToZero()
    {
        // AC-6: same floor contract for Compost.
        var wallet = new CompostWallet();
        wallet.Grant(30);
        Assert.Equal(30, wallet.Amount);
        int spent = wallet.Spend(45);
        Assert.Equal(30, spent);
        Assert.Equal(0, wallet.Amount);
    }

    [Fact]
    public void FertilityMeter_Add_ClampsTo01()
    {
        // AC-6: Fertility clamps to 0.0–1.0 (fertility_bands scale).
        var meter = new FertilityMeter { Value = 0.5 };
        Assert.Equal(0.0, meter.Add(-1.0));
        Assert.Equal(0.0, meter.Value);
        Assert.Equal(1.0, meter.Add(2.0));
        Assert.Equal(1.0, meter.Value);
    }

    [Fact]
    public void RunState_Wallets_SerializeRoundTrip()
    {
        // AC-1: wallets/meter live on RunState and survive System.Text.Json
        // round-trip (mercy checkpoint/replay contract, ARCHITECTURE §1).
        var state = new RunState
        {
            Phase = RunPhase.Combat,
            Wave = 2,
            Sap = new SapWallet { Amount = 42 },
            Compost = new CompostWallet { Amount = 7 },
            Fertility = new FertilityMeter { Value = 0.5 },
            SapLevel = 88,
        };
        state.Enemies.Add(new Enemy
        {
            Id = 1, TypeId = "cinderling", Hp = 20, LeakDamage = 2,
            SpeedTilesPerSec = 3.0f, Tile = new Vec2i(12, 3), Progress = 0.35f,
        });

        string json = JsonSerializer.Serialize(state);
        var restored = JsonSerializer.Deserialize<RunState>(json);
        Assert.NotNull(restored);
        Assert.Equal(42, restored.Sap.Amount);
        Assert.Equal(7, restored.Compost.Amount);
        Assert.Equal(0.5, restored.Fertility.Value);
        Assert.Equal(88, restored.SapLevel);
        Assert.Single(restored.Enemies);
    }

    // ---------- Cycle 2: EconomyConfig loader (data/fertility.json) ----------

    [Fact]
    public void EconomyConfig_LoadsGoldenData()
    {
        // AC-2/AC-10: rate 0.125 Sap/s (≡ 1 Sap per 8 s, GDD §7), Appendix B
        // starting state 120 Sap / 0.2 Fertility — all from data, no hardcode.
        EconomyConfig config = EconomyConfig.Load(Path.Combine(GoldenDataDir, "fertility.json"));
        Assert.Equal(0.125, config.SapTricklePerSecond);
        Assert.Equal(120, config.StartingSap);
        Assert.Equal(0.2, config.StartingFertility);

        // M2-003 Cycle 4 (AC 4): rot bloom threshold — required key, 0.6.
        Assert.Equal(0.6, config.RotBloomThreshold);

        // M2-002 C8: the feeding block is required and exposed (GDD §8).
        Assert.Equal(10, config.Feeding.CompostPerGrowthStage);
        Assert.Equal(40, config.Feeding.OverfeedTriggerCompostPerTendingPhase);
    }

    [Fact]
    public void EconomyConfig_MissingKeys_FailFast()
    {
        // AC-2/AC-10: missing keys fail with the M0-001 loader contract
        // "{path}: [{rule_id}] {field} — {detail}".
        string root = MakeTempDataRoot();
        try
        {
            // Without starting_sap.
            string noSap = Path.Combine(root, "no-starting-sap.json");
            File.WriteAllText(noSap, """{"fertility_bands": [], "starting_fertility": 0.2, "sap_trickle_seconds": 0.125}""");
            MapLoadException e1 = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(noSap));
            Assert.Equal("starting_sap_missing", e1.RuleId);
            Assert.Equal("starting_sap", e1.Field);
            Assert.Contains("[starting_sap_missing]", e1.Message);

            // Without starting_fertility.
            string noFert = Path.Combine(root, "no-starting-fertility.json");
            File.WriteAllText(noFert, """{"fertility_bands": [], "starting_sap": 120, "sap_trickle_seconds": 0.125}""");
            MapLoadException e2 = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(noFert));
            Assert.Equal("starting_fertility_missing", e2.RuleId);
            Assert.Equal("starting_fertility", e2.Field);

            // Without sap_trickle_seconds.
            string noTrickle = Path.Combine(root, "no-trickle.json");
            File.WriteAllText(noTrickle, """{"fertility_bands": [], "starting_sap": 120, "starting_fertility": 0.2}""");
            MapLoadException e3 = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(noTrickle));
            Assert.Equal("sap_trickle_seconds_missing", e3.RuleId);
            Assert.Equal("sap_trickle_seconds", e3.Field);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void EconomyConfig_TrickleRateAboveOne_FailsLoudly()
    {
        // Risk #1 sanity guard: `sap_trickle_seconds: 8` re-authored as
        // "seconds per Sap" would silently yield 8 Sap/s — fail loudly instead.
        string root = MakeTempDataRoot();
        try
        {
            string path = Path.Combine(root, "rate-8.json");
            File.WriteAllText(path, """{"fertility_bands": [], "starting_sap": 120, "starting_fertility": 0.2, "sap_trickle_seconds": 8}""");
            MapLoadException e = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(path));
            Assert.Equal("trickle_rate_out_of_range", e.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- M2-001 Cycle 1: corpse_pile / maw / fertility_bands config (AC 6) ----------

    [Fact]
    public void EconomyConfig_LoadsGoldenData_CorpsePileMawBands()
    {
        // AC 6 (evaluator note 7): every corpse_pile key loads — including
        // survives_season_turn_becomes_rot, which must not be dropped even
        // though no season turns exist yet (WaveDirector lands M3-002).
        EconomyConfig config = EconomyConfig.Load(Path.Combine(GoldenDataDir, "fertility.json"));

        CorpsePileConfig cp = config.CorpsePile;
        Assert.Equal(45, cp.DecaySeconds);
        Assert.Equal(90, cp.RotThresholdSeconds);
        Assert.Equal(8, cp.DecayBanksCompost);
        Assert.Equal(0.04, cp.DecayFertilityGain);
        Assert.Equal(12, cp.SickleBanksCompost);
        Assert.True(cp.SickleFertilityProratedByAge);
        Assert.Equal(0.04, cp.SickleFertilityCap);
        Assert.True(cp.SurvivesSeasonTurnBecomesRot);

        MawConfig maw = config.Maw;
        Assert.Equal(1, maw.EatRadiusTiles);
        Assert.Equal(1.5, maw.EatDecayRateMultiplier);
        Assert.Equal(0.0, maw.EatFertilityGain);

        Assert.Equal(5, config.FertilityBands.Count);
        (double Min, double Max, double Mult)[] expected =
        [
            (0.0, 0.2, 1.0), (0.2, 0.4, 1.25), (0.4, 0.6, 1.5),
            (0.6, 0.8, 2.0), (0.8, 1.0, 2.0),
        ];
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Min, config.FertilityBands[i].Min);
            Assert.Equal(expected[i].Max, config.FertilityBands[i].Max);
            Assert.Equal(expected[i].Mult, config.FertilityBands[i].GrowthMultiplier);
        }

        // M1-001 pins stay asserted (rate 0.125, 120, 0.2).
        Assert.Equal(0.125, config.SapTricklePerSecond);
        Assert.Equal(120, config.StartingSap);
        Assert.Equal(0.2, config.StartingFertility);
    }

    [Fact]
    public void EconomyConfig_MissingCorpsePileKey_FailFast()
    {
        // AC 6 / Risk #10: a missing corpse_pile sub-key fails with the M0-001
        // loader contract "{path}: [{rule_id}] {field} — {detail}".
        string root = MakeTempDataRoot();
        try
        {
            string path = Path.Combine(root, "no-decay-seconds.json");
            File.WriteAllText(path, """{"fertility_bands": [{"min": 0.0, "max": 0.2, "growth_multiplier": 1.0}], "corpse_pile": {"rot_threshold_seconds": 90, "decay_banks_compost": 8, "decay_fertility_gain": 0.04, "sickle_banks_compost": 12, "sickle_fertility_prorated_by_age": true, "sickle_fertility_cap": 0.04, "survives_season_turn_becomes_rot": true}, "maw": {"eat_radius_tiles": 1, "eat_decay_rate_multiplier": 1.5, "eat_fertility_gain": 0.0}, "sap_trickle_seconds": 0.125, "starting_sap": 120, "starting_fertility": 0.2, "rot_bloom_threshold": 0.6}""");
            MapLoadException e = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(path));
            Assert.Equal("corpse_pile_key_missing", e.RuleId);
            Assert.Contains("[corpse_pile_key_missing]", e.Message);
            Assert.Contains("decay_seconds", e.Message);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void EconomyConfig_MissingMawOrBands_FailFast()
    {
        // AC 6 / Risk #10: missing maw object → maw_missing; missing
        // fertility_bands array → fertility_bands_missing; a band entry
        // missing growth_multiplier → fertility_bands_invalid.
        string root = MakeTempDataRoot();
        try
        {
            const string CorpsePileFull = """{"decay_seconds": 45, "rot_threshold_seconds": 90, "decay_banks_compost": 8, "decay_fertility_gain": 0.04, "sickle_banks_compost": 12, "sickle_fertility_prorated_by_age": true, "sickle_fertility_cap": 0.04, "survives_season_turn_becomes_rot": true}""";
            const string MawFull = """{"eat_radius_tiles": 1, "eat_decay_rate_multiplier": 1.5, "eat_fertility_gain": 0.0}""";

            // Without the maw object.
            string noMaw = Path.Combine(root, "no-maw.json");
            File.WriteAllText(noMaw, $$"""{"fertility_bands": [{"min": 0.0, "max": 0.2, "growth_multiplier": 1.0}], "corpse_pile": {{CorpsePileFull}}, "sap_trickle_seconds": 0.125, "starting_sap": 120, "starting_fertility": 0.2, "rot_bloom_threshold": 0.6}""");
            MapLoadException e1 = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(noMaw));
            Assert.Equal("maw_missing", e1.RuleId);

            // Without the fertility_bands array.
            string noBands = Path.Combine(root, "no-bands.json");
            File.WriteAllText(noBands, $$"""{"corpse_pile": {{CorpsePileFull}}, "maw": {{MawFull}}, "sap_trickle_seconds": 0.125, "starting_sap": 120, "starting_fertility": 0.2, "rot_bloom_threshold": 0.6}""");
            MapLoadException e2 = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(noBands));
            Assert.Equal("fertility_bands_missing", e2.RuleId);

            // Band entry missing growth_multiplier.
            string badBand = Path.Combine(root, "bad-band.json");
            File.WriteAllText(badBand, $$"""{"fertility_bands": [{"min": 0.0, "max": 0.2}], "corpse_pile": {{CorpsePileFull}}, "maw": {{MawFull}}, "sap_trickle_seconds": 0.125, "starting_sap": 120, "starting_fertility": 0.2, "rot_bloom_threshold": 0.6}""");
            MapLoadException e3 = Assert.Throws<MapLoadException>(() => EconomyConfig.Load(badBand));
            Assert.Equal("fertility_bands_invalid", e3.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- M2-001 Cycle 2: fertility band lookup (AC 5) ----------

    [Fact]
    public void FertilityMeter_GrowthMultiplier_BandBoundaries()
    {
        // AC 5: first-match-wins [min, max), last band inclusive of 1.0.
        // Exact boundary pins from the golden fertility_bands table.
        EconomyConfig config = EconomyConfig.Load(Path.Combine(GoldenDataDir, "fertility.json"));
        IReadOnlyList<FertilityBand> bands = config.FertilityBands;

        (double Value, double Expected)[] pins =
        [
            (0.19, 1.0),   // just under the 0.2 boundary → band 1
            (0.2, 1.25),   // at the boundary → band 2 (first-match [min, max))
            (0.39, 1.25),
            (0.4, 1.5),
            (0.59, 1.5),
            (0.6, 2.0),
            (0.61, 2.0),
            (0.8, 2.0),    // enters the last band at its min
            (1.0, 2.0),    // last band inclusive of 1.0
        ];
        foreach ((double value, double expected) in pins)
        {
            var meter = new FertilityMeter { Value = value };
            Assert.Equal(expected, meter.GrowthMultiplier(bands));
        }

        // Clamped mid-band sanity.
        var mid = new FertilityMeter { Value = 0.5 };
        Assert.Equal(1.5, mid.GrowthMultiplier(bands));
    }

    // ---------- Cycle 3: Run wiring — Appendix B starting state + wave rewards ----------

    [Fact]
    public void Run_StartingState_AppendixB()
    {
        // AC-10: run construction initializes Sap 120 / Compost 0 / Fertility 0.2
        // (GDD Appendix B line 413, data-driven); SapLevel 100 is map-sourced
        // and untouched by wallet init (AC-7).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
        Assert.Equal(0, run.Sim.State.Compost.Amount);
        Assert.Equal(0.2, run.Sim.State.Fertility.Value);
        Assert.Equal(100, run.Sim.State.SapLevel);
    }

    [Fact]
    public void Run_MissingFertilityJson_FailsFast()
    {
        // Decision 5/6: fertility.json loads last with raw
        // FileNotFoundException (mirrors the enemies/waves per-file behavior
        // pinned in RunDataRootTests).
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-economy-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "enemies.json"),
            Path.Combine(root, "enemies.json"));
        File.Copy(Path.Combine(GoldenDataDir, "waves", "heartwood.json"),
            Path.Combine(root, "waves", "heartwood.json"));
        // No fertility.json.
        try
        {
            Assert.Throws<FileNotFoundException>(
                () => new Bloomfall.Sim.Run(seed: 1234, dataRoot: root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Run_MissingStartingKeys_FailFast()
    {
        // AC-10: Appendix B state can never regress silently — fertility.json
        // without starting_sap fails the loader contract through Run.
        string root = MakeTempDataRoot("""{"fertility_bands": [], "starting_fertility": 0.2, "sap_trickle_seconds": 0.125}""");
        try
        {
            MapLoadException e = Assert.Throws<MapLoadException>(
                () => new Bloomfall.Sim.Run(seed: 1234, dataRoot: root));
            Assert.Equal("starting_sap_missing", e.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GrantWaveReward_Wave1_Adds30_FromData()
    {
        // AC-5/AC-7: wave 1 reward (+30) comes from data/waves/heartwood.json
        // sap_reward; Sap Level is untouched by the grant.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.GrantWaveReward(1);
        Assert.Equal(150, run.Sim.State.Sap.Amount); // 120 + 30
        Assert.Equal(100, run.Sim.State.SapLevel);
    }

    [Fact]
    public void GrantWaveReward_UnknownWave_NoGrant()
    {
        // AC-5: unknown wave → no grant (full 12-wave director lands in M3-002).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.GrantWaveReward(12);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
        run.Sim.GrantWaveReward(0);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
    }

    [Fact]
    public void Run_TrickleRate_ReadsFromData()
    {
        // AC-2: the rate traces to data — a mutated temp data root changes the
        // wired value (no hardcoded 0.125 in sim rule code). M2-001 Cycle 1:
        // the fixture carries the now-required corpse_pile/maw/bands keys;
        // M2-002 C8: the fixture also carries the now-required feeding block.
        // M2-003 Cycle 4: the fixture also carries the now-required
        // rot_bloom_threshold. The asserted 0.25 rate pin is unchanged.
        string root = MakeTempDataRoot("""{"fertility_bands": [{"min": 0.0, "max": 0.2, "growth_multiplier": 1.0}], "corpse_pile": {"decay_seconds": 45, "rot_threshold_seconds": 90, "decay_banks_compost": 8, "decay_fertility_gain": 0.04, "sickle_banks_compost": 12, "sickle_fertility_prorated_by_age": true, "sickle_fertility_cap": 0.04, "survives_season_turn_becomes_rot": true}, "maw": {"eat_radius_tiles": 1, "eat_decay_rate_multiplier": 1.5, "eat_fertility_gain": 0.0}, "feeding": {"compost_per_growth_stage": 10, "overfeed_trigger_compost_per_tending_phase": 40}, "starting_sap": 120, "starting_fertility": 0.2, "rot_bloom_threshold": 0.6, "sap_trickle_seconds": 0.25}""");
        try
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: root);
            Assert.Equal(0.25, run.Sim.SapTricklePerSecond);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- Cycle 4: combat-gated sap trickle in Sim.Step ----------

    [Fact]
    public void Trickle_EmitsExactlyOneSapEvery480Ticks()
    {
        // Decision 4 float pin: 0.125 × (1/60) accumulated 480 times ≈
        // 1.00000005 ≥ 1.0 → exactly 1 Sap on the 480th Combat tick.
        // M1-005 re-tune: wave 1 now completes (parks) at tick 1296, so no
        // wave reward lands before wall tick 481 — Combat ticks are 1–481
        // (no park inside the window), and the single trickle emit at tick
        // 480 is the only wallet movement past the 120 start.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();
        AdvanceTicksAutoReady(run, 481);
        Assert.Equal(121, run.Sim.State.Sap.Amount); // 120 + 0 rewards (wave-1 park at 1296) + 1 trickle
        Assert.Equal(1, run.Sim.State.Wave);         // wave 1 still in progress at 481
    }

    [Fact]
    public void Trickle_3600Ticks_Yields7Sap()
    {
        // AC-4 lower bound: 60 s × 0.125 Sap/s = 7.5 → 7 Sap (floor).
        // AC-7: SapLevel is untouched by trickle. M1-005: waves 1–4 complete
        // leak-only (1296/1812/2402/3142) → rewards +30+35+40+45 = +150;
        // waves 1–4 drain 93 → SapLevel 7, healed to 100 at the wave-5 arm
        // (3142). At the 3600 cap wave 5 is armed (anchor 3142) and has
        // leaked 32 (10 ash_moths × 3 + 1 cinderling escort × 2) → SapLevel
        // 68. Four park ticks are Tending for trickle → 3596 Combat ticks →
        // 7 Sap (floor).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();
        AdvanceTicksAutoReady(run, 3600);
        Assert.Equal(277, run.Sim.State.Sap.Amount); // 120 + 150 wave rewards + 7 trickle
        Assert.Equal(68, run.Sim.State.SapLevel);    // 100 healed − 32 wave-5 leaks
        Assert.Equal(5, run.Sim.State.Wave);
    }

    [Fact]
    public void Trickle_5400Ticks_Yields11Sap()
    {
        // AC-4 upper bound: 90 s × 0.125 Sap/s = 11.25 → 11 Sap (floor).
        // M1-005: waves 1–7 complete leak-only (…/4194/4994) → rewards
        // +30+35+40+45+50+55+60 = +315; wave 8 arms at 4994 (healed to 100,
        // leaked 20 by the cap: 4 spore_thiefs × 2 + 6 cinderlings × 2).
        // Seven park ticks are Tending for trickle → 5393 Combat ticks →
        // 11 Sap (floor).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();
        AdvanceTicksAutoReady(run, 5400);
        Assert.Equal(446, run.Sim.State.Sap.Amount); // 120 + 315 + 11
        Assert.Equal(80, run.Sim.State.SapLevel);    // 100 healed − 20 wave-8 leaks
    }

    [Fact]
    public void Trickle_ScoutingAndTending_ZeroAccrual()
    {
        // M3-001 AC-3: Scouting and Tending freeze the sim entirely — Advance
        // early-returns without consuming the clock (zero tick, zero wave
        // rewards, zero trickle). Only Combat runs the director and accrues.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);

        // Scouting (default): 3600 Advance calls, all frozen — clock never moves.
        AdvanceTicks(run, 3600);
        Assert.Equal(0, run.Sim.Tick);
        Assert.Equal(120, run.Sim.State.Sap.Amount); // no trickle, no wave rewards

        // Combat: M1-005 scripted waves run leak-only with SapLevel healing at
        // wave-≥5 arms — waves 1–4 complete by 3142 (+150 rewards), wave 5 is
        // in progress at the cap. Trickle accrues over 3596 Combat ticks
        // (four park ticks are Tending) → +7 Sap.
        run.Sim.BeginWave();
        AdvanceTicksAutoReady(run, 3600);
        Assert.Equal(120 + 150 + 7, run.Sim.State.Sap.Amount); // 277
        Assert.Equal(68, run.Sim.State.SapLevel);

        // Tending freeze: a fresh run driven to the wave-1 park (tick 1296)
        // WITHOUT pressing Ready parks Tending; further Advance is frozen.
        var frozen = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        frozen.Sim.BeginWave();
        AdvanceTicks(frozen, 1296); // wave 1 completes → +30, parks Tending
        Assert.Equal(RunPhase.Tending, frozen.Sim.State.Phase);
        int sapAtPark = frozen.Sim.State.Sap.Amount; // 120 + 30 + 2 trickle = 152
        long tickAtPark = frozen.Sim.Tick;           // 1296
        AdvanceTicks(frozen, 600); // Tending: frozen
        Assert.Equal(tickAtPark, frozen.Sim.Tick);                 // clock frozen
        Assert.Equal(sapAtPark, frozen.Sim.State.Sap.Amount);      // no accrual
    }

    [Fact]
    public void Trickle_AccumulatorPreservedAcrossFreeze()
    {
        // ARCHITECTURE §3.1 + M3-001: during Tending the sim is frozen
        // (Advance early-returns, clock not consumed); the trickle accumulator
        // carries over on resume (Ready → Combat) — never reset by the freeze.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();

        // Run to the wave-1 park at tick 1296 without Ready: +30 reward; the
        // trickle accrued 1295 Combat ticks × 1/480 ≈ 2.698 → 2 whole Saps
        // emitted (ticks 480/960), accumulator sits at 335/480 ≈ 0.698.
        AdvanceTicks(run, 1296);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(152, run.Sim.State.Sap.Amount); // 120 + 30 wave-1 reward + 2 trickle

        // Tending freeze: 120 ticks, clock and Sap frozen, accumulator untouched.
        AdvanceTicks(run, 120);
        Assert.Equal(1296, run.Sim.Tick);            // frozen
        Assert.Equal(152, run.Sim.State.Sap.Amount); // no accrual

        // Ready resumes Combat; the accumulator carries over. The park tick
        // (1296) was Tending for trickle (step-5b park precedes the step-7
        // gate), so 1295 ticks accrued (remainder 335/480); 145 more Combat
        // ticks (1297–1441) bring the total to 480/480 = 1.0 ≥ 1.0.
        run.Sim.Ready(); // wave 2 arms, Combat resumes at tick 1296
        AdvanceTicks(run, 145); // ticks 1297–1441 → the next emit lands at 1441
        Assert.Equal(153, run.Sim.State.Sap.Amount); // accumulator carried over, not reset
    }

    [Fact]
    public void SapSpend_DoesNotTouchSapLevel()
    {
        // AC-7: wallets hold no Sap Level reference — spending Sap never
        // decrements the Heartwood Sap Level (leaks are the only mutator).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        int spent = run.Sim.State.Sap.Spend(50);
        Assert.Equal(50, spent);
        Assert.Equal(70, run.Sim.State.Sap.Amount);
        Assert.Equal(100, run.Sim.State.SapLevel);
    }

    // ---------- Cycle 5: determinism + full regression ----------

    [Fact]
    public void SameSeed_IdenticalEconomyState()
    {
        // AC-8: same seed + same tick sequence → identical economy state.
        // Trickle is pure arithmetic (+ × ÷) — no new RNG stream needed
        // (ARCHITECTURE §3.14).
        var a = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        var b = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        a.Sim.BeginWave(); // M3-001: arm Combat (wave 1 pre-armed by ctor)
        b.Sim.BeginWave();
        AdvanceTicksAutoReady(a, 3600);
        AdvanceTicksAutoReady(b, 3600);

        Assert.Equal(a.Sim.State.Sap.Amount, b.Sim.State.Sap.Amount);
        Assert.Equal(a.Sim.State.Compost.Amount, b.Sim.State.Compost.Amount);
        Assert.Equal(a.Sim.State.Fertility.Value, b.Sim.State.Fertility.Value);
        Assert.Equal(a.Sim.State.SapLevel, b.Sim.State.SapLevel);
        Assert.Equal(a.Sim.State.Wave, b.Sim.State.Wave);
        Assert.Equal(a.Sim.State.Phase, b.Sim.State.Phase);

        // Sanity: the pinned economy values actually hold (not just equality).
        // M1-005: waves 1–4 rewarded (+150), wave 5 in progress at the cap
        // (healed to 100 at arm, leaked 32 → SapLevel 68), 7 trickle Sap.
        Assert.Equal(277, a.Sim.State.Sap.Amount); // 120 + 150 wave rewards + 7 trickle
        Assert.Equal(68, a.Sim.State.SapLevel);    // 100 healed − 32 wave-5 leaks
    }
}