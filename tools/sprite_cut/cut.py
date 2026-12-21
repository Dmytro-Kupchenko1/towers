#!/usr/bin/env python3
"""M1-004 Cycle 7 (AC 4): cut the wave-1 sprites from the two concept sheets.

python3 + Pillow only (no ImageMagick on this machine). Explicit committed
region table below — sprites → (sheet, x, y, w, h) in sheet pixels of the
2688×1512 concept art. Crop → trim flat background → normalize to a 96×96
transparent cell (story-plan D4) → save PNG under
src/Bloomfall.Game/res/sprites/.

Deterministic: same inputs → byte-identical PNGs (verified by running twice
and comparing sha256sums).

Sheet layout (eyeballed against the sheets, Risk 2 — generous boxes + trim):
- Organism_Frames.jpeg: 5 frame columns (bulb, stalk, maw, bloom, spire) ×
  4 growth-stage rows (top row = stage 0 Sprout). Wave 1 plants Bulb only,
  but Stalk/Maw are cut anyway (ARCHITECTURE §8 budgets them).
- The_Ashen_Basic_Roster.jpeg: top row = portrait tokens, bottom row = full
  bodies. Cinderling = first full body (ember-sprouted quadruped), husk =
  second (ash golem). Husk is sprite-only until M3b (story-plan Risk 6).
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
}

# sprite output path (relative to res/sprites) -> (sheet, x, y, w, h) sheet px.
REGIONS = {
    "frames/bulb_s0": ("frames", 220, 120, 380, 300),
    "frames/stalk_s0": ("frames", 720, 80, 300, 300),
    "frames/maw_s0": ("frames", 1160, 120, 340, 320),
    "enemies/cinderling": ("roster", 112, 980, 376, 400),
    "enemies/husk": ("roster", 552, 860, 360, 520),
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
