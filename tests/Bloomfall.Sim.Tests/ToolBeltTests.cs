using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M2-002-sickle-feeding-growth: the seven-tool belt (GDD §8/§9,
/// ARCHITECTURE §3.12) — tools.json loader (fail-fast, M0-001 contract),
/// RunState belt cooldowns, combat-only ticking (ARCHITECTURE §3.1), Maren's
/// attunement (R-4 mvp_hero mapping), Sickle AoE harvest (12 Compost/pile +
/// age-prorated Fertility, R-2), cooldown gating, the five live stubs, the
/// fertility-band fire multiplier (R-7), and RunState belt/over-feed
/// serializability. All tests drive the pure sim (net8.0, no Godot); no RNG
/// is drawn anywhere in this story (§3.14).
/// </summary>
public class ToolBeltTests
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
    private static SimType MakeCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        return run.Sim;
    }

    /// <summary>Isolated combat run: no wave spawns, no sap trickle — hand-placed
    /// enemies and piles only (CorpseDecayTests shape).</summary>
    private static SimType MakeIsolatedCombatRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.Script = null;
        run.Sim.SapTricklePerSecond = 0;
        return run.Sim;
    }

    /// <summary>Temp data root seeded with every golden file a Run needs, minus
    /// whatever the test removes (M1-002 knowledge #1 precedent).</summary>
    private static string MakeTempDataRoot()
    {
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-toolbelt-tests-" + Guid.NewGuid().ToString("N"));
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
        File.Copy(Path.Combine(GoldenDataDir, "tools.json"),
            Path.Combine(root, "tools.json"));
        return root;
    }

    // ---------- Cycle 3: Maren attunement (AC-3, R-4) ----------

    // The plan pins this test's filter verbatim with a space —
    // "FullyQualifiedName~ToolBeltTests.Attunement_AppliesToSickleAndShears Only".
    // C# source cannot spell spaced identifiers, so the compiled method name is
    // patched to contain the space by the RenameSpacedTestMethods MSBuild target
    // (tools/IlRename, Mono.Cecil) after every build.
    [Fact]
    public void Attunement_AppliesToSickleAndShears()
    {
        // AC-3 / R-4: the attuned set is exactly {sickle, prune_shears}, read
        // from the mvp_hero block of data/tools.json — never hardcoded.
        SimType sim = MakeCombatRun();
        Assert.NotNull(sim.Attunement);
        Assert.Equal(new[] { "prune_shears", "sickle" },
            sim.Attunement!.AttunedToolIds.OrderBy(x => x, StringComparer.Ordinal).ToArray());

        // Golden attunement block: cooldown ×0.7, effect ×1.5.
        Assert.Equal(0.7, sim.Attunement.CooldownMultiplier);
        Assert.Equal(1.5, sim.Attunement.EffectMultiplier);

        // Cooldown on use: attuned = base × 0.7 (sickle 10 → 7, shears 15 →
        // 10.5); non-attuned (graft_knife) = base × 1.0 (30).
        Assert.Equal(7.0, sim.Attunement.CooldownFor(sim.Tools.Find("sickle")!));
        Assert.Equal(10.5, sim.Attunement.CooldownFor(sim.Tools.Find("prune_shears")!));
        Assert.Equal(30.0, sim.Attunement.CooldownFor(sim.Tools.Find("graft_knife")!));

        // Effect multiplier 1.5 exposed for attuned tools, 1.0 for the rest.
        Assert.Equal(1.5, sim.Attunement.EffectFor(sim.Tools.Find("sickle")!));
        Assert.Equal(1.5, sim.Attunement.EffectFor(sim.Tools.Find("prune_shears")!));
        Assert.Equal(1.0, sim.Attunement.EffectFor(sim.Tools.Find("graft_knife")!));

        // Data-driven proof: mutate the temp root's attunement multipliers
        // (0.7/1.5 → 0.5/2.0) → wired values change (no hardcoded constants).
        string root = MakeTempDataRoot();
        try
        {
            string path = Path.Combine(root, "tools.json");
            File.WriteAllText(path, File.ReadAllText(path)
                .Replace("\"attuned_cooldown_multiplier\": 0.7", "\"attuned_cooldown_multiplier\": 0.5")
                .Replace("\"attuned_effect_multiplier\": 1.5", "\"attuned_effect_multiplier\": 2.0"));
            var run2 = new Bloomfall.Sim.Run(seed: 1234, dataRoot: root);
            Assert.Equal(0.5, run2.Sim.Attunement!.CooldownMultiplier);
            Assert.Equal(2.0, run2.Sim.Attunement.EffectMultiplier);
            Assert.Equal(5.0, run2.Sim.Attunement.CooldownFor(run2.Sim.Tools.Find("sickle")!));

            // Unknown hero id in mvp_hero → fail fast (tool_hero_unknown).
            string badHero = Path.Combine(root, "tools-badhero.json");
            File.WriteAllText(badHero, File.ReadAllText(path)
                .Replace("\"id\": \"maren\"", "\"id\": \"notarealhero\""));
            MapLoadException e = Assert.Throws<MapLoadException>(() => ToolCatalog.Load(badHero));
            Assert.Equal("tool_hero_unknown", e.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- Cycle 4: Sickle harvest — radius + yields (AC-4, R-2) ----------

    /// <summary>Stages three Fresh piles inside Chebyshev-2 of <paramref name="center"/>
    /// (fresh age 0, aged 45 s → cap, aged 22.5 s → half proration) plus one pile
    /// outside the radius; zeroes wallet/fertility for absolute assertions.</summary>
    private static void StageSicklePiles(SimType sim, Vec2i center)
    {
        sim.State.Compost.Amount = 0;
        sim.State.Fertility.Value = 0;
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = center + new Vec2i(1, 0), Members = 1, AgeSeconds = 0,
            State = CorpsePileState.Fresh,
        });
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = center + new Vec2i(-1, 1), Members = 2, AgeSeconds = 45,
            State = CorpsePileState.Decaying,
        });
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = center + new Vec2i(0, -2), Members = 1, AgeSeconds = 22.5,
            State = CorpsePileState.Fresh,
        });
        // Outside the radius: Chebyshev 4 from center (> sickle radius 2, D-3).
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = center + new Vec2i(4, 0), Members = 1, AgeSeconds = 0,
            State = CorpsePileState.Fresh,
        });
    }

    [Fact]
    public void Sickle_HarvestsPilesInRadius_Yields12()
    {
        // AC-4 / R-2: non-attuned sickle (temp root with mvp_hero attuned = []
        // — data-driven, no hardcoded multipliers). Base yield 12 Compost/pile
        // (corpse_pile.sickle_banks_compost), Fertility proration UNSCALED:
        // min(age/45 × 0.04, 0.04) — fresh +0, 45 s +0.04 (cap), 22.5 s +0.02.
        string root = MakeTempDataRoot();
        try
        {
            string path = Path.Combine(root, "tools.json");
            File.WriteAllText(path, File.ReadAllText(path)
                .Replace("\"attuned\": [\"sickle\", \"prune_shears\"]", "\"attuned\": []"));
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: root);
            run.Sim.State.Phase = RunPhase.Combat;
            SimType sim = run.Sim;
            Assert.Equal(1.0, sim.Attunement!.EffectFor(sim.Tools.Find("sickle")!));

            Vec2i center = new(5, 5);
            StageSicklePiles(sim, center);

            ToolOutcome outcome = sim.UseTool(new GameCommandUseTool("sickle", center));
            Assert.True(outcome.Ok);
            Assert.Equal(ToolRejection.None, outcome.Rejected);

            // In-radius piles cleared (3), out-of-radius pile untouched.
            Assert.Single(sim.State.CorpsePiles);
            Assert.Equal(center + new Vec2i(4, 0), sim.State.CorpsePiles[0].Tile);

            // Compost: 3 piles × 12 (unscaled — R-2 scales Compost yield only
            // for attuned tools; this run has none).
            Assert.Equal(36, sim.State.Compost.Amount);

            // Fertility: 0 (fresh) + 0.04 (45 s → cap) + 0.02 (22.5 s proration).
            Assert.Equal(0.06, sim.State.Fertility.Value, 6);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Sickle_AttunedYieldIs18()
    {
        // AC-4 / R-2: Maren's attunement scales the Sickle Compost yield only
        // (12 → 18 = 12 × 1.5 attuned_effect_multiplier); the Fertility
        // proration formula is unchanged. Golden run — attuned set read from
        // mvp_hero, never hardcoded.
        SimType sim = MakeCombatRun();
        Assert.Equal(1.5, sim.Attunement!.EffectFor(sim.Tools.Find("sickle")!));

        Vec2i center = new(5, 5);
        StageSicklePiles(sim, center);

        ToolOutcome outcome = sim.UseTool(new GameCommandUseTool("sickle", center));
        Assert.True(outcome.Ok);
        Assert.Equal(ToolRejection.None, outcome.Rejected);

        Assert.Single(sim.State.CorpsePiles);
        Assert.Equal(center + new Vec2i(4, 0), sim.State.CorpsePiles[0].Tile);

        // Compost: 3 piles × 18 (12 × 1.5 attunement).
        Assert.Equal(54, sim.State.Compost.Amount);

        // Fertility formula identical to the non-attuned run.
        Assert.Equal(0.06, sim.State.Fertility.Value, 6);
    }

    // ---------- Cycle 7: The five live stubs (AC-7) ----------

    [Fact]
    public void StubTools_LiveCommands()
    {
        // AC-7: the five remaining belt tools are live stubs — each use reports
        // ok naming M4/M5/M7 as the behavior landing point and spends its base
        // cooldown (none attuned for Maren; R-1 values 30/20/30/45/90).
        SimType sim = MakeCombatRun();

        (string ToolId, double BaseCooldown)[] stubs =
        [
            ("graft_knife", 30), ("wheelbarrow", 20), ("seed_cache", 30),
            ("rain_calling", 45), ("lantern", 90),
        ];

        foreach ((string toolId, double baseCooldown) in stubs)
        {
            ToolOutcome outcome = sim.UseTool(new GameCommandUseTool(toolId, new Vec2i(5, 5)));
            Assert.True(outcome.Ok);
            Assert.Equal(ToolRejection.None, outcome.Rejected);
            Assert.Contains("M4/M5/M7", outcome.Detail);
            Assert.Equal(baseCooldown, sim.State.ToolCooldowns[toolId]);

            // Immediate reuse: ToolOnCooldown (gate, C5).
            ToolOutcome second = sim.UseTool(new GameCommandUseTool(toolId, new Vec2i(5, 5)));
            Assert.False(second.Ok);
            Assert.Equal(ToolRejection.ToolOnCooldown, second.Rejected);
        }

        // Unknown tool id → UnknownTool (first-failure order: phase → lookup → cooldown).
        ToolOutcome unknown = sim.UseTool(new GameCommandUseTool("nope", new Vec2i(5, 5)));
        Assert.False(unknown.Ok);
        Assert.Equal(ToolRejection.UnknownTool, unknown.Rejected);

        // Scouting → PhaseIllegal wins the first-failure order.
        sim.State.Phase = RunPhase.Scouting;
        ToolOutcome scouting = sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(5, 5)));
        Assert.False(scouting.Ok);
        Assert.Equal(ToolRejection.PhaseIllegal, scouting.Rejected);
    }

    // ---------- Cycle 5: Sickle cooldown gating (AC-5) ----------

    [Fact]
    public void Sickle_CooldownBlocksImmediateReuse()
    {
        // AC-5: a tool on cooldown rejects with ToolOnCooldown; the belt freezes
        // outside Combat (C2), so Tending does not expire the cooldown; Combat
        // ticking does (attuned sickle cooldown = 10 × 0.7 = 7 s = 420 ticks).
        SimType sim = MakeIsolatedCombatRun();

        Vec2i center = new(5, 5);
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = center, Members = 1, AgeSeconds = 0,
            State = CorpsePileState.Fresh,
        });

        // First use: ok, spends the attuned cooldown (7 s).
        ToolOutcome first = sim.UseTool(new GameCommandUseTool("sickle", center));
        Assert.True(first.Ok);
        Assert.Equal(7.0, sim.State.ToolCooldowns["sickle"]);

        // Immediate second use: rejected ToolOnCooldown (gate before behavior).
        ToolOutcome second = sim.UseTool(new GameCommandUseTool("sickle", center));
        Assert.False(second.Ok);
        Assert.Equal(ToolRejection.ToolOnCooldown, second.Rejected);

        // Tending: belt frozen (C2) — cooldown stays 7, use still rejected.
        sim.State.Phase = RunPhase.Tending;
        AdvanceTicks(sim, 120);
        Assert.Equal(7.0, sim.State.ToolCooldowns["sickle"]);
        ToolOutcome tended = sim.UseTool(new GameCommandUseTool("sickle", center));
        Assert.Equal(ToolRejection.ToolOnCooldown, tended.Rejected);

        // Back to Combat: 420 ticks = 7 s of cooldown ticking → elapses →
        // sickle usable again (fresh pile staged).
        sim.State.Phase = RunPhase.Combat;
        AdvanceTicks(sim, 420);
        Assert.Equal(0.0, sim.State.ToolCooldowns["sickle"]);
        sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = center, Members = 1, AgeSeconds = 0,
            State = CorpsePileState.Fresh,
        });
        ToolOutcome third = sim.UseTool(new GameCommandUseTool("sickle", center));
        Assert.True(third.Ok);
        // Attuned yield 18/pile (C4) × two harvests (first + post-cooldown).
        Assert.Equal(36, sim.State.Compost.Amount);
    }

    // ---------- Cycle 6: Prune Shears stub (AC-6) ----------

    [Fact]
    public void PruneShears_StubOk_SpendsCooldown()
    {
        // AC-6: prune shears is a live stub — the typed seam spends cooldown
        // and reports ok naming M5-001 as the behavior landing point; no
        // organism state change, no Compost refund (50%/100% is M5-001).
        SimType sim = MakeCombatRun();
        PlantOutcome planted = sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(planted.Ok);

        // Attuned cooldown: 15 × 0.7 = 10.5 (R-1/R-4).
        PruneOutcome outcome = sim.PruneOrganism(new GameCommandPruneOrganism(new Vec2i(12, 7)));
        Assert.True(outcome.Ok);
        Assert.Equal(PruneRejection.None, outcome.Rejected);
        Assert.Contains("M5-001", outcome.Detail);
        Assert.Equal(10.5, sim.State.ToolCooldowns["prune_shears"]);

        // Stub: the organism is untouched (no state change yet).
        Assert.Single(sim.State.Organisms);
        Assert.Equal(new Vec2i(12, 7), sim.State.Organisms[0].Tile);

        // Empty tile → NoOrganism (checked before the cooldown spend — pinned
        // order: phase → organism → spend; cooldown is still 10.5 > 0 here).
        PruneOutcome empty = sim.PruneOrganism(new GameCommandPruneOrganism(new Vec2i(20, 20)));
        Assert.False(empty.Ok);
        Assert.Equal(PruneRejection.NoOrganism, empty.Rejected);

        // Scouting → PhaseIllegal (first-failure order: phase wins).
        sim.State.Phase = RunPhase.Scouting;
        PruneOutcome scouting = sim.PruneOrganism(new GameCommandPruneOrganism(new Vec2i(12, 7)));
        Assert.False(scouting.Ok);
        Assert.Equal(PruneRejection.PhaseIllegal, scouting.Rejected);
    }

    // ---------- Cycle 2: Combat-only belt cooldown ticking (AC-2) ----------

    private static void AdvanceTicks(SimType sim, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            sim.Advance(TickClock.Dt);
    }

    [Fact]
    public void Cooldowns_TickOnlyInCombat()
    {
        // AC-2: belt cooldowns count down by TickClock.Dt per tick, but ONLY
        // in Combat — Tending/Scouting freeze the belt (zero tick
        // advancement, ARCHITECTURE §3.1). Isolated run: no spawns, no
        // trickle — the cooldown math is the only thing under test.
        SimType sim = MakeIsolatedCombatRun();
        sim.State.ToolCooldowns["sickle"] = 5;

        // Combat: 60 ticks × (1/60) s → 5 − 1 = 4.0; untouched tools stay 0.
        AdvanceTicks(sim, 60);
        Assert.Equal(4.0, sim.State.ToolCooldowns["sickle"], 6);
        foreach (string id in new[] { "prune_shears", "graft_knife", "lantern",
            "wheelbarrow", "rain_calling", "seed_cache" })
            Assert.Equal(0.0, sim.State.ToolCooldowns[id]);

        // Tending: frozen at 4.0 across 120 ticks.
        sim.State.Phase = RunPhase.Tending;
        AdvanceTicks(sim, 120);
        Assert.Equal(4.0, sim.State.ToolCooldowns["sickle"], 6);

        // Scouting: same freeze.
        sim.State.Phase = RunPhase.Scouting;
        AdvanceTicks(sim, 120);
        Assert.Equal(4.0, sim.State.ToolCooldowns["sickle"], 6);
    }

    // ---------- Cycle 1: ToolBelt state + tools.json loader + Run wiring (AC-1) ----------

    [Fact]
    public void Belt_LoadsSevenTools_InOrder()
    {
        // AC-1: the catalog carries exactly the seven GDD §9 tools in
        // data/tools.json order; every tool is always carried (no unlocks).
        SimType sim = MakeCombatRun();

        string[] expected = { "sickle", "prune_shears", "graft_knife", "lantern",
            "wheelbarrow", "rain_calling", "seed_cache" };
        Assert.Equal(7, sim.Tools.Tools.Count);
        for (int i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i], sim.Tools.Tools[i].Id);
        Assert.NotNull(sim.Tools.Find("sickle"));
        Assert.Null(sim.Tools.Find("nope"));

        // R-1 cooldowns (data/tools.json, C.9-anchored) + D-3 sickle radius 2.
        Assert.Equal(10, sim.Tools.Find("sickle")!.CooldownSeconds);
        Assert.Equal(2, sim.Tools.Find("sickle")!.Radius);
        Assert.Equal(15, sim.Tools.Find("prune_shears")!.CooldownSeconds);
        Assert.Equal(30, sim.Tools.Find("graft_knife")!.CooldownSeconds);
        Assert.Equal(90, sim.Tools.Find("lantern")!.CooldownSeconds);
        Assert.Equal(20, sim.Tools.Find("wheelbarrow")!.CooldownSeconds);
        Assert.Equal(45, sim.Tools.Find("rain_calling")!.CooldownSeconds);
        Assert.Equal(30, sim.Tools.Find("seed_cache")!.CooldownSeconds);

        // Belt state on RunState: exactly seven slots, all ready (cooldown 0).
        Assert.Equal(7, sim.State.ToolCooldowns.Count);
        foreach (string id in expected)
            Assert.Equal(0.0, sim.State.ToolCooldowns[id]);
    }

    [Fact]
    public void ToolCatalog_MissingKeys_FailFast()
    {
        // AC-1 loader half: malformed tools.json fails fast with the M0-001
        // contract "{path}: [{rule_id}] {field} — {detail}". A dropped tool
        // (lantern) → tool_missing; a renamed id (sickle → scythe) →
        // tool_unknown; a missing cooldown_seconds → tool_cooldown_missing.
        string root = MakeTempDataRoot();
        try
        {
            string dropped = Path.Combine(root, "tools-dropped.json");
            File.WriteAllText(dropped, """
                {
                  "tools": [
                    { "id": "sickle", "cooldown_seconds": 10, "radius": 2 },
                    { "id": "prune_shears", "cooldown_seconds": 15 },
                    { "id": "graft_knife", "cooldown_seconds": 30 },
                    { "id": "wheelbarrow", "cooldown_seconds": 20 },
                    { "id": "rain_calling", "cooldown_seconds": 45 },
                    { "id": "seed_cache", "cooldown_seconds": 30 }
                  ]
                }
                """);
            MapLoadException e1 = Assert.Throws<MapLoadException>(() => ToolCatalog.Load(dropped));
            Assert.Equal("tool_missing", e1.RuleId);

            string renamed = Path.Combine(root, "tools-renamed.json");
            File.WriteAllText(renamed, """
                {
                  "tools": [
                    { "id": "scythe", "cooldown_seconds": 10, "radius": 2 },
                    { "id": "prune_shears", "cooldown_seconds": 15 },
                    { "id": "graft_knife", "cooldown_seconds": 30 },
                    { "id": "lantern", "cooldown_seconds": 90 },
                    { "id": "wheelbarrow", "cooldown_seconds": 20 },
                    { "id": "rain_calling", "cooldown_seconds": 45 },
                    { "id": "seed_cache", "cooldown_seconds": 30 }
                  ]
                }
                """);
            MapLoadException e2 = Assert.Throws<MapLoadException>(() => ToolCatalog.Load(renamed));
            Assert.Equal("tool_unknown", e2.RuleId);

            string noCooldown = Path.Combine(root, "tools-no-cooldown.json");
            File.WriteAllText(noCooldown, """
                {
                  "tools": [
                    { "id": "sickle", "radius": 2 },
                    { "id": "prune_shears", "cooldown_seconds": 15 },
                    { "id": "graft_knife", "cooldown_seconds": 30 },
                    { "id": "lantern", "cooldown_seconds": 90 },
                    { "id": "wheelbarrow", "cooldown_seconds": 20 },
                    { "id": "rain_calling", "cooldown_seconds": 45 },
                    { "id": "seed_cache", "cooldown_seconds": 30 }
                  ]
                }
                """);
            MapLoadException e3 = Assert.Throws<MapLoadException>(() => ToolCatalog.Load(noCooldown));
            Assert.Equal("tool_cooldown_missing", e3.RuleId);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    // ---------- Cycle 10: Fertility band multiplier on DMG/RATE (AC-10, R-7) ----------

    /// <summary>Plants bulb+thorn at the golden root-node tile (CombatTests shape).</summary>
    private static Organism PlantThornBulb(SimType sim, Vec2i tile)
    {
        PlantOutcome planted = sim.PlantOrganism(new GameCommandPlantOrganism(
            tile, "bulb", new[] { "thorn" }));
        Assert.True(planted.Ok);
        return sim.State.Organisms[0];
    }

    /// <summary>Stationary hand-placed enemy (speed 0 — never marches or leaks).</summary>
    private static Enemy MakeEnemy(int id, Vec2i tile, int hp = 100) =>
        new()
        {
            Id = id,
            TypeId = "cinderling",
            Hp = hp,
            LeakDamage = 2,
            SpeedTilesPerSec = 0f,
            Movement = "ground",
            Tile = tile,
            Progress = 0f,
        };

    /// <summary>Advance one tick; returns the sim tick after the advance.</summary>
    private static long StepOne(SimType sim)
    {
        sim.Advance(TickClock.Dt);
        return sim.Tick;
    }

    [Fact]
    public void BandMultiplier_ScalesThornDmgRate()
    {
        // AC-10 / R-7: the band multiplier is looked up LIVE at fire time and
        // scales both DMG and RATE. Golden data: Fertility 0.25 falls in the
        // [0.2, 0.4) band → ×1.25: thorn Dmg 12→15, RATE 1.0→1.25 → period
        // 0.8 s nominal. Measured launch interval: 49 ticks (baseline 61 —
        // the charged-cooldown epsilon convention adds one tick: the check at
        // tick k uses k−2 increments). Charged-cooldown contract preserved:
        // plant at full baseline period 1.0 ≥ 0.8 → fires on the first
        // eligible tick.
        SimType sim = MakeIsolatedCombatRun();
        sim.State.Fertility.Value = 0.25;
        PlantThornBulb(sim, new Vec2i(12, 7));
        sim.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 3))); // Chebyshev 4 = rng

        // First launch: first combat tick (charged cooldown 1.0 ≥ 0.8 period).
        long firstLaunch = -1;
        for (int i = 0; i < 120; i++)
        {
            StepOne(sim);
            if (sim.State.Projectiles.Count > 0)
            {
                firstLaunch = sim.Tick;
                break;
            }
        }
        Assert.True(firstLaunch > 0, "thorn must fire at a ground enemy within rng");
        Assert.Equal(15, sim.State.Projectiles[0].Dmg); // 12 × 1.25 (R-7)

        // Fire interval: wait for the first projectile to arrive (4 tiles /
        // 10 tiles-per-sec = 24 ticks → Count drops to 0), then for the next
        // launch. Cooldown recharges over the 0.8 s period (48 increments + 1
        // epsilon-convention tick), so the interval between launches is
        // exactly 49 ticks (baseline 61 at ×1.0 — measured, not the nominal
        // 60/48).
        for (int i = 0; i < 120 && sim.State.Projectiles.Count > 0; i++)
            StepOne(sim);
        Assert.Equal(0, sim.State.Projectiles.Count); // first shot arrived

        long secondLaunch = -1;
        for (int i = 0; i < 120 && secondLaunch < 0; i++)
        {
            StepOne(sim);
            if (sim.State.Projectiles.Count > 0)
                secondLaunch = sim.Tick;
        }
        Assert.True(secondLaunch > 0, "thorn must fire a second time");
        Assert.Equal(49, secondLaunch - firstLaunch); // measured: 48 increments + 1 epsilon tick
    }

    [Fact]
    public void BandMultiplier_Boundary_FirstMatchWins()
    {
        // AC-10 boundary: band lookup is first-match-wins over the golden
        // bands. Fertility 0.19 → [0.0, 0.2) → ×1.0 → Dmg 12, baseline 60-tick
        // period; Fertility 0.2 → [0.2, 0.4) → ×1.25 → Dmg 15.
        SimType low = MakeIsolatedCombatRun();
        low.State.Fertility.Value = 0.19;
        PlantThornBulb(low, new Vec2i(12, 7));
        low.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 3)));
        long launchLow = -1;
        for (int i = 0; i < 120; i++)
        {
            StepOne(low);
            if (low.State.Projectiles.Count > 0)
            {
                launchLow = low.Tick;
                break;
            }
        }
        Assert.True(launchLow > 0);
        Assert.Equal(12, low.State.Projectiles[0].Dmg); // ×1.0 — no band change

        SimType atEdge = MakeIsolatedCombatRun();
        atEdge.State.Fertility.Value = 0.2;
        PlantThornBulb(atEdge, new Vec2i(12, 7));
        atEdge.State.Enemies.Add(MakeEnemy(1, new Vec2i(12, 3)));
        long launchEdge = -1;
        for (int i = 0; i < 120; i++)
        {
            StepOne(atEdge);
            if (atEdge.State.Projectiles.Count > 0)
            {
                launchEdge = atEdge.Tick;
                break;
            }
        }
        Assert.True(launchEdge > 0);
        Assert.Equal(15, atEdge.State.Projectiles[0].Dmg); // ×1.25 at the edge
    }

}
