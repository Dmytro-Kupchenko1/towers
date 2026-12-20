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
}