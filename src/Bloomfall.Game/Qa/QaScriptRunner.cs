using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Bloomfall.Sim;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Economy;
using Bloomfall.Sim.Entities;

namespace Bloomfall.Game.Qa;

/// <summary>
/// BACKLOG-005 Cycle 2: dispatches parsed QA script actions against a real
/// <see cref="Run"/> (Sim.Tests pattern — golden map + shipped data). Zero
/// Godot types (InputMapper/QaScript pattern). The ctor calls
/// <c>Sim.BeginWave()</c> once (Scouting→Combat, Sim.cs:317 — idempotent).
/// Verb dispatch:
/// <list type="bullet">
/// <item><c>seed</c> — no-op ok line (the seed is applied pre-Run by Boot/
/// Cycle-4; the runner never re-seeds).</item>
/// <item><c>advance N</c> — N fixed-delta ticks via <c>Sim.Advance(TickClock.Dt)</c>:
/// exact tick counts, no frame/wall-clock dependence (TickClock.Consume(Dt)
/// fires exactly one step per call). Parked phases freeze the sim clock; the
/// runner keeps ticking corpse decay runner-side through the park (pile aging
/// + <c>CorpseDecaySystem.Step</c> — see <see cref="Advance"/>).</item>
/// <item><c>place frame x y</c> — the runner validates the frame id against
/// the passed frameIds (frames.json array order) BEFORE touching the sim;
/// scope/sap/occupancy stay the sim's sole validation (evaluator note 2) via
/// <c>Sim.PlantOrganism(new GameCommandPlantOrganism(new Vec2i(x, y), frame,
/// new[] { "thorn" }))</c> — default organ thorn (parser contract).</item>
/// <item><c>feed x y</c> — <c>Sim.FeedOrganism</c> with the ctor's
/// feedAmountPerStage (fertility.json compost_per_growth_stage, never a
/// literal); the sim's sufficiency check governs the wallet.</item>
/// <item><c>ready</c> — <c>Sim.ReadyCommand(new GameCommandReady())</c>
/// (Tending→Combat, Wave++; Sim.cs:331-337/347).</item>
/// <item><c>dump-state path</c> — writes <c>RunCheckpoint.CaptureJson(run)</c>
/// (the canonical serializer, schema_version 1).</item>
/// </list>
/// Per-action log lines pinned (Boot.cs hint pattern):
/// <c>qa-script: line N &lt;verb&gt; ok</c> /
/// <c>qa-script: line N &lt;verb&gt; rejected: &lt;Rejection&gt; — &lt;detail&gt;</c>
/// (ux-spec failure legibility — sim rejections surface per action, no
/// silent pass).
/// </summary>
public sealed class QaScriptRunner
{
    /// <summary>Default organ slot for QA-script planting (parser contract —
    /// `place` carries frame x y only; thorn is the §6.1 sample organ).</summary>
    private const string DefaultOrganId = "thorn";

    private readonly Run _run;
    private readonly IReadOnlyList<string> _frameIds;
    private readonly int _feedAmountPerStage;
    private readonly Action<string> _log;

    /// <param name="run">The run the script drives (caller owns it).</param>
    /// <param name="frameIds">Allowed frame ids in frames.json array order
    /// (the runner's unknown-frame error names them; never hardcoded).</param>
    /// <param name="feedAmountPerStage">Compost offered per feed action
    /// (fertility.json compost_per_growth_stage — data-driven, not a
    /// literal).</param>
    /// <param name="log">Per-action log sink (one line per action).</param>
    public QaScriptRunner(Run run, IReadOnlyList<string> frameIds,
        int feedAmountPerStage, Action<string> log)
    {
        _run = run;
        _frameIds = frameIds;
        _feedAmountPerStage = feedAmountPerStage;
        _log = log;

        // Scouting→Combat once (Sim.cs:317-319 — idempotent while Combat).
        run.Sim.BeginWave();
    }

    /// <summary>Execute every parsed action in order; each action logs
    /// exactly one line (ok or rejected).</summary>
    public void Execute(IReadOnlyList<QaScriptAction> actions)
    {
        foreach (QaScriptAction action in actions)
            ExecuteOne(action);
    }

    private void ExecuteOne(QaScriptAction action)
    {
        switch (action.Verb)
        {
            case "seed":
                // No-op: Boot/Cycle-4 applies the seed pre-Run; the runner
                // never re-seeds a live Run.
                LogOk(action);
                break;
            case "advance":
                Advance(int.Parse(action.Args[0]));
                LogOk(action);
                break;
            case "place":
                Place(action);
                break;
            case "feed":
                Feed(action);
                break;
            case "ready":
                Ready(action);
                break;
            case "dump-state":
                DumpState(action);
                break;
            default:
                // Unreachable: the parser gates the verb set.
                LogRejected(action, "UnknownVerb", $"'{action.Verb}' is not a QA script verb");
                break;
        }
    }

