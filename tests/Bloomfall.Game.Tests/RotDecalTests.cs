using Bloomfall.Game.View;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-002 Cycle 5 (impl-plan, AC 6): rot decals — a distinct decal per
/// <see cref="RunState.RotTiles"/> tile. Pure zero-Godot projection
/// (<c>RotDecalLayout.Projection</c>, one decal per distinct tile, deduped)
/// plus the sim-driven end-to-end: a corpse pile aged to
/// <c>rot_threshold_seconds</c> (data/fertility.json `corpse_pile`, 90 s)
/// converts in <c>CorpseDecaySystem</c> (CorpseDecaySystem.cs:69-89) into a
/// RotTile, and the decal is present for its tile. Note: the story's
/// "RotTileView already exists" is FALSE (Q2 ruling) — RotTileView.cs is new
/// GREEN work, build-verified in Cycle 7, not instantiated here (M0-003).
/// </summary>
public class RotDecalTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    [Fact]
    public void Projection_OneDecalPerTile()
    {
        // Pure projection: State.RotTiles tiles {(3,4),(9,2)} → decal tile set
        // = the same tiles, one decal per tile (deduped — one per distinct
        // Tile, not one per RotTile entity).
        RunState state = new();
        state.RotTiles.Add(new RotTile { Tile = new Vec2i(3, 4) });
        state.RotTiles.Add(new RotTile { Tile = new Vec2i(9, 2) });

        IReadOnlyList<Vec2i> decals = RotDecalLayout.Projection(state.RotTiles);

        Assert.Equal(2, decals.Count); // one decal per tile, no duplicates
        Assert.Contains(new Vec2i(3, 4), decals);
        Assert.Contains(new Vec2i(9, 2), decals);
    }

    [Fact]
    public void RotDecals_SimDriven_AgedCorpsePile()
    {
        // PhaseStateMachineTests.MakeRun pattern: leak-only Combat run on the
        // golden map, wave 1, trickle zeroed.
        Run run = new(1234, GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        run.Sim.SapTricklePerSecond = 0;

        // 90 = rot_threshold_seconds (data/fertility.json `corpse_pile`) —
        // read from the data-loaded config, never hardcoded.
        double rotThreshold = run.Sim.CorpsePile.RotThresholdSeconds;
        Assert.Equal(90, rotThreshold);

        // Pile seeded one tick short of the threshold: CombatStep ages piles
        // (+Dt) BEFORE CorpseDecaySystem.Step runs (Sim.cs step order), so the
        // pile crosses 90 s within the same tick and converts. The Fresh →
        // Decaying grant (+8 Compost, +0.04 Fertility) also fires at ≥45 s —
        // harmless side effect (evaluation note 3); fertility stays below the
        // 0.6 rot-bloom threshold, so the aging path is the sole driver.
        run.Sim.State.CorpsePiles.Add(new CorpsePile
        {
            Tile = new Vec2i(11, 8),
            Members = 1,
            AgeSeconds = rotThreshold - TickClock.Dt,
        });

        run.Sim.Advance(TickClock.Dt); // one tick: pile ages to 90 s → converts

        // CorpseDecaySystem rot pass (CorpseDecaySystem.cs:69-89): the pile is
        // removed and leaves exactly one RotTile at its tile.
        Assert.Empty(run.Sim.State.CorpsePiles);
        RotTile rot = Assert.Single(run.Sim.State.RotTiles);
        Assert.Equal(new Vec2i(11, 8), rot.Tile);

        // AC 6: the decal is present for the rot tile.
        IReadOnlyList<Vec2i> decals = RotDecalLayout.Projection(run.Sim.State.RotTiles);
        Assert.Contains(new Vec2i(11, 8), decals);
    }
}