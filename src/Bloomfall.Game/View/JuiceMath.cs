using System;

namespace Bloomfall.Game.View;

/// <summary>
/// VIS-004 juice-pass pure view math (impl-plan Cycle 1, AC 6): breathing
/// idle scale, stage-swap pop, death→pile morph curves, hit flash, and
/// tracer length/yaw. Static class, ZERO Godot types — plain floats plus one
/// small record <see cref="TracerTransform"/> (ViewMath pattern). Phase seeds
/// are integer mixes of entity coordinates/ids — no System.Random, no new RNG
/// streams; sin/atan2 are view presentation only (ViewMath precedent), never
/// rule code. Pinned presentation constants per impl-plan Cycle 1.
/// </summary>
public static class JuiceMath
{
    /// <summary>Breathing idle amplitude: scale oscillates within ±A of 1.</summary>
    public const float BreatheAmplitude = 0.04f;

    /// <summary>Breathing idle period in seconds (one full scale cycle).</summary>
    public const float BreathePeriodSeconds = 2.4f;

    /// <summary>Stage-swap pop duration in seconds.</summary>
    public const float PopDurationSeconds = 0.25f;

    /// <summary>Stage-swap pop overshoot above 1.0 at the curve peak.</summary>
    public const float PopOvershoot = 0.25f;

    /// <summary>Death→corpse-pile morph duration in seconds.</summary>
    public const float MorphDurationSeconds = 0.35f;

    /// <summary>Hit flash duration in seconds (intensity 1 → 0).</summary>
    public const float FlashDurationSeconds = 0.12f;

    /// <summary>Combined tracer output: clamped length + flight yaw (radians).</summary>
    public sealed record TracerTransform(float Length, float YawRadians);

    private const float TwoPi = 6.2831853f; // 2π, pinned view constant

    /// <summary>
    /// Deterministic per-entity phase seed in [0, 1) from tile coords:
    /// integer mix (x·73856093 ⊕ y·19349663) → fmix32 avalanche → mod 1e6.
    /// Stable (same input → same seed), distinct entities → distinct seeds
    /// (no unison pulsing). No System.Random, no RNG streams.
    /// </summary>
    public static float PhaseSeed(int x, int y)
    {
        uint h = (uint)(x * 73856093) ^ ((uint)y * 19349663);
        return FmixSeed(h);
    }

    /// <summary>
    /// Deterministic per-entity phase seed in [0, 1) from an entity id
    /// (Enemy.Id is int): integer mix (id·2654435761) → fmix32 avalanche →
    /// mod 1e6. Stable and distinct per id.
    /// </summary>
    public static float PhaseSeed(int id)
    {
        uint h = (uint)id * 2654435761u;
        return FmixSeed(h);
    }

    /// <summary>
    /// fmix32 avalanche (bijective on uint32) then map to [0, 1) via
    /// (h mod 1e6) / 1e6 — distinct mixed values stay distinct for the
    /// small entity sets views use.
    /// </summary>
    private static float FmixSeed(uint h)
    {
        h ^= h >> 16;
        h *= 0x7feb352d;
        h ^= h >> 15;
        h *= 0x846ca68b;
        h ^= h >> 16;
        return (h % 1_000_000u) / 1_000_000f;
    }

    /// <summary>
    /// AC 1 breathing idle: scale = 1 + A·sin(2π·(t/period + seed)) for
    /// anim-time <paramref name="animTime"/> seconds and per-entity
    /// <paramref name="phaseSeed"/> ∈ [0, 1). Bounds [1−A, 1+A], period
    /// <see cref="BreathePeriodSeconds"/>, phase-offset distinct seeds →
    /// no unison pulsing.
    /// </summary>
    public static float BreatheScale(float animTime, float phaseSeed) =>
        1f + BreatheAmplitude * MathF.Sin(TwoPi * (animTime / BreathePeriodSeconds + phaseSeed));

    /// <summary>
    /// AC 2 stage-swap pop: progress t ∈ [0, 1] over
    /// <see cref="PopDurationSeconds"/> seconds; overshoots then settles to
    /// exactly 1 at both endpoints — 1 + PopOvershoot·sin(π·t)·(1 − t)
    /// (peaks ≈ 1.1427 at t ≈ 0.4).
    /// </summary>
    public static float PopScale(float t) =>
        1f + PopOvershoot * MathF.Sin(MathF.PI * t) * (1f - t);

    /// <summary>
    /// AC 3 morph easing: normalized progress t ∈ [0, 1] → smoothstep
    /// t²·(3 − 2t), monotonic 0 → 1 with exact endpoints. Shared by
    /// <see cref="GhostScale"/>/<see cref="GhostAlpha"/>/<see cref="PileGrow"/>.
    /// </summary>
    public static float MorphT(float t) => t * t * (3f - 2f * t);

    /// <summary>
    /// AC 3 ghost shrink: corpse-ghost scale 1 → 0 over the morph
    /// (1 − MorphT(t)), monotonic non-increasing, exact endpoints.
    /// </summary>
    public static float GhostScale(float t) => 1f - MorphT(t);

    /// <summary>
    /// AC 3 ghost fade: corpse-ghost alpha 1 → 0 over the morph
    /// (1 − MorphT(t)), monotonic non-increasing, exact endpoints.
    /// </summary>
    public static float GhostAlpha(float t) => 1f - MorphT(t);

    /// <summary>
    /// AC 3 pile grow: corpse-pile rise 0 → 1 over the morph (smoothstep),
    /// monotonic non-decreasing, exact endpoints.
    /// </summary>
    public static float PileGrow(float t) => MorphT(t);

    /// <summary>
    /// AC hit flash: intensity 1 → 0 linearly over
    /// <see cref="FlashDurationSeconds"/> SECONDS (not normalized),
    /// clamped to [0, 1] — never negative past the flash end.
    /// </summary>
    public static float FlashIntensity(float tSeconds) =>
        Math.Clamp(1f - tSeconds / FlashDurationSeconds, 0f, 1f);

    /// <summary>
    /// AC 4 tracer length: clamped travelled distance ∈ [0, max] — zero or
    /// negative travel → 0, over max → max.
    /// </summary>
    public static float TracerLength(float travelled, float max) =>
        Math.Clamp(travelled, 0f, max);

    /// <summary>
    /// AC 4 tracer yaw: flight direction angle atan2(toY − fromY,
    /// toX − fromX) in radians (pure floats — no Vector2).
    /// </summary>
    public static float TracerYaw(float fromX, float fromY, float toX, float toY) =>
        MathF.Atan2(toY - fromY, toX - fromX);

    /// <summary>
    /// AC 4 combined tracer: <see cref="TracerLength"/> of the travelled
    /// distance against <paramref name="max"/> plus <see cref="TracerYaw"/>
    /// of the from→to flight direction.
    /// </summary>
    public static TracerTransform Tracer(
        float travelled, float max, float fromX, float fromY, float toX, float toY) =>
        new(TracerLength(travelled, max), TracerYaw(fromX, fromY, toX, toY));
}