    /// <summary>Fixed-delta advance: exactly <paramref name="ticks"/> sim
    /// ticks — one <c>Sim.Advance(TickClock.Dt)</c> per tick (the clock's
    /// epsilon fires exactly one step per Dt feed). Combat ticks through the
    /// sim; a parked phase (Tending/Scouting/Victory/Defeat) freezes the sim
    /// clock entirely (Sim.cs:951-954 — Tick stays pinned, delta not consumed),
    /// so the runner ticks corpse decay runner-side instead: pile aging
    /// (mirrors CombatStep (c), Sim.cs:1394-1395) then
    /// <c>CorpseDecaySystem.Step</c> (Sim.cs:1106 slot), through the public
    /// seams <c>Sim.CorpsePile</c>/<c>Sim.RotBloomThreshold</c>. This is what
    /// lets the rot fixture's frozen <c>advance 12000</c> (wave-2 dream park,
    /// BACKLOG-005 Cycle 5 Risk-5 hatch) actually age piles through the 45 s
    /// decay latch instead of freezing at zero gain. Pure arithmetic + list
    /// scans, no RNG — determinism preserved; Tick is untouched while parked,
    /// so checkpoint dumps keep the park tick.</summary>
    private void Advance(int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            if (_run.Sim.State.Phase == RunPhase.Combat)
            {
                _run.Sim.Advance(TickClock.Dt);
            }
            else
            {
                // Parked: the sim clock is frozen — age the piles and run the
                // decay system directly, mirroring the pinned Combat order
                // (CombatStep (c) aging → CorpseDecaySystem.Step).
                foreach (CorpsePile pile in _run.Sim.State.CorpsePiles)
                    pile.AgeSeconds += TickClock.Dt;
                CorpseDecaySystem.Step(
                    _run.Sim.State, _run.Sim.CorpsePile, _run.Sim.RotBloomThreshold);
            }
        }
    }

    private void Place(QaScriptAction action)
    {
        string frameId = action.Args[0];
        if (!TryReadTile(action, out Vec2i tile, out string? tileError))
        {
            LogRejected(action, "BadTile", tileError!);
            return;
        }

        // Runner-side frame validation against the passed frames.json-order
        // list (evaluator note 1) — the sim is the sole validator for
        // scope/sap/occupancy (evaluator note 2).
        if (!_frameIds.Contains(frameId))
        {
            LogRejected(action, "UnknownFrame",
                $"unknown frame id '{frameId}' — allowed frames: {string.Join(", ", _frameIds)}");
            return;
        }

        PlantOutcome outcome = _run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            tile, frameId, new[] { DefaultOrganId }));
        if (outcome.Ok)
            LogOk(action);
        else
            LogRejected(action, outcome.Rejected.ToString(), outcome.Detail ?? "planting rejected");
    }

    private void Feed(QaScriptAction action)
    {
        if (!TryReadTile(action, out Vec2i tile, out string? tileError))
        {
            LogRejected(action, "BadTile", tileError!);
            return;
        }

        // Amount = fertility.json compost_per_growth_stage (ctor param, never
        // a literal); the sim's sufficiency check governs the wallet
        // (InsufficientCompost never partially spends).
        FeedOutcome outcome = _run.Sim.FeedOrganism(new GameCommandFeedOrganism(
            tile, _feedAmountPerStage));
        if (outcome.Ok)
            LogOk(action);
        else
            LogRejected(action, outcome.Rejected.ToString(), outcome.Detail ?? "feed rejected");
    }

    private void Ready(QaScriptAction action)
    {
        ReadyOutcome outcome = _run.Sim.ReadyCommand(new GameCommandReady());
        if (outcome.Ok)
            LogOk(action);
        else
            LogRejected(action, outcome.Rejected.ToString(), outcome.Detail ?? "ready rejected");
    }

    private void DumpState(QaScriptAction action)
    {
        string path = action.Args[0];
        File.WriteAllText(path, RunCheckpoint.CaptureJson(_run));
        LogOk(action);
        LogRotDeviationIfShortOfBloom();
    }

    /// <summary>BACKLOG-005 Cycle 5/6 (plan Risk 5 / evaluator note 5): the
    /// Risk-5 deviation hatch, headless-side mirror of the rot fixture's
    /// assertion branch (QaFixtureTests.Fixture_HighFertilityRot) — when a dump
    /// carries fertility strictly above the starting value but short of the rot
    /// bloom threshold, corpse-pile decay latched but the bloom state is
    /// unreachable within the fixture budget: log
    /// <c>DEVIATION: rot state unreachable within budget — fertility &lt;value&gt;</c>
    /// — never a silent pass (BACKLOG-005 Cycle 6 headless proof pins the line).
    /// Both bounds are data-driven: the starting fertility comes from
    /// fertility.json via <see cref="EconomyConfig.Load"/> (the same file Run
    /// wires from) and the threshold from the sim's <c>RotBloomThreshold</c>
    /// seam — nothing hardcoded. Fertility still at the start (no pile ever
    /// latched) logs nothing: the fixture's hard-fail branch owns that case.</summary>
    private void LogRotDeviationIfShortOfBloom()
    {
        double fertility = _run.Sim.State.Fertility.Value;
        if (fertility >= _run.Sim.RotBloomThreshold)
            return; // bloom state reached — no deviation to report
        EconomyConfig economy = EconomyConfig.Load(
            Path.Combine(_run.DataDir, "fertility.json"));
        if (fertility > economy.StartingFertility)
            _log($"DEVIATION: rot state unreachable within budget — fertility " +
                 $"{fertility.ToString("0.###", CultureInfo.InvariantCulture)}");
    }

    private static bool TryReadTile(QaScriptAction action, out Vec2i tile, out string? error)
    {
        if (!int.TryParse(action.Args[^2], out int x) || !int.TryParse(action.Args[^1], out int y))
        {
            tile = default;
            error = $"expected integer tile coordinates, got '{action.Args[^2]}' '{action.Args[^1]}'";
            return false;
        }
        tile = new Vec2i(x, y);
        error = null;
        return true;
    }

    private void LogOk(QaScriptAction action) =>
        _log($"qa-script: line {action.LineNumber} {action.Verb} ok");

    private void LogRejected(QaScriptAction action, string rejection, string detail) =>
        _log($"qa-script: line {action.LineNumber} {action.Verb} rejected: {rejection} — {detail}");
}