using Bloomfall.Game.View;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// VIS-004 Cycle 1 (impl-plan): JuiceMath pure-helper contract — AC 6 (pure
/// math, zero Godot types) plus the formulas for AC 1 (breathing), AC 2 (pop),
/// AC 3 (morph curves), AC 4 (tracer). Pinned API contract for the GREEN
/// half — `src/Bloomfall.Game/View/JuiceMath.cs`, static class, plain floats +
/// one small record `TracerTransform(float Length, float YawRadians)`:
///
///   PhaseSeed(int x, int y) / PhaseSeed(int id)  → float in [0, 1)
///   BreatheScale(animTime, phaseSeed)            → 1 + A·sin(2π·(t/period + seed))
///   PopScale(t)  (t ∈ [0,1] pop progress)        → overshoots, settles to exactly 1
///   MorphT(t) / GhostScale(t) / GhostAlpha(t) / PileGrow(t)
///                                                  (t = normalized morph progress ∈ [0,1])
///   FlashIntensity(tSeconds)                     → 1 → 0 over FlashDurationSeconds, clamped ≥ 0
///   TracerLength(travelled, max)                 → clamp(travelled, 0, max)
///   TracerYaw(fromX, fromY, toX, toY)            → atan2(toY − fromY, toX − fromX)
///   Tracer(travelled, max, fromX, fromY, toX, toY) → TracerTransform(Length, YawRadians)
///
/// Pinned presentation constants (impl-plan Cycle 1): BreatheAmplitude 0.04,
/// BreathePeriodSeconds 2.4, PopDurationSeconds 0.25, PopOvershoot 0.25,
/// MorphDurationSeconds 0.35, FlashDurationSeconds 0.12.
/// </summary>
public class JuiceMathTests
{
    private const float Eps = 1e-5f;

    // ---- AC 6 / phase seeds: per-entity deterministic offset, no unison ----

    [Fact]
    public void PhaseSeed_DiffersPerEntity_IsStable()
    {
        // Stability: same input → same seed (integer mix of tile coords /
        // enemy id — no System.Random, no new RNG streams).
        Assert.Equal(JuiceMath.PhaseSeed(12, 8), JuiceMath.PhaseSeed(12, 8));
        Assert.Equal(JuiceMath.PhaseSeed(3, 4), JuiceMath.PhaseSeed(3, 4));
        Assert.Equal(JuiceMath.PhaseSeed(42), JuiceMath.PhaseSeed(42)); // enemy Id is int (Entities/Enemy.cs)

        // Range [0, 1).
        foreach (var (x, y) in new (int, int)[] { (0, 0), (12, 8), (23, 0), (31, 17), (-5, 9) })
        {
            float s = JuiceMath.PhaseSeed(x, y);
            Assert.True(s >= 0f && s < 1f, $"PhaseSeed({x}, {y}) = {s} outside [0, 1)");
        }
        foreach (int id in new[] { 0, 1, 7, 42, 1000 })
        {
            float s = JuiceMath.PhaseSeed(id);
            Assert.True(s >= 0f && s < 1f, $"PhaseSeed(id {id}) = {s} outside [0, 1)");
        }

        // Distinct entities → distinct seeds (no unison pulsing possible).
        Assert.NotEqual(JuiceMath.PhaseSeed(0, 0), JuiceMath.PhaseSeed(1, 0));
        Assert.NotEqual(JuiceMath.PhaseSeed(0, 0), JuiceMath.PhaseSeed(0, 1));
        Assert.NotEqual(JuiceMath.PhaseSeed(3, 4), JuiceMath.PhaseSeed(4, 3));
        Assert.NotEqual(JuiceMath.PhaseSeed(7), JuiceMath.PhaseSeed(8));
        var tileSeeds = new HashSet<float>();
        foreach (var (x, y) in new (int, int)[] { (0, 0), (1, 0), (0, 1), (2, 3), (12, 8), (23, 0), (31, 17), (5, 5) })
            tileSeeds.Add(JuiceMath.PhaseSeed(x, y));
        Assert.Equal(8, tileSeeds.Count); // all 8 distinct tiles → 8 distinct seeds
        var idSeeds = new HashSet<float>();
        for (int id = 0; id < 10; id++) idSeeds.Add(JuiceMath.PhaseSeed(id));
        Assert.Equal(10, idSeeds.Count);
    }

    // ---- AC 1: breathing idle scale ----

