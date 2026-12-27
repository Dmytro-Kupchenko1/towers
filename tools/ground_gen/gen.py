#!/usr/bin/env python3
"""VIS-002 cycle 1 (AC 1): generate the six tileable ground albedo tiles.

Deterministic generator (tools/sprite_cut pattern): seeded-PRNG wrapped
value-noise fbm → per-kind painterly recipes → 128×128 RGBA PNGs under
src/Bloomfall.Game/res/sprites/ground/, each with a sibling .import pinned
per VISUAL_UX_BIBLE §7 / AssetImportGuardTests (importer="texture",
compress/mode=0, mipmaps/generate=false, process/fix_alpha_border=true).

Style: painterly Ghibli-warmth-meets-dark-decay (art_prompts/15 + 19) —
amber/moss/bark against gray-ash, single ember-orange accent on vent,
purple-black rot with veins. Low-frequency, low-internal-contrast noise
(ux-spec load flag: 96-px entity sprites must pop off the ground).

Tileability: every noise lattice wraps (sample coords mod freq), so the
field is periodic across both axes; GroundTextureTests' wrapped-edge seam
proxy (mean |Δ| col0↔colW-1 / row0↔rowH-1 ≤ 24/255) lands ~5–12.

Mean albedo: each tile is mean-calibrated to the GridRenderer hex anchor
(test tolerance ±0.18/channel; the generator lands within ~2/255):
base #21291F, lane #574229, vent #381F14, rootnode #428C47,
heartwood #4DB842 (G/R = 2.39 ≥ 2.3 amber pin); rot_patch purple-black
own anchor (mean R ≤ 0.25, G ≤ 0.25, R ≥ G, B−R ≥ 30/255 BUG-02 blue
push; target mean (36,28,78)).

Same seed → byte-identical PNGs (sha256 printed at the end; idempotent on
unchanged input, sprite_cut convention).
"""
import hashlib
import os
import random
import struct
import sys
import zlib

from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_DIR = os.path.join(REPO, "src", "Bloomfall.Game", "res", "sprites", "ground")

SIZE = 128
SEED = 20261227  # story date; fixed for determinism

# GridRenderer hex anchors (GroundTextureTests KindAnchors) + rot own anchor.
ANCHORS = {
    "base": (33, 41, 31),       # #21291F dark mossy soil, G-leaning
    "lane": (87, 66, 41),       # #574229 R-dominant bark-brown trod lane
    "vent": (56, 31, 20),       # #381F14 cracked ash ground
    "rootnode": (66, 140, 71),  # #428C47 woven roots, G-dominant green
    "heartwood": (77, 184, 66), # #4DB842 warm amber-green anchor (G/R 2.39)
    "rot_patch": (36, 28, 78),  # purple-black toxic soil (R≥G, both ≤ 0.25,
                                # B−R ≥ 30/255 — BUG-02 blue push so the decal
                                # reads purple-black under the VIS-003 warm rig)
}

KINDS = ("base", "lane", "vent", "rootnode", "heartwood", "rot_patch")


# ---- wrapped value noise (tileable fbm) ----

def lattice(seed, fx, fy):
    rng = random.Random(seed)
    return [[rng.random() for _ in range(fx)] for _ in range(fy)]


def sample_wrapped(lat, fx, fy, u, v):
    """Bilinear + smoothstep sample of a wrapping fx×fy lattice at tile coords
    (u, v) ∈ [0,1). Periodic across both axes → seamless tiles."""
    gx = u * fx
    gy = v * fy
    ix = int(gx)
    iy = int(gy)
    tx = gx - ix
    ty = gy - iy
    tx = tx * tx * (3.0 - 2.0 * tx)
    ty = ty * ty * (3.0 - 2.0 * ty)
    x0 = ix % fx
    y0 = iy % fy
    x1 = (ix + 1) % fx
    y1 = (iy + 1) % fy
    v00 = lat[y0][x0]
    v10 = lat[y0][x1]
    v01 = lat[y1][x0]
    v11 = lat[y1][x1]
    a = v00 + (v10 - v00) * tx
    b = v01 + (v11 - v01) * tx
    return a + (b - a) * ty


