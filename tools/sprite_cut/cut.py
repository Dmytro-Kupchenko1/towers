#!/usr/bin/env python3
"""M1-004 Cycle 7 (AC 4) + M3a-005 Cycle 1 + VIS-001: cut the sprite set from
the concept sheets.

python3 + Pillow only (no ImageMagick on this machine). Explicit committed
region table below — sprites → (sheet, x, y, w, h) in sheet pixels of the
2688×1512 concept art. Crop → edge flood-fill cutout (adaptive tolerance,
VIS-001 Cycle 1) → bottom-center normalize to a 96×96 transparent cell
(story-plan D4) → dark outline + baked contact shadow (VIS-001 Cycle 2) →
save PNG under src/Bloomfall.Game/res/sprites/.

Deterministic: no RNG anywhere; BFS in fixed order; fixed filters/blur radii;
fixed PNG save params. Same inputs → byte-identical PNGs (verified by running
twice and comparing sha256sums — AC 4 idempotency pin).

VIS-001 Cycle 1 replaces the old flat BG_TOL=28 corner-color trim (defeated by
the textured painterly JPEG backgrounds — vignetted gray that never matched the
corner pixel) with an edge flood-fill cutout:

- bg estimate = mean color of the four 3×3 corner patches of the crop;
- adaptive tolerance tol = clamp(24 + 2 * stddev(border-ring luminance), 28,
  80), Euclidean RGB distance;
- edge flood-fill seeds a BFS queue (fixed order: top row L→R, bottom row
  L→R, left col T→B, right col T→B, deduped) with every border pixel within
  tol of the bg estimate, floods 4-connected; reached → alpha 0, rest → 255;
- leak guard: flooded fraction > 0.92 → widen tol once to 96 and re-flood;
  still > 0.97 → raise (sanctioned per-sheet transparent-bg regeneration
  fallback, recorded in the story worklog).

Normalize bottom-centers: thumbnail((88, 88)) onto a transparent 96×96 canvas
at x0 = (96 - w) // 2 with the content's bottom row pinned to row 90
(y0 = 90 - h + 1). Full-height (portrait-crop) sheets (h = 88) occupy rows
3..90; Cycle 2's 2 px outline ring extends to rows 1..92; the shadow band
occupies ~rows 83–95 — all inside the cell.

Sheet layout (eyeballed against the sheets, Risk 2 — generous boxes + trim):
- Organism_Frames.jpeg: 5 frame columns (bulb, stalk, maw, bloom, spire) ×
  4 growth-stage rows (top row = stage 0 Sprout). Grid-derived cells:
  colW = 2688/5 = 537, rowH = 1512/4 = 378; column c, row r =
  (c*537, r*378, 537, 378). M3a-005 adds the 17 cells beyond the three
  committed s0 boxes (bulb/stalk/maw × s1–s3, bloom/spire × s0–s3), each
  tightened after the eyeball pass so neighbour roots don't bleed in.
- The_Ashen_Basic_Roster.jpeg: top row = portrait tokens, bottom row = full
  bodies, stride 440 (552−112 from the committed boxes): body i =
  (112+i*440, 860, 440, 520). Cinderling = first body (ember-sprouted
  quadruped), husk = second (ash golem) — committed boxes kept byte-stable;
  ash_moth/burrower/corruptor/spore_thief = bodies 2–5, boxes shifted left
  onto the art (the 112+i*440 grid clips left edges ~30–130px) and the
  spore_thief width clamped to the 2688px sheet edge.
- Soloist_Combat_Phases.jpeg: 3 combat phases side by side; left third
  (0, 0, 896, 1512) = base phase (armoured scythe warrior) → enemies/soloist.
"""
import hashlib
import math
import os
import sys
from collections import deque

from PIL import Image, ImageChops, ImageDraw, ImageFilter

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ASSETS = os.path.join(REPO, "assets")
OUT_DIR = os.path.join(REPO, "src", "Bloomfall.Game", "res", "sprites")

SHEETS = {
    "frames": "Organism_Frames.jpeg",
    "roster": "The_Ashen_Basic_Roster.jpeg",
    "soloist": "Soloist_Combat_Phases.jpeg",
}

