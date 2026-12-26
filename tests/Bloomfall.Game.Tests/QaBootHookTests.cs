using System;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Bloomfall.Game.Tests;

/// <summary>
/// BACKLOG-005 Cycle 4 (AC 1/2/3/7): source-text pins on
/// src/Bloomfall.Game/Scenes/Boot.cs for the QA script hook — SpriteQaHookTests
/// pattern (plain text parse, no Godot instantiation). Pins:
/// --qa-script / --qa-screenshot / --qa-ticks detection via
/// OS.GetCmdlineUserArgs() (mirroring the Boot.cs:398/416 --scripted-loop/
/// --sprite-qa lines), script read + parse + ExtractSeed textually before
/// `new Run(seed:` (default seed 1234 and the res://res/data + repo-root
/// fallback resolution kept intact — plan Risk 2), dump-state through
/// RunCheckpoint.CaptureJson via QaScriptRunner, SavePng capture in exactly
/// the three pinned modes (script final action / --qa-ticks no script / first
/// processed frame with no flags — no fourth mode, plan Risk 6) with a
/// capture log line recording tick, phase, _animTime (ux-spec capture
/// contract; _animTime Combat gate Boot.cs:491), and the "Bloomfall QA
/// preflight" line emitted when QA flags are active (AC 7 — Boot.cs cannot
/// pgrep portably; the shell command lives in the skill, evaluator note 8).
/// RED state: Boot.cs has no QA code yet — every pin fails on absent tokens.
/// </summary>
public class QaBootHookTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string BootCs => File.ReadAllText(
        Path.Combine(RepoRoot(), "src", "Bloomfall.Game", "Scenes", "Boot.cs"));

    /// <summary>AC 1/2: flag detection mirrors the --scripted-loop line
    /// (OS.GetCmdlineUserArgs().Contains); the script/screenshot path is the
    /// cmdline token after the flag (value extraction = flag index + 1).</summary>
    [Fact]
    public void QaFlags_DetectedFromCmdlineUserArgs()
    {
        string boot = BootCs;

        Regex scriptDetect = new(@"OS\.GetCmdlineUserArgs\(\)\s*\.Contains\(\s*""--qa-script""\s*\)");
        Assert.True(scriptDetect.IsMatch(boot),
            "Boot.cs has no OS.GetCmdlineUserArgs().Contains(\"--qa-script\") detection " +
            "(mirror of the --scripted-loop/--sprite-qa lines)");

        Regex shotDetect = new(@"OS\.GetCmdlineUserArgs\(\)\s*\.Contains\(\s*""--qa-screenshot""\s*\)");
        Assert.True(shotDetect.IsMatch(boot),
            "Boot.cs has no OS.GetCmdlineUserArgs().Contains(\"--qa-screenshot\") detection");

        // Value extraction: the path is the token after the flag — either the
        // loop-index form args[i + 1] or IndexOf(flag) + 1.
        Regex valueExtraction = new(
            @"\[\s*\w+\s*\+\s*1\s*\]|IndexOf\(\s*""--qa-(?:script|screenshot)""\s*\)\s*\+\s*1");
        Assert.True(valueExtraction.IsMatch(boot),
            "Boot.cs has no flag-value extraction (token after the flag: args[i + 1] / " +
            "IndexOf(flag) + 1)");
    }

    /// <summary>AC 1/2 (plan Risk 2 regression): in _Ready the script read +
    /// parse + ExtractSeed textually precede `new Run(seed:`; default seed 1234
    /// and the res://res/data + repo-root fallback resolution (Boot.cs:80-83)
    /// stay intact; parse errors log `qa-script error: line N: ...` and exit
    /// non-zero via GetTree().Quit(1).</summary>
    [Fact]
    public void QaSeed_ParsedBeforeRunConstruction()
    {
        string boot = BootCs;

        // Risk 2: the data-root resolution + default-seed Run construction are
        // kept intact (regression guards — pass on the current Boot.cs too).
        Assert.Contains("res://res/data", boot);
        Regex runCtor = new(@"new Run\(\s*seed:");
        Assert.True(runCtor.IsMatch(boot),
            "Boot.cs lost the Run construction (new Run(seed: …))");
        Assert.Contains("1234", boot); // default seed 1234 (parser DefaultSeed / literal)

        // Script parse + ExtractSeed happen BEFORE the Run is constructed —
        // the seed is applied pre-Run (QaScriptRunner never re-seeds).
        int parseIdx = boot.IndexOf("QaScriptParser.Parse", StringComparison.Ordinal);
        int extractIdx = boot.IndexOf("ExtractSeed", StringComparison.Ordinal);
        int runIdx = boot.IndexOf("new Run(seed:", StringComparison.Ordinal);
        Assert.True(parseIdx >= 0,
            "Boot.cs has no QaScriptParser.Parse call (script read + parse in _Ready)");
        Assert.True(extractIdx >= 0,
            "Boot.cs has no ExtractSeed call (default seed 1234 via QaScriptParser.ExtractSeed)");
        Assert.True(runIdx > parseIdx,
            "the script parse must textually precede `new Run(seed:` (seed applied pre-Run)");
        Assert.True(runIdx > extractIdx,
            "ExtractSeed must textually precede `new Run(seed:` (seed applied pre-Run)");

        // Parse error: `qa-script error: line N: ...` + non-zero exit.
        Assert.Contains("qa-script error", boot);
        Assert.Matches(@"GetTree\(\)\.Quit\(\s*1\s*\)", boot);
    }

    /// <summary>AC 2: dump-state goes through the canonical serializer —
    /// Boot.cs constructs QaScriptRunner with the data-driven loaders (the
    /// Boot.cs:694-714 LoadFrameIds/LoadCompostPerGrowthStage reuse) and the
    /// runner's dump-state writes RunCheckpoint.CaptureJson.</summary>
    [Fact]
    public void QaDump_UsesCaptureJson()
    {
        string boot = BootCs;

        Assert.Contains("RunCheckpoint.CaptureJson", boot);

        Regex runnerCtor = new(
            @"new QaScriptRunner\(\s*_run,\s*LoadFrameIds\(\s*_run\.DataDir\s*\),\s*" +
            @"LoadCompostPerGrowthStage\(\s*_run\.DataDir\s*\),\s*GD\.Print\s*\)");
        Assert.True(runnerCtor.IsMatch(boot),
            "Boot.cs does not construct QaScriptRunner(_run, LoadFrameIds(_run.DataDir), " +
            "LoadCompostPerGrowthStage(_run.DataDir), GD.Print)");
    }

    /// <summary>AC 3 (plan Risk 6): SavePng capture via the SDK-verified chain
    /// GetViewport().GetTexture().GetImage().SavePng(path) — GodotSharp 4.8.0
    /// reflection probe: Viewport.GetTexture() → ViewportTexture,
    /// ViewportTexture.GetImage() → Godot.Image, Image.SavePng(String path).
    /// Exactly the three pinned capture modes (after the script's final action;
    /// --qa-ticks &lt;n&gt; with no script; first processed frame with no flags —
    /// no fourth mode: one SavePng call site shared by all three), and the
    /// capture log line records tick, phase, _animTime (ux-spec capture
    /// contract; _animTime Combat gate Boot.cs:491).</summary>
    [Fact]
    public void QaScreenshot_SavePngAndCaptureModes()
    {
        string boot = BootCs;

        // The SDK-verified save chain — one call site (the three trigger modes
        // share it; a fourth mode would need another call site).
        Regex saveChain = new(@"GetViewport\(\)\s*\.GetTexture\(\)\s*\.GetImage\(\)\s*\.SavePng\(");
        Assert.True(saveChain.IsMatch(boot),
            "Boot.cs has no GetViewport().GetTexture().GetImage().SavePng(path) capture " +
            "(GodotSharp 4.8.0-verified chain)");
        Assert.Single(Regex.Matches(boot, @"SavePng\("));

        // Mode 2 marker: --qa-ticks <n> with no script (advance n ticks via
        // the same fixed-delta path, then capture).
        Regex ticksDetect = new(@"OS\.GetCmdlineUserArgs\(\)\s*\.Contains\(\s*""--qa-ticks""\s*\)");
        Assert.True(ticksDetect.IsMatch(boot),
            "Boot.cs has no OS.GetCmdlineUserArgs().Contains(\"--qa-ticks\") detection " +
            "(no-script tick-count capture mode)");

        // QA state fields — mirror of _scriptedLoop/_scriptDone (advancing
        // stops after capture; mode 3 captures on the first processed frame).
        foreach (string field in new[] { "_qaScriptPath", "_qaScreenshotPath", "_qaTicks", "_qaScript", "_qaDone" })
            Assert.Contains(field, boot);

        // Capture log line records tick, phase, _animTime (ux-spec contract).
        MatchCollection prints = Regex.Matches(boot, @"GD\.Print\(\$""[^""]*""\)");
        Assert.Contains(prints, m =>
            m.Value.Contains("tick=") && m.Value.Contains("phase=") && m.Value.Contains("_animTime"));
    }

    /// <summary>BUG-01 (revision loop 1, bugs/BUG-01.md): the --qa-script read
    /// catch must be broad — File.ReadAllText throws IOException on a missing
    /// path; a QaScriptError-only catch escaped _Ready, left _run null, and
    /// flooded _Process with NREs at the `_run.Sim.Grid` read (no quit). Pins:
    /// broad catch right after the read, the `qa-script error: cannot read
    /// <path>: <msg>` log format, and the non-zero exit.</summary>
    [Fact]
    public void QaScriptMissingFile_CaughtAndQuits()
    {
        string boot = BootCs;

        int parseIdx = boot.IndexOf("QaScriptParser.Parse(File.ReadAllText", StringComparison.Ordinal);
        Assert.True(parseIdx >= 0,
            "Boot.cs lost the File.ReadAllText script read (QaScriptParser.Parse(File.ReadAllText(…)))");

        int catchIdx = boot.IndexOf("catch (Exception", parseIdx, StringComparison.Ordinal);
        Assert.True(catchIdx >= 0 && catchIdx - parseIdx < 400,
            "the script read must sit in a broad catch (BUG-01: a missing --qa-script " +
            "path throws IOException, not QaScriptError)");

        Assert.DoesNotContain("catch (QaScriptError e)", boot);
        Assert.Contains("qa-script error: cannot read", boot);
        Assert.Matches(@"GetTree\(\)\.Quit\(\s*1\s*\)", boot);

        // The pending-frame NRE: Quit(1) in _Ready does not stop _Process for
        // the frame in flight — _Process must guard a null _run before the
        // `_run.Sim.Grid` read.
        int procIdx = boot.IndexOf("public override void _Process", StringComparison.Ordinal);
        int guardIdx = boot.IndexOf("if (_run is null)", procIdx, StringComparison.Ordinal);
        Assert.True(guardIdx >= 0 && guardIdx - procIdx < 600,
            "_Process must guard a null _run (BUG-01 quit path) before the Grid read");
    }

    /// <summary>AC 7: the "Bloomfall QA preflight" log line is emitted when QA
    /// flags are active (Boot.cs cannot pgrep portably — the shell command
    /// lives in the sdlc-manual-test skill, evaluator note 8; pinned here as a
    /// text marker emitted after the QA-flag detection).</summary>
    [Fact]
    public void QaPreflight_LogLine()
    {
        string boot = BootCs;

        Assert.Contains("Bloomfall QA preflight", boot);

        // Emitted when QA flags are active: the line textually follows the
        // --qa-script detection (flag-gated emission).
        int detectIdx = boot.IndexOf("--qa-script", StringComparison.Ordinal);
        int preflightIdx = boot.IndexOf("Bloomfall QA preflight", StringComparison.Ordinal);
        Assert.True(detectIdx >= 0 && preflightIdx > detectIdx,
            "\"Bloomfall QA preflight\" must be emitted when QA flags are active " +
            "(textually after the --qa-script detection)");
    }
}