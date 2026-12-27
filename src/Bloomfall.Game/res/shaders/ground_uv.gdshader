// VIS-002 cycle 3 (AC 2/AC 5): ground UV shader — per-variant-bucket UV
// quadrant offset. Instance colors are ignored by the renderer in Transform3D
// MultiMesh format (M3a-007 pin), so the deterministic variant variation must
// ride the shader UV: each variant bucket's ShaderMaterial sets uv_offset to
// its quadrant — (0,0) / (0.5,0) / (0,0.5) / (0.5,0.5) — so the four buckets
// sample different quadrants of the kind's tileable texture (seamless wrap
// makes the quadrant boundary invisible). Lit spatial shader (no render_mode
// unshaded — M3a-007 trap: an Unshaded MaterialOverride on a
// MultiMeshInstance3D draws nothing).
shader_type spatial;

// Per-tile UV jitter uniform — set per variant bucket by GridRenderer.Setup.
uniform vec2 uv_offset = vec2(0.0, 0.0);

// The ground kind's tileable texture (GroundTextures guarded cache; the
// shader material is only built when the cache resolves non-null).
uniform sampler2D albedo_tex : source_color;

// AmbientCompensation carrier (VIS-003 re-derivation: 1.0 = no compensation;
// kept as a shader parameter so the textured route applies it like the flat
// StandardMaterial3D fallback does).
uniform vec3 albedo_comp = vec3(1.0);

void fragment() {
    ALBEDO = texture(albedo_tex, UV + uv_offset).rgb * albedo_comp;
}