# sprite output path (relative to res/sprites) -> (sheet, x, y, w, h) sheet px.
REGIONS = {
    # committed M1-004 boxes — byte-stable, do not touch.
    "frames/bulb_s0": ("frames", 220, 120, 380, 300),
    "frames/stalk_s0": ("frames", 720, 80, 300, 300),
    "frames/maw_s0": ("frames", 1160, 120, 340, 320),
    "enemies/cinderling": ("roster", 112, 980, 376, 400),
    "enemies/husk": ("roster", 552, 860, 360, 520),
    # M3a-005: frames sheet, grid cells (col c, row r) = (c*537, r*378, 537, 378).
    "frames/bulb_s1": ("frames", 200, 440, 240, 210),
    "frames/bulb_s2": ("frames", 120, 730, 400, 280),
    "frames/bulb_s3": ("frames", 50, 1090, 540, 390),
    "frames/stalk_s1": ("frames", 710, 490, 210, 260),
    "frames/stalk_s2": ("frames", 700, 755, 260, 240),
    "frames/stalk_s3": ("frames", 650, 1040, 465, 440),
    "frames/maw_s1": ("frames", 1230, 435, 230, 215),
    "frames/maw_s2": ("frames", 1180, 705, 340, 295),
    "frames/maw_s3": ("frames", 1095, 1065, 570, 415),
    "frames/bloom_s0": ("frames", 1770, 215, 180, 165),
    "frames/bloom_s1": ("frames", 1750, 430, 225, 215),
    "frames/bloom_s2": ("frames", 1680, 705, 370, 295),
    "frames/bloom_s3": ("frames", 1560, 1070, 640, 410),
    "frames/spire_s0": ("frames", 2295, 225, 160, 150),
    "frames/spire_s1": ("frames", 2265, 430, 225, 215),
    "frames/spire_s2": ("frames", 2225, 690, 300, 305),
    "frames/spire_s3": ("frames", 2145, 1040, 465, 440),
    # M3a-005: roster bottom row, bodies 2–5 (stride 440, shifted onto art).
    "enemies/ash_moth": ("roster", 880, 700, 530, 720),
    "enemies/burrower": ("roster", 1400, 800, 360, 620),
    "enemies/corruptor": ("roster", 1795, 770, 430, 650),
    "enemies/spore_thief": ("roster", 2215, 850, 473, 570),
    # M3a-005: soloist base phase (left third).
    "enemies/soloist": ("soloist", 0, 0, 896, 1512),
}

CELL = 96          # normalized cell size (story-plan D4)
PAD = 4            # transparent margin around the fitted sprite
BOTTOM_ROW = 90    # content bottom row pin (VIS-001 Cycle 1; AC 2)
OUTLINE_RGB = (16, 14, 20)  # dark outline fill (VIS-001 Cycle 2; AC 3)
SHADOW_RGB = (20, 16, 24)   # baked contact shadow fill (alpha peak 110 < 128)
SHADOW_ALPHA = 110


def bg_estimate(region):
    """Mean color of the four 3×3 corner patches — robust bg estimate."""
    px = region.load()
    w, h = region.size
    total = [0, 0, 0]
    n = 0
    for cx, cy in ((0, 0), (w - 3, 0), (0, h - 3), (w - 3, h - 3)):
        for dy in range(3):
            for dx in range(3):
                r, g, b = px[cx + dx, cy + dy][:3]
                total[0] += r
                total[1] += g
                total[2] += b
                n += 1
    return (total[0] / n, total[1] / n, total[2] / n)


def border_ring_luminance_stddev(region):
    """Population stddev of the luminance of the 2 px outer border ring."""
    px = region.load()
    w, h = region.size
    lums = []
    for y in range(h):
        for x in range(w):
            if x < 2 or x >= w - 2 or y < 2 or y >= h - 2:
                r, g, b = px[x, y][:3]
                lums.append(0.299 * r + 0.587 * g + 0.114 * b)
    mean = sum(lums) / len(lums)
    var = sum((v - mean) ** 2 for v in lums) / len(lums)
    return math.sqrt(var)


def adaptive_tolerance(region):
    """tol = clamp(24 + 2 * stddev(border-ring luminance), 28, 80)."""
    sd = border_ring_luminance_stddev(region)
    return max(28, min(80, 24 + 2 * sd))


def flood_background(region, bg, tol):
    """Edge flood-fill: returns a bytearray mask (1 = background).

    Seeds a BFS queue in fixed order (top row L→R, bottom row L→R, left col
    T→B, right col T→B, deduped) with every border pixel within Euclidean RGB
    distance `tol` of the bg estimate, then floods 4-connected.
    """
    px = region.load()
    w, h = region.size
    bg_r, bg_g, bg_b = bg

    def near(x, y):
        r, g, b = px[x, y][:3]
        return (r - bg_r) ** 2 + (g - bg_g) ** 2 + (b - bg_b) ** 2 <= tol * tol

    mask = bytearray(w * h)
    queue = deque()

    def seed(x, y):
        i = y * w + x
        if not mask[i] and near(x, y):
            mask[i] = 1
            queue.append((x, y))

    for x in range(w):
        seed(x, 0)
        seed(x, h - 1)
    for y in range(h):
        seed(0, y)
        seed(w - 1, y)

    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h:
                i = ny * w + nx
                if not mask[i] and near(nx, ny):
                    mask[i] = 1
                    queue.append((nx, ny))
    return mask


