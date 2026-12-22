using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M1-002-plant-organisms-root-nodes: frame/organ catalogs (data-driven,
/// fail-fast schema validation), the Organism shape + RunState.Organisms
/// serializability, and the Sim.PlantOrganism command seam with
/// phase / frame / organ / root-node / occupancy / socket / sap-cost
/// validation. All tests drive the pure sim (net8.0, no Godot).
/// </summary>
public class PlantingTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Fresh run in Combat (M1-001 knowledge #2: no phase transitions
    /// exist until M3-001, so tests set the phase directly).</summary>
    private static Bloomfall.Sim.Run MakeCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        return run;
    }

    /// <summary>Temp data root seeded with the golden files a Run needs, minus
    /// whatever the test removes.</summary>
    private static string MakeTempDataRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-planting-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "enemies.json"),
            Path.Combine(root, "enemies.json"));
        File.Copy(Path.Combine(GoldenDataDir, "waves", "heartwood.json"),
            Path.Combine(root, "waves", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "fertility.json"),
            Path.Combine(root, "fertility.json"));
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

    // ---------- Cycle 1: frame/organ catalogs + additive data (AC 1, AC 2 loader half) ----------

    [Fact]
    public void FramesJson_LoadsGoldenData()
    {
        // AC 1: golden frames.json loads with per-frame sockets + sap_cost.
        // Bulb 2 sockets / 40 Sap (GDD Appendix A line 304); Stalk 3, Maw 2,
        // Bloom 3, Spire 4 (GDD §6 table — validated, not re-invented).
        FrameCatalog catalog = FrameCatalog.Load(Path.Combine(GoldenDataDir, "frames.json"));

        FrameDef bulb = catalog.Find("bulb")!;
        Assert.Equal("bulb", bulb.Id);
        Assert.Equal(2, bulb.Sockets);
        Assert.Equal(40, bulb.SapCost);

        Assert.Equal(3, catalog.Find("stalk")!.Sockets);
        Assert.Equal(2, catalog.Find("maw")!.Sockets);
        Assert.Equal(3, catalog.Find("bloom")!.Sockets);
        Assert.Equal(4, catalog.Find("spire")!.Sockets);

        // All five frames present; unknown id → null.
        Assert.Null(catalog.Find("nope"));
    }

    [Fact]
    public void OrgansJson_LoadsGoldenData()
    {
        // AC 1: golden organs.json loads; Thorn carries the GDD Appendix A
        // baseline 12 DMG / 1.0 RATE. All 9 base organ ids load.
        OrganCatalog catalog = OrganCatalog.Load(Path.Combine(GoldenDataDir, "organs.json"));

        OrganDef thorn = catalog.Find("thorn")!;
        Assert.Equal("thorn", thorn.Id);
        Assert.Equal("physical_projectile", thorn.Kind);
        Assert.Equal(12, thorn.Dmg);
        Assert.Equal(1.0, thorn.Rate);

        string[] ids = { "thorn", "lash", "spit", "hum", "leech", "lure", "beacon", "rootlock", "eye" };
        foreach (string id in ids)
            Assert.NotNull(catalog.Find(id));
        Assert.Null(catalog.Find("nope"));
    }

    [Fact]
    public void FrameCatalog_MissingFile_FailsFast()
    {
        // AC 1 / evaluator note: missing file → raw FileNotFoundException,
        // consistent with the enemies/waves/fertility per-file behavior.
        string root = MakeTempDataRoot();
        try
        {
            string path = Path.Combine(root, "frames-missing.json");
            Assert.Throws<FileNotFoundException>(() => FrameCatalog.Load(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void FrameCatalog_MissingKeys_FailFast()
    {
        // AC 1: malformed content fails fast with the M0-001 loader contract
        // "{path}: [{rule_id}] {field} — {detail}".
        string root = MakeTempDataRoot();
        try
        {
            // Missing top-level `frames` key.
            string noFrames = Path.Combine(root, "no-frames.json");
            File.WriteAllText(noFrames, """{"$comment": "x"}""");
            MapLoadException e1 = Assert.Throws<MapLoadException>(() => FrameCatalog.Load(noFrames));
            Assert.Equal("frames_key_missing", e1.RuleId);

            // Frame missing `sockets`.
            string noSockets = Path.Combine(root, "no-sockets.json");
            File.WriteAllText(noSockets, """{"frames": [{"id": "bulb", "sap_cost": 40}]}""");
            MapLoadException e2 = Assert.Throws<MapLoadException>(() => FrameCatalog.Load(noSockets));
            Assert.Equal("frame_sockets_missing", e2.RuleId);

            // Frame missing `sap_cost`.
            string noCost = Path.Combine(root, "no-cost.json");
            File.WriteAllText(noCost, """{"frames": [{"id": "bulb", "sockets": 2}]}""");
            MapLoadException e3 = Assert.Throws<MapLoadException>(() => FrameCatalog.Load(noCost));
            Assert.Equal("frame_sap_cost_missing", e3.RuleId);

            // Frame missing `id`.
            string noId = Path.Combine(root, "no-id.json");
            File.WriteAllText(noId, """{"frames": [{"sockets": 2, "sap_cost": 40}]}""");
            MapLoadException e4 = Assert.Throws<MapLoadException>(() => FrameCatalog.Load(noId));
            Assert.Equal("frame_id_missing", e4.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void OrganCatalog_MissingKeys_FailFast()
    {
        // AC 1: same fail-fast contract for organs.json.
        string root = MakeTempDataRoot();
        try
        {
            // Missing top-level `organs` key.
            string noOrgans = Path.Combine(root, "no-organs.json");
            File.WriteAllText(noOrgans, """{"$comment": "x"}""");
            MapLoadException e1 = Assert.Throws<MapLoadException>(() => OrganCatalog.Load(noOrgans));
            Assert.Equal("organs_key_missing", e1.RuleId);

            // Organ missing `id`.
            string noId = Path.Combine(root, "organ-no-id.json");
            File.WriteAllText(noId, """{"organs": [{"kind": "physical_projectile"}]}""");
            MapLoadException e2 = Assert.Throws<MapLoadException>(() => OrganCatalog.Load(noId));
            Assert.Equal("organ_id_missing", e2.RuleId);

            // Organ missing `kind`.
            string noKind = Path.Combine(root, "organ-no-kind.json");
            File.WriteAllText(noKind, """{"organs": [{"id": "thorn"}]}""");
            MapLoadException e3 = Assert.Throws<MapLoadException>(() => OrganCatalog.Load(noKind));
            Assert.Equal("organ_kind_missing", e3.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void FrameCatalog_DuplicateIds_FailFast()
    {
        // AC 1: duplicate frame ids fail fast (no silent last-wins).
        string root = MakeTempDataRoot();
        try
        {
            string path = Path.Combine(root, "dup-frames.json");
            File.WriteAllText(path, """{"frames": [{"id": "bulb", "sockets": 2, "sap_cost": 40}, {"id": "bulb", "sockets": 3, "sap_cost": 50}]}""");
            MapLoadException e = Assert.Throws<MapLoadException>(() => FrameCatalog.Load(path));
            Assert.Equal("frame_id_duplicate", e.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- Cycle 2: Organism shape + RunState.Organisms (AC 8 shape half) ----------

    [Fact]
    public void RunState_Organisms_SerializeRoundTrip()
    {
        // AC 8: organisms live on RunState and survive System.Text.Json
        // round-trip (mercy checkpoint/replay contract, ARCHITECTURE §1/§5).
        // Shape pin (plan Risk 7): List<Organism> + Vec2i Tile property,
        // { get; set; } properties throughout — no Dictionary<Vec2i, …> keys.
        var state = new RunState
        {
            Phase = RunPhase.Combat,
            Sap = new Bloomfall.Sim.Economy.SapWallet { Amount = 80 },
        };
        state.Organisms.Add(new Organism
        {
            FrameId = "bulb",
            OrganSlots = new[] { "thorn" },
            Tile = new Vec2i(12, 7),
            GrowthStage = 0,
            FedCompost = 0,
            IsFeral = false,
        });

        string json = JsonSerializer.Serialize(state);
        var restored = JsonSerializer.Deserialize<RunState>(json);
        Assert.NotNull(restored);
        Assert.Single(restored.Organisms);

        Organism o = restored.Organisms[0];
        Assert.Equal("bulb", o.FrameId);
        Assert.Equal(new[] { "thorn" }, o.OrganSlots);
        Assert.Equal(new Vec2i(12, 7), o.Tile);
        Assert.Equal(0, o.GrowthStage);
        Assert.Equal(0, o.FedCompost);
        Assert.False(o.IsFeral);
    }

    // ---------- Cycle 3: GameCommand seam + phase gate + Run wiring (AC 3, AC 4, AC 2 runtime half) ----------

    [Fact]
    public void Plant_Combat_Accepted()
    {
        // AC 4: planting is legal in Combat.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok);
        Assert.Equal(PlantRejection.None, outcome.Rejected);
        Assert.Single(run.Sim.State.Organisms);
        Assert.Equal(80, run.Sim.State.Sap.Amount); // 120 − 40 (Bulb)
    }

    [Fact]
    public void Plant_Tending_Accepted()
    {
        // AC 4: planting is legal in Tending (strict Combat gate is the
        // trickle's rule, not planting's — decision 2).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Tending;
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok);
        Assert.Single(run.Sim.State.Organisms);
    }

    [Fact]
    public void Plant_Scouting_Rejected()
    {
        // AC 4: Scouting rejects. Plan Risk 4: pin the fresh-run default
        // explicitly so M1-004 doesn't rediscover it (M1-001 knowledge #2 —
        // no phase transitions exist until M3-001, tests set RunPhase directly).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.PhaseIllegal, outcome.Rejected);
        Assert.Empty(run.Sim.State.Organisms);
        Assert.Equal(120, run.Sim.State.Sap.Amount); // no spend on rejection
    }

    [Fact]
    public void Plant_VictoryAndDefeat_Rejected()
    {
        // AC 4: only Combat/Tending are legal phases.
        foreach (RunPhase phase in new[] { RunPhase.Victory, RunPhase.Defeat })
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            run.Sim.State.Phase = phase;
            PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
                new Vec2i(12, 7), "bulb", new[] { "thorn" }));
            Assert.False(outcome.Ok);
            Assert.Equal(PlantRejection.PhaseIllegal, outcome.Rejected);
            Assert.Empty(run.Sim.State.Organisms);
        }
    }

    [Fact]
    public void Plant_UnknownFrameId_Rejected()
    {
        // AC 2 runtime half: unknown frame id → UnknownFrame; detail names the id.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "nope", new[] { "thorn" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.UnknownFrame, outcome.Rejected);
        Assert.Contains("nope", outcome.Detail);
        Assert.Empty(run.Sim.State.Organisms);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
    }

    [Fact]
    public void Plant_UnknownOrganId_Rejected()
    {
        // AC 2 runtime half: unknown organ id → UnknownOrgan; detail names the id.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "nope" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.UnknownOrgan, outcome.Rejected);
        Assert.Contains("nope", outcome.Detail);
        Assert.Empty(run.Sim.State.Organisms);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
    }

    [Fact]
    public void PlantOrganism_AppliesImmediately_InOrder()
    {
        // AC 3: commands apply immediately to State (ARCHITECTURE §3.1) —
        // no queue, no deferred tick. Two commands in sequence: both
        // organisms + wallet deltas present right after each apply.
        var run = MakeCombatRun();

        PlantOutcome first = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(first.Ok);
        Assert.Single(run.Sim.State.Organisms);
        Assert.Equal(80, run.Sim.State.Sap.Amount); // 120 − 40, applied immediately

        PlantOutcome second = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(13, 7), "bulb", new[] { "thorn", "lash" }));
        Assert.True(second.Ok);
        Assert.Equal(2, run.Sim.State.Organisms.Count);
        Assert.Equal(40, run.Sim.State.Sap.Amount); // 80 − 40, applied immediately
    }

    [Fact]
    public void Run_MissingFramesJson_FailsFast()
    {
        // AC 2: temp data root with maps + enemies + waves + fertility but no
        // frames.json → raw FileNotFoundException from the catalog loader
        // (per-file contract consistent with RunDataRootTests).
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-planting-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "enemies.json"),
            Path.Combine(root, "enemies.json"));
        File.Copy(Path.Combine(GoldenDataDir, "waves", "heartwood.json"),
            Path.Combine(root, "waves", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "fertility.json"),
            Path.Combine(root, "fertility.json"));
        // No frames.json, no organs.json.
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

    // ---------- Cycle 4: occupancy + non-node rejection (AC 5) ----------

    [Fact]
    public void Plant_OnRootNode_Succeeds()
    {
        // AC 5: golden Root Node [12,7] accepts a Bulb; the organism carries
        // the tile.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(outcome.Ok);
        Assert.Equal(new Vec2i(12, 7), run.Sim.State.Organisms[0].Tile);
    }

    [Fact]
    public void Plant_SecondOnSameNode_Rejected()
    {
        // AC 5: one organism per Root Node (list-scan occupancy, plan Risk 8).
        var run = MakeCombatRun();
        PlantOutcome first = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(first.Ok);

        PlantOutcome second = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.False(second.Ok);
        Assert.Equal(PlantRejection.Occupied, second.Rejected);
        Assert.Single(run.Sim.State.Organisms);          // count stays 1
        Assert.Equal(80, run.Sim.State.Sap.Amount);      // wallet unchanged
    }

    [Fact]
    public void Plant_OnNonRootNodeTile_Rejected()
    {
        // AC 5: lane tile [12,5] and Heartwood tile [12,8] are not Root Nodes.
        var run = MakeCombatRun();

        PlantOutcome lane = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 5), "bulb", new[] { "thorn" }));
        Assert.False(lane.Ok);
        Assert.Equal(PlantRejection.NotRootNode, lane.Rejected);

        PlantOutcome heartwood = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 8), "bulb", new[] { "thorn" }));
        Assert.False(heartwood.Ok);
        Assert.Equal(PlantRejection.NotRootNode, heartwood.Rejected);

        Assert.Empty(run.Sim.State.Organisms);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
    }

    [Fact]
    public void Occupancy_QueryablesFromRunState()
    {
        // AC 5: occupancy is queryable from RunState — plant on two distinct
        // golden nodes and read both tiles back off the list.
        var run = MakeCombatRun();
        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" })).Ok);
        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(13, 7), "stalk", new[] { "thorn", "lash", "spit" })).Ok);

        Assert.Equal(2, run.Sim.State.Organisms.Count);
        Assert.Contains(run.Sim.State.Organisms, o => o.Tile == new Vec2i(12, 7));
        Assert.Contains(run.Sim.State.Organisms, o => o.Tile == new Vec2i(13, 7));
        Assert.Contains(run.Sim.State.Organisms, o => o.FrameId == "stalk");
    }

    // ---------- Cycle 5: sap cost + sockets (AC 6, AC 7) ----------

    [Fact]
    public void Plant_DeductsFrameSapCost_FromWallet()
    {
        // AC 6: Bulb 40 → wallet 120 → 80; the cost comes from the catalog,
        // not a hardcoded 40 — a Stalk (sap_cost 60) deducts 60.
        var run = MakeCombatRun();
        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" })).Ok);
        Assert.Equal(80, run.Sim.State.Sap.Amount);

        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(13, 7), "stalk", new[] { "thorn" })).Ok);
        Assert.Equal(20, run.Sim.State.Sap.Amount); // 80 − 60 (Stalk cost from data)
    }

    [Fact]
    public void Plant_InsufficientSap_Rejected_NoPartialSpend()
    {
        // AC 6: wallet 10 < Bulb 40 → InsufficientSap, wallet still 10 (the
        // pre-spend sufficiency check — SapWallet.Spend clamps, so an
        // unchecked spend would partially drain), no organism planted.
        var run = MakeCombatRun();
        run.Sim.State.Sap.Amount = 10;

        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.InsufficientSap, outcome.Rejected);
        Assert.Equal(10, run.Sim.State.Sap.Amount);
        Assert.Empty(run.Sim.State.Organisms);
    }

    [Fact]
    public void Plant_WalletNeverTouchesSapLevel()
    {
        // AC 6 / M1-001 AC-7 contract (knowledge #4): spending wallet Sap
        // never decrements the Heartwood Sap Level — leaks are the only mutator.
        var run = MakeCombatRun();
        Assert.Equal(100, run.Sim.State.SapLevel);
        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" })).Ok);
        Assert.Equal(100, run.Sim.State.SapLevel);
    }

    [Fact]
    public void Plant_Bulb_TwoOrgans_Accepted()
    {
        // AC 7: Bulb sockets = 2 (data-driven) → two organs accepted.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn", "lash" }));
        Assert.True(outcome.Ok);
        Assert.Equal(new[] { "thorn", "lash" }, run.Sim.State.Organisms[0].OrganSlots);
    }

    [Fact]
    public void Plant_Bulb_ThreeOrgans_Rejected()
    {
        // AC 7: Bulb sockets = 2 → three organs → TooManyOrgans, no spend.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn", "lash", "spit" }));
        Assert.False(outcome.Ok);
        Assert.Equal(PlantRejection.TooManyOrgans, outcome.Rejected);
        Assert.Empty(run.Sim.State.Organisms);
        Assert.Equal(120, run.Sim.State.Sap.Amount);
    }

    [Fact]
    public void Plant_Stalk_ThreeOrgans_Accepted()
    {
        // AC 7: socket count is per-frame data — Stalk sockets = 3, so three
        // organs are accepted (not a Bulb constant).
        var run = MakeCombatRun();
        run.Sim.State.Sap.Amount = 200; // Stalk costs 60; headroom for clarity
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "stalk", new[] { "thorn", "lash", "spit" }));
        Assert.True(outcome.Ok);
        Assert.Equal(new[] { "thorn", "lash", "spit" }, run.Sim.State.Organisms[0].OrganSlots);
    }

    [Fact]
    public void Plant_ZeroOrgans_Accepted()
    {
        // Plan Risk 6 defaults (evaluator-accepted): 0 organs is legal — the
        // socket cap is the only count rule.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", System.Array.Empty<string>()));
        Assert.True(outcome.Ok);
        Assert.Empty(run.Sim.State.Organisms[0].OrganSlots);
        Assert.Equal(80, run.Sim.State.Sap.Amount);
    }

    [Fact]
    public void Plant_DuplicateOrgans_Accepted()
    {
        // Plan Risk 6 defaults (evaluator-accepted): duplicate organ ids are
        // legal — revisit only if a later story needs a ≥1-distinct rule.
        var run = MakeCombatRun();
        PlantOutcome outcome = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn", "thorn" }));
        Assert.True(outcome.Ok);
        Assert.Equal(new[] { "thorn", "thorn" }, run.Sim.State.Organisms[0].OrganSlots);
    }

    // ---------- Cycle 6: baseline, organism state pins, determinism (AC 8, AC 9, AC 10) ----------

    [Fact]
    public void PlantedOrganism_CarriesState()
    {
        // AC 8: the planted organism carries frame/slots/tile and the static
        // Sprout defaults (GrowthStage 0, FedCompost 0, IsFeral false —
        // growth is M2-002).
        var run = MakeCombatRun();
        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" })).Ok);

        Organism o = run.Sim.State.Organisms[0];
        Assert.Equal("bulb", o.FrameId);
        Assert.Equal(new[] { "thorn" }, o.OrganSlots);
        Assert.Equal(new Vec2i(12, 7), o.Tile);
        Assert.Equal(0, o.GrowthStage);
        Assert.Equal(0, o.FedCompost);
        Assert.False(o.IsFeral);
    }

    [Fact]
    public void BulbThorn_Baseline_DataLevel()
    {
        // AC 9 (GDD Appendix A line 304 baseline): a bare Bulb with one Thorn
        // = 40 Sap for 2 sockets; Thorn 12 DMG at 1.0 RATE. Data-level only —
        // DamagePipeline application is M1-003.
        FrameCatalog frames = FrameCatalog.Load(Path.Combine(GoldenDataDir, "frames.json"));
        OrganCatalog organs = OrganCatalog.Load(Path.Combine(GoldenDataDir, "organs.json"));

        FrameDef bulb = frames.Find("bulb")!;
        Assert.Equal(40, bulb.SapCost);
        Assert.Equal(2, bulb.Sockets);

        OrganDef thorn = organs.Find("thorn")!;
        Assert.Equal(12, thorn.Dmg);
        Assert.Equal(1.0, thorn.Rate);

        var run = MakeCombatRun();
        Assert.True(run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" })).Ok);
        Assert.Equal(80, run.Sim.State.Sap.Amount); // 120 → 80 (Bulb costs 40)
        Assert.Equal(new[] { "thorn" }, run.Sim.State.Organisms[0].OrganSlots);
    }

    [Fact]
    public void SameSeed_SameCommandSequence_IdenticalState()
    {
        // AC 10: same seed + same command sequence → identical serialized
        // RunState. Planting draws no RNG stream (§3.14) — pure arithmetic +
        // table lookups. Sap ends at 120 − 40 − 40 = 40.
        var a = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        var b = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        a.Sim.State.Phase = RunPhase.Combat;
        b.Sim.State.Phase = RunPhase.Combat;

        void Plant(Bloomfall.Sim.Run run)
        {
            run.Sim.PlantOrganism(new GameCommandPlantOrganism(
                new Vec2i(12, 7), "bulb", new[] { "thorn" }));
            run.Sim.PlantOrganism(new GameCommandPlantOrganism(
                new Vec2i(13, 7), "bulb", new[] { "thorn" }));
        }
        Plant(a);
        Plant(b);

        Assert.Equal(40, a.Sim.State.Sap.Amount); // 120 − 40 − 40
        Assert.Equal(JsonSerializer.Serialize(a.Sim.State), JsonSerializer.Serialize(b.Sim.State));
    }
}