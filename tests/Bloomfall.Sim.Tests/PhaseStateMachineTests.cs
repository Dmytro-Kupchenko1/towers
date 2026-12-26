using Bloomfall.Sim.Core;
using Bloomfall.Sim.Entities;
using Bloomfall.Sim.Grid;
using Bloomfall.Sim.Waves;
using Xunit;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Sim.Tests;

/// <summary>
/// M3-001/M3-002 phase state machine (GDD §4, ARCHITECTURE §3.1): Scouting →
/// Combat → Tending cycle with a frozen sim outside Combat (zero tick
/// advancement), the player-paced <see cref="SimType.Ready"/> resume, wave-N
/// completion parking Tending (wave N+1 arms only on Ready), M3-002: all 12
/// Heartwood waves scripted — waves 5–11 complete on spawn exhaustion + leak
/// clearance, wave 12 lands Victory via the table-driven `HasWave(wave + 1)`
/// terminal check, the command phase matrix, and the over-feed counter reset
/// at Tending entry. No new RNG streams; RunState gains no fields (AC 10).
/// </summary>
public class PhaseStateMachineTests
{
    private static string RepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BLOOMFALL.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root (BLOOMFALL.sln) not found");
    }

    private static string GoldenDataDir => Path.Combine(RepoRoot(), "data");

    /// <summary>Leak-only Combat run on the golden map: wave 1 armed, trickle
    /// zeroed so completions are wallet-isolated (M1-001 knowledge #2 pattern;
    /// the phase is set directly until Boot's BeginWave rework lands in Cycle 3).
    /// Wave 1 activates at tick 0 (WaveActiveSinceTick default).</summary>
    private static Bloomfall.Sim.Run MakeRun()
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = RunPhase.Combat;
        run.Sim.State.Wave = 1;
        run.Sim.SapTricklePerSecond = 0; // isolate completions from trickle
        return run;
    }

    /// <summary>Drive one-tick advances until the wave parks Tending (or a
    /// terminal phase lands). Returns the park tick. Guards against a runaway
    /// loop so a broken transition fails with a named assertion, not a hang.</summary>
    private static long AdvanceUntilParked(Bloomfall.Sim.Run run, int maxTicks = 5000)
    {
        int guard = 0;
        while (run.Sim.State.Phase == RunPhase.Combat && guard < maxTicks)
        {
            run.Sim.Advance(1f / TickClock.TickRate);
            guard++;
        }
        Assert.True(guard < maxTicks, "wave never completed (no park/terminal transition)");
        Assert.NotEqual(RunPhase.Combat, run.Sim.State.Phase);
        return run.Sim.Tick;
    }

    /// <summary>Ready() from a Tending park back into Combat (the player-paced
    /// resume). Harness sugar for the command seam that lands in Cycle 4.</summary>
    private static void Ready(Bloomfall.Sim.Run run) => run.Sim.Ready();

    // ---------- AC 1: Scouting → BeginWave → Combat; Tending frozen ----------

    [Fact]
    public void PhaseStateMachine_ScoutingBeginWaveEntersCombat_TendingFrozen()
    {
        // Fresh run starts Scouting (RunState default; Boot's hard-kick removal
        // lands in Cycle 3 — until then the default is the pin).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);

        // Scouting is frozen: Advance does not tick, nothing spawns.
        run.Sim.Advance(10f); // 600 ticks
        Assert.Equal(0, run.Sim.Tick);
        Assert.Empty(run.Sim.State.Enemies);

        // BeginWave arms wave 1 → Combat.
        run.Sim.BeginWave();
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.State.Wave);

        // Drive the leak-only wave 1 to completion → park Tending (M1-005
        // re-pin: wave 1 completes at tick 1296 — last spawn 1200 + 96-tick
        // north march at cinderling 5.0 t/s).
        long parkTick = AdvanceUntilParked(run);
        Assert.Equal(1296, parkTick);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.State.Wave); // no auto-advance
        Assert.Equal(1, run.Sim.State.LastRewardedWave);

        // Tending frozen: ticks, wallets, enemies all frozen.
        long frozenTick = run.Sim.Tick;
        int sapBefore = run.Sim.State.Sap.Amount;
        int sapLevelBefore = run.Sim.State.SapLevel;
        run.Sim.Advance(10f); // 600 ticks
        Assert.Equal(frozenTick, run.Sim.Tick);
        Assert.Equal(sapBefore, run.Sim.State.Sap.Amount);
        Assert.Equal(sapLevelBefore, run.Sim.State.SapLevel);
        Assert.Empty(run.Sim.State.Enemies);

        // Ready resumes Combat and arms wave 2 relative to the resume tick.
        Ready(run);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave);
        Assert.Equal(frozenTick, run.Sim.State.WaveActiveSinceTick);

        // Spawns resume: wave 2's first vent_north cinderling (due 0) releases
        // the tick after arming (M0-002 convention).
        run.Sim.Advance(1f / TickClock.TickRate);
        Assert.Equal(frozenTick + 1, run.Sim.Tick);
        Assert.Single(run.Sim.State.Enemies);
        Assert.Equal("cinderling", run.Sim.State.Enemies[0].TypeId);
    }

    // ---------- AC 2: wave completion parks Tending; Ready arms next wave ----------

    [Fact]
    public void PhaseStateMachine_Wave1CompletionParksTending_ReadyArmsWave2()
    {
        var run = MakeRun();

        long parkTick = AdvanceUntilParked(run);
        Assert.Equal(1296, parkTick); // leak-only pin (M1-005 re-pin)
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.State.Wave);
        Assert.Equal(1, run.Sim.State.LastRewardedWave);
        Assert.Equal(150, run.Sim.State.Sap.Amount); // 120 start + 30 wave-1 reward

        // Frozen while parked.
        run.Sim.Advance(1f);
        Assert.Equal(parkTick, run.Sim.Tick);

        // Ready arms wave 2 at the resume tick.
        Ready(run);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave);
        Assert.Equal(parkTick, run.Sim.State.WaveActiveSinceTick);

        // Wave 2's N-vent dues are relative to the anchor: north dues 0/60/…
        // release at anchor+1/anchor+60/… (the anchor tick's spawn block already
        // ran under wave 1). M1-005 re-pin: vent_north group interval 30 → 60.
        run.Sim.Advance(1f / TickClock.TickRate);
        Assert.Equal(parkTick + 1, run.Sim.Tick);
        Assert.Single(run.Sim.State.Enemies); // first north cinderling (due 0)
        run.Sim.Advance(59f / TickClock.TickRate); // to anchor+60
        Assert.Equal(parkTick + 60, run.Sim.Tick);
        Assert.Equal(2, run.Sim.State.Enemies.Count); // second north cinderling (due 60)
    }

    [Fact]
    public void PhaseStateMachine_Wave2CompletionParksTending()
    {
        var run = MakeRun();

        // Wave 1 parks at 1296 → Ready → wave 2 armed at 1296.
        long park1 = AdvanceUntilParked(run);
        Assert.Equal(1296, park1);
        Ready(run);

        // Wave 2 (leak-only) completes at the empirical pin 1812 (M1-005
        // re-pin): last vent_north cinderling spawns at 1296+420 = 1716 (due 420
        // at the re-tuned interval 60) and leaks after 96 ticks of north march.
        long park2 = AdvanceUntilParked(run);
        Assert.Equal(1812, park2);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave); // parked, not advanced
        Assert.Equal(2, run.Sim.State.LastRewardedWave);
        Assert.Equal(185, run.Sim.State.Sap.Amount); // 150 + 35 wave-2 reward

        // Frozen while parked; Ready arms wave 3.
        run.Sim.Advance(1f);
        Assert.Equal(park2, run.Sim.Tick);
        Ready(run);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(3, run.Sim.State.Wave);
        Assert.Equal(park2, run.Sim.State.WaveActiveSinceTick);
    }

    // ---------- AC 3: scripted waves 5–11 complete on spawn exhaustion ----------

    [Fact]
    public void PhaseStateMachine_ScriptedWave5CompletesOnSpawnExhaustion_LockedUntilTendingReady()
    {
        var run = MakeRun();

        // Full chain: waves 1–4 park/Ready (M1-005 leak-only pins 1296/1812/2402/3142).
        long park1 = AdvanceUntilParked(run);
        Assert.Equal(1296, park1);
        Ready(run);
        long park2 = AdvanceUntilParked(run);
        Assert.Equal(1812, park2);
        Ready(run);
        long park3 = AdvanceUntilParked(run);
        Assert.Equal(2402, park3);
        Ready(run);
        long park4 = AdvanceUntilParked(run);
        Assert.Equal(3142, park4);
        Assert.Equal(4, run.Sim.State.LastRewardedWave);

        // Ready arms wave 5 — M3-002: scripted on Heartwood (spawn schedule,
        // not a sap-only reward entry). Heal SapLevel: waves 1–4 drained 93
        // (→ 7) and the scripted wave-5 drain (38 leak-only) would defeat.
        Ready(run);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(5, run.Sim.State.Wave);
        Assert.True(run.Sim.Script!.HasWave(5)); // scripted, not sap-only
        Assert.Equal(50, run.Sim.WaveSapRewards[5]); // data/waves/heartwood.json
        run.Sim.State.SapLevel = 100;

        // Scripted completion: the wave stays armed in Combat while its spawn
        // queues run and enemies march/leak; completion lands when every queue
        // is exhausted and the field is empty (last E-vent cinderling spawns
        // 3142+390 = 3532 and leaks after 132 ticks of east march → 3664).
        long park5 = AdvanceUntilParked(run);
        Assert.Equal(3664, park5);
        Assert.Equal(5, run.Sim.State.LastRewardedWave);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(5, run.Sim.State.Wave); // parked, not advanced
        Assert.Equal(120 + 30 + 35 + 40 + 45 + 50, run.Sim.State.Sap.Amount); // granted once
        Assert.Equal(62, run.Sim.State.SapLevel); // 100 healed − 38 wave-5 leaks (10 ash_moths ×3 + 4 cinderlings ×2)

        // Locked while Tending: the completion is inert (frozen — no
        // re-evaluation, no re-grant).
        run.Sim.Advance(1f);
        Assert.Equal(park5, run.Sim.Tick);
        Assert.Equal(5, run.Sim.State.LastRewardedWave);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);

        // Ready re-arms: wave 6 (scripted). Heal again — the wave-6 drain (60:
        // 8 husks ×6 + 6 cinderlings ×2) against SapLevel 62 would leave the
        // run one leak from defeat.
        Ready(run);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(6, run.Sim.State.Wave);
        Assert.Equal(55, run.Sim.WaveSapRewards[6]);
        run.Sim.State.SapLevel = 100;
        long park6 = AdvanceUntilParked(run);
        Assert.Equal(4194, park6); // wave-6 completion pin (M1-005 re-pin)
        Assert.Equal(6, run.Sim.State.LastRewardedWave);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
    }

    // ---------- AC 4: non-Combat phases are frozen ----------

    [Fact]
    public void PhaseStateMachine_ScoutingFrozen_TendingFrozen_VictoryFrozen()
    {
        // Scouting (fresh run default): 600 ticks advance, nothing moves.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);
        run.Sim.Advance(10f);
        Assert.Equal(0, run.Sim.Tick);
        Assert.Empty(run.Sim.State.Enemies);
        Assert.Equal(120, run.Sim.State.Sap.Amount); // no trickle while frozen

        // Tending (from the wave-1 park): frozen across 600 advances — Tick,
        // SapLevel, wallets, enemies, rot all frozen.
        var parked = MakeRun();
        long parkTick = AdvanceUntilParked(parked);
        int sapBefore = parked.Sim.State.Sap.Amount;
        int sapLevelBefore = parked.Sim.State.SapLevel;
        parked.Sim.Advance(10f);
        Assert.Equal(parkTick, parked.Sim.Tick);
        Assert.Equal(sapBefore, parked.Sim.State.Sap.Amount);
        Assert.Equal(sapLevelBefore, parked.Sim.State.SapLevel);
        Assert.Empty(parked.Sim.State.Enemies);
        Assert.Empty(parked.Sim.State.RotTiles);

        // Victory: drive to the wave-4 completion, force Victory (Cycle 1 pins
        // the parked shape; Cycle 5 makes wave 4 land Victory directly), then
        // frozen — and SapLevel ≤ 0 does NOT flip to Defeat from Victory.
        var victory = MakeRun();
        AdvanceUntilParked(victory);
        Ready(victory);
        AdvanceUntilParked(victory);
        Ready(victory);
        AdvanceUntilParked(victory);
        Ready(victory);
        AdvanceUntilParked(victory); // wave 4 parks Tending (Cycle 2 shape)
        victory.Sim.State.Phase = RunPhase.Victory;
        victory.Sim.State.SapLevel = 0; // would be Defeat in Combat
        long victoryTick = victory.Sim.Tick;
        victory.Sim.Advance(10f);
        Assert.Equal(RunPhase.Victory, victory.Sim.State.Phase); // no Defeat flip
        Assert.Equal(victoryTick, victory.Sim.Tick); // frozen

        // Tool-belt cooldown freeze pin (AC 4, evaluator note 2): spend the
        // sickle cooldown in Combat, park, advance → unchanged; resume → the
        // countdown resumes.
        var cooldownRun = MakeRun();
        var use = cooldownRun.Sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(12, 8)));
        Assert.True(use.Ok, use.Detail);
        double spent = cooldownRun.Sim.State.ToolCooldowns["sickle"];
        Assert.True(spent > 0);
        cooldownRun.Sim.State.Phase = RunPhase.Tending; // park
        cooldownRun.Sim.Advance(10f);
        Assert.Equal(spent, cooldownRun.Sim.State.ToolCooldowns["sickle"]); // frozen
        Ready(cooldownRun); // Tending → Combat
        Assert.Equal(RunPhase.Combat, cooldownRun.Sim.State.Phase);
        cooldownRun.Sim.Advance(1f); // 60 ticks of countdown
        Assert.True(cooldownRun.Sim.State.ToolCooldowns["sickle"] < spent);
    }

    // ---------- AC 5: the wave-12 terminal stays table-driven ----------

    [Fact]
    public void PhaseStateMachine_Wave12CompletionVictoryIsTableDriven()
    {
        // Real table (M3-002): all 12 Heartwood waves are scripted; the terminal
        // check is `HasWave(wave + 1)` — wave 12 lands Victory directly. Drive
        // the full leak-only chain with SapLevel healing at every wave-≥5 arm
        // (the scripted drains 38–97/wave would otherwise defeat).
        var run = MakeRun();
        long[] parks = { 1296, 1812, 2402, 3142, 3664, 4194, 4994, 5734, 6684, 7361, 8521 }; // M1-005 re-pin
        for (int wave = 1; wave <= 11; wave++)
        {
            long park = AdvanceUntilParked(run);
            Assert.Equal(parks[wave - 1], park);
            Assert.Equal(wave, run.Sim.State.LastRewardedWave);
            Assert.Equal(wave, run.Sim.State.Wave); // parked, not advanced
            Ready(run); // arm the next wave
            if (run.Sim.State.Wave >= 5)
                run.Sim.State.SapLevel = 100; // heal against the scripted drain
        }
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(12, run.Sim.State.Wave);

        long terminal = AdvanceUntilParked(run); // wave 12 completes → Victory
        Assert.Equal(9403, terminal); // M1-005 re-pin: last escort spawns 8521+750 = 9271, leaks after 132-tick east march
        Assert.Equal(12, run.Sim.State.LastRewardedWave); // gate marked (no reward)
        Assert.Equal(12, run.Sim.State.Wave); // no wave past the table end
        Assert.False(run.Sim.Script!.HasWave(13)); // table-driven terminal check
        Assert.Equal(RunPhase.Victory, run.Sim.State.Phase);
        Assert.Equal(43, run.Sim.State.SapLevel); // 100 healed − 57 wave-12 leaks

        // Truncated table: a script whose definitions end at wave 1 makes wave 1
        // terminal — the check is `HasWave(wave + 1)`, never a hardcoded wave.
        // M3-002: the terminal landing is Victory (not the old Tending park).
        var truncated = MakeRun();
        truncated.Sim.Script = new WaveScript(new[]
        {
            new WaveDefinition(1, false, 30, new List<SpawnQueue>
            {
                new SpawnQueue(new Vec2i(12, 0), new[] { new SpawnEntry("cinderling", 0) }),
            }),
        });
        truncated.Sim.BeginWave();
        long terminal1 = AdvanceUntilParked(truncated); // single cinderling leaks → wave 1 terminal
        Assert.Equal(97, terminal1); // spawn 1 + 96-tick north march (M1-005 re-pin: 5.0 t/s)
        Assert.Equal(1, truncated.Sim.State.LastRewardedWave);
        Assert.Equal(1, truncated.Sim.State.Wave); // terminal: no wave 2
        Assert.False(truncated.Sim.Script.HasWave(2));
        Assert.Equal(RunPhase.Victory, truncated.Sim.State.Phase);
    }

    // ---------- AC 7: over-feed counter resets at Tending entry ----------

    [Fact]
    public void PhaseStateMachine_OverfeedCounterResetsAtTendingEntry()
    {
        var run = MakeRun(); // Combat, wave 1
        run.Sim.State.Compost.Amount = 100;

        // Plant a seedling on a root node (PlantingTests precedent).
        var planted = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(planted.Ok, planted.Detail);

        // Combat feeding accumulates toward the latch: 2 × 10 = 20, then park
        // the counter one short of the data threshold (40, fertility.json).
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10)).Ok);
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10)).Ok);
        Assert.Equal(20, run.Sim.State.CompostFedThisPhase);
        run.Sim.State.CompostFedThisPhase = 39; // one short of the latch

        // Wave-1 completion parks Tending → counter resets on entry (AC 7).
        AdvanceUntilParked(run);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(0, run.Sim.State.CompostFedThisPhase);
        Assert.False(run.Sim.State.OverfeedTriggered);

        // Feed once in Tending (fresh organism on another root node — the first
        // is at the stage cap): the counter counts Tending feeding.
        var second = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(13, 7), "bulb", new[] { "thorn" }));
        Assert.True(second.Ok, second.Detail);
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(13, 7), 10)).Ok);
        Assert.Equal(10, run.Sim.State.CompostFedThisPhase);
        Assert.False(run.Sim.State.OverfeedTriggered); // 10 ≤ 40, latch quiet

        // Park again (wave 2 completes → Tending) → fresh counter on entry.
        Ready(run); // wave 2 armed
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave);
        Assert.Equal(10, run.Sim.State.CompostFedThisPhase); // Combat keeps it
        AdvanceUntilParked(run);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(0, run.Sim.State.CompostFedThisPhase); // reset on entry

        // Fresh latch: push the counter past the threshold in this Tending with
        // a third organism → OverfeedTriggered fires (strictly-greater-than).
        var third = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(11, 7), "bulb", new[] { "thorn" }));
        Assert.True(third.Ok, third.Detail);
        run.Sim.State.CompostFedThisPhase = 40; // at the threshold — not over
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(11, 7), 10)).Ok);
        Assert.Equal(50, run.Sim.State.CompostFedThisPhase); // 40 + 10 > 40
        Assert.True(run.Sim.State.OverfeedTriggered);
    }

    // ---------- AC 6 (Cycle 4): command phase matrix + Ready seam ----------

    /// <summary>Run pinned to an explicit phase for the command matrix (Combat
    /// shape otherwise: wave 1 armed, trickle zeroed, compost stocked).</summary>
    private static Bloomfall.Sim.Run RunInPhase(RunPhase phase)
    {
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        run.Sim.State.Phase = phase;
        run.Sim.State.Compost.Amount = 100;
        run.Sim.SapTricklePerSecond = 0;
        return run;
    }

    [Fact]
    public void PhaseStateMachine_CommandMatrix_AcrossPhases()
    {
        // Story-plan matrix (Cycle 4): Plant/Harvest/UseTool/Prune/Feed legal in
        // Combat+Tending (phase gate passes — Ok or a non-phase rejection); Ready
        // legal in Tending only. Scouting/Victory reject every command with
        // PhaseIllegal, and the rejection Detail names the phase.
        foreach (RunPhase phase in new[] { RunPhase.Scouting, RunPhase.Combat, RunPhase.Tending, RunPhase.Victory })
        {
            var run = RunInPhase(phase);
            bool fighting = phase is RunPhase.Combat or RunPhase.Tending;

            var plant = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
                new Vec2i(12, 7), "bulb", Array.Empty<string>()));
            var harvest = run.Sim.HarvestCorpsePile(new Vec2i(12, 8)); // no pile → NothingToHarvest
            var tool = run.Sim.UseTool(new GameCommandUseTool("sickle", new Vec2i(12, 8)));
            var prune = run.Sim.PruneOrganism(new GameCommandPruneOrganism(new Vec2i(12, 7)));
            var feed = run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10));
            var ready = run.Sim.ReadyCommand(new GameCommandReady());

            if (!fighting)
            {
                // Scouting/Victory: the phase gate fires first for all five.
                Assert.False(plant.Ok);
                Assert.Equal(PlantRejection.PhaseIllegal, plant.Rejected);
                Assert.Contains(phase.ToString(), plant.Detail);
                Assert.False(harvest.Ok);
                Assert.Equal(HarvestRejection.PhaseIllegal, harvest.Rejected);
                Assert.Contains(phase.ToString(), harvest.Detail);
                Assert.False(tool.Ok);
                Assert.Equal(ToolRejection.PhaseIllegal, tool.Rejected);
                Assert.Contains(phase.ToString(), tool.Detail);
                Assert.False(prune.Ok);
                Assert.Equal(PruneRejection.PhaseIllegal, prune.Rejected);
                Assert.Contains(phase.ToString(), prune.Detail);
                Assert.False(feed.Ok);
                Assert.Equal(FeedRejection.PhaseIllegal, feed.Rejected);
                Assert.Contains(phase.ToString(), feed.Detail);
                Assert.False(ready.Ok);
                Assert.Equal(ReadyRejection.PhaseIllegal, ready.Rejected);
                Assert.Contains(phase.ToString(), ready.Detail);
                continue;
            }

            // Combat/Tending: the phase gate passes for all five.
            Assert.True(plant.Ok, plant.Detail); // root node [12,7], sap 120 ≥ 40
            Assert.False(harvest.Ok); // phase passed; no pile at [12,8]
            Assert.Equal(HarvestRejection.NothingToHarvest, harvest.Rejected);
            Assert.True(tool.Ok, tool.Detail); // sickle fires (cooldown spent)
            Assert.True(prune.Ok, prune.Detail); // organism planted above
            Assert.True(feed.Ok, feed.Detail); // compost 100 ≥ 10, stage 0 → 1
            Assert.Equal(RunPhase.Combat, run.Sim.State.Phase); // commands don't transition

            if (phase == RunPhase.Tending)
            {
                // Ready: Tending-only accept — arms wave 2 and resumes Combat.
                Assert.True(ready.Ok, ready.Detail);
                Assert.Equal(ReadyRejection.None, ready.Rejected);
                Assert.Null(ready.Detail);
                Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
                Assert.Equal(2, run.Sim.State.Wave);
            }
            else
            {
                // Combat: Ready rejected (already fighting), phase unchanged.
                Assert.False(ready.Ok);
                Assert.Equal(ReadyRejection.PhaseIllegal, ready.Rejected);
                Assert.Contains("Combat", ready.Detail);
                Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
                Assert.Equal(1, run.Sim.State.Wave); // no increment on rejection
            }
        }
    }

    [Fact]
    public void ReadySeam_ScoutingRejected_TendingAccepted_CombatRejected()
    {
        // Fresh run: Scouting — Ready rejects (BeginWave owns the kickoff).
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);
        var scouting = run.Sim.ReadyCommand(new GameCommandReady());
        Assert.False(scouting.Ok);
        Assert.Equal(ReadyRejection.PhaseIllegal, scouting.Rejected);
        Assert.Contains("Scouting", scouting.Detail);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase); // no transition
        Assert.Equal(1, run.Sim.State.Wave); // Run ctor pre-arm untouched

        // BeginWave → Combat; drive wave 1 to its leak-only park (1296).
        run.Sim.BeginWave();
        long park = AdvanceUntilParked(run);
        Assert.Equal(1296, park);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);

        // Tending: Ready accepted — the Tending → Combat seam via the command.
        var accepted = run.Sim.ReadyCommand(new GameCommandReady());
        Assert.True(accepted.Ok, accepted.Detail);
        Assert.Equal(ReadyRejection.None, accepted.Rejected);
        Assert.Null(accepted.Detail);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave);
        Assert.Equal(park, run.Sim.State.WaveActiveSinceTick); // re-anchored at the resume tick

        // Combat: rejected (already fighting), no double increment.
        var combat = run.Sim.ReadyCommand(new GameCommandReady());
        Assert.False(combat.Ok);
        Assert.Equal(ReadyRejection.PhaseIllegal, combat.Rejected);
        Assert.Contains("Combat", combat.Detail);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave);

        // Victory: rejected, phase unchanged.
        run.Sim.State.Phase = RunPhase.Victory;
        var victory = run.Sim.ReadyCommand(new GameCommandReady());
        Assert.False(victory.Ok);
        Assert.Equal(ReadyRejection.PhaseIllegal, victory.Rejected);
        Assert.Contains("Victory", victory.Detail);
        Assert.Equal(RunPhase.Victory, run.Sim.State.Phase);
    }

    // ---------- ACs 7/8 (Cycle 6): Combat feeding never feeds the Tending latch ----------

    [Fact]
    public void PhaseStateMachine_CombatFeedingNeverCountsTowardTendingLatch()
    {
        var run = MakeRun(); // Combat, wave 1
        run.Sim.State.Compost.Amount = 100;
        var planted = run.Sim.PlantOrganism(new GameCommandPlantOrganism(
            new Vec2i(12, 7), "bulb", new[] { "thorn" }));
        Assert.True(planted.Ok, planted.Detail);

        // Combat feeding accumulates toward the latch: 2 × 10 = 20, then park
        // the counter one short of the data threshold (40, fertility.json).
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10)).Ok);
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10)).Ok);
        Assert.Equal(20, run.Sim.State.CompostFedThisPhase);
        run.Sim.State.CompostFedThisPhase = 39; // one short of the latch

        // Wave-1 completion parks Tending → the Combat-fed counter is zeroed on
        // entry: Combat feeds never count toward the Tending latch.
        AdvanceUntilParked(run);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(0, run.Sim.State.CompostFedThisPhase);
        Assert.False(run.Sim.State.OverfeedTriggered);

        // Tending feeding counts toward the fresh latch: one feed of one
        // growth-stage (10 compost — the per-stage cost) → counter += 10.
        // (The plan's pin of 1 assumed feed amount == counter delta; FeedOrganism
        // actually adds the stage spend, so the pin is 10 here.)
        Assert.True(run.Sim.FeedOrganism(new GameCommandFeedOrganism(new Vec2i(12, 7), 10)).Ok);
        Assert.Equal(10, run.Sim.State.CompostFedThisPhase);

        // Ready → wave 2 Combat keeps the counter; the wave-2 park resets it again.
        Ready(run);
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(2, run.Sim.State.Wave);
        Assert.Equal(10, run.Sim.State.CompostFedThisPhase); // Combat keeps it
        AdvanceUntilParked(run);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);
        Assert.Equal(0, run.Sim.State.CompostFedThisPhase); // reset on entry
    }

    // ---------- AC 9 (Cycle 7): Ready preview ----------

    [Fact]
    public void PhaseStateMachine_ReadyPreview_Wave1AndWave4()
    {
        // Fresh run (Scouting, wave 1 armed by the Run ctor): the preview is the
        // wave the next BeginWave/Ready arms — wave 1.
        var run = new Bloomfall.Sim.Run(seed: 1234, dataRoot: GoldenDataDir);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);

        WavePreview w1 = run.Sim.PreviewNextWave();
        Assert.Equal(1, w1.WaveNumber);
        Assert.Equal(30, w1.SapReward); // data/waves/heartwood.json
        Assert.False(w1.Pressure);
        VentPreview north = Assert.Single(w1.Vents);
        Assert.Equal("vent_north", north.VentId);
        Assert.Equal(new[] { ("cinderling", 6) }, north.Composition);

        // Purity: the preview is a lookup — no mutation, no RNG, no tick.
        long tickBefore = run.Sim.Tick;
        int sapBefore = run.Sim.State.Sap.Amount;
        int compostBefore = run.Sim.State.Compost.Amount;
        int sapLevelBefore = run.Sim.State.SapLevel;
        int organismsBefore = run.Sim.State.Organisms.Count;
        int enemiesBefore = run.Sim.State.Enemies.Count;
        int rewardedBefore = run.Sim.State.LastRewardedWave;
        run.Sim.PreviewNextWave();
        run.Sim.PreviewNextWave();
        Assert.Equal(tickBefore, run.Sim.Tick);
        Assert.Equal(sapBefore, run.Sim.State.Sap.Amount);
        Assert.Equal(compostBefore, run.Sim.State.Compost.Amount);
        Assert.Equal(sapLevelBefore, run.Sim.State.SapLevel);
        Assert.Equal(organismsBefore, run.Sim.State.Organisms.Count);
        Assert.Equal(enemiesBefore, run.Sim.State.Enemies.Count);
        Assert.Equal(rewardedBefore, run.Sim.State.LastRewardedWave);
        Assert.Equal(RunPhase.Scouting, run.Sim.State.Phase);

        // BeginWave → Combat; the preview still names wave 1 (Phase != Tending
        // previews the armed wave; nothing has spawned yet at tick 0).
        run.Sim.BeginWave();
        Assert.Equal(RunPhase.Combat, run.Sim.State.Phase);
        Assert.Equal(1, run.Sim.PreviewNextWave().WaveNumber);

        // Drive to the wave-3 park (Tending, Wave = 3): the preview is wave 4 —
        // the wave Ready will arm.
        AdvanceUntilParked(run); // wave 1 parks (1296)
        Ready(run);
        AdvanceUntilParked(run); // wave 2 parks (1812)
        Ready(run);
        AdvanceUntilParked(run); // wave 3 parks (2402)
        Assert.Equal(3, run.Sim.State.Wave);
        Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);

        WavePreview w4 = run.Sim.PreviewNextWave();
        Assert.Equal(4, w4.WaveNumber);
        Assert.Equal(45, w4.SapReward);
        Assert.True(w4.Pressure); // wave 4 is the pressure wave (data)
        VentPreview east = Assert.Single(w4.Vents);
        Assert.Equal("vent_east", east.VentId);
        Assert.Equal(new[] { ("cinderling", 8), ("corruptor", 3) }, east.Composition);

        // Wave-4 park (Tending, Wave = 4): the preview is wave 5 — M3-002:
        // scripted on Heartwood (spawn schedule, not a sap-only entry).
        Ready(run);
        long park4 = AdvanceUntilParked(run);
        Assert.Equal(3142, park4); // M1-005 re-pin
        Assert.Equal(4, run.Sim.State.Wave);
        WavePreview w5 = run.Sim.PreviewNextWave();
        Assert.Equal(5, w5.WaveNumber);
        Assert.Equal(50, w5.SapReward); // data/waves/heartwood.json (re-tuned)
        Assert.False(w5.Pressure);
        Assert.Equal(2, w5.Vents.Count); // ash_moths → vent_north, escorts → vent_east
        VentPreview w5North = w5.Vents[0];
        Assert.Equal("vent_north", w5North.VentId);
        Assert.Equal(new[] { ("ash_moth", 10) }, w5North.Composition);
        VentPreview w5East = w5.Vents[1];
        Assert.Equal("vent_east", w5East.VentId);
        Assert.Equal(new[] { ("cinderling", 4) }, w5East.Composition);

        // Waves 5–11 are all scripted: drive each wave to its park (healing
        // SapLevel at every wave-≥5 arm — the scripted drains would defeat a
        // leak-only run), previewing each armed wave's spawn schedule.
        Ready(run); // arms wave 5
        run.Sim.State.SapLevel = 100; // waves 1–4 drained 93 → heal
        Assert.Equal(5, run.Sim.State.Wave);
        for (int wave = 5; wave <= 11; wave++)
        {
            WavePreview preview = run.Sim.PreviewNextWave(); // Combat: next = armed wave
            Assert.Equal(wave, preview.WaveNumber);
            Assert.Equal(run.Sim.WaveSapRewards[wave], preview.SapReward);
            Assert.NotEmpty(preview.Vents); // scripted spawn schedule

            long park = AdvanceUntilParked(run); // scripted completion → Tending
            Assert.Equal(new[] { 3664, 4194, 4994, 5734, 6684, 7361, 8521 }[wave - 5], park); // M1-005 re-pin
            Assert.Equal(wave, run.Sim.State.LastRewardedWave);
            Assert.Equal(RunPhase.Tending, run.Sim.State.Phase);

            if (wave < 11)
            {
                Ready(run); // arm the next scripted wave
                run.Sim.State.SapLevel = 100; // heal against the next drain
            }
        }
    }
}