def fallback_cutout(region, sprite):
    """Sanctioned VIS-001 fallback (story AC 4): reconstruct the silhouette
    from a chroma background model when the pinned Euclidean flood leaks.

    The concept-sheet backgrounds are cool gray-green (r − b ≤ 12); the stalk
    art (stalk_s3) is warm brown/ember (r − b > 12) with continuous mid-tones
    that defeat any Euclidean-only distance. Background := cool/neutral pixels
    within Euclidean 96 of the corner-bg estimate, flooded from the border in
    the fixed BFS order; everything else (warm-toned art, ember highlights) is
    foreground. Deterministic — same inputs → same mask.
    """
    bg = bg_estimate(region)
    px = region.convert("RGB").load()
    w, h = region.size
    seen = bytearray(w * h)
    queue = deque()

    def bglike(x, y):
        r, g, b = px[x, y]
        if r - b > 12:
            return False
        return (r - bg[0]) ** 2 + (g - bg[1]) ** 2 + (b - bg[2]) ** 2 <= 96 * 96

    def seed(x, y):
        i = y * w + x
        if not seen[i] and bglike(x, y):
            seen[i] = 1
            queue.append((x, y))

    for x in range(w):
        seed(x, 0)
        seed(x, h - 1)
    for y in range(h):
        seed(0, y)
        seed(w - 1, y)

    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h:
                i = ny * w + nx
                if not seen[i] and bglike(nx, ny):
                    seen[i] = 1
                    queue.append((nx, ny))

    flooded = sum(seen) / (w * h)
    if flooded > 0.97:
        raise RuntimeError(
            f"{sprite}: fallback cut also leaked ({flooded:.3f} flooded) — "
            f"sanctioned transparent-bg regeneration required")

    out = region.convert("RGBA")
    pxo = out.load()
    for y in range(h):
        for x in range(w):
            p = pxo[x, y]
            pxo[x, y] = (p[0], p[1], p[2], 0 if seen[y * w + x] else 255)
    return out


def cutout(region, sprite=""):
    """Cut the sprite silhouette out of a concept-sheet region.

    Returns an RGBA image (same size as the region) with background alpha 0
    and foreground alpha 255. Adaptive tolerance + leak guards per the plan:
    flooded fraction > 0.92 → widen tol once to 96 and re-flood; still > 0.97
    → sanctioned chroma fallback (fallback_cutout), recorded in the worklog.
    """
    bg = bg_estimate(region)
    tol = adaptive_tolerance(region)
    w, h = region.size
    total = w * h

    mask = flood_background(region, bg, tol)
    flooded = sum(mask) / total
    if flooded > 0.92:
        tol = 96
        mask = flood_background(region, bg, tol)
        flooded = sum(mask) / total
        if flooded > 0.97:
            print(f"note: {sprite or 'sheet'} Euclidean flood leaked "
                  f"({flooded:.3f} at tol 96) — sanctioned chroma fallback")
            return fallback_cutout(region, sprite)

    out = region.convert("RGBA")
    px = out.load()
    for y in range(h):
        for x in range(w):
            px[x, y] = (px[x, y][0], px[x, y][1], px[x, y][2],
                        0 if mask[y * w + x] else 255)
    return out


def content_bbox(rgba):
    """Opaque (alpha ≥ 128) bbox of an RGBA image, or None if empty."""
    px = rgba.load()
    w, h = rgba.size
    min_x, min_y = w, h
    max_x = max_y = -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] >= 128:
                if x < min_x:
                    min_x = x
                if x > max_x:
                    max_x = x
                if y < min_y:
                    min_y = y
                if y > max_y:
                    max_y = y
    if max_y < min_y:
        return None
    return (min_x, min_y, max_x + 1, max_y + 1)


