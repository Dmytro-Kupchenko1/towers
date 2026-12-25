using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// M3a-005 Cycle 2 (AC 3 part 1, D5 + cache-poisoning rule): the
/// SpriteTextures frame branch must fall back to s0 on a stage&gt;0 miss,
/// log GD.PrintWarn, and cache the result under the requested
/// {kind}/{id}/s{stage} key. Source-text pins — ViewNodeBindingTests
/// pattern: SpriteTextures.Get needs the Godot runtime (ResourceLoader),
/// so no instantiation; read the .cs file as text from repo root.
/// RED at cycle start: no s0 fallback, no GD.PrintWarn in
/// src/Bloomfall.Game/View/SpriteTextures.cs.
/// </summary>
public class SpriteWiringTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string ReadView(string file) =>
        File.ReadAllText(Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "View", file));

    /// <summary>Brace-matched class body for precise per-class pins.</summary>
    private static string ClassBody(string code, string className)
    {
        Match decl = Regex.Match(code, $@"\b(?:partial\s+)?class\s+{className}\b[^{{]*\{{");
        Assert.True(decl.Success, $"SpriteTextures.cs declares no class {className}");
        int i = decl.Index + decl.Length;
        int depth = 1;
        while (i < code.Length && depth > 0)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}') depth--;
            i++;
        }
        return code[decl.Index..i];
    }

    /// <summary>
    /// D5: on a stage&gt;0 miss the frame branch retries the s0 path
    /// (SpriteRegistry.PathForFrame(id, 0) or PathFor("frame", id, 0)),
    /// logs GD.PrintWarn, and caches the fallback under the requested
    /// {kind}/{id}/s{growthStage} key — cache-poisoning rule: the fallback
    /// texture caches under its own s{stage} key; the s0 entry keeps
    /// independent semantics; a missing s0 still caches null →
    /// placeholder path.
    /// </summary>
    [Fact]
    public void SpriteTextures_FrameFallbackToS0_WithWarn()
    {
        string code = ReadView("SpriteTextures.cs");
        string body = ClassBody(code, "SpriteTextures");

        // Stage>0 guard on the fallback branch (enemy branch keeps stage
        // ignored — the retry itself pins frame semantics).
        Assert.Matches(new Regex(@"growthStage\s*(?:>=|!=|>)\s*0"), body);

        // Stage-0 retry in either sanctioned API form.
        Match viaPathForFrame = Regex.Match(body, @"PathForFrame\(\s*[\w.]+\s*,\s*0\s*\)");
        Match viaPathFor = Regex.Match(body, @"PathFor\(\s*""frame""\s*,\s*[\w.]+\s*,\s*0\s*\)");
        Assert.True(viaPathForFrame.Success || viaPathFor.Success,
            "frame branch has no s0 retry: expected SpriteRegistry.PathForFrame(id, 0) " +
            "or PathFor(\"frame\", id, 0) on a stage>0 miss");

        // Logged warning when the fallback fires (D5).
        Assert.Contains("GD.PrintWarn", body);

        // Cache-poisoning rule: the result (fallback or null) caches under
        // the requested key {kind}/{id}/s{growthStage} — not under the s0 key.
        Assert.Contains("{kind}/{id}/s{growthStage}", body);
        Assert.Matches(new Regex(@"_cache\[key\]\s*="), body);
    }

    // ── Cycle 3 (AC 3 part 2): OrganismViewNode stage re-pick + wrapper
    // assignment. Source pins on src/Bloomfall.Game/View/ViewSyncNode.cs —
    // RED today: GrowthStage is a plain field picked once in _Ready, and
    // SyncViews assigns it only inside the creation-only initializer.

    /// <summary>
    /// OrganismViewNode must declare a change-detecting GrowthStage property
    /// (the CorpsePileViewNode.Members pattern: get/set with an early-return
    /// on unchanged value) whose setter swaps the sprite child via
    /// SpriteTextures.Get — AC 3: renders _s{GrowthStage} and swaps on stage
    /// change.
    /// </summary>
    [Fact]
    public void OrganismViewNode_RepicksSpriteOnGrowthStageChange()
    {
        string code = ReadView("ViewSyncNode.cs");
        string body = ClassBody(code, "OrganismViewNode");

        // Property form (not the plain field `public int GrowthStage;`):
        // the name is followed by a `{` body, with a set accessor — the
        // Members-mirror shape (`public int Members { get; set { ... } }`).
        Match propertyForm = Regex.Match(body, @"public\s+int\s+GrowthStage\s*\{");
        Assert.True(propertyForm.Success,
            "OrganismViewNode declares `public int GrowthStage;` as a plain " +
            "field — expected a change-detecting property (CorpsePileViewNode." +
            "Members pattern) so stage changes re-pick the sprite");
        Assert.Matches(new Regex(@"\bset\b\s*(?:\r?\n)?\s*\{"), body);

        // The sprite is (re)picked through SpriteTextures.Get inside the
        // class — the setter must drive a sprite child swap on change.
        Assert.Contains("SpriteTextures.Get", body);
    }

    /// <summary>
    /// SyncViews must assign node.GrowthStage = view.GrowthStage EVERY sync
    /// (not only at creation), mirroring the sanctioned CorpsePileViewNode
    /// shape: `CorpsePileViewNode pileNode = (CorpsePileViewNode)view.Node;
    /// pileNode.Members = view.Members;` — cast + assign outside the
    /// `if (view.Node is null)` creation block.
    /// </summary>
    [Fact]
    public void SyncViews_AssignsGrowthStageEverySync()
    {
        string code = ReadView("ViewSyncNode.cs");

        // The cast form is the sanctioned mirror: `(OrganismViewNode)view.Node`
        // followed (nearby) by `GrowthStage = view.GrowthStage`. Today the
        // only occurrence of the assignment is inside the creation-only
        // object initializer, with no cast anywhere in the file.
        Match castAssign = Regex.Match(code,
            @"\(OrganismViewNode\)\s*view\.Node[\s\S]{0,300}?GrowthStage\s*=\s*view\.GrowthStage");
        Assert.True(castAssign.Success,
            "SyncViews assigns GrowthStage only at creation — expected the " +
            "CorpsePileViewNode.Members mirror: `(OrganismViewNode)view.Node` " +
            "cast + `GrowthStage = view.GrowthStage` assignment every sync");
    }

    /// <summary>
    /// M0-003 bug-1 trap guard: the null-texture placeholder quad path must
    /// survive the cycle 3 refactor (passes today — pinned anyway so the
    /// GREEN half cannot silently drop it).
    /// </summary>
    [Fact]
    public void OrganismViewNode_PlaceholderQuadPreserved()
    {
        string code = ReadView("ViewSyncNode.cs");
        string body = ClassBody(code, "OrganismViewNode");

        Assert.Contains("ViewPlaceholders.Quad(\"OrganismPlaceholder\"", body);
    }
}