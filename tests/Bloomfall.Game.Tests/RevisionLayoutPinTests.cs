using System;
using System.IO;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// BACKLOG-005 revision loop 1 (6c defects 1 + 3): source-text pins on the
/// view-side layout fixes — Godot Control/scene-tree code is not xunit-
/// testable headless (AGENTS.md), so the fixes are pinned textually
/// (QaBootHookTests pattern). Defect 1: DreamModal._Ready must give the root
/// Control an explicit anchored center size/position and explicit stacked
/// sizes on _dreamText/_optionA/_optionB (bible §6: no zero-size nested
/// Controls). Defect 3: the HUD left-column labels must carry explicit Sizes
/// and the preview panel an explicit offset clear of the soil-band seam.
/// </summary>
public class RevisionLayoutPinTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string Read(string relativePath) =>
        File.ReadAllText(Path.Combine(RepoRoot(), relativePath));

    /// <summary>6c defect 1 (MAJOR): DreamModal root + children explicitly
    /// sized/positioned — centered 420×180 anchored panel, stacked children.
    /// Revision loop 2 (6c re-grade defect 1, axis 3): the side-by-side
    /// 188×48 button row clipped "Plant something that hates silence."
    /// mid-word and fused the two labels with zero gutter — buttons stack
    /// vertically at full panel width (388×36, y≈96/138) so each option is
    /// a distinct, fully legible row (ux-spec modal-open checklist).</summary>
    [Fact]
    public void DreamModal_Ready_ExplicitCenteredLayout()
    {
        string modal = Read(Path.Combine("src", "Bloomfall.Game", "Scenes", "DreamModal.cs"));

        // Root Control: anchored center preset + explicit 420×180 size.
        Assert.Contains("SetAnchorsPreset(Control.LayoutPreset.Center)", modal);
        Assert.Contains("Size = new Vector2(420f, 180f)", modal);
        // Centered on the viewport rect (point anchors + parent-space top-left).
        Assert.Contains("GetViewport().GetVisibleRect().Size - Size", modal);

        // Bark backing plate behind the text + buttons (ux-spec modal-open).
        Assert.Contains("BarkBacking", modal);

        // Stacked children with explicit sizes (bible §6): dream text on top.
        Assert.Contains("Name = \"DreamText\"", modal);
        Assert.Contains("Position = new Vector2(16f, 16f)", modal);
        Assert.Contains("Size = new Vector2(388f, 72f)", modal);

        // Option buttons: vertical stack, full panel width (388 px) — loop 2
        // fix. Option A at y=96, Option B at y=138; both 388×36 so every
        // option label ("Plant something that hates silence." /
        // "Feed the roots what falls.") fits on one legible row with a
        // 6 px gutter between rows.
        Assert.Contains("Name = \"OptionA\"", modal);
        Assert.Contains("Position = new Vector2(16f, 96f)", modal);
        Assert.Contains("Size = new Vector2(388f, 36f)", modal);
        Assert.Contains("Name = \"OptionB\"", modal);
        Assert.Contains("Position = new Vector2(16f, 138f)", modal);
        // No leftover side-by-side row (old 188×48 at y=108).
        Assert.DoesNotContain("Position = new Vector2(216f, 108f)", modal);
        Assert.DoesNotContain("Size = new Vector2(188f, 48f)", modal);

        // Visible gating kept as-is (6c defect 1: "keep Visible gating").
        Assert.Contains("Visible = false; // shown by _Process once a dream goes pending", modal);
    }

    /// <summary>6c defect 3 (MINOR): HUD left-column labels explicitly sized;
    /// hint box + preview offset clear of the soil-band seam / diagonal stripe
    /// that struck through the vent line in the modal-open + rot goldens.</summary>
    [Fact]
    public void Hud_LeftColumn_ExplicitSizesAndOffsets()
    {
        string hud = Read(Path.Combine("src", "Bloomfall.Game", "Ui", "Hud.cs"));

        // Wallet labels + hint carry explicit sizes (zero-size class swept).
        Assert.Contains("_sapLabel.Size = new Vector2(320, 22);", hud);
        Assert.Contains("_compostLabel.Size = new Vector2(320, 22);", hud);
        Assert.Contains("_sapLevelLabel.Size = new Vector2(320, 22);", hud);
        Assert.Contains("_waveLabel.Size = new Vector2(320, 22);", hud);
        Assert.Contains("_tickLabel.Size = new Vector2(320, 22);", hud);
        Assert.Contains("_phaseLabel.Size = new Vector2(320, 22);", hud);
        Assert.Contains("_hintLabel.Size = new Vector2(560, 22);", hud);

        // Preview panel: explicit offset right of the diagonal soil stripe
        // (x ≤ 101 through y 272–372) and below the band seam (y ≈ 248).
        Assert.Contains("_previewLabel.Position = new Vector2(120, 272);", hud);
        Assert.Contains("_previewLabel.Size = new Vector2(560, 100);", hud);
    }
}