using System.Collections.Generic;
using Bloomfall.Game.Ui;
using Bloomfall.Sim.Core;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 7 (impl-plan) / AC 8: HudSnapshot value-change-only updates.
/// The cached-last-values pattern extends to every displayed HUD field via a
/// pure <c>HudModel.HudSnapshot</c> record + <c>HudModel.NeedsUpdate(prev, cur)</c>:
/// the Hud node compares snapshots and only re-texts when a displayed value
/// actually changed (no per-frame string allocation). Pure record diff — zero
/// scene tree (M0-003), zero Run construction needed.
///
/// Snapshot shape pinned here for GREEN (worklog cycle 7 red):
/// <c>HudSnapshot(int Sap, int Compost, int SapLevel, double FertilityValue,
/// int FertilityBand, int Wave, long Tick, RunPhase Phase, string? Preview,
/// IReadOnlyList&lt;BeltSlot&gt; Belt, IReadOnlyList&lt;Vec2i&gt; RotTiles,
/// OverlayKind Overlay)</c> — all displayed fields. Rot tiles are stored as
/// <see cref="Vec2i"/> (pure readonly record struct, value equality) projected
/// from <c>RunState.RotTiles</c> — <c>RotTile</c> itself is a class without
/// value equality. Belt slots are the cycle-3 <see cref="HudModel.BeltSlot"/>
/// records (cooldown + selection are displayed). Tick is <c>long</c>
/// (<c>Sim.Tick</c> is long; Hud labels cast to int — convention kept).
/// <see cref="HudModel.NeedsUpdate"/> must compare the belt/rot lists
/// element-wise (count + per-element equality), NOT via record Equals —
/// record equality on list members is reference equality.
/// </summary>
public class HudSnapshotTests
{
    /// <summary>
    /// Fresh-run belt in data/tools.json array order (cycle 3 pin): all seven
    /// tools, names from data/tools.json <c>name</c> (ToolDef has no Name),
    /// cooldown 0 (Run.cs:302 — fresh ToolCooldowns all zero), no selection
    /// (InputMapper.SelectedToolId null by default, M1-004). Built fresh per
    /// call so two snapshots hold distinct list instances.
    /// </summary>
    private static List<HudModel.BeltSlot> BaseBelt() => new()
    {
        new("sickle", "Sickle", 0, false),
        new("prune_shears", "Prune Shears", 0, false),
        new("graft_knife", "Graft Knife", 0, false),
        new("lantern", "Lantern", 0, false),
        new("wheelbarrow", "Wheelbarrow", 0, false),
        new("rain_calling", "Rain Calling", 0, false),
        new("seed_cache", "Seed Cache", 0, false),
    };

    /// <summary>
    /// Fresh-run snapshot: Sap 120 / Compost 0 / SapLevel 100 (wallet pins,
    /// M1-001), FertilityValue 0.2 → FertilityBand 1 (cycle 1 pin: starting
    /// fertility 0.2 lands in the [0.2, 0.4) ×1.25 band), Wave 1 / Tick 0 /
    /// Phase Scouting (fresh run), Preview = wave-1 PreviewFor-format string
    /// (cycle 2 pin: reward 30, vent_north 6 cinderling), belt as above,
    /// no rot tiles (fresh run), overlay None.
    /// </summary>
    private static HudModel.HudSnapshot BaseSnapshot() => new(
        Sap: 120,
        Compost: 0,
        SapLevel: 100,
        FertilityValue: 0.2,
        FertilityBand: 1,
        Wave: 1,
        Tick: 0,
        Phase: RunPhase.Scouting,
        Preview: "Wave: 1\nSap: +30\nvent_north: 6 cinderling",
        Belt: BaseBelt(),
        RotTiles: new List<Vec2i>(),
        Overlay: HudModel.OverlayKind.None);

    [Fact]
    public void Snapshot_Identical_NoUpdate()
    {
        // AC 8: two identical snapshots → NeedsUpdate false. The two snapshots
        // are built independently — their belt/rot lists are distinct instances
        // with equal contents — so NeedsUpdate must compare lists element-wise,
        // not by reference (record Equals would report a difference here).
        HudModel.HudSnapshot a = BaseSnapshot();
        HudModel.HudSnapshot b = BaseSnapshot();

        Assert.False(ReferenceEquals(a.Belt, b.Belt)); // distinct list instances
        Assert.False(ReferenceEquals(a.RotTiles, b.RotTiles));
        Assert.False(HudModel.NeedsUpdate(a, b));      // element-wise equality
        Assert.False(HudModel.NeedsUpdate(a, a));      // same instance: no update
    }

    [Fact]
    public void Snapshot_ValueChange_Updates()
    {
        // AC 8: change of ANY displayed field → NeedsUpdate true. One field at
        // a time via `with`, covering every snapshot member.
        HudModel.HudSnapshot fresh = BaseSnapshot();

        // Wallet fields (Sap / Compost wallets + Heartwood Sap Level).
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Sap = 121 }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Compost = 5 }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { SapLevel = 95 }));

        // Fertility value + resolved band (band marker on the meter).
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { FertilityValue = 0.4 }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { FertilityBand = 2 }));

        // Wave / tick / phase labels.
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Wave = 2 }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Tick = 1 }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Phase = RunPhase.Tending }));

        // Preview panel text (nullable: shown in Scouting/Tending only).
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Preview = null }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with
        {
            Preview = "Wave: 2 (PRESSURE)\nSap: +45\nvent_east: 8 cinderling, 3 corruptor",
        }));

        // Belt: cooldown change + selection-highlight change.
        List<HudModel.BeltSlot> cooled = BaseBelt();
        cooled[0] = cooled[0] with { CooldownSeconds = 7.0 };
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Belt = cooled }));

        List<HudModel.BeltSlot> selected = BaseBelt();
        selected[1] = selected[1] with { Selected = true };
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Belt = selected }));

        // Rot tile set: add, move, remove.
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { RotTiles = new List<Vec2i> { new(3, 4) } }));
        HudModel.HudSnapshot withRot = fresh with { RotTiles = new List<Vec2i> { new(3, 4) } };
        Assert.True(HudModel.NeedsUpdate(fresh, withRot));
        Assert.True(HudModel.NeedsUpdate(withRot, withRot with { RotTiles = new List<Vec2i> { new(3, 5) } }));
        Assert.True(HudModel.NeedsUpdate(withRot, withRot with { RotTiles = new List<Vec2i>() }));

        // Overlay kind (Victory/Defeat panels).
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Overlay = HudModel.OverlayKind.Victory }));
        Assert.True(HudModel.NeedsUpdate(fresh, fresh with { Overlay = HudModel.OverlayKind.Defeat }));
    }
}