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
        // Revision loop 1 (6c defect 1, bible §6): the root Control kept the
        // default zero size / position (0,0) — the dream banner rendered as a
        // small dark strip in the top-left corner, collided with the "Sap"
        // HUD line, and both option buttons sat off-frame. Explicit anchored
        // center panel + stacked children with explicit sizes.
        SetAnchorsPreset(Control.LayoutPreset.Center);
        Size = new Vector2(420f, 180f);
        // Center preset = point anchors (0.5/0.5); Position is parent-space
        // top-left, so center the 420×180 panel on the current viewport rect.
        Position = (GetViewport().GetVisibleRect().Size - Size) / 2f;

        // Bark-panel backing (ux-spec modal-open checklist): a dark bark plate
        // behind the text + buttons so the modal reads as a panel over the
        // field instead of floating glyphs.
        ColorRect backing = new()
        {
            Name = "BarkBacking",
            Position = Vector2.Zero,
            Size = new Vector2(420f, 180f),
            Color = new Color(0.13f, 0.10f, 0.07f, 0.92f),
        };
        AddChild(backing);

        _dreamText = new Label
        {
            Name = "DreamText",
            Position = new Vector2(16f, 16f),
            Size = new Vector2(388f, 72f),
            // Long dream bark text wraps inside the panel (bible §6 legibility).
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        AddChild(_dreamText);

        // Revision loop 2 (6c re-grade defect 1, axis 3 MAJOR): the
        // side-by-side 188×48 row clipped "Plant something that hates
        // silence." mid-word and fused both labels into one run-on string
        // ("…that hatsFeed the roots…") with zero gutter. Stack the two
        // options vertically at full panel width so each label fits on one
        // legible row with a visible 6 px gutter (ux-spec modal-open:
        // "option buttons legible at 1152×648").
        _optionA = new Button
        {
            Name = "OptionA",
            Position = new Vector2(16f, 96f),
            Size = new Vector2(388f, 36f),
        };
        _optionA.Pressed += () => Choose("A");
        AddChild(_optionA);

        _optionB = new Button
        {
            Name = "OptionB",
            Position = new Vector2(16f, 138f),
            Size = new Vector2(388f, 36f),
        };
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