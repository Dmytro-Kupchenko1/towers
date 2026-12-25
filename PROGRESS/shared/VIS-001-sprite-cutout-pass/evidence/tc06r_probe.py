#!/usr/bin/env python3
"""TC-06R PIL probes — QA re-run (QA-FAIL loop 1 verification).

Same ViewMath port (pitch 50/yaw 10, M3a-007 pin) as tc06_probe.py, but the
capture is the GUI viewport texture via get_texture().get_image() — natively
1152x648, no titlebar crop. Reads TC-06R.log for the tick (march offset)."""
import math, re
from PIL import Image

RAW = "/tmp/godot_qa_raw_rerun.png"
EVID = "/Users/admin/Development/software/AI/towers/towers/PROGRESS/shared/VIS-001-sprite-cutout-pass/evidence"
OUT = f"{EVID}/TC-06R.png"
LOG = f"{EVID}/TC-06R.pil.log"

raw = Image.open(RAW).convert("RGB")
raw.save(OUT)
W, H = raw.size
lines = [f"TC-06R PIL probes — {OUT} ({W}x{H}); capture: GUI viewport get_texture().get_image() (no titlebar)",
         f"engine viewport 1152x648 device px (576x324 pt) — pinned M3a-007 geometry"]

tick = 0
for ln in open(f"{EVID}/TC-06R.log"):
    m = re.search(r"Bloomfall sim tick — tick=(\d+)", ln)
    if m: tick = max(tick, int(m.group(1)))
march = tick / 60.0 * 0.5
cap = None
for ln in open(f"{EVID}/TC-06R.log"):
    m = re.search(r"TC-06R — captured viewport (\d+)x(\d+) at elapsed=([\d.]+)", ln)
    if m: cap = m.groups()
lines.append(f"log ticks: last={tick} -> marched {march:.2f} tiles (0.5 tiles/s); capture line: {cap} (est_tick = elapsed*60 = {float(cap[2])*60:.0f})")

TILE = 64.0
PITCH, YAW = 50.0, 10.0
elev = math.radians(90.0 - PITCH)
sy_, cy_ = math.sin(math.radians(YAW)), math.cos(math.radians(YAW))
se, ce = math.sin(elev), math.cos(elev)
R = (cy_, 0.0, -sy_)
U = (-sy_ * se, ce, -cy_ * se)
GW, GH = 24 * TILE, 16 * TILE
aspect = W / H
width_extent = GW * abs(cy_) + GH * abs(sy_)
height_extent = (GW * abs(sy_) + GH * abs(cy_)) * se
size = max(width_extent * 1.1 / aspect, height_extent * 1.1)
cam = (GW * 0.5 + 2000 * sy_ * ce, 2000 * se, GH * 0.5 + 2000 * cy_ * ce)
halfW = size * aspect * 0.5
halfH = size * 0.5
lines.append(f"ViewMath port: Size={size:.3f} (M3a-007 pin 1045.985), cam=({cam[0]:.3f},{cam[1]:.3f},{cam[2]:.3f})")

def tile_center_world(tx, ty):
    return ((tx + 0.5) * TILE, 0.0, (ty + 0.5) * TILE)

def w2s(wx, wy, wz):
    vx, vy, vz = wx - cam[0], wy - cam[1], wz - cam[2]
    sx = W * 0.5 + (vx * R[0] + vy * R[1] + vz * R[2]) / halfW * W * 0.5
    syy = H * 0.5 - (vx * U[0] + vy * U[1] + vz * U[2]) / halfH * H * 0.5
    return sx, syy

def sprite_center(tx, ty):
    wx, wy, wz = tile_center_world(tx, ty)
    return w2s(wx, wy + 48.0, wz)

px = raw.load()
lines.append(f"(b) PNG dimensions: {W}x{H} (criterion: exactly 1152x648) -> {'PASS' if (W,H)==(1152,648) else 'FAIL'}")

# ground palette: sampled tile refs + verified hardcoded albedos + top bg pixel
GROUND = []
for name, (tx, ty) in {"base-top(13,2)": (13, 2), "laneN(12,2)": (12, 2), "heartwood(12,8)": (12, 8)}.items():
    wx, wy, wz = tile_center_world(tx, ty)
    sx, syy = w2s(wx, wy, wz)
    c = px[int(round(sx)), int(round(syy))]
    GROUND.append(c)
    lines.append(f"ground ref {name} proj=({sx:.0f},{syy:.0f}) pixel={c}")