def fbm(seed, fx, fy, octaves=4):
    """Sum of wrapped value-noise octaves (lattice dims double per octave, so
    every octave stays periodic). Returns f(u, v) ∈ ~[0,1]."""
    dims = [(fx << o, fy << o) for o in range(octaves)]
    lats = [lattice(seed + o * 7919, d[0], d[1]) for o, d in enumerate(dims)]
    amps = [1.0 / (1 << o) for o in range(octaves)]
    norm = sum(amps)

    def f(u, v):
        total = 0.0
        for o in range(octaves):
            total += sample_wrapped(lats[o], dims[o][0], dims[o][1], u, v) * amps[o]
        return total / norm

    return f


def clamp(v, lo=0.0, hi=255.0):
    return lo if v < lo else hi if v > hi else v


# ---- per-kind painterly recipes (float RGB per pixel) ----

def recipe_base(u, v):
    """Dark mossy soil: low-frequency clumping + green moss patches."""
    ar, ag, ab = ANCHORS["base"]
    n = fbm(SEED + 1, 4, 4)(u, v)            # soil clumping
    moss = fbm(SEED + 2, 2, 2)(u, v)         # moss patches (G shift)
    j = fbm(SEED + 3, 16, 16)(u, v) - 0.5    # fine grain
    mossy = max(0.0, moss - 0.58)
    r = ar + (n - 0.5) * 18 + j * 6 - mossy * 30
    g = ag + (n - 0.5) * 14 + j * 6 + mossy * 34
    b = ab + (n - 0.5) * 10 + j * 5
    return r, g, b


def recipe_lane(u, v):
    """Bark-brown trod lane: horizontal grain streaks + grit."""
    ar, ag, ab = ANCHORS["lane"]
    streak = fbm(SEED + 4, 6, 2)(u, v)       # anisotropic: horizontal streaks
    grit = fbm(SEED + 5, 12, 12)(u, v) - 0.5
    r = ar + (streak - 0.5) * 22 + grit * 8
    g = ag + (streak - 0.5) * 18 + grit * 7
    b = ab + (streak - 0.5) * 13 + grit * 6
    return r, g, b


def recipe_vent(u, v):
    """Cracked ash ground: dark crack network over low-contrast ash."""
    ar, ag, ab = ANCHORS["vent"]
    ash = fbm(SEED + 6, 4, 4)(u, v)
    crack = fbm(SEED + 7, 3, 3)(u, v)
    dark = max(0.0, 1.0 - abs(crack - 0.5) / 0.07)  # 1 at crack center
    r = ar + (ash - 0.5) * 14
    g = ag + (ash - 0.5) * 10
    b = ab + (ash - 0.5) * 8
    # darken cracks toward charred (24,13,9)
    dr, dg, db = 24.0, 13.0, 9.0
    k = dark * 0.85
    r += (dr - r) * k
    g += (dg - g) * k
    b += (db - b) * k
    return r, g, b


def recipe_rootnode(u, v):
    """Woven roots: crossing horizontal/vertical root strands, pale G-green."""
    ar, ag, ab = ANCHORS["rootnode"]
    base = fbm(SEED + 8, 4, 4)(u, v)
    h_strand = abs(fbm(SEED + 9, 8, 2)(u, v) - 0.5)   # horizontal roots
    v_strand = abs(fbm(SEED + 10, 2, 8)(u, v) - 0.5)  # vertical roots
    root = max(0.0, 1.0 - max(h_strand, v_strand) / 0.10)
    pr, pg, pb = 118.0, 172.0, 96.0  # pale root highlight, G-dominant
    r = ar + (base - 0.5) * 12
    g = ag + (base - 0.5) * 10
    b = ab + (base - 0.5) * 8
    k = root * 0.55
    r += (pr - r) * k
    g += (pg - g) * k
    b += (pb - b) * k
    return r, g, b


def recipe_heartwood(u, v):
    """Warm amber-green anchor: green base with warm amber mottling."""
    ar, ag, ab = ANCHORS["heartwood"]
    n = fbm(SEED + 11, 3, 3)(u, v)
    warm = fbm(SEED + 12, 2, 2)(u, v)
    w = max(0.0, warm - 0.55) * 2.2          # amber mottling mask
    j = fbm(SEED + 13, 12, 12)(u, v) - 0.5
    r = ar + (n - 0.5) * 16 + w * 46 + j * 6
    g = ag + (n - 0.5) * 12 - w * 14 + j * 6
    b = ab + (n - 0.5) * 10 + j * 5
    return r, g, b


