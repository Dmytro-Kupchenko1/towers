using System;
using Bloomfall.Sim.Core;
using Bloomfall.Sim.Waves;
using Godot;
using SimType = Bloomfall.Sim.Core.Sim;

namespace Bloomfall.Game.Scenes;

/// <summary>
/// Dream choice modal (M3-005 D12, build-verify only — no animation/polish):
/// shown while <see cref="RunState.PendingDreamId"/> != "" — the dream text
/// plus the two option buttons (GDD Appendix B); each button emits
/// <c>Sim.ChooseDream(new GameCommandChooseDream(dreamId, optionId))</c> and
/// the modal hides once the pending dream resolves. Children are built in
/// code (Boot.tscn pattern — the scene root stays a bare Control).
/// </summary>
public partial class DreamModal : Control
{
    private SimType _sim = null!;
    private Label _dreamText = null!;
    private Button _optionA = null!;
    private Button _optionB = null!;
    private string _shownDreamId = "";

    public override void _Ready()
    {
        _dreamText = new Label { Name = "DreamText" };
        AddChild(_dreamText);

        _optionA = new Button { Name = "OptionA" };
        _optionA.Pressed += () => Choose("A");
        AddChild(_optionA);

        _optionB = new Button { Name = "OptionB" };
        _optionB.Pressed += () => Choose("B");
        AddChild(_optionB);

        Visible = false; // shown by _Process once a dream goes pending
    }

    /// <summary>Wire the modal to the sim (Boot calls this before AddChild).</summary>
    public void Bind(SimType sim) => _sim = sim;

    private void Choose(string optionId)
    {
        if (_sim is null || _sim.State.PendingDreamId == "")
            return;
        _sim.ChooseDream(new GameCommandChooseDream(_sim.State.PendingDreamId, optionId));
    }

    public override void _Process(double delta)
    {
        if (_sim is null)
            return;

        string pending = _sim.State.PendingDreamId;
        if (pending == _shownDreamId)
            return;
        _shownDreamId = pending;

        if (pending == "")
        {
            Visible = false; // D7 step 5 resolved the dream — hide
            return;
        }

        // Look up the pending dream's texts in the catalog (null catalog on
        // hand-built sims → stay hidden). Pure lookup, no RNG (§3.14).
        DreamDefinition? dream = null;
        if (_sim.Dreams is not null)
        {
            foreach (DreamDefinition candidate in _sim.Dreams.Dreams)
            {
                if (candidate.Id == pending)
                {
                    dream = candidate;
                    break;
                }
            }
        }
        if (dream is null)
        {
            Visible = false;
            return;
        }

        _dreamText.Text = dream.Text;
        _optionA.Text = dream.Options.Count > 0 ? dream.Options[0].Text : "A";
        _optionB.Text = dream.Options.Count > 1 ? dream.Options[1].Text : "B";
        Visible = true;
    }
}