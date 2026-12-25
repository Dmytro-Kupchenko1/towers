#!/usr/bin/env python3
"""M1-004 Cycle 7 (AC 4) + M3a-005 Cycle 1: cut the sprite set from the
concept sheets.

python3 + Pillow only (no ImageMagick on this machine). Explicit committed
region table below — sprites → (sheet, x, y, w, h) in sheet pixels of the
2688×1512 concept art. Crop → trim flat background → normalize to a 96×96
transparent cell (story-plan D4) → save PNG under
src/Bloomfall.Game/res/sprites/.

Deterministic: same inputs → byte-identical PNGs (verified by running twice
and comparing sha256sums).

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
import os
import sys

from PIL import Image, ImageChops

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
BG_TOL = 28        # per-channel distance from the sheet background color


def trim_background(img, bg, tol=BG_TOL):
    """Return the bbox of pixels that differ from the flat background color."""
    diff = ImageChops.difference(img, Image.new("RGB", img.size, bg))
    mask = diff.convert("L").point(lambda v: 255 if v > tol else 0)
    bbox = mask.getbbox()
    return bbox if bbox else (0, 0, img.width, img.height)


def normalize(cropped):
    """Fit the trimmed sprite into a (CELL-PAD×2) box, centered on a CELL² canvas."""
    inner = CELL - 2 * PAD
    cropped = cropped.copy()
    cropped.thumbnail((inner, inner), Image.LANCZOS)
    canvas = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    offset = ((CELL - cropped.width) // 2, (CELL - cropped.height) // 2)
    canvas.paste(cropped, offset)
    return canvas


def main():
    sheets = {}
    for key, filename in SHEETS.items():
        sheets[key] = Image.open(os.path.join(ASSETS, filename)).convert("RGB")

    outputs = []
    for sprite, (sheet_key, x, y, w, h) in sorted(REGIONS.items()):
        sheet = sheets[sheet_key]
        region = sheet.crop((x, y, x + w, y + h))
        bg = region.getpixel((2, 2))  # flat sheet background near the box corner
        trimmed = region.crop(trim_background(region, bg))
        cell = normalize(trimmed)

        out_path = os.path.join(OUT_DIR, f"{sprite}.png")
        os.makedirs(os.path.dirname(out_path), exist_ok=True)
        cell.save(out_path, "PNG")
        outputs.append(out_path)
        print(f"cut {sprite} -> {os.path.relpath(out_path, REPO)} "
              f"(trimmed {trimmed.width}x{trimmed.height})")

    for path in outputs:
        with open(path, "rb") as fh:
            print(hashlib.sha256(fh.read()).hexdigest(), os.path.relpath(path, REPO))
    return 0


if __name__ == "__main__":
    sys.exit(main())
