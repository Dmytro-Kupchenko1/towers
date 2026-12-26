
### Diagnosis: Why Your Current Pipeline Leaks Visual & UX Defects

Your workflow in [SDLC.md](file:///Users/admin/Development/software/AI/towers/towers/.opencode/SDLC.md) is unusually strong for deterministic simulation engineering (`Bloomfall.Sim` + pure-core `ViewMath`/`HudModel`/`InputMapper` seams, RED/GREEN worker isolation, provenance hashes, and disk-only handoffs).

However, **the exact rule that makes it great for deterministic code makes it blind to gamer experience and visual quality**:
- [sdlc-test-plan/SKILL.md](file:///Users/admin/Development/software/AI/towers/towers/.opencode/skills/sdlc-test-plan/SKILL.md#L37-L39) mandates: *"Never write a case whose pass criterion requires human judgment. 'Looks right' is not a pass criterion."*

You can already see the side effects of an engineering-only pipeline in your own [INDEX.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/INDEX.md) and knowledge logs:
1. **"Passes pixel probes, fails the eye":** Opaque gray rectangular cards shipped across two milestones (`M1-004` and `M3a-005`) before a human audit caught them ([VIS-001 story.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/stories/VIS-001-sprite-cutout-pass/story.md)). Likewise, `M3a-003` / `M3a-007` passed mechanical contrast pins (`Δ ≥ 8/255`) while lighting Heartwood's *"Eternal Summer — warm amber"* as a dark night-navy void ([VIS-003 story.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/stories/VIS-003-environment-repin/story.md)).
2. **Godot 4.8 C# generalists fighting the engine:** In [2026-12-m3a-003-25d-view-conversion.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/knowledge/2026-12-m3a-003-25d-view-conversion.md) and [2026-12-m3a-002-hud-fertility-soil.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/knowledge/2026-12-m3a-002-hud-fertility-soil.md), C# implementers hit zero-sized `Control` bugs, `MultiMesh` `UseColors`/`CustomAabb` culling traps, `Sprite3D` alpha-sort washouts over `SoilTintView`, and built programmer-art `ColorRect` UI instead of proper Godot `Theme` / `StyleBoxTexture` 9-patches ([VIS-005 story.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/stories/VIS-005-hud-bark-theme/story.md)).
3. **"Moving spreadsheet" game feel:** Because nobody owns **3Cs (Controls, Camera, Character/Feedback)** or cognitive load at planning time, sim milestones (`M0`–`M3`) landed before playable input/juice ([VIS-004 story.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/stories/VIS-004-juice-pass/story.md)).

---

### The 4 Roles to Add to `.opencode/agents/`

To preserve your **Producer vs. Read-Only Gate** architecture and least-privilege permissions, add **four specialized subagents**—three conditional pipeline roles (triggered *only* when a story touches `src/Bloomfall.Game/**`, `res/**`, or `VIS-*`/`UX-*`) plus one milestone-level gamer agent.

#### 1. `sdlc-ux-designer` — Game UX, Readability & "Juice" Planner
- **Where it runs:** **Step 1b** (or replaces `sdlc-planner` on UX/UI/View stories), writing `ux-spec.md` + feeding `brief.md` *before* Step 3 locks TDD cycles.
- **Permissions:** Same least-privilege sandbox as [sdlc-planner.md](file:///Users/admin/Development/software/AI/towers/towers/.opencode/agents/sdlc-planner.md) (`edit` allowed only in `PROGRESS/stories/**`).
- **What it owns:**
    - **Screen-Space Readability Budget:** At `1152×648` with your 50°-pitch / 10°-yaw ortho camera (`Size = 1046`), one 64-unit tile projects to roughly a `39×25 px` diamond. It enforces silhouette separation across all 5 Fertility soil tints, peripheral-vision readability of the Fertility meter, and clear Feral telegraphs (`AtRisk` vs `Triggered` per `ARCHITECTURE.md §4.1`) before `M4-003` (Bench/Codex/Socket UI) and `M5` (Ferals) land.
    - **Input Affordances & Failure Feedback:** Hover states on `RootNode`s/organisms/branches, armed tool-cursor visuals (`1–7`), drag/socket snap targets, and **diegetic rejection cues** (e.g., Sap flash + subtle shake when an `InputMapper` command is rejected, rather than relying solely on a text hint line).
    - **Motion & Time-Freeze Envelopes:** Defines exact tween durations/overshoots (anticipation → impact → settle) and enforces the **Tending-phase freeze distinction**: world/organism respiration and particles pause in `RunPhase.Tending`, while UI hover/bench feedback stays responsive via unscaled delta.
- **Artifact & Verdict:** `PROGRESS/stories/<key>/ux-spec.md` → `VERDICT: DONE — <path>` | `VERDICT: BLOCKED — <reason>`.

#### 2. `sdlc-tech-artist` — Godot 4.8 Technical Artist & Asset Pipeline Worker
- **Where it runs:** **Step 5 worker** (dispatched by `sdlc-implement-orchestrator` alongside `sdlc-code-implementer` when cycles touch `res/**`, `.gdshader`, `.tres`, lighting, particles, or `tools/` asset scripts).
- **Permissions:** Allow `edit` on `src/Bloomfall.Game/{res,View,Ui,Scenes}/**` and `tools/**`; **explicitly `deny` on `src/Bloomfall.Sim/**`, `data/**`, and `tests/**`** (enforcing your hard architecture boundary at the agent permission layer).
- **What it owns:**
    - **Repeatable Asset Pipelines (`tools/`):** Slicing raw concept sheets in `assets/*.jpeg` (guided by `art_prompts/*.md`) into production assets—cutouts with alpha/outlines/contact shadows (`tools/sprite_cut/`), 9-patch bark/seed-pod slices from `assets/UI_Kit.jpeg`, painterly ground variants from `assets/Map_Objects.jpeg`, and pinning Godot `.import` flags (VRAM/lossless compression, mipmaps, filter/repeat) so Godot doesn't silently re-import assets with blurred edges.
    - **Godot 4.8 Forward+ Shaders & Materials:** Authoring `.gdshader` / `.tres` materials instead of brittle C# `StandardMaterial3D` workarounds—e.g., `ALPHA_SCISSOR_THRESHOLD` on `Sprite3D` cutouts (enabling proper depth-buffer writes and directional shadow casting without `RenderPriority` sorting bugs against `SoilTintView`), vertex-shader organism respiration driven by a `sim_time` uniform, emissive ember masks for `WorldEnvironment` AgX + Glow (`VIS-003`), and `GPUParticles3D` (`VIS-004`).
    - **Idiomatic Godot UI (`Theme` + Containers):** Building `.tres` `Theme` resources (`StyleBoxTexture` 9-patch margins, embedded display fonts, button states) and proper `Container` sizing rules while keeping C# projections (`HudModel`) 100% pure.
- **Verdict:** Matches Step 5 worker contract (`CYCLE: GREEN — <summary>` / `CYCLE: BLOCKED — <reason>`).

#### 3. `sdlc-visual-critic` — Multimodal Art Direction & UX Gate
- **Where it runs:** **Step 6c** (immediately after `sdlc-qa` finishes Step 6b on any view/UI story).
- **Why keep it separate from `sdlc-qa`:** Keep [sdlc-qa.md](file:///Users/admin/Development/software/AI/towers/towers/.opencode/agents/sdlc-qa.md) 100% mechanical (log greps, PIL pixel probes, 0-alloc/FPS checks, capturing standardized viewport screenshots via `get_texture().get_image()`). Then hand those PNGs to `sdlc-visual-critic`—a **vision-capable, read-only evaluator** modeled on [sdlc-evaluator.md](file:///Users/admin/Development/software/AI/towers/towers/.opencode/agents/sdlc-evaluator.md).
- **Permissions:** `shell: deny`, `subagent: deny`, `edit: deny` everywhere except `PROGRESS/stories/**`.
- **What it evaluates (comparing `PROGRESS/shared/<key>/evidence/*.png` side-by-side against `assets/*.jpeg` + `ux-spec.md`):**
    1. **Art Direction & Lighting Match:** Does the frame actually honor the GDD target (warm amber Eternal Summer, desaturated ash + glowing ember-orange accents, "UI grown not drawn")?
    2. **Gameplay Squint / Silhouette Test:** At `1152×648`, are enemy archetypes, growth stages `s0`–`s3`, lanes, Root Nodes, and rot tiles distinguishable in <1 second without card borders, clipping, or z-fighting?
    3. **UI Craft & Hierarchy:** Text contrast over bark textures, 9-patch corner stretching, padding/alignment, zero default Godot gray chrome, and clear active/cooldown states on the 7-slot belt.
- **Artifact & Verdict:** `visual-evaluation.md` → `VERDICT: APPROVED — <path>` | `VERDICT: REVISE — <path>` (re-dispatches Step 5 with concrete visual defect notes, max 1–2 loops) | `VERDICT: NEEDS_HUMAN — <reason>` (critical for `sdlc-night-shift`: escalates subjective taste calls to your morning report instead of burning night-shift loops).

#### 4. `sdlc-playtester` — "Screen-Only" Gamer Experience & Cognitive-Load Agent
- **Where it runs:** **Milestone / Playable-Slice Audit** (run on demand or at milestone boundaries like `M3a`, `M4`, `M5`, `M6`—not on every micro-story).
- **Why a headless bot (`M7-004`) isn't enough:** A sim auto-play bot reads `RunState` directly; it never suffers bad UI, hidden telegraphs, or click fatigue.
- **Permissions & Hard Rule:** Full shell to drive Godot via `BACKLOG-005` (`--qa-script` + `--qa-screenshot` + `InputMapper` commands), **explicitly forbidden from reading `src/Bloomfall.Sim/**` or `data/**`**. It must play 3–6 waves using *only* what the screen and HUD expose.
- **What it produces (`PROGRESS/playtests/<milestone>-playtest.md`):**
    - **Attribution & Telegraph Audits:** *"When Sap dropped or an organism turned Feral, could I tell WHY from the screen before and after it happened?"*
    - **APM / Click-Tax Friction:** Counts clicks/hotkeys required during high-Fertility waves vs. Tending (e.g., Sickle harvesting vs. feeding vs. bench grafting in `M4-003`) to spot tedious micro-management.
    - **Backlog Story Generation:** Emits draft `VIS-*` / `UX-*` stories (and informs `M6-002` tutorial beats) for human approval.

---

### How This Fits Into [sdlc-orchestrator.md](file:///Users/admin/Development/software/AI/towers/towers/.opencode/agents/sdlc-orchestrator.md) Without Context Exhaustion

Per [workflow_issues.md](file:///Users/admin/Development/software/AI/towers/towers/notices/workflow_issues.md), context exhaustion and post-compaction re-investigation are already a pressure point. Avoid slowing down pure-sim stories (`M4-001`, `M5-001`, `M7-004`) by gating these roles behind a frontmatter key in `story.md`: `surface: sim-only | view-ux`.

| Step | `surface: sim-only` (unchanged) | `surface: view-ux` (touches `Bloomfall.Game` / `res/` / `VIS-*`) |
| :--- | :--- | :--- |
| **1** | `sdlc-planner` → `story-plan.md`, `brief.md` | `sdlc-planner` + **`sdlc-ux-designer`** → adds `ux-spec.md` & visual digest in `brief.md` |
| **2** | `sdlc-evaluator` (checks GDD + Sim rules) | `sdlc-evaluator` (also checks `ux-spec.md` readability/freeze/theme constraints) |
| **3–4** | `sdlc-planner` → `sdlc-evaluator` | Same (TDD plan includes pure-core view math + asset/shader tasks) |
| **5** | `sdlc-test-implementer` + `sdlc-code-implementer` | Adds **`sdlc-tech-artist`** worker for `res/**`, `.gdshader`, `.tres`, `tools/` asset cuts |
| **6a–6b** | `sdlc-planner` → `sdlc-qa` (headless) | `sdlc-qa` runs mechanical probes **and** dumps canonical `1152×648` golden PNGs |
| **6c** | *Skipped* | **`sdlc-visual-critic`** grades PNGs vs `assets/*.jpeg` + `ux-spec.md` (`APPROVED`/`REVISE`/`NEEDS_HUMAN`) |
| **7** | `sdlc-reviewer` → PR | `sdlc-reviewer` embeds before/after PNG links in PR body for 10-second human review |

---

### 3 Repo-Specific Enablers to Make These Roles Succeed

1. **Create a ~120-line `VISUAL_UX_BIBLE.md` at repo root (fixes context burn):**
   Right now visual specs are fragmented across 20 files in `art_prompts/`, 18 JPEGs in `assets/`, `BLOOMFALL_GDD.md §12`, and `PROGRESS/knowledge/*25d*`. Distill one compact source of truth—pinned camera/tile projection sizes, hex palettes per map & Fertility band, z-layer/`RenderPriority` table (`Ground 0 < Markers 1 < SoilTint 2 < Rot 3 < Sprites/Particles`), 9-patch UI margins, and Tending-freeze animation rules—so Step 1 quotes 15 lines into `brief.md` and downstream agents never re-investigate.
2. **Pull `BACKLOG-005-godot-qa-harness` forward before `M4-003` / `VIS-004`:**
   In `VIS-001`, `sdlc-qa` had to improvise a temporary GDScript scene (`tc06_dump.tscn`) calling `get_texture().get_image()`, hit GDScript parse canaries, and battled an open Godot editor PID stripping `project.godot` ([VIS-001 test-report.md](file:///Users/admin/Development/software/AI/towers/towers/PROGRESS/stories/VIS-001-sprite-cutout-pass/test-report.md#L113-L132)). Formalizing `--qa-script` + viewport-native `--qa-screenshot` (at standardized states: *wave-combat*, *tending-hud*, *high-fertility-rot*, *modal-open*) + a pre-flight check for running Godot editor PIDs gives `sdlc-qa`, `sdlc-visual-critic`, and `sdlc-playtester` deterministic eyes.
3. **Add an Asset/Import Guard test suite in `Bloomfall.Game.Tests`:**
   Just as `SpriteCutoutTests` pinned corner transparency and bottom-center anchoring for `VIS-001`, have `sdlc-tech-artist` codify mechanical invariants (e.g., every `.png` under `res/sprites/` and `res/ui/` has an expected `.import` config, every `.tres` `Theme`/`Material` parses cleanly in headless boot without `SCRIPT ERROR` or missing UID warnings) so `sdlc-visual-critic` spends its tokens purely on aesthetics, readability, and feel.

 