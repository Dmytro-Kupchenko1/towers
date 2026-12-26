using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Bloomfall.Game.Input;
using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 3 (impl-plan, AC 4): tool belt HUD model. 7 slots in
/// data/tools.json array order (sickle, prune_shears, graft_knife, lantern,
/// wheelbarrow, rain_calling, seed_cache — read from the golden JSON, never
/// hardcoded; display names from the same file's <c>name</c> field, since
/// ToolDef carries no Name). Per-slot cooldown seconds read from
/// <see cref="RunState.ToolCooldowns"/> (Dictionary&lt;string, double&gt;,
/// RunState.cs:122; Run.cs:302 initializes every tool to 0 — ready);
/// 0/missing → ready. The belt freezes in Tending (M2-002 combat-only tick,
/// Sim.cs:1227 strict Combat gate) and the display shows the frozen value
/// honestly. Selection highlight from <see cref="InputMapper.SelectedToolId"/>
/// (null by default, M1-004; 1-based hotkey slots). RED state: HudModel has
/// no belt API yet → CS0117 on HudModel.Belt / HudModel.BeltSlot.
/// </summary>
public class ToolBeltHudTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Array-order ids from data/tools.json (InputMapperTests pattern).</summary>
    private static IReadOnlyList<string> ToolOrder()
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, "tools.json")));
        List<string> ids = [];
        foreach (JsonElement entry in doc.RootElement.GetProperty("tools").EnumerateArray())
            ids.Add(entry.GetProperty("id").GetString()!);
        return ids;
    }

    /// <summary>id → display name from the same data/tools.json <c>name</c>
    /// field (ToolDef has no Name — names come from the JSON, AC 4 pin).</summary>
    private static Dictionary<string, string> ToolNames()
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, "tools.json")));
        Dictionary<string, string> names = new();
        foreach (JsonElement entry in doc.RootElement.GetProperty("tools").EnumerateArray())
            names[entry.GetProperty("id").GetString()!] = entry.GetProperty("name").GetString()!;
        return names;
    }

    /// <summary>Array-order frame ids from data/frames.json (InputMapperTests pattern).</summary>
    private static IReadOnlyList<string> FrameOrder()
    {
        using JsonDocument doc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(GoldenDataDir, "frames.json")));
        List<string> ids = [];
        foreach (JsonElement entry in doc.RootElement.GetProperty("frames").EnumerateArray())
            ids.Add(entry.GetProperty("id").GetString()!);
        return ids;
    }

    [Fact]
    public void Belt_Order_MatchesData()
    {
        // AC 4: 7 slots in data/tools.json array order — read from the golden
        // file, never hardcoded (the pin below is the data value, not the source).
        IReadOnlyList<string> toolOrder = ToolOrder();
        Dictionary<string, string> names = ToolNames();
        Assert.Equal(7, toolOrder.Count);
        Assert.Equal(
            new[] { "sickle", "prune_shears", "graft_knife", "lantern",
                    "wheelbarrow", "rain_calling", "seed_cache" },
            toolOrder);

        var belt = HudModel.Belt(toolOrder, names, new Dictionary<string, double>(), selectedToolId: null);
        Assert.Equal(7, belt.Count);
        for (int i = 0; i < toolOrder.Count; i++)
        {
            Assert.Equal(toolOrder[i], belt[i].ToolId);
            // Display name from the same JSON's `name` field.
            Assert.Equal(names[toolOrder[i]], belt[i].Name);
        }

        // data/tools.json name pins (GDD §9 belt).
        Assert.Equal("Sickle", belt[0].Name);
        Assert.Equal("Prune Shears", belt[1].Name);
        Assert.Equal("Graft Knife", belt[2].Name);
        Assert.Equal("Lantern", belt[3].Name);
        Assert.Equal("Wheelbarrow", belt[4].Name);
        Assert.Equal("Rain Calling", belt[5].Name);
        Assert.Equal("Seed Cache", belt[6].Name);
    }

    [Fact]
    public void Belt_Cooldowns_FromState()
    {
        // AC 4: per-slot seconds remaining read from RunState.ToolCooldowns;
        // 0/missing → ready. Fresh golden run: Run.cs:302 initializes every
        // tool's cooldown to 0 (all ready — AC-1).
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<string> toolOrder = ToolOrder();
        Dictionary<string, string> names = ToolNames();
        Dictionary<string, double> cooldowns = run.Sim.State.ToolCooldowns;
        Assert.Equal(7, cooldowns.Count); // every tool initialized (Run.cs:302)

        var belt = HudModel.Belt(toolOrder, names, cooldowns, selectedToolId: null);
        Assert.All(belt, slot => Assert.Equal(0, slot.CooldownSeconds)); // ready

        // Seed partial state: remaining seconds surface per slot; an explicit
        // 0 and a missing key both read as ready (0 seconds).
        cooldowns["lantern"] = 42.5;
        cooldowns.Remove("prune_shears"); // missing key → ready
        belt = HudModel.Belt(toolOrder, names, cooldowns, selectedToolId: null);

        Assert.Equal(0, belt[0].CooldownSeconds); // sickle: still 0 → ready
        Assert.Equal(0, belt[1].CooldownSeconds); // prune_shears: missing → ready
        Assert.Equal(42.5, belt[3].CooldownSeconds); // lantern: honest remaining
        Assert.Equal(0, belt[4].CooldownSeconds); // wheelbarrow: still 0 → ready
        Assert.Equal(0, belt[5].CooldownSeconds); // rain_calling: still 0 → ready
        Assert.Equal(0, belt[6].CooldownSeconds); // seed_cache: still 0 → ready
    }

    [Fact]
    public void Belt_Cooldowns_FrozenInTending()
    {
        // AC 4 + M2-002: the belt cooldown only ticks down in Combat (Sim.cs:1227
        // strict Combat gate) — Tending parks freeze it and the display shows the
        // frozen value honestly.
        Run run = new(1234, GoldenDataDir);
        run.Sim.BeginWave(); // Scouting → Combat; wave 1 armed (tick 0)

        // Real cooldown spend in Combat: sickle (tools.json base 10s; maren
        // attunement ×0.7 → 7s spent — InputMapperTests.Sickle_Cooldown_
        // RejectionSurfacesRemainingTime pattern).
        ToolOutcome use = run.Sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(12, 7)));
        Assert.True(use.Ok, use.Detail);
        double spent = run.Sim.State.ToolCooldowns["sickle"];
        Assert.True(spent > 0);

        // Drive wave 1 to its leak-only park (tick 1296 — the M1-005
        // interval-240 retune; HudLabelTests pin). The 7s attuned sickle
        // cooldown (420 ticks) would burn out long before the park, so re-spend
        // it late: ready again at tick 420, re-spent at tick 1000 → runs to
        // 1420, still nonzero at the 1296 park (296 Combat ticks ≈ 4.93s down).
        long park = 0;
        bool respent = false;
        while (run.Sim.State.Phase != RunPhase.Tending)
        {
            if (!respent && run.Sim.Tick >= 1000)
            {
                ToolOutcome use2 = run.Sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(12, 7)));
                Assert.True(use2.Ok, use2.Detail);
                respent = true;
            }
            run.Sim.Advance(TickClock.Dt);
            park = run.Sim.Tick;
        }
        Assert.Equal(1296, park);
        double frozen = run.Sim.State.ToolCooldowns["sickle"];
        Assert.True(frozen > 0, $"cooldown must survive the park (spent {spent}s, parked at tick {park})");

        // The freeze window: 120 ticks parked in Tending (no Ready) — the value
        // is unchanged across the park (combat-only ticking, M2-002).
        for (int i = 0; i < 120; i++)
            run.Sim.Advance(TickClock.Dt);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase); // still parked
        Assert.Equal(frozen, run.Sim.State.ToolCooldowns["sickle"]);

        // The belt display shows the frozen value honestly (not ready).
        var belt = HudModel.Belt(ToolOrder(), ToolNames(), run.Sim.State.ToolCooldowns, selectedToolId: null);
        Assert.Equal(frozen, belt[0].CooldownSeconds);
    }

    [Fact]
    public void Belt_Selection_Highlight()
    {
        // AC 4: selection highlight from InputMapper.SelectedToolId — default
        // null → no highlight; after SelectToolSlot(1) → sickle selected.
        // InputMapper is zero Godot types (InputMapperTests construction pattern).
        IReadOnlyList<string> toolOrder = ToolOrder();
        Dictionary<string, string> names = ToolNames();
        Dictionary<string, double> cooldowns = new();

        InputMapper mapper = new(
            toolOrder,
            FrameOrder(), // frames.json array order (InputMapperTests pattern)
            System.Array.Empty<Vec2i>(),
            feedAmountPerStage: 10); // fertility.json compost_per_growth_stage (M3a brief pin)

        // Default: no tool selected (M1-004 contract) → no slot highlighted.
        Assert.Null(mapper.SelectedToolId);
        var belt = HudModel.Belt(toolOrder, names, cooldowns, mapper.SelectedToolId);
        Assert.All(belt, slot => Assert.False(slot.Selected));

        // Slot 1 (1-based hotkey) = sickle (tools.json order).
        Assert.True(mapper.SelectToolSlot(1));
        Assert.Equal("sickle", mapper.SelectedToolId);
        belt = HudModel.Belt(toolOrder, names, cooldowns, mapper.SelectedToolId);
        Assert.True(belt[0].Selected); // sickle highlighted
        Assert.Equal(1, belt.Count(slot => slot.Selected)); // exactly one highlight
    }
}