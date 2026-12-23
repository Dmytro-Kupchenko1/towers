using System.Reflection;
using System.Text.Json;
using Bloomfall.Sim.Grid;
using Xunit;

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
/// </summary>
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
}
