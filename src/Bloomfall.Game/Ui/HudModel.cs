using System.Collections.Generic;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Waves;

namespace Bloomfall.Game.Ui;

/// <summary>
/// Pure HUD model (M3a-002 Cycle 1, ACs 1/2/9): headless-testable projections
/// over <see cref="RunState"/> — wallet strings, fertility meter band
/// resolution, wave/phase passthrough. Zero Godot types (M0-003): the thin
/// <see cref="Hud"/> node is a projection over these helpers.
/// <see cref="HudLabels"/> Format's 4-tuple is left intact.
/// </summary>
public static class HudModel
{
    /// <summary>
    /// Wallet labels (M1-001 naming rule: wallet "Sap:" ≠ Heartwood
    /// "Sap Level:" — two distinct pools, distinct labels).
    /// </summary>
    public static (string Sap, string Compost, string SapLevel) Wallets(RunState state) =>
        ($"Sap: {state.Sap.Amount}", $"Compost: {state.Compost.Amount}", $"Sap Level: {state.SapLevel}");

    /// <summary>
    /// Resolve a fertility value against the ordered bands table:
    /// first-match-wins over [min, max) — the first band with
    /// <c>value &lt; band.Max</c> wins; if no band matches (value exactly 1.0,
    /// or past the last max) the last band applies (fallthrough, last band
    /// inclusive of 1.0). Mirrors <see cref="FertilityMeter.GrowthMultiplier"/>
    /// (src/Bloomfall.Sim/Economy/FertilityMeter.cs:25-34) but also returns
    /// the band index. Pure table lookup; no transcendentals.
    /// </summary>
    public static (int BandIndex, double Multiplier) MeterBand(double value, IReadOnlyList<FertilityBand> bands)
    {
        if (bands.Count == 0)
            return (-1, 1.0);
        for (int i = 0; i < bands.Count; i++)
        {
            if (value < bands[i].Max)
                return (i, bands[i].GrowthMultiplier);
        }
        return (bands.Count - 1, bands[bands.Count - 1].GrowthMultiplier);
    }

    /// <summary>
    /// Band-marker tick x-positions for the fertility meter (M3a-002 BUG-01,
    /// AC 1): one tick per band boundary — <c>band.Max</c> of every band but
    /// the last, normalized to the last band's Max (the meter's full scale) —
    /// in meter pixels. Pure geometry shared with <c>Hud.BandMarkers._Draw</c>
    /// so the tick math is headless-testable (M0-003: no Control in xunit).
    /// Bands come from data/fertility.json — never hardcoded. Fewer than two
    /// bands or a degenerate full scale (last Max ≤ 0) → no ticks.
    /// </summary>
    public static IReadOnlyList<float> MeterMarkerXs(IReadOnlyList<FertilityBand> bands, float meterWidth)
    {
        List<float> xs = new();
        if (bands.Count < 2)
            return xs;
        double scale = bands[bands.Count - 1].Max; // full-scale boundary
        if (scale <= 0)
            return xs;
        for (int i = 0; i < bands.Count - 1; i++)
            xs.Add((float)(bands[i].Max / scale) * meterWidth);
        return xs;
    }

    /// <summary>Honest passthrough: <c>"Wave: {RunState.Wave}"</c> (AC 2).</summary>
    public static string WaveLabel(RunState state) => $"Wave: {state.Wave}";

    /// <summary>Honest passthrough: <c>"Phase: {RunState.Phase}"</c> (AC 2).</summary>
    public static string PhaseLabel(RunState state) => $"Phase: {state.Phase}";