def normalize(cropped):
    """Fit the cutout into a (CELL-PAD×2) box, bottom-center anchored on a
    CELL² canvas with the content's bottom row pinned to BOTTOM_ROW (90)."""
    inner = CELL - 2 * PAD
    cropped = cropped.copy()
    cropped.thumbnail((inner, inner), Image.LANCZOS)
    # Alpha binarization (VIS-001): LANCZOS softens thin roots/limb edges below
    # the opaque threshold (alpha < 128), which would break the bottom-row-90
    # pin and shift the opaque center-x on asymmetric silhouettes (ash_moth,
    # stalk_s3). Boost alpha >= 4 to 255, drop speckles < 4 — the silhouette's
    # opaque bottom edge then equals the paste box bottom (row BOTTOM_ROW) for
    # every sheet.
    px = cropped.load()
    for y in range(cropped.height):
        for x in range(cropped.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255 if a >= 4 else 0)
    canvas = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    x0 = (CELL - cropped.width) // 2
    y0 = BOTTOM_ROW - cropped.height + 1
    canvas.paste(cropped, (x0, y0))
    return canvas


def bake_shadow(cell, content_bottom_row, content_width):
    """Composite a soft baked contact shadow UNDER the content (VIS-001
    Cycle 2, AC 3): ellipse centered (48, content_bottom_row − 1) — pinned
    example: content bottom row 90 → center (48, 89) — width max(24, content
    width), height 12, fill (20, 16, 24, 110), GaussianBlur(3). Alpha peak
    110 < 128 keeps the shadow out of the opaque bbox (Risk 4)."""
    shadow = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    ew = max(24, content_width)
    cx, cy = CELL // 2, content_bottom_row - 1
    ellipse = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    draw = ImageDraw.Draw(ellipse)
    draw.ellipse((cx - ew // 2, cy - 6, cx + ew // 2, cy + 6),
                 fill=SHADOW_RGB + (SHADOW_ALPHA,))
    ellipse = ellipse.filter(ImageFilter.GaussianBlur(3))
    # Floor the blur tail: alpha < 20 → 0 keeps the cell corners exactly
    # transparent (AC 1) while the shadow core (alpha ~110) still lands in
    # rows 93–95 for the AC 3 band probe (needs alpha ∈ [20, 200]).
    alpha = ellipse.getchannel("A").point(lambda v: v if v >= 20 else 0)
    ellipse.putalpha(alpha)
    shadow = Image.alpha_composite(shadow, ellipse)
    return Image.alpha_composite(shadow, cell)  # shadow first, content on top


def add_outline(cell):
    """2 px dark outline ring (VIS-001 Cycle 2, AC 3): dilate the alpha channel
    with MaxFilter(5); ring = dilated − original mask; ring pixels become
    OUTLINE_RGB at alpha 255. Applied uniformly to all 27 sheets."""
    alpha = cell.getchannel("A")
    dilated = alpha.filter(ImageFilter.MaxFilter(5))
    ring = ImageChops.subtract(dilated, alpha)
    dark = Image.new("RGBA", cell.size, OUTLINE_RGB + (255,))
    layer = Image.new("RGBA", cell.size, (0, 0, 0, 0))
    layer.paste(dark, (0, 0), ring)
    return Image.alpha_composite(cell, layer)


def main():
    sheets = {}
    for key, filename in SHEETS.items():
        sheets[key] = Image.open(os.path.join(ASSETS, filename)).convert("RGB")

    outputs = []
    for sprite, (sheet_key, x, y, w, h) in sorted(REGIONS.items()):
        sheet = sheets[sheet_key]
        region = sheet.crop((x, y, x + w, y + h))
        cut = cutout(region, sprite)
        bbox = content_bbox(cut)
        if bbox is None:
            raise RuntimeError(f"{sprite}: cutout produced no opaque pixels")
        cut = cut.crop(bbox)  # tight crop to the opaque silhouette (old trim convention)
        cell = normalize(cut)

        # VIS-001 Cycle 2 (AC 3): baked contact shadow under the content, then
        # the 2 px dark outline ring on top. Content bottom row is 90 (pinned),
        # so the shadow ellipse centers at (48, 89) and the ring extends to
        # rows 1..92 for full-height sheets — all inside the cell.
        cb = content_bbox(cell)
        if cb is None:
            raise RuntimeError(f"{sprite}: normalize produced no opaque pixels")
        content_width = cb[2] - cb[0]
        cell = bake_shadow(cell, cb[3] - 1, content_width)
        cell = add_outline(cell)

        out_path = os.path.join(OUT_DIR, f"{sprite}.png")
        os.makedirs(os.path.dirname(out_path), exist_ok=True)
        cell.save(out_path, "PNG")
        outputs.append(out_path)
        print(f"cut {sprite} -> {os.path.relpath(out_path, REPO)} "
              f"(content {bbox[2] - bbox[0]}x{bbox[3] - bbox[1]}, bbox {bbox})")

    for path in outputs:
        with open(path, "rb") as fh:
            print(hashlib.sha256(fh.read()).hexdigest(), os.path.relpath(path, REPO))
    return 0


if __name__ == "__main__":
    sys.exit(main())