    [Fact]
    public void BreatheScale_StaysWithinAmplitude_IsPeriodic_PhaseOffset()
    {
        Assert.Equal(0.04f, JuiceMath.BreatheAmplitude);
        Assert.Equal(2.4f, JuiceMath.BreathePeriodSeconds);
        float a = JuiceMath.BreatheAmplitude;

        // Bounds: BreatheScale(t, seed) ∈ [1−A, 1+A] for a full multi-period
        // sweep at several phase seeds.
        foreach (float seed in new[] { 0f, 0.25f, 0.5f, 0.75f })
        {
            for (float t = 0f; t <= 5f; t += 0.05f)
            {
                float s = JuiceMath.BreatheScale(t, seed);
                Assert.True(s >= 1f - a - Eps && s <= 1f + a + Eps,
                    $"BreatheScale({t}, {seed}) = {s} outside [{1 - a}, {1 + a}]");
            }
        }

        // Periodicity: BreatheScale(t + period, seed) == BreatheScale(t, seed).
        foreach (float t in new[] { 0.3f, 1.7f, 4.2f })
        {
            Assert.Equal(JuiceMath.BreatheScale(t, 0.3f),
                JuiceMath.BreatheScale(t + JuiceMath.BreathePeriodSeconds, 0.3f), 4);
        }

        // Phase offset: two different seeds give different scales at the same
        // time (the whole point of the per-entity seed — no unison pulsing).
        Assert.NotEqual(JuiceMath.BreatheScale(0.7f, 0f), JuiceMath.BreatheScale(0.7f, 0.5f));
        Assert.NotEqual(JuiceMath.BreatheScale(1.1f, 0.25f), JuiceMath.BreatheScale(1.1f, 0.75f));
    }

    // ---- AC 2: stage-swap pop — overshoot then settle to exactly 1 ----

    [Fact]
    public void PopScale_OverShootsThenSettlesExactlyToOne()
    {
        Assert.Equal(0.25f, JuiceMath.PopDurationSeconds);
        Assert.Equal(0.25f, JuiceMath.PopOvershoot);

        // Endpoints exact: PopScale(0) == 1, PopScale(1) == 1 exactly.
        Assert.Equal(1f, JuiceMath.PopScale(0f));
        Assert.Equal(1f, JuiceMath.PopScale(1f));

        // Overshoot: max over t ∈ (0,1) > 1 + 0.05 (pinned formula
        // 1 + PopOvershoot·sin(π·t)·(1 − t) peaks ≈ 1.1427 at t ≈ 0.4).
        float max = float.NegativeInfinity;
        for (float t = 0.05f; t <= 0.95f; t += 0.05f)
            max = MathF.Max(max, JuiceMath.PopScale(t));
        Assert.True(max > 1f + 0.05f, $"PopScale max over (0,1) = {max}, expected > 1.05");
    }

    // ---- AC 3: death → corpse-pile morph curves ----