    /// <summary>
    /// Wave preview text (M3a-002 Cycle 2, AC 3 / Q3 ruling): displays in
    /// Scouting + Tending; hidden (null) in Combat/Victory/Defeat — Combat
    /// hides it as the safer default. Format: line 1 <c>Wave: {N}</c> with a
    /// <c> (PRESSURE)</c> suffix when <see cref="WavePreview.Pressure"/>;
    /// line 2 <c>Sap: +{SapReward}</c>; then one line per vent
    /// <c>{VentId}: {count} {enemy}, ...</c> (composition entries joined
    /// ", "). Read-only projection over <see cref="WavePreview"/> (sim
    /// read-only, data/waves/heartwood.json untouched); no RNG, no
    /// transcendentals — pure string formatting.
    /// </summary>
    public static string? PreviewFor(RunPhase phase, WavePreview preview)
    {
        if (phase != RunPhase.Scouting && phase != RunPhase.Tending)
            return null;

        string header = preview.Pressure
            ? $"Wave: {preview.WaveNumber} (PRESSURE)"
            : $"Wave: {preview.WaveNumber}";
        List<string> lines = new()
        {
            header,
            $"Sap: +{preview.SapReward}",
        };
        foreach (VentPreview vent in preview.Vents)
        {
            List<string> entries = new();
            foreach ((string enemyId, int count) in vent.Composition)
                entries.Add($"{count} {enemyId}");
            lines.Add($"{vent.VentId}: {string.Join(", ", entries)}");
        }
        return string.Join("\n", lines);
    }

    /// <summary>
    /// One tool belt slot (M3a-002 Cycle 3, AC 4): tool id, display name from
    /// data/tools.json <c>name</c> (ToolDef carries no Name), cooldown seconds
    /// remaining, selection-highlight flag. Read-only projection — no RNG, no
    /// transcendentals.
    /// </summary>
    public sealed record BeltSlot(string ToolId, string Name, double CooldownSeconds, bool Selected);

    /// <summary>
    /// Tool belt projection (M3a-002 Cycle 3, AC 4): one slot per <paramref name="toolOrder"/>
    /// entry (data/tools.json array order). <c>CooldownSeconds</c> reads
    /// <see cref="RunState.ToolCooldowns"/> — 0 or a missing key means ready;
    /// the sim freezes cooldowns outside Combat (Sim.cs:1227 strict Combat gate,
    /// M2-002), so a parked Tending belt honestly shows the frozen value.
    /// <c>Selected</c> highlights exactly the slot matching
    /// <paramref name="selectedToolId"/> (InputMapper.SelectedToolId — null by
    /// default per M1-004, so no slot highlights). Pure list build; sim and
    /// data/tools.json read-only.
    /// </summary>
    public static IReadOnlyList<BeltSlot> Belt(
        IReadOnlyList<string> toolOrder,
        IReadOnlyDictionary<string, string> names,
        IReadOnlyDictionary<string, double> cooldowns,
        string? selectedToolId)
    {
        List<BeltSlot> slots = new(toolOrder.Count);
        foreach (string id in toolOrder)
        {
            double cooldownSeconds = cooldowns.TryGetValue(id, out double seconds) ? seconds : 0;
            slots.Add(new BeltSlot(id, names[id], cooldownSeconds, selectedToolId != null && id == selectedToolId));
        }
        return slots;
    }

    /// <summary>
    /// Soil tint for a fertility band (M3a-002 Cycle 4, AC 5): band index +
    /// growth multiplier (same first-match-wins resolution as
    /// <see cref="MeterBand"/>) plus the view-layer hue for that band. Pure
    /// table lookup — no RNG, no transcendentals.
    /// </summary>
    public sealed record SoilTint(int BandIndex, double Multiplier, string Hue);