GROUND.append((118, 94, 66))   # laneE albedo (verified in grid dumps)
GROUND.append((161, 190, 93))  # greenish ground patch near heartwood
GROUND.append((171, 201, 111)) # heartwood edge variant
bg = px[576, 20]
GROUND.append(bg)
lines.append(f"ground ref top-bg pixel(576,20) = {bg}")
TOL = 12

def is_ground(c):
    return any(all(abs(c[i] - g[i]) <= TOL for i in range(3)) for g in GROUND)

def lum(c):
    return 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2]

# 7 enemies + bulb: positions from hook seeding + march
ents = []
names = ["cinderling", "husk", "ash_moth", "burrower", "corruptor", "spore_thief", "soloist"]
for i in range(7):
    p0 = (i % 4) * 0.5
    t = p0 + march
    if i % 2 == 0:
        ents.append((f"e{i} {names[i]}@ventN", (12.0, t)))
    else:
        ents.append((f"e{i} {names[i]}@ventE", (23.0 - t, 8.0)))
ents.append(("bulb(11,8)", (11.0, 8.0)))

results = {}
def probe_window(name, cx, cy, half):
    x0, y0 = int(max(0, cx - half)), int(max(0, cy - half))
    x1, y1 = int(min(W, cx + half)), int(min(H, cy + half))
    mask_rows = {}
    mask_px = 0
    minx, maxx, miny, maxy = 10**9, -1, 10**9, -1
    dark_s = 0
    for y in range(y0, y1):
        cnt = 0
        for x in range(x0, x1):
            c = px[x, y]
            if not is_ground(c):
                cnt += 1
                mask_px += 1
                minx, maxx = min(minx, x), max(maxx, x)
                miny, maxy = min(miny, y), max(maxy, y)
                if lum(c) <= 40:
                    dark_s += 1
        if cnt:
            mask_rows[y] = cnt
    counts = list(mask_rows.values())
    distinct = len(set(counts))
    top = mask_rows[min(mask_rows)] if mask_rows else 0
    mx = max(counts) if counts else 0
    bbox_area = (maxx - minx + 1) * (maxy - miny + 1) if mask_px else 0
    fill = mask_px / bbox_area if bbox_area else 0.0
    lines.append(f"{name} window=({x0},{y0})-({x1},{y1}) center=({cx:.0f},{cy:.0f}) half={half}")
    lines.append(f"  (c) mask px = {mask_px} (need >= 200) -> {'PASS' if mask_px >= 200 else 'FAIL'}")
    lines.append(f"  (d) distinct per-row counts = {distinct} (need >= 2); topmost mask row = {top}, max row = {mx} (need top < max) -> {'PASS' if distinct >= 2 and top < mx else 'FAIL'}")
    lines.append(f"  (e) bbox=({minx},{miny})-({maxx},{maxy}) area={bbox_area} fill={fill:.3f} (need <= 0.75) -> {'PASS' if fill <= 0.75 else 'FAIL'}")
    lines.append(f"  (f) outline ring strict L<=40 px = {dark_s} (need >= 10) -> {'PASS' if dark_s >= 10 else 'FAIL'}")
    results[name] = (mask_px, distinct, top, mx, fill, dark_s)

# per-entity tight windows (100x100 around projected sprite center)
for name, (tx, ty) in ents:
    cx, cy = sprite_center(tx, ty)
    probe_window(name, cx, cy, 50)

# cluster windows for silhouette/fill signature
nx0, ny0 = sprite_center(12, march - 0.5)
nx1, ny1 = sprite_center(12, march + 2.0)
probe_window("cluster ventN(12,0)", (nx0 + nx1) / 2, (ny0 + ny1) / 2, 150)
ex0, ey0 = sprite_center(23 - (march - 0.5), 8)
ex1, ey1 = sprite_center(23 - (march + 3.0), 8)
probe_window("cluster ventE(23,8)", (ex0 + ex1) / 2, (ey0 + ey1) / 2, 170)

with open(LOG, "w") as f:
    f.write("\n".join(lines) + "\n")
print("\n".join(lines))