def recipe_rot_patch(u, v):
    """Purple-black toxic soil with violet-blue veins (BUG-02 blue push)."""
    ar, ag, ab = ANCHORS["rot_patch"]
    n = fbm(SEED + 14, 4, 4)(u, v)
    vein = abs(fbm(SEED + 15, 5, 5)(u, v) - 0.5)
    vm = max(0.0, 1.0 - vein / 0.06)          # vein mask
    vr, vg, vb = 96.0, 44.0, 168.0            # violet-blue vein color (BUG-02)
    r = ar + (n - 0.5) * 14
    g = ag + (n - 0.5) * 10
    b = ab + (n - 0.5) * 12
    k = vm * 0.7
    r += (vr - r) * k
    g += (vg - g) * k
    b += (vb - b) * k
    return r, g, b


RECIPES = {
    "base": recipe_base,
    "lane": recipe_lane,
    "vent": recipe_vent,
    "rootnode": recipe_rootnode,
    "heartwood": recipe_heartwood,
    "rot_patch": recipe_rot_patch,
}

EMBER_RGB = (255, 122, 46)  # single ember-orange accent (art_prompts/15)


def ember_dots():
    """Deterministic vent ember specks, kept off the tile edges (margin 4) so
    the wrapped-edge seam proxy stays clean."""
    rng = random.Random(SEED + 100)
    return [(rng.randint(4, SIZE - 5), rng.randint(4, SIZE - 5)) for _ in range(26)]


def build_kind(kind):
    """Float RGB grid for one kind, mean-calibrated to its anchor, then
    rounded/clamped to 8-bit bytes."""
    recipe = RECIPES[kind]
    grid = [[recipe((x + 0.5) / SIZE, (y + 0.5) / SIZE) for x in range(SIZE)]
            for y in range(SIZE)]

    if kind == "vent":
        # Single ember-orange accent: 26 deterministic specks, each authored as
        # a 2x2 solid-core blob + soft halo ring (6c defect 2: the old
        # single-px-cross specks were sub-pixel at the 31x20 px projection).
        # R-G vs the cracked-ash body (~+25): core k=0.85 -> ~+117, halo
        # k=0.35 -> ~+63; both clear the ember pin (R-G >= +40/255) after the
        # mean-albedo recenter (~-1/255 shift on R-G).
        for (ex, ey) in ember_dots():
            for (dx, dy, k) in (((0, 0, 0.85), (1, 0, 0.85),
                                 (0, 1, 0.85), (1, 1, 0.85),
                                 (-1, -1, 0.35), (0, -1, 0.35), (1, -1, 0.35),
                                 (2, -1, 0.35), (-1, 0, 0.35), (2, 0, 0.35),
                                 (-1, 1, 0.35), (2, 1, 0.35),
                                 (-1, 2, 0.35), (0, 2, 0.35), (1, 2, 0.35),
                                 (2, 2, 0.35))):
                x = ex + dx
                y = ey + dy
                if 0 <= x < SIZE and 0 <= y < SIZE:
                    r, g, b = grid[y][x]
                    grid[y][x] = (r + (EMBER_RGB[0] - r) * k,
                                  g + (EMBER_RGB[1] - g) * k,
                                  b + (EMBER_RGB[2] - b) * k)

    # Mean calibration: shift the whole tile so the mean lands on the anchor
    # (test tolerance ±0.18/channel ≈ ±46/255; this lands within ~2/255).
    ar, ag, ab = ANCHORS[kind]
    n = SIZE * SIZE
    mr = sum(p[0] for row in grid for p in row) / n
    mg = sum(p[1] for row in grid for p in row) / n
    mb = sum(p[2] for row in grid for p in row) / n
    dr, dg, db = ar - mr, ag - mg, ab - mb

    img = Image.new("RGBA", (SIZE, SIZE))
    px = img.load()
    for y in range(SIZE):
        for x in range(SIZE):
            r, g, b = grid[y][x]
            px[x, y] = (int(round(clamp(r + dr))) & 0xFF,
                        int(round(clamp(g + dg))) & 0xFF,
                        int(round(clamp(b + db))) & 0xFF,
                        255)
    return img


# ---- .import pins (VISUAL_UX_BIBLE §7 / AssetImportGuardTests) ----