    // View-layer tuning constants (Q5 ruling: GDD pins no colors — identity/
    // stability only). One hue per band, sandy → dark loam → lush progression;
    // same band always maps to the same hue (stability). BUG-07 (QA loop 2,
    // TC-07 e): band 1 cooled from the warm brown "#8b5a2b" (sRGB R−G = 49 →
    // ≈ +24/255 encoded R bias through the 0.5-alpha tint overlay) to the
    // olive "#7d7a30" (R−G = 3): QA measured the soil ember-warm (R−G = 43
    // fog-on vs the < 8 bar) — the tint hue was the dominant contributor.
    // BUG-10 (QA loop 3, TC-07 e): the olive still left soil R−G = 16.0 ≥ 8
    // fog-on — the warm fog (R−G = 0.22) re-adds ≈ +9 R bias over the 7.1
    // rig+tint floor. Band 1 pushed G-dominant: "#6e7a30" (olive-green,
    // sRGB R−G = −12 → −6/255 encoded tint contribution vs +1.5 old, Δ −7.5),
    // paired with the R-cooled FogLightColor (Boot.cs, R−G 0.22 → 0.12):
    // expected soil R−G fog-on ≈ 16.0 − 7.5 − 4.1 ≈ 4.4 < 8. Ladder identity
    // kept: luminance band 0 (0.64) > band 1 (0.43) > band 2 (0.29), all 5
    // hues distinct (SoilTintTests pins).
    // VIS-002 cycle 4 (AC 3, Multiply rework): band 3 darkened
    // "#3e6b1f" → "#355c1b" (hue-preserving: 95.53° → 96.00°) to separate the
    // green cluster (bands 1/3/4 — ux-spec readability flag) under the Multiply
    // blend: pair 3/4 Rec.709 ΔLum 0.0288 → 0.0603 and pair 1/3 0.0581 → 0.0896
    // (floor 0.04); hue distances 26.27° (1/3) / 43.57° (3/4) ≥ 12°. Band 1
    // untouched (BUG-10 R−G = −12 ≤ 0); the lum band 0 (0.3661) > band 1
    // (0.1745) > band 2 (0.0727) ladder is untouched; lane-vs-base multiply Δ
    // band 3 = 43.06/255 ≥ 8 (BandSeparationTests conventions).
    private static readonly string[] SoilHues = { "#b0a18c", "#6e7a30", "#5c4a1e", "#355c1b", "#1e7a3c" };
    private const string SoilHueFallback = "#b0a18c";

    /// <summary>
    /// Resolve a fertility value to its soil tint (M3a-002 Cycle 4, AC 5):
    /// <see cref="BandIndex"/>/<see cref="SoilTint.Multiplier"/> mirror
    /// <see cref="MeterBand"/> (first-match-wins over [min, max), last-band
    /// fallthrough — identical to <see cref="FertilityMeter.GrowthMultiplier"/>,
    /// so the HUD tint and the sim multiplier can never disagree);
    /// <see cref="SoilTint.Hue"/> is the named tuning constant for the band.
    /// Empty bands → <c>(-1, 1.0, fallback hue)</c>, matching MeterBand's
    /// existing convention. Bands come from data/fertility.json — never
    /// hardcoded; hues are the only view-layer constants.
    /// </summary>
    public static SoilTint SoilTintFor(double value, IReadOnlyList<FertilityBand> bands)
    {
        (int bandIndex, double multiplier) = MeterBand(value, bands);
        string hue = bandIndex >= 0 && bandIndex < SoilHues.Length ? SoilHues[bandIndex] : SoilHueFallback;
        return new SoilTint(bandIndex, multiplier, hue);
    }

    /// <summary>
    /// Overlay panel kind (M3a-002 Cycle 6, AC 7): one overlay kind per run
    /// phase — the three non-terminal phases show no overlay, the two
    /// terminal phases each show theirs.
    /// </summary>
    public enum OverlayKind { None, Victory, Defeat }

    /// <summary>
    /// Overlay panel content (M3a-002 Cycle 6, AC 7): kind + title/body
    /// strings. Terminal overlays carry non-empty title/body (tests pin
    /// non-whitespace); None panels carry empty strings.
    /// </summary>
    public sealed record Overlay(OverlayKind Kind, string Title, string Body);

