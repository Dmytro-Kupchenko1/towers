using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// Cycle 4 (impl-plan): the `Run` dataRoot overload — the only sim change in
/// this story. Explicit data root wins; otherwise the repo-root walk is kept.
/// Per-file exception behavior asserted as-is (impl-plan Risk 3 / evaluator
/// note): missing map → `MapLoadException map_file_missing`; missing
/// enemies.json / waves → raw `FileNotFoundException` from File.ReadAllText.
/// </summary>
public class RunDataRootTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Float-exact tick driving (impl-plan pinned convention).</summary>
    private static void AdvanceTicks(Bloomfall.Sim.Run run, int ticks)
    {
        for (int i = 0; i < ticks; i++)
            run.Sim.Advance(TickClock.Dt);
    }

    [Fact]
    public void ExplicitDataRoot_ConstructsAndMarchesIdentically()
    {
        // M1-005 re-tune pins: 160 ticks → Sap 98, 0 enemies (#1 leaked at
        // tick 97; the next spawn's due is 240); 309 ticks → Sap 98, 1 enemy
        // (#2 spawned at 240, marching — 69 ticks × 5.0 t/s ≈ 5.75 tiles →
        // [12,5]). M3-001: arm wave 1 via BeginWave (fresh runs start
        // Scouting, frozen).
        var run = new Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.BeginWave();
        AdvanceTicks(run, 160);
        Assert.Equal(160, run.Sim.Tick);
        Assert.Equal(98, run.Sim.State.SapLevel);
        Assert.Empty(run.Sim.State.Enemies);

        AdvanceTicks(run, 149);
        Assert.Equal(309, run.Sim.Tick);
        Assert.Equal(98, run.Sim.State.SapLevel);
        Assert.Single(run.Sim.State.Enemies);
        Assert.Equal(2, run.Sim.State.Enemies[0].Id);
        Assert.Equal("cinderling", run.Sim.State.Enemies[0].TypeId);
        Assert.Equal(new Vec2i(12, 5), run.Sim.State.Enemies[0].Tile);
    }

    [Fact]
    public void NullDataRoot_KeepsRepoWalk()
    {
        // Regression guard: the original constructor path is unchanged.
        // M3-001: arm wave 1 via BeginWave (fresh runs start Scouting, frozen).
        var run = new Run(seed: 1234);
        run.Sim.BeginWave();
        AdvanceTicks(run, 1);
        Assert.Single(run.Sim.State.Enemies);
        Assert.Equal(new Vec2i(12, 0), run.Sim.State.Enemies[0].Tile);
    }

    [Fact]
    public void MissingMapFile_FailsFast_MapLoadException()
    {
        // Empty root with a maps/ directory but no heartwood.json — Run.cs
        // wraps FileNotFoundException into the MapLoadException contract.
        // (A root without even maps/ throws raw DirectoryNotFoundException
        // from File.ReadAllText — the same per-file behavior as enemies/waves.)
        string emptyRoot = Path.Combine(Path.GetTempPath(), "bloomfall-run-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(emptyRoot, "maps"));
        try
        {
            MapLoadException e = Assert.Throws<MapLoadException>(
                () => new Run(seed: 1234, dataRoot: emptyRoot));
            Assert.Equal("map_file_missing", e.RuleId);
        }
        finally
        {
            Directory.Delete(emptyRoot, recursive: true);
        }
    }

    [Fact]
    public void MissingEnemiesJson_ThrowsRawFileNotFoundException()
    {
        // Actual per-file behavior (Run.cs File.ReadAllText): no wrapping.
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-run-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        try
        {
            Assert.Throws<FileNotFoundException>(
                () => new Run(seed: 1234, dataRoot: root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void MissingWavesJson_ThrowsRawFileNotFoundException()
    {
        // maps + enemies present, no waves/heartwood.json → raw
        // FileNotFoundException (Run.cs waves File.ReadAllText).
        string root = Path.Combine(Path.GetTempPath(), "bloomfall-run-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "maps"));
        Directory.CreateDirectory(Path.Combine(root, "waves"));
        File.Copy(Path.Combine(GoldenDataDir, "maps", "heartwood.json"),
            Path.Combine(root, "maps", "heartwood.json"));
        File.Copy(Path.Combine(GoldenDataDir, "enemies.json"),
            Path.Combine(root, "enemies.json"));
        try
        {
            Assert.Throws<FileNotFoundException>(
                () => new Run(seed: 1234, dataRoot: root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}