    [Fact]
    public void MorphCurve_GhostShrinkFadeMonotonic_PileGrowRises()
    {
        Assert.Equal(0.35f, JuiceMath.MorphDurationSeconds);
        Assert.Equal(0.12f, JuiceMath.FlashDurationSeconds);

        // t = normalized morph progress ∈ [0, 1].
        const float step = 0.05f;

        // MorphT: monotonic non-decreasing 0 → 1, endpoints exact.
        Assert.Equal(0f, JuiceMath.MorphT(0f));
        Assert.Equal(1f, JuiceMath.MorphT(1f));
        float prev = float.NegativeInfinity;
        for (float t = 0f; t <= 1f; t += step)
        {
            float m = JuiceMath.MorphT(t);
            Assert.True(m >= prev - Eps && m >= 0f && m <= 1f,
                $"MorphT({t}) = {m} not monotonic in [0,1] (prev {prev})");
            prev = m;
        }

        // GhostScale / GhostAlpha: monotonic non-increasing 1 → 0, endpoints exact.
        Assert.Equal(1f, JuiceMath.GhostScale(0f));
        Assert.Equal(0f, JuiceMath.GhostScale(1f));
        Assert.Equal(1f, JuiceMath.GhostAlpha(0f));
        Assert.Equal(0f, JuiceMath.GhostAlpha(1f));
        prev = float.PositiveInfinity;
        for (float t = 0f; t <= 1f; t += step)
        {
            float gs = JuiceMath.GhostScale(t);
            float ga = JuiceMath.GhostAlpha(t);
            Assert.True(gs <= prev + Eps && gs >= 0f && gs <= 1f,
                $"GhostScale({t}) = {gs} not monotonic non-increasing in [0,1] (prev {prev})");
            Assert.True(ga <= prev + Eps && ga >= 0f && ga <= 1f,
                $"GhostAlpha({t}) = {ga} not monotonic non-increasing in [0,1] (prev {prev})");
        }

        // PileGrow: monotonic non-decreasing 0 → 1, endpoints exact.
        Assert.Equal(0f, JuiceMath.PileGrow(0f));
        Assert.Equal(1f, JuiceMath.PileGrow(1f));
        prev = float.NegativeInfinity;
        for (float t = 0f; t <= 1f; t += step)
        {
            float p = JuiceMath.PileGrow(t);
            Assert.True(p >= prev - Eps && p >= 0f && p <= 1f,
                $"PileGrow({t}) = {p} not monotonic in [0,1] (prev {prev})");
            prev = p;
        }

        // FlashIntensity: t in SECONDS, 1 → 0 over FlashDurationSeconds,
        // clamped non-negative beyond.
        Assert.Equal(1f, JuiceMath.FlashIntensity(0f));
        Assert.Equal(0f, JuiceMath.FlashIntensity(JuiceMath.FlashDurationSeconds));
        Assert.Equal(0f, JuiceMath.FlashIntensity(2f * JuiceMath.FlashDurationSeconds)); // clamped, never negative
        prev = float.PositiveInfinity;
        for (float t = 0f; t <= JuiceMath.FlashDurationSeconds; t += JuiceMath.FlashDurationSeconds / 4f)
        {
            float f = JuiceMath.FlashIntensity(t);
            Assert.True(f <= prev + Eps && f >= 0f && f <= 1f,
                $"FlashIntensity({t}) = {f} not monotonic non-increasing in [0,1] (prev {prev})");
            prev = f;
        }
    }

    // ---- AC 4: tracer — length clamp + yaw alignment ----

    [Fact]
    public void Tracer_LengthClamped_YawAligned_ZeroAndUnitCases()
    {
        // TracerLength clamps travelled to [0, max]; zero distance → 0.
        Assert.Equal(0f, JuiceMath.TracerLength(0f, 10f));    // zero-distance → 0
        Assert.Equal(0f, JuiceMath.TracerLength(-3f, 10f));   // negative → 0
        Assert.Equal(4.5f, JuiceMath.TracerLength(4.5f, 10f)); // inside → unchanged
        Assert.Equal(10f, JuiceMath.TracerLength(11f, 10f));  // over max → max

        // TracerYaw = atan2 of the flight direction; unit-length cases pin the
        // angle (from (0,0), to (1,0) → 0; to (0,1) → π/2; to (1,1) → π/4).
        Assert.Equal(0f, JuiceMath.TracerYaw(0f, 0f, 1f, 0f), 6);
        Assert.Equal(MathF.PI / 2f, JuiceMath.TracerYaw(0f, 0f, 0f, 1f), 6);
        Assert.Equal(MathF.PI / 4f, JuiceMath.TracerYaw(0f, 0f, 1f, 1f), 6);
        Assert.Equal(MathF.PI, JuiceMath.TracerYaw(0f, 0f, -1f, 0f), 6);
        // Off-origin case: (2,3) → (5,7) is direction (4,3), atan2(4,3) ≈ 0.9272952.
        Assert.Equal(0.9272952f, JuiceMath.TracerYaw(2f, 3f, 5f, 7f), 6);

        // TracerTransform record shape pinned: fields .Length / .YawRadians,
        // positional ctor (float, float) in that order.
        JuiceMath.TracerTransform pinned = new(2.5f, 0.5f);
        Assert.Equal(2.5f, pinned.Length);
        Assert.Equal(0.5f, pinned.YawRadians);

        // Combined: Tracer(12, 10, (0,0) → (4,3)) → length clamped to max 10,
        // yaw = atan2(3, 4) ≈ 0.6435011.
        JuiceMath.TracerTransform t = JuiceMath.Tracer(12f, 10f, 0f, 0f, 4f, 3f);
        Assert.Equal(10f, t.Length);
        Assert.Equal(0.6435011f, t.YawRadians, 6);
    }
}