    /// <summary>
    /// Pure phase→overlay mapping (M3a-002 Cycle 6, AC 7 / Q4 ruling):
    /// Scouting/Combat/Tending → <see cref="OverlayKind.None"/>;
    /// Victory → <see cref="OverlayKind.Victory"/>;
    /// Defeat → <see cref="OverlayKind.Defeat"/>. The sim's own transitions
    /// (wave-12 terminality Sim.cs:1156-1158, SapLevel≤0 Defeat Sim.cs:1182-1183)
    /// are already sim-tested — this is a read-only projection over
    /// <see cref="RunState.Phase"/>; Godot panels + back action are Cycle 7.
    /// No RNG, no transcendentals.
    /// </summary>
    public static Overlay OverlayFor(RunPhase phase) => phase switch
    {
        RunPhase.Victory => new Overlay(
            OverlayKind.Victory,
            "Victory — the Heartwood blooms",
            "All 12 waves held and the Heartwood stands. Replay the run, or head back to scouting for a fresh attempt."),
        RunPhase.Defeat => new Overlay(
            OverlayKind.Defeat,
            "Defeat — the Heartwood withered",
            "Sap level drained to zero and the Heartwood failed. Try a new run with a different tool and graft strategy."),
        _ => new Overlay(OverlayKind.None, string.Empty, string.Empty),
    };

    /// <summary>
    /// Full displayed-HUD snapshot (M3a-002 Cycle 7, AC 8): every field the
    /// Hud renders, as plain values — the cached-last-values diff unit. Sap /
    /// Compost are wallet amounts (M1-001 distinct pools); SapLevel is the
    /// Heartwood pool. FertilityValue + resolved band index are both stored
    /// (band markers). Tick is <c>long</c> (<see cref="Sim.Tick"/> is long;
    /// Hud labels cast to int — convention kept). Preview is null in
    /// Combat/Victory/Defeat (<see cref="PreviewFor"/>). Belt slots are the
    /// cycle-3 <see cref="BeltSlot"/> records; rot tiles are projected to
    /// <see cref="Vec2i"/> (pure readonly record struct — value equality;
    /// <c>RotTile</c> is a class without value equality).
    /// </summary>
    public sealed record HudSnapshot(
        int Sap,
        int Compost,
        int SapLevel,
        double FertilityValue,
        int FertilityBand,
        int Wave,
        long Tick,
        RunPhase Phase,
        string? Preview,
        IReadOnlyList<BeltSlot> Belt,
        IReadOnlyList<Vec2i> RotTiles,
        OverlayKind Overlay);

    /// <summary>
    /// True when any displayed value differs (M3a-002 Cycle 7, AC 8): scalar
    /// fields compared directly; preview compared null-safe (string equality
    /// handles nulls); belt and rot lists compared count + element-wise
    /// (<see cref="BeltSlot"/> record / <see cref="Vec2i"/> struct value
    /// equality) — NOT record Equals, whose list members would compare by
    /// reference. Pure diff; no RNG, no transcendentals.
    /// </summary>
    public static bool NeedsUpdate(HudSnapshot prev, HudSnapshot cur)
    {
        if (prev.Sap != cur.Sap) return true;
        if (prev.Compost != cur.Compost) return true;
        if (prev.SapLevel != cur.SapLevel) return true;
        if (prev.FertilityValue != cur.FertilityValue) return true;
        if (prev.FertilityBand != cur.FertilityBand) return true;
        if (prev.Wave != cur.Wave) return true;
        if (prev.Tick != cur.Tick) return true;
        if (prev.Phase != cur.Phase) return true;
        if (prev.Preview != cur.Preview) return true; // string == is null-safe
        if (prev.Overlay != cur.Overlay) return true;
        if (!SameBelt(prev.Belt, cur.Belt)) return true;
        return !SameRotTiles(prev.RotTiles, cur.RotTiles);
    }

    private static bool SameBelt(IReadOnlyList<BeltSlot>? a, IReadOnlyList<BeltSlot>? b)
    {
        if (a is null || b is null)
            return ReferenceEquals(a, b);
        if (a.Count != b.Count)
            return false;
        for (int i = 0; i < a.Count; i++)
            if (!a[i].Equals(b[i])) // BeltSlot record value equality
                return false;
        return true;
    }

    private static bool SameRotTiles(IReadOnlyList<Vec2i>? a, IReadOnlyList<Vec2i>? b)
    {
        if (a is null || b is null)
            return ReferenceEquals(a, b);
        if (a.Count != b.Count)
            return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i] != b[i]) // Vec2i readonly record struct value equality
                return false;
        return true;
    }
}
