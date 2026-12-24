using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// AC 4 (BACKLOG-004 impl-plan Cycle 2): `.tscn` binding guard, pure text
/// parsing — no Godot types instantiated (Node2D crashes headless xunit,
/// M0-003 knowledge note 2). Mirrors ViewSyncTests.RepoRoot()'s BLOOMFALL.sln
/// walk. Guards the da28b41 editor-stripping failure mode: a scene whose
/// script bindings were stripped by the editor still loads headless but
/// renders nothing.
/// </summary>
public class SceneBindingTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string ScenesDir => Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes");

    private static string ProjectRoot => Path.Combine(RepoRoot(), "src", "Bloomfall.Game");

    /// <summary>Explicit Node-base allowlist (eval note 1) — extend with a comment if future scenes need it.</summary>
    private static readonly HashSet<string> NodeBaseAllowlist = new(StringComparer.Ordinal)
    {
        "Node", "Node2D", "Control", "CanvasItem", "Camera2D", "Node3D",
    };

    private static IEnumerable<string> SceneFiles() => Directory.EnumerateFiles(ScenesDir, "*.tscn").OrderBy(p => p, StringComparer.Ordinal);

    /// <summary>AC 4 item 5 (the golden shape): Boot.tscn binds Scenes/Boot.cs exactly.</summary>
    [Fact]
    public void Boot_Tscn_Pins_CurrentGoldenBinding()
    {
        string boot = File.ReadAllText(Path.Combine(ScenesDir, "Boot.tscn"));
        Assert.Contains("[ext_resource type=\"Script\" path=\"res://Scenes/Boot.cs\" id=\"1_boot\"]", boot);
        Assert.Contains("script = ExtResource(\"1_boot\")", boot);
    }

    /// <summary>
    /// M3a-003-25d Cycle 2 (AC 3): Boot.tscn root is Node3D and Boot.cs declares
    /// `partial class Boot : Node3D`. Text parse only — no Godot instantiation.
    /// The golden binding test above is unchanged: script binding + uid survive
    /// the root-type swap.
    /// </summary>
    [Fact]
    public void Boot_Tscn_Root_IsNode3D()
    {
        string boot = File.ReadAllText(Path.Combine(ScenesDir, "Boot.tscn"));
        Assert.Contains("[node name=\"Boot\" type=\"Node3D\"]", boot);

        string code = File.ReadAllText(Path.Combine(ProjectRoot, "Scenes", "Boot.cs"));
        Match decl = Regex.Match(code, @"\bpartial\s+class\s+Boot\s*:\s*([A-Za-z_][\w.]*)");
        Assert.True(decl.Success, "Boot.cs declares no 'partial class Boot : <Base>'");
        Assert.Equal("Node3D", decl.Groups[1].Value);
    }

    /// <summary>AC 4 item 1: every scene declares ≥1 Script ext_resource (zero script bindings is the da28b41 failure).</summary>
    [Fact]
    public void EveryScene_DeclaresAtLeastOneScriptExtResource()
    {
        string[] scenes = SceneFiles().ToArray();
        Assert.NotEmpty(scenes);
        Regex extScript = new(@"^\[ext_resource\s+type=""Script""\s", RegexOptions.Multiline);
        foreach (string scene in scenes)
            Assert.True(extScript.IsMatch(File.ReadAllText(scene)),
                $"{Path.GetFileName(scene)} declares no [ext_resource type=\"Script\" …] binding");
    }

    /// <summary>AC 4 item 2: every script = ExtResource("id") has a matching Script ext_resource with that id.</summary>
    [Fact]
    public void EveryScriptBinding_MatchesAnExtResourceId()
    {
        Regex binding = new(@"script\s*=\s*ExtResource\(""([^""]+)""\)");
        Regex extId = new(@"^\[ext_resource\s+type=""Script""[^]]*id=""([^""]+)""\]", RegexOptions.Multiline);
        foreach (string scene in SceneFiles())
        {
            string text = File.ReadAllText(scene);
            HashSet<string> declared = extId.Matches(text).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
            foreach (Match m in binding.Matches(text))
                Assert.Contains(m.Groups[1].Value, declared);
        }
    }

    /// <summary>AC 4 item 3: each res:// path in a Script ext_resource resolves to an existing file (res:// → project root).</summary>
    [Fact]
    public void EveryScriptPath_ResolvesToExistingCsFile()
    {
        Regex extScript = new(@"^\[ext_resource\s+type=""Script""\s+path=""res://([^""]+)""", RegexOptions.Multiline);
        foreach (string scene in SceneFiles())
        {
            string text = File.ReadAllText(scene);
            foreach (Match m in extScript.Matches(text))
            {
                string resolved = Path.Combine(ProjectRoot, m.Groups[1].Value);
                Assert.True(File.Exists(resolved),
                    $"{Path.GetFileName(scene)}: res://{m.Groups[1].Value} does not resolve under src/Bloomfall.Game/");
            }
        }
    }

    /// <summary>AC 4 item 4: each referenced .cs declares a partial class deriving from an allowlisted Node base.</summary>
    [Fact]
    public void EveryBoundCs_DeclaresPartialNodeBaseClass()
    {
        Regex extScript = new(@"^\[ext_resource\s+type=""Script""\s+path=""res://([^""]+)""", RegexOptions.Multiline);
        // e.g. "public partial class Boot : Node2D" (also abstract/partial orderings).
        Regex classDecl = new(@"\bpartial\s+class\s+\w+\s*:\s*([A-Za-z_][\w.]*)");
        foreach (string scene in SceneFiles())
        {
            string text = File.ReadAllText(scene);
            foreach (Match m in extScript.Matches(text))
            {
                string cs = Path.Combine(ProjectRoot, m.Groups[1].Value);
                string code = File.ReadAllText(cs);
                Match decl = classDecl.Match(code);
                Assert.True(decl.Success, $"{Path.GetFileName(cs)} declares no 'partial class <Name> : <Base>'");
                string baseName = decl.Groups[1].Value.Split('.').Last();
                Assert.Contains(baseName, NodeBaseAllowlist);
            }
        }
    }
}