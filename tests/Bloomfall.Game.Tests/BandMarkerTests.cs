using Bloomfall.Game.Ui;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// BUG-01 fix (step 6b TC-02 / AC 1): the fertility meter's band markers
/// rendered invisibly — the <c>BandMarkers</c> Control was never sized
/// (Size = (0,0)), collapsing every boundary tick to a zero-length segment.
/// The fix gets a pure, headless-testable seam: <see cref="HudModel.MeterMarkerXs"/>
/// computes the tick x-positions from the data-loaded bands + meter width
/// (the same math Hud.BandMarkers._Draw uses), so the geometry is pinned here
/// without a scene tree (M0-003 — no Control/Node2D in xunit). The Control
/// sizing itself is verified via the GUI pixel criterion (TC-02 re-run).
/// </summary>
public class BandMarkerTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    // Hud layout constants (presentation-only, src/Bloomfall.Game/Ui/Hud.cs):
    // meter is 360×28 px at screen x=396 (top center of the 1152×648 window).
    private const float MeterWidth = 360f;
    private const float MeterX = 396f;

    [Fact]
    public void MeterMarkerXs_DataBands_TC02Pin()
    {
        // AC 1 / TC-02 pin: one tick per band boundary (band.Max of every band
        // but the last, normalized to the last band's Max = full scale). Bands
        // from data/fertility.json via run.Sim.FertilityBands — never hardcoded.
        Run run = new(1234, GoldenDataDir);
        IReadOnlyList<FertilityBand> bands = run.Sim.FertilityBands;
        Assert.Equal(5, bands.Count); // 0–0.2, 0.2–0.4, 0.4–0.6, 0.6–0.8, 0.8–1.0

        IReadOnlyList<float> xs = HudModel.MeterMarkerXs(bands, MeterWidth);

        // 5 bands → 4 boundary ticks at 0.2/0.4/0.6/0.8 of full scale 1.0.
        Assert.Equal(4, xs.Count);
        float[] expectedRelative = { 72f, 144f, 216f, 288f }; // boundary × 360
        for (int i = 0; i < expectedRelative.Length; i++)
            Assert.Equal(expectedRelative[i], xs[i], 3); // float-cast tolerance

        // TC-02 screen pin: white tick pixels at screen x ∈ {468, 540, 612, 684}.
        float[] expectedScreen = { 468f, 540f, 612f, 684f }; // MeterX + relative
        for (int i = 0; i < expectedScreen.Length; i++)
            Assert.Equal(expectedScreen[i], MeterX + xs[i], 3);
    }

    [Fact]
    public void MeterMarkerXs_EdgeCases()
    {
        // Synthetic bands — pure math, no data needed.
        IReadOnlyList<FertilityBand> two = new FertilityBand[]
        {
            new(0.0, 0.5, 1.0),
            new(0.5, 1.0, 2.0),
        };
        IReadOnlyList<float> xs = HudModel.MeterMarkerXs(two, 200f);
        Assert.Single(xs);
        Assert.Equal(100f, xs[0], 3); // 0.5 / 1.0 × 200

        // Fewer than 2 bands → no boundaries → no ticks.
        Assert.Empty(HudModel.MeterMarkerXs(Array.Empty<FertilityBand>(), MeterWidth));
        Assert.Empty(HudModel.MeterMarkerXs(new[] { new FertilityBand(0.0, 1.0, 1.0) }, MeterWidth));

        // Degenerate full scale (last band Max ≤ 0) → no ticks, no division by zero.
        Assert.Empty(HudModel.MeterMarkerXs(
            new[] { new FertilityBand(0.0, 0.0, 1.0), new FertilityBand(0.0, 0.0, 2.0) }, MeterWidth));
    }
}