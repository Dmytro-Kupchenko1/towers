using System.Reflection;
using System.Text.Json;
using Xunit;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// Mechanical enforcement of the AGENTS.md hard boundaries and ARCHITECTURE §1/§3
/// contracts, so the SDLC gates don't have to rely on reviewer vigilance:
/// - Bloomfall.Sim has zero Godot dependencies (net8.0).
/// - No unseeded System.Random anywhere in the sim (seeded named Rng streams only).
/// - Rule code uses only + − × ÷ sqrt — no transcendentals.
/// - Every data/ JSON file parses and keeps its expected top-level shape.
/// </summary>
public class ArchitectureTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static IEnumerable<string> SimSourceFiles() =>
        Directory.GetFiles(Path.Combine(RepoRoot(), "src", "Bloomfall.Sim"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.Combine("obj", "")) && !f.Contains(Path.Combine("bin", "")));

    [Fact]
    public void SimProject_HasZeroGodotReferences()
    {
        string csproj = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Bloomfall.Sim", "Bloomfall.Sim.csproj"));
        // Ignore XML comments — the boundary is about actual references/SDKs.
        string code = System.Text.RegularExpressions.Regex.Replace(csproj, @"<!--.*?-->", "",
            System.Text.RegularExpressions.RegexOptions.Singleline);
        Assert.DoesNotContain("Godot", code, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("net8.0", code);
    }

    [Fact]
    public void SimSource_UsesNoUnseededSystemRandom()
    {
        foreach (string file in SimSourceFiles())
        {
            string text = File.ReadAllText(file);
            Assert.DoesNotContain("new System.Random", text);
            Assert.DoesNotContain("new Random(", text);
            Assert.DoesNotContain("Random.Shared", text);
        }
    }

    [Fact]
    public void SimSource_UsesNoTranscendentals()
    {
        // ARCHITECTURE §1: rule code uses only + − × ÷ sqrt and table lookups.
        // Abs/Min/Max/Sqrt/Floor/Ceiling/Round are allowed; transcendentals are not.
        var forbidden = new System.Text.RegularExpressions.Regex(
            @"Math\.(Sin|Cos|Tan|Asin|Acos|Atan2?|Exp|Log10?|Pow|Cbrt|Sinh|Cosh|Tanh|Hyperbolic)\b");
        foreach (string file in SimSourceFiles())
        {
            string text = File.ReadAllText(file);
            var match = forbidden.Match(text);
            Assert.False(match.Success,
                $"{Path.GetRelativePath(RepoRoot(), file)} uses transcendental '{match.Value}' — rule code is + − × ÷ sqrt only.");
        }
    }

    [Fact]
    public void DataFiles_ParseAndKeepExpectedShape()
    {
        string dataDir = Path.Combine(RepoRoot(), "data");
        Assert.True(Directory.Exists(dataDir), "data/ directory missing");

        // Expected top-level keys per canonical file (relative to data/).
        // New files only need to be valid JSON; known files must keep their shape.
        var expected = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["enemies.json"] = ["enemies"],
            ["ferals.json"] = ["archetypes"],
            ["fertility.json"] = ["fertility_bands"],
            ["frames.json"] = ["frames"],
            ["hybrids.json"] = ["combos"],
            ["mood.json"] = ["bands"],
            ["organs.json"] = ["organs"],
            ["tools.json"] = ["tools"],
            // M3-005 Cycle 1 (AC 9): dream script catalog (D9) — top-level shape
            // pinned now; the 3-dreams content pin lives in DreamTests.
            ["dreams/heartwood.json"] = ["dreams"],
        };

        int count = 0;
        foreach (string file in Directory.GetFiles(dataDir, "*.json", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(dataDir, file).Replace(Path.DirectorySeparatorChar, '/');
            string text = File.ReadAllText(file);
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(text);
            }
            catch (JsonException e)
            {
                Assert.Fail($"data/{rel} is not valid JSON: {e.Message}");
                continue;
            }

            using (doc)
            {
                Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
                if (expected.TryGetValue(rel, out string[]? keys) && keys is not null)
                {
                    foreach (string key in keys)
                        Assert.True(doc.RootElement.TryGetProperty(key, out _),
                            $"data/{rel} is missing expected top-level key '{key}'.");
                }
                else if (rel.StartsWith("maps/", StringComparison.Ordinal))
                {
                    Assert.True(doc.RootElement.TryGetProperty("id", out _), $"data/{rel} missing 'id'.");
                    Assert.True(doc.RootElement.TryGetProperty("grid", out _), $"data/{rel} missing 'grid'.");
                }
                else if (rel.StartsWith("waves/", StringComparison.Ordinal))
                {
                    Assert.True(doc.RootElement.TryGetProperty("waves", out _), $"data/{rel} missing 'waves'.");
                }
            }
            count++;
        }
        Assert.True(count > 0, "no JSON files found under data/");
    }

    // ---------- M3-003 Cycle 10: checkpoint API boundaries (AC 7) ----------

    /// <summary>Walk a type graph's public instance property types
    /// (recursing through arrays/lists); yields every distinct non-primitive
    /// type reachable from the root.</summary>
    private static IEnumerable<Type> PropertyTypeGraph(Type root)
    {
        var seen = new HashSet<Type>();
        var stack = new Stack<Type>();
        stack.Push(root);
        var result = new List<Type>();
        while (stack.Count > 0)
        {
            Type t = stack.Pop();
            if (t.IsPrimitive || t == typeof(string) || t == typeof(decimal) || !seen.Add(t))
                continue;
            if (t.IsArray)
            {
                stack.Push(t.GetElementType()!);
                continue;
            }
            if (t.IsGenericType)
            {
                foreach (Type arg in t.GetGenericArguments())
                    stack.Push(arg);
                continue;
            }
            result.Add(t);
            foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                if (p.CanRead && p.GetMethod is not null && p.GetMethod.IsPublic)
                    stack.Push(p.PropertyType);
        }
        return result;
    }

    [Fact]
    public void CheckpointApi_HasNoGodotTypes()
    {
        // The serialized graph (envelope + every nested section POCO, and the
        // RunState entity graph behind it) must resolve only to System.* /
        // Bloomfall.Sim.* types — no Godot types can ever enter the JSON
        // (ARCHITECTURE §2/§5; Bloomfall.Sim is net8.0 zero-Godot).
        Type[] apiRoots =
        {
            typeof(Bloomfall.Sim.RunCheckpoint),
            typeof(Bloomfall.Sim.CheckpointEnvelope),
            typeof(Bloomfall.Sim.CheckpointMapSection),
            typeof(Bloomfall.Sim.CheckpointSimSection),
            typeof(Bloomfall.Sim.CheckpointRngSection),
        };

        foreach (Type root in apiRoots)
        {
            foreach (Type t in PropertyTypeGraph(root))
            {
                string ns = t.Namespace ?? "";
                bool allowed = ns == "System" || ns == "System.Collections.Generic"
                    || ns.StartsWith("System.", StringComparison.Ordinal)
                    || ns == "Bloomfall.Sim" || ns.StartsWith("Bloomfall.Sim.", StringComparison.Ordinal);
                Assert.True(allowed,
                    $"checkpoint API type '{t.FullName}' is outside System.* / Bloomfall.Sim.*");
                Assert.DoesNotContain("Godot", t.FullName, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void SimFolderLayout_MatchesArchitectureSection2()
    {
        // M3a-006: Economy/ToolCatalog.cs → Tools/, Economy/SampleRack.cs →
        // Grafting/, namespaces aligned with folders; Mutation/ is reserved
        // for M5-002 (FeralTriggerSystem/ContagionSystem/FeralResolution) and
        // keeps a README.md placeholder until then (ARCHITECTURE §2).
        string simDir = Path.Combine(RepoRoot(), "src", "Bloomfall.Sim");
        Assert.True(File.Exists(Path.Combine(simDir, "Tools", "ToolCatalog.cs")),
            "ToolCatalog.cs must live in src/Bloomfall.Sim/Tools/ (ARCHITECTURE §2)");
        Assert.True(File.Exists(Path.Combine(simDir, "Grafting", "SampleRack.cs")),
            "SampleRack.cs must live in src/Bloomfall.Sim/Grafting/ (ARCHITECTURE §2)");
        Assert.False(File.Exists(Path.Combine(simDir, "Economy", "ToolCatalog.cs")),
            "ToolCatalog.cs must have moved out of Economy/");
        Assert.False(File.Exists(Path.Combine(simDir, "Economy", "SampleRack.cs")),
            "SampleRack.cs must have moved out of Economy/");
        // Resolve by simple name (reflection) so the test compiles pre-move —
        // RED must be assertion-red (wrong namespace), not compile-red.
        var simAsm = typeof(Bloomfall.Sim.Run).Assembly;
        Type? toolCatalog = simAsm.GetTypes().FirstOrDefault(t => t.Name == "ToolCatalog");
        Type? sampleRack = simAsm.GetTypes().FirstOrDefault(t => t.Name == "SampleRack");
        Assert.NotNull(toolCatalog);
        Assert.NotNull(sampleRack);
        Assert.Equal("Bloomfall.Sim.Tools", toolCatalog!.Namespace);
        Assert.Equal("Bloomfall.Sim.Grafting", sampleRack!.Namespace);
        Assert.True(File.Exists(Path.Combine(simDir, "Mutation", "README.md")),
            "Mutation/ is reserved for M5-002 — keep a README.md placeholder");
    }
}