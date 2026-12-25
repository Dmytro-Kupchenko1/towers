#!/usr/bin/env python3
"""QF forensic probes for BUG-01 — per-variant sprite visibility at logged world positions."""
import math, re
from PIL import Image

EVID = "/Users/admin/Development/software/AI/towers/towers/PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence"
VARIANTS = ["baseline", "nolane", "nobase", "nomarkers", "nodepthtest", "prio", "notint_nolane"]

# --- ViewMath port (identical to tc06_probe.py, M3a-007 pin) ---
TILE = 64.0
PITCH, YAW = 50.0, 10.0
elev = math.radians(90.0 - PITCH)
sy_, cy_ = math.sin(math.radians(YAW)), math.cos(math.radians(YAW))
se, ce = math.sin(elev), math.cos(elev)
R = (cy_, 0.0, -sy_)
U = (-sy_ * se, ce, -cy_ * se)
GW, GH = 24 * TILE, 16 * TILE
W, H = 1152, 648
aspect = W / H
width_extent = GW * abs(cy_) + GH * abs(sy_)
height_extent = (GW * abs(sy_) + GH * abs(cy_)) * se
size = max(width_extent * 1.1 / aspect, height_extent * 1.1)
cam = (GW * 0.5 + 2000 * sy_ * ce, 2000 * se, GH * 0.5 + 2000 * cy_ * ce)
halfW = size * aspect * 0.5
halfH = size * 0.5

def w2s(wx, wy, wz):
    vx, vy, vz = wx - cam[0], wy - cam[1], wz - cam[2]
    sx = W * 0.5 + (vx * R[0] + vy * R[1] + vz * R[2]) / halfW * W * 0.5
    syy = H * 0.5 - (vx * U[0] + vy * U[1] + vz * U[2]) / halfH * H * 0.5
    return sx, syy

def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]

# --- parse QF-run.log: positions logged right after each capture ---
positions = {v: [] for v in VARIANTS}
cur = None
for ln in open(f"{EVID}/QF-run.log"):
    m = re.search(r"QF — captured (\w+) elapsed", ln)
    if m:
        cur = m.group(1)
        continue
    m = re.search(r"QF — pos (\w+) node=(\S+) pos=\(([^)]+)\) tex=(\S+)", ln)
    if m and cur:
        v, node, nums, tex = m.groups()
        toks = nums.split(",")
        assert len(toks) == 6, f"bad pos {nums}"
        x = float(toks[0] + "." + toks[1]); y = float(toks[2] + "." + toks[3]); z = float(toks[4] + "." + toks[5])
        positions[v].append((node, x, y, z, tex))

out = []
for v in VARIANTS:
    img = Image.open(f"{EVID}/QF-{VARIANTS.index(v)}-{v}.png").convert("RGB")
    px = img.load()
    # ground palette (same as QA TC-06)
    GROUND = []
    for (tx, ty) in [(13, 2), (12, 2), (12, 8)]:
        sx, syy = w2s((tx + 0.5) * TILE, 0.0, (ty + 0.5) * TILE)
        GROUND.append(px[int(round(sx)), int(round(syy))])
    GROUND += [(118, 94, 66), (161, 190, 93), (171, 201, 111), px[576, 20]]
    TOL = 12
    def is_ground(c):
        return any(all(abs(c[i] - g[i]) <= TOL for i in range(3)) for g in GROUND)

    out.append(f"=== variant {v} ===")
    for node, x, y, z, tex in positions[v]:
        if tex == "-":
            continue
        name = tex.rsplit("/", 1)[-1].replace(".png", "")
        sx, syy = w2s(x, y + 48.0, z)  # sprite center: global pos + SpriteQuadOffset y=48
        half = 50
        x0, y0 = int(max(0, sx - half)), int(max(0, syy - half))
        x1, y1 = int(min(W, sx + half)), int(min(H, syy + half))
        mask = 0
        dark = 0
        for yy in range(y0, y1):
            for xx in range(x0, x1):
                c = px[xx, yy]
                if not is_ground(c):
                    mask += 1
                    if lum(c) <= 40:
                        dark += 1
        out.append(f"  {name:12s} world=({x:.1f},{z:.1f}) screen=({sx:.0f},{syy:.0f}) mask={mask:4d} darkL<=40={dark:3d}")

text = "\n".join(out)
with open(f"{EVID}/QF-probe.log", "w") as f:
    f.write(text + "\n")
print(text)