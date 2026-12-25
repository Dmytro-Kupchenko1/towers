using System;
using System.Collections;
using System.Reflection;
using System.Text.Json;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Grid;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-005 Cycle 1 (AC 1, AC 9 data half): dream data pins + catalog/modifier
/// type surface.
/// - <c>Data_ThreeDreamsTwoOptions_AppendixB</c> — data/dreams/heartwood.json is
///   populated per GDD Appendix B: exactly 3 dreams (ids/after_wave/texts per D6),
///   2 options (A/B) each, effect types/values verbatim per AC 1. The stub
///   ("dreams": []) is red for exactly this reason until GREEN populates it.
/// - <c>Data_EffectIdsResolveInRunModifiers</c> — every effect type in data is in
///   the ten pinned effect ids (D6) and maps to a RunModifiers member (D8) or the
///   pinned immediate mutation (sap_grant, D11). Red while RunModifiers does not
///   exist / data has no effects (plan Cycle 1).
/// - <c>RunModifiers_Defaults</c> — D4 defaults: FeralCap 3, SoloistRewriteCount 3,
///   SoloistSeedPayout 3; everything else zero/false (D8).
/// - <c>DreamScript_LoadFailsFast</c> — malformed/missing file → MapLoadException
///   with the M0-001 message convention "{FilePath}: [{RuleId}] {Field} — {detail}".
/// RunModifiers/DreamScript are resolved reflectively (they do not exist yet in
/// Cycle 1's RED state), so every test is runtime-red, not compile-red; GREEN's
/// types (names pinned by D8/D9) make them pass without test edits.
///
/// Cycle 2 (AC 2/AC 3): pending-dream consumption (D10) + the ChooseDream
/// command seam (D7) + the ReadyCommand DreamPending gate (D1). The same
/// reflection trick keeps these runtime-red while the Cycle-2 surface is
/// absent: <c>GameCommandChooseDream</c>/<c>DreamRejection</c>/<c>DreamOutcome</c>
/// (Bloomfall.Sim.Core, GameCommandDream.cs), <c>Sim.ChooseDream</c>,
/// <c>RunState.PendingDreamId</c>/<c>DreamChoices</c>, and the new
/// <c>ReadyRejection.DreamPending</c> member (compared via its name). The
/// wave-driving harness mirrors WaveDirectorTests (golden-map data root,
/// seed 1234, SapTricklePerSecond = 0, leak-only parks, ArmSapLevel on
/// waves 5+) and drives with the ungated internal <c>sim.Ready()</c> (D1).
///
/// Cycle 3 (AC 4/AC 5): effect pins for all six dream options + the feral
/// cap. Each test resets the STATIC RunModifiers members to their D4
/// defaults before driving (statics leak across tests in-process — cycle-1
/// orchestrator gotcha) and resets again after, so the cycle-1/2 pins
/// (RunModifiers_Defaults) stay order-independent. The assertions pin the
/// D11 application: sap_grant → immediate <c>State.Sap.Grant</c> wallet
/// (120 → 140), fertility_start_shift → immediate <c>Fertility.Add</c>
/// (0.2 → 0.3) + FertilityStartShift 0.10 (D2), sap_level_bonus → immediate
/// SapLevel +15 + HeartwoodSapLevelBonus 15, the rest modifier-only; any
/// soloist effect sets EnragedSoloist. RED while ChooseDream only records
/// the choice (cycle-2 scope) — effects do nothing yet.
/// </summary>
// Risk-3 gate (M3a-004 impl-plan): RunModifiers members are STATIC — this
// class shares ONE xunit collection with SoloistTests (whose Enraged-Soloist
// tests mutate SoloistStartHpFraction/SoloistRewriteCount/EnragedSoloist)
// so RunModifiers_Defaults' D4-default assertions can't race them.
[Collection("RunModifiersStatics")]
public class DreamTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string DreamsPath => Path.Combine(RepoRoot(), "data", "dreams", "heartwood.json");

    /// <summary>D6 — the ten canonical effect ids (ARCHITECTURE §9 referential
    /// integrity): each resolves to a RunModifiers field or a pinned immediate
    /// mutation. sap_grant is the immediate wallet mutation (State.Sap.Grant,
    /// D11) — no RunModifiers member.</summary>
    private static readonly string[] PinnedEffectIds =
    {
        "sap_grant", "growth_stage_bonus", "fertility_start_shift", "reveal_wave_7_plus",
        "spore_thief_extra_samples", "sap_level_bonus", "soloist_start_hp_fraction",
        "soloist_rewrite_count", "soloist_seed_payout", "feral_cap",
    };

    /// <summary>Effect id → RunModifiers member (D8 field names). null = pinned
    /// immediate mutation (sap_grant only, D11).</summary>
    private static readonly Dictionary<string, string?> EffectToModifierMember = new(StringComparer.Ordinal)
    {
        ["sap_grant"] = null, // immediate: State.Sap.Grant(amount) — D11
        ["growth_stage_bonus"] = "GrowthStageBonus",
        ["fertility_start_shift"] = "FertilityStartShift",
        ["reveal_wave_7_plus"] = "RevealWave7PlusCompositions",
        ["spore_thief_extra_samples"] = "SporeThiefExtraSamples",
        ["sap_level_bonus"] = "HeartwoodSapLevelBonus",
        ["soloist_start_hp_fraction"] = "SoloistStartHpFraction",
        ["soloist_rewrite_count"] = "SoloistRewriteCount",
        ["soloist_seed_payout"] = "SoloistSeedPayout",
        ["feral_cap"] = "FeralCap",
    };

    private static Type? ResolveSimType(string fullName) =>
        typeof(Bloomfall.Sim.Run).Assembly.GetType(fullName);

    private static object? GetMember(Type type, object? instance, string name)
    {
        FieldInfo? field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
        if (field is not null)
            return field.GetValue(instance);
        PropertyInfo? prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
        return prop?.GetValue(instance);
    }

    private static void AssertDreamsFileShape()
    {
        Assert.True(File.Exists(DreamsPath), $"missing data file: {DreamsPath}");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DreamsPath));
        JsonElement root = doc.RootElement;
        Assert.Equal(JsonValueKind.Object, root.ValueKind);
        Assert.True(root.TryGetProperty("dreams", out JsonElement dreams),
            "data/dreams/heartwood.json is missing the top-level 'dreams' array");
        Assert.Equal(JsonValueKind.Array, dreams.ValueKind);
    }

    private static List<(string Type, double Value)> ReadEffects(JsonElement option)
    {
        Assert.True(option.TryGetProperty("effects", out JsonElement effects),
            $"option '{option.GetProperty("id").GetString()}' is missing 'effects'");
        Assert.Equal(JsonValueKind.Array, effects.ValueKind);
        var result = new List<(string, double)>();
        foreach (JsonElement effect in effects.EnumerateArray())
        {
            Assert.True(effect.TryGetProperty("type", out JsonElement type)
                && type.ValueKind == JsonValueKind.String, "effect is missing a string 'type'");
            Assert.True(effect.TryGetProperty("value", out JsonElement value)
                && value.ValueKind == JsonValueKind.Number, $"effect '{type.GetString()}' is missing a numeric 'value'");
            result.Add((type.GetString()!, value.GetDouble()));
        }
        return result;
    }

    [Fact]
    public void Data_ThreeDreamsTwoOptions_AppendixB()
    {
        // AC 1: exactly 3 dreams × 2 options, GDD Appendix B texts verbatim,
        // effect values verbatim (D6 ids; option ids A/B pinned strictly —
        // option `text`/`kind` unpinned per the plan's pinning note).
        AssertDreamsFileShape();
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DreamsPath));
        JsonElement dreams = doc.RootElement.GetProperty("dreams");

        Assert.Equal(3, dreams.GetArrayLength());

        var expectedIds = new[] { "ash_snow", "backwards_voice", "do_you_remember" };
        var expectedWaves = new[] { 2, 6, 10 };
        var expectedTexts = new[]
        {
            "I dreamt of ash falling like snow.",
            "I dreamt of a voice singing my name backwards.",
            "I dreamt I was afraid. Do you remember that?",
        };
        // AC 1 verbatim effect pins, in data order (D11 applies in data order).
        var expectedEffects = new (string Type, double Value)[][]
        {
            new[] // Dream A (ash_snow)
            {
                ("sap_grant", 20.0), // option A: +20 Sap now
            },
            new[] // Dream B (backwards_voice)
            {
                ("reveal_wave_7_plus", 1.0), // option A: reveal all Wave 7+ compositions
            },
            new[] // Dream C (do_you_remember)
            {
                ("sap_level_bonus", 15.0), // option A: Heartwood +15 Sap Level
            },
        };
        var expectedOptionB = new (string Type, double Value)[][]
        {
            new[] { ("growth_stage_bonus", 1.0), ("fertility_start_shift", 0.10) }, // A: grow +1 stage, Fertility +10%
            new[] { ("spore_thief_extra_samples", 2.0) },                           // B: 2 extra Organ Samples
            new[] { ("soloist_start_hp_fraction", 0.4), ("soloist_rewrite_count", 4.0),
                    ("soloist_seed_payout", 5.0), ("feral_cap", 4.0) },             // B: Enraged Soloist 40%/4/5/cap 4
        };

        int index = 0;
        foreach (JsonElement dream in dreams.EnumerateArray())
        {
            string id = dream.GetProperty("id").GetString()!;
            Assert.Equal(expectedIds[index], id);
            Assert.Equal(expectedWaves[index], dream.GetProperty("after_wave").GetInt32());
            Assert.Equal(expectedTexts[index], dream.GetProperty("text").GetString());

            JsonElement options = dream.GetProperty("options");
            Assert.Equal(JsonValueKind.Array, options.ValueKind);
            Assert.Equal(2, options.GetArrayLength());

            string[] optionIds = { "A", "B" };
            int optionIndex = 0;
            foreach (JsonElement option in options.EnumerateArray())
            {
                Assert.Equal(optionIds[optionIndex], option.GetProperty("id").GetString());
                // Option A carries the expectedEffects pin; option B the
                // expectedOptionB pin (D11 applies effects in data order).
                Assert.Equal(optionIndex == 0 ? expectedEffects[index] : expectedOptionB[index],
                    ReadEffects(option));
                optionIndex++;
            }
            index++;
        }
        Assert.Equal(3, index);
    }

    [Fact]
    public void Data_EffectIdsResolveInRunModifiers()
    {
        // AC 9: schema + referential integrity (ARCHITECTURE §9). Every effect
        // type in data ∈ the ten pinned ids (D6) and maps to a RunModifiers
        // member (D8) or the pinned immediate mutation (D11). Red while
        // RunModifiers does not exist and/or the data carries no effects.
        foreach (string id in PinnedEffectIds)
            Assert.True(EffectToModifierMember.ContainsKey(id), $"pin table missing effect id '{id}'");

        Type? modifiers = ResolveSimType("Bloomfall.Sim.Waves.RunModifiers");
        Assert.NotNull(modifiers); // Cycle 1 RED: type does not exist yet (plan).
        Assert.True(modifiers!.IsClass, "RunModifiers must be a serializable class (D8)");

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DreamsPath));
        var dataEffectTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement dream in doc.RootElement.GetProperty("dreams").EnumerateArray())
            foreach (JsonElement option in dream.GetProperty("options").EnumerateArray())
                foreach ((string type, _) in ReadEffects(option))
                    dataEffectTypes.Add(type);

        Assert.NotEmpty(dataEffectTypes); // stub "dreams": [] is red here too.
        foreach (string type in dataEffectTypes)
        {
            Assert.True(PinnedEffectIds.Contains(type),
                $"effect '{type}' is not one of the ten pinned D6 effect ids");
            string? member = EffectToModifierMember[type];
            if (member is not null)
                Assert.NotNull(GetMember(modifiers, null, member));
        }
    }

    [Fact]
    public void RunModifiers_Defaults()
    {
        // D4 defaults: FeralCap 3, SoloistRewriteCount 3, SoloistSeedPayout 3;
        // everything else zero/false (D8). Dream C Option B will override to
        // 4/4/5 + StartHpFraction 0.4 (Cycle 3 pin).
        ResetModifiers(); // statics leak across tests — pin the defaults explicitly
        Type? type = ResolveSimType("Bloomfall.Sim.Waves.RunModifiers");
        Assert.NotNull(type); // Cycle 1 RED: type does not exist yet (plan).
        object instance = Activator.CreateInstance(type!)!;

        Assert.Equal(3, Convert.ToInt32(GetMember(type, instance, "FeralCap")));
        Assert.Equal(3, Convert.ToInt32(GetMember(type, instance, "SoloistRewriteCount")));
        Assert.Equal(3, Convert.ToInt32(GetMember(type, instance, "SoloistSeedPayout")));

        foreach (string name in new[]
        {
            "FertilityStartShift", "GrowthStageBonus", "RevealWave7PlusCompositions",
            "SporeThiefExtraSamples", "HeartwoodSapLevelBonus", "SoloistStartHpFraction",
            "EnragedSoloist",
        })
        {
            object? value = GetMember(type, instance, name);
            Assert.NotNull(value);
            if (value is bool b)
                Assert.False(b, $"{name} defaults to false");
            else
                Assert.Equal(0m, Convert.ToDecimal(value));
        }
    }

    [Fact]
    public void DreamScript_LoadFailsFast()
    {
        // D9: DreamScript.Load(path) fail-fast loader, M0-001 convention —
        // MapLoadException(FilePath, Field, RuleId), message
        // "{FilePath}: [{RuleId}] {Field} — {detail}".
        Type? type = ResolveSimType("Bloomfall.Sim.Waves.DreamScript");
        Assert.NotNull(type); // Cycle 1 RED: type does not exist yet (plan).
        MethodInfo? load = type!.GetMethod("Load", BindingFlags.Public | BindingFlags.Static,
            binder: null, types: new[] { typeof(string) }, modifiers: null);
        Assert.NotNull(load);

        string tempDir = Path.Combine(Path.GetTempPath(), $"dreamload-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            // Malformed JSON → json_parse (the convention every data loader uses).
            string badPath = Path.Combine(tempDir, "heartwood.json");
            File.WriteAllText(badPath, "{ \"dreams\": [");
            MapLoadException badEx = Assert.Throws<MapLoadException>(() => InvokeLoad(load!, badPath));
            Assert.Equal(badPath, badEx.FilePath);
            Assert.Equal("json_parse", badEx.RuleId);
            Assert.StartsWith($"{badPath}: [json_parse] ", badEx.Message);

            // Missing file → also fail-fast MapLoadException (not raw IO).
            string missingPath = Path.Combine(tempDir, "absent.json");
            MapLoadException missingEx = Assert.Throws<MapLoadException>(() => InvokeLoad(load!, missingPath));
            Assert.Equal(missingPath, missingEx.FilePath);
            Assert.Contains("missing", missingEx.RuleId, StringComparison.Ordinal);
            Assert.StartsWith($"{missingPath}: [{missingEx.RuleId}] ", missingEx.Message);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private static object? InvokeLoad(MethodInfo load, string path)
    {
        try
        {
            return load.Invoke(null, new object[] { path });
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            throw e.InnerException; // surface the loader's real exception
        }
    }

    // ---------- Cycle 2 (AC 2/AC 3): pending consumption + ChooseDream ----------

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>WaveDirectorTests harness pattern: arm wave-1 SapLevel for
    /// waves 5+ at reward + 10 (waves 5–11 arm at reward + 10, wave 12 at
    /// 100) so every scripted completion lands below the old sap gate.</summary>
    private static void ArmSapLevel(SimType sim)
    {
        int armed = sim.State.Wave;
        if (armed >= 5)
            sim.State.SapLevel = armed == 12 ? 100 : sim.WaveSapRewards[armed] + 10;
    }

    /// <summary>Advance (60 Hz) until the armed wave parks Tending — the
    /// leak-only park WaveDirectorTests relies on.</summary>
    private static void AdvanceUntilPark(SimType sim)
    {
        int guard = 0;
        while (sim.State.Phase == RunPhase.Combat && guard++ < 20000)
            sim.Advance(TickClock.Dt);
        Assert.True(guard <= 20000, "wave never parked");
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
    }

    /// <summary>Leak-only drive from a Combat run to <paramref name="targetWave"/>'s
    /// Tending park. Between waves uses the ungated internal sim.Ready() (D1 —
    /// every existing multi-wave harness does the same); waves 5+ arm via
    /// ArmSapLevel on the park.</summary>
    private static void DriveToWavePark(SimType sim, int targetWave)
    {
        int hops = 0;
        while (sim.State.Wave < targetWave && hops++ < 20)
        {
            AdvanceUntilPark(sim);
            sim.Ready();
            ArmSapLevel(sim);
        }
        Assert.Equal(targetWave, sim.State.Wave);
        AdvanceUntilPark(sim);
    }

    /// <summary>D10 pending state — RunState.PendingDreamId ("" = none).
    /// Cycle 2 RED: the member does not exist yet.</summary>
    private static string PendingDreamId(SimType sim)
    {
        object? value = GetMember(sim.State.GetType(), sim.State, "PendingDreamId");
        Assert.NotNull(value); // Cycle 2 RED: RunState.PendingDreamId missing (D10)
        return (string)value!;
    }

    /// <summary>D10 pending state — RunState.DreamChoices. Cycle 2 RED: missing.</summary>
    private static IDictionary DreamChoices(SimType sim)
    {
        object? value = GetMember(sim.State.GetType(), sim.State, "DreamChoices");
        Assert.NotNull(value); // Cycle 2 RED: RunState.DreamChoices missing (D10)
        return (IDictionary)value!;
    }

    /// <summary>Invoke Sim.ChooseDream(GameCommandChooseDream) reflectively —
    /// the command record, rejection enum, outcome record, and handler are all
    /// Cycle-2 GREEN surface (GameCommandDream.cs + Sim.cs). Returns the
    /// DreamOutcome as object; read it with <see cref="OutcomeOk"/>/
    /// <see cref="OutcomeRejection"/>.</summary>
    private static object ChooseDream(SimType sim, string dreamId, string optionId)
    {
        Type? cmdType = ResolveSimType("Bloomfall.Sim.Core.GameCommandChooseDream");
        Assert.NotNull(cmdType); // Cycle 2 RED: GameCommandDream.cs does not exist yet
        object cmd = Activator.CreateInstance(cmdType!, new object[] { dreamId, optionId })!;
        MethodInfo? method = typeof(SimType).GetMethod("ChooseDream",
            BindingFlags.Public | BindingFlags.Instance, binder: null,
            types: new[] { cmdType }, modifiers: null);
        Assert.NotNull(method); // Cycle 2 RED: Sim.ChooseDream does not exist yet
        return method!.Invoke(sim, new object[] { cmd })!;
    }

    private static bool OutcomeOk(object outcome) =>
        (bool)GetMember(outcome.GetType(), outcome, "Ok")!;

    /// <summary>First-failure rejection reason, by enum member name — works for
    /// both the reflected DreamOutcome (DreamRejection) and the typed
    /// ReadyOutcome (ReadyRejection, incl. the Cycle-2 DreamPending member).</summary>
    private static string OutcomeRejection(object outcome) =>
        GetMember(outcome.GetType(), outcome, "Rejected")!.ToString()!;

    [Fact]
    public void PendingWiring_Waves2610_InOrder()
    {
        // AC 2 (D10): wave completion consumes the DreamScript catalog into
        // PendingDreamId — wave-2 park → "ash_snow", wave-6 → "backwards_voice",
        // wave-10 → "do_you_remember", in that order; each choice clears pending
        // and records the choice (D7 step 5). Co-existence pin: DreamEvents is
        // unchanged — still exactly [2,6,10] (M3-002 AC 4). No effects in Cycle 2,
        // so the leak arithmetic matches WaveDirectorTests (no divergence).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        // Wave-1 park: no dream (NoPending_OnNonDreamWaves pins this strictly).
        AdvanceUntilPark(sim);
        sim.Ready();

        // Wave-2 park → pending ash_snow (D6: after_wave 2).
        AdvanceUntilPark(sim);
        Assert.Equal(2, sim.State.Wave);
        Assert.Equal("ash_snow", PendingDreamId(sim));

        var first = ChooseDream(sim, "ash_snow", "A");
        Assert.True(OutcomeOk(first), OutcomeRejection(first));
        Assert.Equal("", PendingDreamId(sim)); // D7 step 5: choice clears pending
        sim.Ready();
        ArmSapLevel(sim);

        AdvanceUntilPark(sim); // wave 3 park
        sim.Ready(); ArmSapLevel(sim);
        AdvanceUntilPark(sim); // wave 4 park
        sim.Ready(); ArmSapLevel(sim);
        AdvanceUntilPark(sim); // wave 5 park
        sim.Ready(); ArmSapLevel(sim);

        // Wave-6 park → pending backwards_voice.
        AdvanceUntilPark(sim);
        Assert.Equal(6, sim.State.Wave);
        Assert.Equal("backwards_voice", PendingDreamId(sim));
        var second = ChooseDream(sim, "backwards_voice", "A");
        Assert.True(OutcomeOk(second), OutcomeRejection(second));
        Assert.Equal("", PendingDreamId(sim));
        sim.Ready(); ArmSapLevel(sim);

        AdvanceUntilPark(sim); // wave 7 park
        sim.Ready(); ArmSapLevel(sim);
        AdvanceUntilPark(sim); // wave 8 park
        sim.Ready(); ArmSapLevel(sim);
        AdvanceUntilPark(sim); // wave 9 park
        sim.Ready(); ArmSapLevel(sim);

        // Wave-10 park → pending do_you_remember.
        AdvanceUntilPark(sim);
        Assert.Equal(10, sim.State.Wave);
        Assert.Equal("do_you_remember", PendingDreamId(sim));
        var third = ChooseDream(sim, "do_you_remember", "A");
        Assert.True(OutcomeOk(third), OutcomeRejection(third));
        Assert.Equal("", PendingDreamId(sim));

        // AC 2 co-existence: the M3-002 DreamEvents list is untouched —
        // exactly [2,6,10] (transient list, D10).
        Assert.Equal(new[] { 2, 6, 10 }, sim.DreamEvents.Select(d => d.AfterWave).ToArray());

        // D7 step 5: every choice recorded, in order, one entry per dream.
        IDictionary choices = DreamChoices(sim);
        Assert.Equal(3, choices.Count);
        Assert.Equal("A", choices["ash_snow"]);
        Assert.Equal("A", choices["backwards_voice"]);
        Assert.Equal("A", choices["do_you_remember"]);
    }

    [Fact]
    public void NoPending_OnNonDreamWaves()
    {
        // AC 2: a non-dream wave carries no pending dream — wave-1 park leaves
        // PendingDreamId == "" (D10) and DreamChoices empty.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        AdvanceUntilPark(sim); // wave-1 leak-only park
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
        Assert.Equal(1, sim.State.Wave);
        Assert.Equal("", PendingDreamId(sim));
        Assert.Empty(DreamChoices(sim));
    }

    [Fact]
    public void ChooseDream_PhaseGating_ScoutingCombat()
    {
        // AC 3 (D7 step 1): ChooseDream is legal in Tending only — Scouting
        // (fresh-run default) and mid-wave Combat both reject PhaseIllegal,
        // phase unchanged.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        Assert.Equal(RunPhase.Scouting, sim.State.Phase); // fresh-run default

        var scouting = ChooseDream(sim, "ash_snow", "A");
        Assert.False(OutcomeOk(scouting));
        Assert.Equal("PhaseIllegal", OutcomeRejection(scouting));
        Assert.Equal(RunPhase.Scouting, sim.State.Phase); // no transition

        // Mid-wave (Combat): also PhaseIllegal (first-failure order: phase wins).
        sim.BeginWave();
        sim.Advance(TickClock.Dt);
        Assert.Equal(RunPhase.Combat, sim.State.Phase);
        var combat = ChooseDream(sim, "ash_snow", "A");
        Assert.False(OutcomeOk(combat));
        Assert.Equal("PhaseIllegal", OutcomeRejection(combat));
        Assert.Equal(RunPhase.Combat, sim.State.Phase); // no transition
    }

    [Fact]
    public void ChooseDream_RejectsUnknownDreamOption()
    {
        // AC 3 (D7 steps 2–4), deterministic first-failure: no pending +
        // unchosen id → NoPendingDream; dream id != pending → UnknownDream;
        // option not among the pending dream's options → UnknownOption.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        // Wave-1 park: Tending, no pending, nothing chosen → NoPendingDream.
        AdvanceUntilPark(sim);
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
        var noPending = ChooseDream(sim, "not_a_dream", "A");
        Assert.False(OutcomeOk(noPending));
        Assert.Equal("NoPendingDream", OutcomeRejection(noPending));
        Assert.Equal(RunPhase.Tending, sim.State.Phase); // validation failure: no mutation

        sim.Ready();
        AdvanceUntilPark(sim); // wave-2 park → pending ash_snow
        Assert.Equal("ash_snow", PendingDreamId(sim));

        // D7 step 3: wrong dream id → UnknownDream, pending unchanged.
        var unknownDream = ChooseDream(sim, "not_a_dream", "A");
        Assert.False(OutcomeOk(unknownDream));
        Assert.Equal("UnknownDream", OutcomeRejection(unknownDream));
        Assert.Equal("ash_snow", PendingDreamId(sim));

        // D7 step 4: unknown option id → UnknownOption, pending unchanged.
        var unknownOption = ChooseDream(sim, "ash_snow", "Z");
        Assert.False(OutcomeOk(unknownOption));
        Assert.Equal("UnknownOption", OutcomeRejection(unknownOption));
        Assert.Equal("ash_snow", PendingDreamId(sim));
    }

    [Fact]
    public void ChooseDream_RejectsSecondChoice()
    {
        // AC 3 (D7 step 2): pending cleared but the dream already chosen →
        // AlreadyChosen (checked before NoPendingDream); exactly one recorded
        // choice remains.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        AdvanceUntilPark(sim); // wave-1 park
        sim.Ready();
        AdvanceUntilPark(sim); // wave-2 park → pending ash_snow
        Assert.Equal("ash_snow", PendingDreamId(sim));

        var first = ChooseDream(sim, "ash_snow", "A");
        Assert.True(OutcomeOk(first), OutcomeRejection(first));
        Assert.Equal("", PendingDreamId(sim)); // D7 step 5 clears pending

        var second = ChooseDream(sim, "ash_snow", "A");
        Assert.False(OutcomeOk(second));
        Assert.Equal("AlreadyChosen", OutcomeRejection(second));

        IDictionary choices = DreamChoices(sim);
        Assert.Equal(1, choices.Count); // exactly one entry
        Assert.Equal("A", choices["ash_snow"]);
    }

    [Fact]
    public void Ready_BlockedWhilePending_UnblockedAfterChoice()
    {
        // AC 3 (D1): the ReadyCommand seam blocks while a dream is pending —
        // ReadyRejection.DreamPending, phase stays Tending, Wave unchanged;
        // after ChooseDream the seam accepts (Combat, Wave + 1, re-anchored).
        // The internal sim.Ready() stays ungated (D1) — the drive above uses it.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        AdvanceUntilPark(sim); // wave-1 park
        sim.Ready();
        AdvanceUntilPark(sim); // wave-2 park → pending ash_snow
        Assert.Equal(RunPhase.Tending, sim.State.Phase);
        Assert.Equal(2, sim.State.Wave);
        Assert.Equal("ash_snow", PendingDreamId(sim));

        // Blocked at the command seam (D1): DreamPending, frozen Tending park.
        long parkTick = sim.Tick;
        var blocked = sim.ReadyCommand(new GameCommandReady());
        Assert.False(blocked.Ok, blocked.Detail);
        Assert.Equal("DreamPending", blocked.Rejected.ToString()); // ReadyRejection.DreamPending (D1)
        Assert.Equal(RunPhase.Tending, sim.State.Phase); // phase stays Tending
        Assert.Equal(2, sim.State.Wave);                  // Wave unchanged
        Assert.Equal(parkTick, sim.Tick);                 // frozen clock, no advance

        // Choose (D7 step 5 clears pending) → the seam unblocks.
        var chosen = ChooseDream(sim, "ash_snow", "A");
        Assert.True(OutcomeOk(chosen), OutcomeRejection(chosen));
        Assert.Equal("", PendingDreamId(sim));

        var accepted = sim.ReadyCommand(new GameCommandReady());
        Assert.True(accepted.Ok, accepted.Detail);
        Assert.Equal(RunPhase.Combat, sim.State.Phase);
        Assert.Equal(3, sim.State.Wave);
        Assert.Equal(parkTick, sim.State.WaveActiveSinceTick); // re-anchored at the resume tick
    }

    // ---------- Cycle 3 (AC 4/AC 5): effect pins + feral cap ----------

    /// <summary>RunModifiers is a static-member class (cycle-1 GREEN; forced by
    /// the fixed reflective cycle-1 tests). Statics LEAK across tests
    /// in-process — reset the D4 defaults before AND after every effect test
    /// (orchestrator gotcha, cycle 2 worklog).</summary>
    private static Type RunModifiersType()
    {
        Type? type = ResolveSimType("Bloomfall.Sim.Waves.RunModifiers");
        Assert.NotNull(type); // exists since cycle-1 GREEN
        return type!;
    }

    private static void SetModifier(string name, object value)
    {
        PropertyInfo? prop = RunModifiersType().GetProperty(name, BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(prop);
        prop!.SetValue(null, value); // statics: null instance
    }

    /// <summary>D4 defaults: FeralCap 3, SoloistRewriteCount 3,
    /// SoloistSeedPayout 3; everything else zero/false (D8).</summary>
    private static void ResetModifiers()
    {
        SetModifier("FertilityStartShift", 0.0);
        SetModifier("GrowthStageBonus", 0);
        SetModifier("RevealWave7PlusCompositions", false);
        SetModifier("SporeThiefExtraSamples", 0);
        SetModifier("HeartwoodSapLevelBonus", 0);
        SetModifier("SoloistStartHpFraction", 0.0);
        SetModifier("SoloistRewriteCount", 3);
        SetModifier("SoloistSeedPayout", 3);
        SetModifier("FeralCap", 3);
        SetModifier("EnragedSoloist", false);
    }

    private static object? ModifierValue(string name) => GetMember(RunModifiersType(), null, name);
    private static int ModifierInt(string name) => Convert.ToInt32(ModifierValue(name));
    private static double ModifierDouble(string name) => Convert.ToDouble(ModifierValue(name));
    private static bool ModifierBool(string name) => (bool)ModifierValue(name)!;

    /// <summary>Fresh run driven to <paramref name="targetWave"/>'s Tending
    /// park (dream wave 2/6/10 per D6) with the target option chosen there.
    /// Earlier dream parks en route choose option "A" (their effects don't
    /// touch the asserted fields once statics are reset). Mirrors the proven
    /// PendingWiring harness: seed 1234, golden data root, leak-only parks,
    /// ungated sim.Ready() between waves, ArmSapLevel on waves 5+.
    /// <paramref name="beforeTargetChoice"/> runs at the target park just
    /// before the choice (wallet/SapLevel/Fertility normalization + pre-reads).</summary>
    private static SimType DriveToDreamPark(int targetWave, string targetOptionId,
        Action<SimType>? beforeTargetChoice = null)
    {
        Assert.Contains(targetWave, new[] { 2, 6, 10 }); // dream waves only
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        AdvanceUntilPark(sim); // wave-1 park: no dream (NoPending pins this)
        sim.Ready();

        while (sim.State.Wave < targetWave)
        {
            AdvanceUntilPark(sim); // park at the current wave
            if (sim.State.PendingDreamId != "") // non-target dream park (waves 2/6 en route)
            {
                var interim = ChooseDream(sim, PendingDreamId(sim), "A");
                Assert.True(OutcomeOk(interim), OutcomeRejection(interim));
            }
            sim.Ready();
            ArmSapLevel(sim);
        }

        AdvanceUntilPark(sim); // park at the target wave
        Assert.Equal(targetWave, sim.State.Wave);
        Assert.NotEqual("", PendingDreamId(sim)); // target wave is a dream wave (D6)
        beforeTargetChoice?.Invoke(sim);
        var choice = ChooseDream(sim, PendingDreamId(sim), targetOptionId);
        Assert.True(OutcomeOk(choice), OutcomeRejection(choice));
        Assert.Equal("", PendingDreamId(sim)); // D7 step 5: choice clears pending
        return sim;
    }

    [Fact]
    public void DreamA_OptionA_Sap20()
    {
        // AC 4 (D11): sap_grant is an IMMEDIATE wallet mutation —
        // State.Sap.Grant(20). Normalize the wallet to starting_sap 120
        // (data/economy starting_sap) at the wave-2 park so the pin is the
        // literal 120 → 140 (wave rewards banked before the choice are
        // normalized away; trickle is Combat-only, frozen in Tending).
        ResetModifiers();
        try
        {
            SimType sim = DriveToDreamPark(2, "A", s => s.State.Sap.Amount = 120);
            Assert.Equal(140, sim.State.Sap.Amount); // RED at cycle-3 start: stays 120
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void DreamA_OptionB_Growth1_Fertility10()
    {
        // AC 4 + D2: growth_stage_bonus 1 → Modifiers.GrowthStageBonus == 1;
        // fertility_start_shift 0.10 → immediate State.Fertility.Add (0.2 → 0.3,
        // clamped) AND Modifiers.FertilityStartShift == 0.10 (queryable).
        ResetModifiers();
        try
        {
            double fertilityBefore = 0;
            SimType sim = DriveToDreamPark(2, "B", s => fertilityBefore = s.State.Fertility.Value);
            Assert.Equal(0.2, fertilityBefore, 9); // starting_fertility 0.2 (data)
            Assert.Equal(0.3, sim.State.Fertility.Value, 9); // RED: stays 0.2
            Assert.Equal(1, ModifierInt("GrowthStageBonus")); // RED: 0
            Assert.Equal(0.10, ModifierDouble("FertilityStartShift"), 9); // RED: 0
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void DreamB_OptionA_RevealWave7Plus()
    {
        // AC 4: reveal_wave_7_plus → Modifiers.RevealWave7PlusCompositions = true
        // (modifier-only, D11). Dream B parks at wave 6.
        ResetModifiers();
        try
        {
            DriveToDreamPark(6, "A");
            Assert.True(ModifierBool("RevealWave7PlusCompositions")); // RED: false
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void DreamB_OptionB_ExtraSamples2()
    {
        // AC 4: spore_thief_extra_samples → Modifiers.SporeThiefExtraSamples = 2
        // (modifier-only; consumer M3-004 drop rules, D4).
        ResetModifiers();
        try
        {
            DriveToDreamPark(6, "B");
            Assert.Equal(2, ModifierInt("SporeThiefExtraSamples")); // RED: 0
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void DreamC_OptionA_SapLevel15()
    {
        // AC 4 (D11): sap_level_bonus 15 → immediate State.SapLevel += 15 AND
        // Modifiers.HeartwoodSapLevelBonus += 15 (queryable). Dream C parks at
        // wave 10; the delta is read at the park (pre-choice), immune to the
        // ArmSapLevel arming and leak damage en route.
        ResetModifiers();
        try
        {
            int sapLevelBefore = 0;
            SimType sim = DriveToDreamPark(10, "A", s => sapLevelBefore = s.State.SapLevel);
            Assert.Equal(sapLevelBefore + 15, sim.State.SapLevel); // RED: no delta
            Assert.Equal(15, ModifierInt("HeartwoodSapLevelBonus")); // RED: 0
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void DreamC_OptionB_EnragedParams()
    {
        // AC 4 (D11): the curse option sets EnragedSoloist = true (any soloist
        // effect) + SoloistStartHpFraction 0.4, SoloistRewriteCount 4,
        // SoloistSeedPayout 5, FeralCap 4 — all modifier-only (consumers
        // M6-001/M5-001, D4 queryable-only).
        ResetModifiers();
        try
        {
            DriveToDreamPark(10, "B");
            Assert.True(ModifierBool("EnragedSoloist")); // RED: false
            Assert.Equal(0.4, ModifierDouble("SoloistStartHpFraction"), 9); // RED: 0
            Assert.Equal(4, ModifierInt("SoloistRewriteCount")); // RED: 3
            Assert.Equal(5, ModifierInt("SoloistSeedPayout")); // RED: 3
            Assert.Equal(4, ModifierInt("FeralCap")); // RED: 3
        }
        finally
        {
            ResetModifiers();
        }
    }

    // ---------- Cycle 4 (AC 6/AC 7/AC 8): determinism hash + Codex stub +
    // checkpoint dream round-trip. CodexLog (D5, Bloomfall.Sim.Grafting) and
    // Sim.Codex do not exist yet → resolved reflectively (cycle-1 pattern) so
    // the file compiles; the two Codex tests are the cycle's RED carriers
    // (assertion-red on the missing type/property). The hash/Rng/round-trip
    // tests pin AC 7/AC 6 behavior on the cycle-2/3 surface (pending +
    // choices + effects already exist) — they may be green at RED; noted in
    // the worklog.

    /// <summary>Drive all 12 waves leak-only to Victory (mirrors
    /// DriveAll12ToVictory + PendingWiring): seed 1234, golden data root,
    /// SapTricklePerSecond = 0, ungated sim.Ready() + ArmSapLevel between
    /// waves. Every dream park resolves: the wave-2 park takes
    /// <paramref name="wave2OptionId"/>, the wave-6/10 parks take "A" — so two
    /// runs with the same wave-2 option share an identical command sequence
    /// and the option-A vs option-B divergence is isolated to wave 2.</summary>
    private static Bloomfall.Sim.Run DriveToVictoryWithChoice(string wave2OptionId)
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        SimType sim = run.Sim;
        sim.SapTricklePerSecond = 0;
        sim.BeginWave();

        AdvanceUntilPark(sim); // wave-1 park: no dream
        sim.Ready();

        int guard = 0;
        while (sim.State.Phase != RunPhase.Victory && guard++ < 20000)
        {
            sim.Advance(TickClock.Dt);
            if (sim.State.Phase == RunPhase.Tending)
            {
                if (sim.State.PendingDreamId != "")
                {
                    string option = sim.State.Wave == 2 ? wave2OptionId : "A";
                    var choice = ChooseDream(sim, sim.State.PendingDreamId, option);
                    Assert.True(OutcomeOk(choice), OutcomeRejection(choice));
                }
                sim.Ready();
                ArmSapLevel(sim);
            }
        }
        Assert.Equal(RunPhase.Victory, sim.State.Phase);
        Assert.Equal(3, sim.State.DreamChoices.Count); // waves 2/6/10 all resolved
        return run;
    }

    /// <summary>Dream texts keyed by id (data/dreams/heartwood.json) — the
    /// Codex lore pin (D5: lore = dream text + option text; the AC 6 row
    /// pins lore = dream text, so both are asserted via Contains).</summary>
    private static Dictionary<string, string> DreamTexts()
    {
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DreamsPath));
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonElement dream in doc.RootElement.GetProperty("dreams").EnumerateArray())
            texts[dream.GetProperty("id").GetString()!] = dream.GetProperty("text").GetString()!;
        return texts;
    }

    [Fact]
    public void DreamChoice_IdenticalStateHash()
    {
        // AC 7 (D3/AC 7): two seed-1234 runs with the identical command
        // sequence (drive to the wave-2 park, ChooseDream(ash_snow, B),
        // Ready, drive to Victory) → identical RunCheckpoint.CaptureJson
        // hash; an option-A run (wave 2: sap_grant +20 wallet) hashes
        // differently (non-trivial coverage). Statics leak in-process →
        // reset before every run (cycle-3 orchestrator gotcha).
        ResetModifiers();
        try
        {
            Bloomfall.Sim.Run runB1 = DriveToVictoryWithChoice("B");
            string hashB1 = RunCheckpoint.Hash(RunCheckpoint.CaptureJson(runB1));
            Assert.Matches("^[0-9a-f]{64}$", hashB1);

            ResetModifiers();
            Bloomfall.Sim.Run runB2 = DriveToVictoryWithChoice("B");
            Assert.Equal(hashB1, RunCheckpoint.Hash(RunCheckpoint.CaptureJson(runB2)));

            ResetModifiers();
            Bloomfall.Sim.Run runA = DriveToVictoryWithChoice("A");
            Assert.NotEqual(hashB1, RunCheckpoint.Hash(RunCheckpoint.CaptureJson(runA)));
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void DreamChoice_RngPositionsUnchanged()
    {
        // AC 7 (D11): ChooseDream applies no RNG — main Rng + all five §3.14
        // named streams keep their GetState() immediately before/after the
        // choice (pure arithmetic/table lookup, no transcendentals).
        ResetModifiers();
        try
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            SimType sim = run.Sim;
            sim.SapTricklePerSecond = 0;
            sim.BeginWave();

            AdvanceUntilPark(sim); // wave-1 park
            sim.Ready();
            AdvanceUntilPark(sim); // wave-2 park → pending ash_snow
            Assert.Equal("ash_snow", PendingDreamId(sim));

            var beforeMain = sim.Rng.GetState();
            var beforeStreams = new Dictionary<string, (ulong, ulong, ulong, ulong)>();
            foreach (string name in RngStreams.StreamNames)
                beforeStreams[name] = sim.Streams.Get(name).GetState();

            var choice = ChooseDream(sim, "ash_snow", "B");
            Assert.True(OutcomeOk(choice), OutcomeRejection(choice));

            Assert.Equal(beforeMain, sim.Rng.GetState()); // main Rng untouched
            foreach (string name in RngStreams.StreamNames)
                Assert.Equal(beforeStreams[name], sim.Streams.Get(name).GetState());
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void Codex_EntriesRecordedPerChoice()
    {
        // AC 6 (D5): after all three choices (waves 2/6/10 driven to Victory),
        // Sim.Codex (Bloomfall.Sim.Grafting.CodexLog) holds exactly 3 entries
        // (dream_id, option_id, lore). RED at cycle-4 start: the CodexLog type
        // and the Sim.Codex property do not exist yet.
        ResetModifiers();
        try
        {
            Bloomfall.Sim.Run run = DriveToVictoryWithChoice("B");
            SimType sim = run.Sim;

            Type? codexType = ResolveSimType("Bloomfall.Sim.Grafting.CodexLog");
            Assert.NotNull(codexType); // Cycle 4 RED: CodexLog missing (D5)
            object? codex = GetMember(typeof(SimType), sim, "Codex");
            Assert.NotNull(codex);     // Cycle 4 RED: Sim.Codex missing

            object? entries = GetMember(codexType!, codex, "Entries");
            Assert.NotNull(entries);
            var items = new List<object?>();
            foreach (object? entry in (IEnumerable)entries!)
                items.Add(entry);
            Assert.Equal(3, items.Count); // one entry per resolved dream

            var expected = new (string DreamId, string OptionId)[]
            {
                ("ash_snow", "B"),
                ("backwards_voice", "A"),
                ("do_you_remember", "A"),
            };
            Dictionary<string, string> texts = DreamTexts();
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i].DreamId, GetMember(codexType!, items[i], "DreamId"));
                Assert.Equal(expected[i].OptionId, GetMember(codexType!, items[i], "OptionId"));
                object? loreObj = GetMember(codexType!, items[i], "Lore");
                Assert.NotNull(loreObj);
                string lore = (string)loreObj!;
                Assert.Contains(texts[expected[i].DreamId], lore); // lore = dream text (AC 6)
            }
            // D5: lore = dream text + option text — pin the option text too.
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DreamsPath)))
            {
                var optionTexts = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (JsonElement dream in doc.RootElement.GetProperty("dreams").EnumerateArray())
                    foreach (JsonElement option in dream.GetProperty("options").EnumerateArray())
                        optionTexts[$"{dream.GetProperty("id").GetString()}:{option.GetProperty("id").GetString()}"]
                            = option.GetProperty("text").GetString()!;
                for (int i = 0; i < expected.Length; i++)
                {
                    string lore = (string)GetMember(codexType!, items[i], "Lore")!;
                    Assert.Contains(optionTexts[$"{expected[i].DreamId}:{expected[i].OptionId}"], lore);
                }
            }
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void Codex_SaveStubFileShape()
    {
        // AC 6 (D5): Save(tempPath) rewrites the whole stub file as
        // {"codex": [{dream_id, option_id, lore} × 3]} — snake_case keys,
        // exactly three keys per entry. RED at cycle-4 start (no CodexLog /
        // Sim.Codex yet).
        ResetModifiers();
        string tempDir = Path.Combine(Path.GetTempPath(), $"codex-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            Bloomfall.Sim.Run run = DriveToVictoryWithChoice("B");
            SimType sim = run.Sim;

            Type? codexType = ResolveSimType("Bloomfall.Sim.Grafting.CodexLog");
            Assert.NotNull(codexType); // Cycle 4 RED: CodexLog missing (D5)
            object? codex = GetMember(typeof(SimType), sim, "Codex");
            Assert.NotNull(codex);     // Cycle 4 RED: Sim.Codex missing

            MethodInfo? save = codexType!.GetMethod("Save", BindingFlags.Public | BindingFlags.Instance,
                binder: null, types: new[] { typeof(string) }, modifiers: null);
            Assert.NotNull(save);

            string path = Path.Combine(tempDir, "codex.json");
            save!.Invoke(codex, new object[] { path });
            Assert.True(File.Exists(path), "Save did not write the stub file");

            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = doc.RootElement;
            Assert.Equal(JsonValueKind.Object, root.ValueKind);
            Assert.True(root.TryGetProperty("codex", out JsonElement codexArr),
                "stub file missing the top-level 'codex' array");
            Assert.Equal(JsonValueKind.Array, codexArr.ValueKind);
            Assert.Equal(3, codexArr.GetArrayLength());

            var expected = new (string DreamId, string OptionId)[]
            {
                ("ash_snow", "B"),
                ("backwards_voice", "A"),
                ("do_you_remember", "A"),
            };
            for (int i = 0; i < expected.Length; i++)
            {
                JsonElement entry = codexArr[i];
                Assert.Equal(JsonValueKind.Object, entry.ValueKind);
                Assert.Equal(expected[i].DreamId, entry.GetProperty("dream_id").GetString());
                Assert.Equal(expected[i].OptionId, entry.GetProperty("option_id").GetString());
                Assert.Equal(JsonValueKind.String, entry.GetProperty("lore").ValueKind);
                Assert.Equal(3, entry.EnumerateObject().Count()); // exactly dream_id/option_id/lore
            }
        }
        finally
        {
            ResetModifiers();
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void Checkpoint_DreamStateRoundTrip()
    {
        // AC 6/AC 8 (D3): capture at the wave-2 TENDING park (avoids the
        // Combat Debug.Assert capture convention) → restore → PendingDreamId +
        // DreamChoices identical; capture after the choice → restore → choice
        // state identical. SchemaVersion stays 1 (D3 — RunState embeds
        // wholesale, additive dream props ride v1). RunModifiers members are
        // STATIC → RunState.Modifiers serializes as {} — "Modifiers identical"
        // is trivially true; PendingDreamId + DreamChoices are pinned strictly.
        ResetModifiers();
        try
        {
            var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
            SimType sim = run.Sim;
            sim.SapTricklePerSecond = 0;
            sim.BeginWave();

            AdvanceUntilPark(sim); // wave-1 park
            sim.Ready();
            AdvanceUntilPark(sim); // wave-2 park → pending ash_snow (Tending)
            Assert.Equal(RunPhase.Tending, sim.State.Phase);
            Assert.Equal("ash_snow", PendingDreamId(sim));

            // Capture BEFORE the choice → restore → pending state identical.
            Assert.Equal(1, RunCheckpoint.CurrentSchemaVersion); // D3: schema stays v1
            string jsonBefore = RunCheckpoint.CaptureJson(run);
            using (JsonDocument beforeDoc = JsonDocument.Parse(jsonBefore))
                Assert.Equal(1, beforeDoc.RootElement.GetProperty("schema_version").GetInt32());

            Bloomfall.Sim.Run restored = RunCheckpoint.Restore(jsonBefore, GoldenDataDir);
            Assert.Equal("ash_snow", restored.Sim.State.PendingDreamId);
            Assert.Empty(restored.Sim.State.DreamChoices);
            Assert.Equal(sim.State.PendingDreamId, restored.Sim.State.PendingDreamId);

            // Choose → capture AFTER → restore → choice state identical.
            var choice = ChooseDream(sim, "ash_snow", "B");
            Assert.True(OutcomeOk(choice), OutcomeRejection(choice));
            Assert.Equal("", PendingDreamId(sim)); // D7 step 5 clears pending

            string jsonAfter = RunCheckpoint.CaptureJson(run);
            using (JsonDocument afterDoc = JsonDocument.Parse(jsonAfter))
                Assert.Equal(1, afterDoc.RootElement.GetProperty("schema_version").GetInt32());

            Bloomfall.Sim.Run restoredAfter = RunCheckpoint.Restore(jsonAfter, GoldenDataDir);
            Assert.Equal("", restoredAfter.Sim.State.PendingDreamId);
            Assert.Equal(new Dictionary<string, string> { ["ash_snow"] = "B" },
                restoredAfter.Sim.State.DreamChoices);
            Assert.Equal(sim.State.DreamChoices, restoredAfter.Sim.State.DreamChoices);
            Assert.Equal(sim.State.Fertility.Value, restoredAfter.Sim.State.Fertility.Value, 9);
        }
        finally
        {
            ResetModifiers();
        }
    }

    [Fact]
    public void FeralCap_Default3_Enraged4()
    {
        // AC 5: a fresh run reads Modifiers.FeralCap == 3 (D4 default); after
        // Dream C Option B it reads 4. Queryable + serializable only — the
        // Feral system consumer lands M5-001. The fresh-run assert passes even
        // at cycle-3 RED (the static default is 3); the red is the after-choice
        // == 4 assert.
        ResetModifiers();
        try
        {
            int feralCapAtPark = 0;
            DriveToDreamPark(10, "B", s => feralCapAtPark = ModifierInt("FeralCap"));
            Assert.Equal(3, feralCapAtPark); // fresh-run default (D4)
            Assert.Equal(4, ModifierInt("FeralCap")); // RED: stays 3
        }
        finally
        {
            ResetModifiers();
        }
    }
}