IMPORT_TEMPLATE = """[remap]

importer="texture"
type="CompressedTexture2D"
uid="uid://{uid}"
path="res://.godot/imported/{kind}.png-{hash}.ctex"
metadata={{
"vram_texture": false
}}

[deps]

source_file="res://res/sprites/ground/{kind}.png"
dest_files=["res://.godot/imported/{kind}.png-{hash}.ctex"]

[params]

compress/mode=0
compress/high_quality=false
compress/high_quality_mode=0
compress/lossy_quality=0.7
compress/uastc_level=0
compress/rdo_quality_loss=0.0
compress/hdr_compression=1
compress/normal_map=0
compress/channel_pack=0
mipmaps/generate=false
mipmaps/limit=-1
mipmaps/preserve_alpha_test_coverage=false
mipmaps/alpha_test_threshold=0.5
roughness/mode=0
roughness/src_normal=""
process/channel_remap/red=0
process/channel_remap/green=1
process/channel_remap/blue=2
process/channel_remap/alpha=3
process/fix_alpha_border=true
process/premult_alpha=false
process/normal_map_invert_y=false
process/hdr_as_srgb=false
process/hdr_clamp_exposure=false
process/size_limit=0
detect_3d/compress_to=1
"""

UID_DIGITS = "0123456789abcdefghijklmnopqrstuvwxyz"


def make_uid(seed_off):
    """Deterministic base-36 uid body (Godot ResourceUID text format, no
    "uid://" prefix — the template adds it). Godot keeps a valid uid on
    import; an invalid one is regenerated, so this is safe."""
    rng = random.Random(SEED + seed_off)
    v = rng.getrandbits(62) | (1 << 61)  # ≥ 12 chars, like the committed set
    s = ""
    while v:
        s = UID_DIGITS[v % 36] + s
        v //= 36
    return s


def write_import(kind, idx, png_bytes):
    h = hashlib.md5(png_bytes).hexdigest()  # placeholder; Godot rewrites on import
    text = IMPORT_TEMPLATE.format(kind=kind, uid=make_uid(200 + idx), hash=h)
    path = os.path.join(OUT_DIR, f"{kind}.png.import")
    with open(path, "w", encoding="utf-8") as fh:
        fh.write(text)
    return path


# ---- self-check: mirror GroundTextureTests' metrics ----

def check(kind, img):
    px = img.load()
    n = SIZE * SIZE
    mr = sum(px[x, y][0] for y in range(SIZE) for x in range(SIZE)) / n / 255.0
    mg = sum(px[x, y][1] for y in range(SIZE) for x in range(SIZE)) / n / 255.0
    mb = sum(px[x, y][2] for y in range(SIZE) for x in range(SIZE)) / n / 255.0

    def seam(a, b):
        s = 0
        for i in range(SIZE):
            pa = a(i)
            pb = b(i)
            s += abs(pa[0] - pb[0]) + abs(pa[1] - pb[1]) + abs(pa[2] - pb[2])
        return s / (SIZE * 3)

    col_seam = seam(lambda y: px[0, y], lambda y: px[SIZE - 1, y])
    row_seam = seam(lambda x: px[x, 0], lambda x: px[x, SIZE - 1])
    ok_seam = col_seam <= 24.0 and row_seam <= 24.0
    if kind == "rot_patch":
        # Purple-black own anchor + BUG-02 blue push (matches
        # GroundTextures_MeanAlbedo_NearKindAnchor): mean R ≤ 0.25, G ≤ 0.25,
        # R ≥ G, and mean B−R ≥ 30/255 so the decal survives the VIS-003 warm
        # rig (ambient 0.75/0.62/0.38 + AgX) as purple-black (on-screen R−B < 0).
        ok_alb = (mr <= 0.25 and mg <= 0.25 and mr >= mg
                  and mb - mr >= 30.0 / 255)
    else:
        ar, ag, ab = ANCHORS[kind]
        ok_alb = (abs(mr - ar / 255.0) <= 0.18 and abs(mg - ag / 255.0) <= 0.18
                  and abs(mb - ab / 255.0) <= 0.18)
    status = "OK" if (ok_seam and ok_alb) else "FAIL"
    print(f"{kind:10s} mean ({mr:.3f},{mg:.3f},{mb:.3f}) "
          f"seam col={col_seam:.1f} row={row_seam:.1f} [{status}]")
    return ok_seam and ok_alb


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    all_ok = True
    for idx, kind in enumerate(KINDS):
        img = build_kind(kind)
        out_path = os.path.join(OUT_DIR, f"{kind}.png")
        img.save(out_path, "PNG")
        write_import(kind, idx, open(out_path, "rb").read())
        with open(out_path, "rb") as fh:
            print(f"gen {kind} -> {os.path.relpath(out_path, REPO)} "
                  f"{hashlib.sha256(fh.read()).hexdigest()}")
        all_ok &= check(kind, img)
    return 0 if all_ok else 1


if __name__ == "__main__":
    sys.exit(main())