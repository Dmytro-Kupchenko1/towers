#!/usr/bin/env python3
"""VIS-003 QA loop-3 TC-06/TC-07 pixel checks (REV 3 plan)."""
from PIL import Image

E = "PROGRESS/shared/VIS-003/evidence"
day = Image.open(f"{E}/TC-06.day.png").convert("RGB")
nofog = Image.open(f"{E}/TC-06b.day-nofog.png").convert("RGB")
assert day.size == (1152, 648), day.size

def px(img, x, y): return img.getpixel((x, y))
def patch(img, x, y, r):
    xs = range(max(0, x - r), min(img.width, x + r + 1))
    ys = range(max(0, y - r), min(img.height, y + r + 1))
    ps = [px(img, i, j) for i in xs for j in ys]
    n = len(ps)
    return tuple(sum(p[c] for p in ps) / n for c in range(3))
def lum(c): return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]
def maxdiff(a, b): return max(abs(a[i] - b[i]) for i in range(3))

out = []
def say(s): out.append(s); print(s)

say(f"day size={day.size} nofog size={nofog.size}")

# ---- TC-06 (fog ON, day frame) ----
bg = px(day, 5, 5)
say(f"TC-06a bg(5,5)={bg} R>G>B={bg[0]>bg[1]>bg[2]} R-B={bg[0]-bg[2]} (loop-2: (214,180,137) R-B=77; need R>B, R-B>=12)")
hw = patch(day, 592, 339, 2)
say(f"TC-06b heartwood 5x5={tuple(round(v,1) for v in hw)} |diff vs bg|={maxdiff(hw, bg):.1f} (loop-2: 72; need >=10)")
far = patch(day, 296, 94, 0)  # x in [257,335], y in [90,98] -> use strip mean
far_strip = [px(day, x, y) for x in range(257, 336) for y in range(90, 99)]
near_strip = [px(day, x, y) for x in range(160, 318) for y in range(441, 450)]
fm = tuple(sum(p[c] for p in far_strip) / len(far_strip) for c in range(3))
nm = tuple(sum(p[c] for p in near_strip) / len(near_strip) for c in range(3))
say(f"TC-06c far strip mean={tuple(round(v,1) for v in fm)} lum={lum(fm):.1f}; near strip mean={tuple(round(v,1) for v in nm)} lum={lum(nm):.1f}")
say(f"TC-06c far-near lum delta={lum(fm)-lum(nm):.1f} (loop-2: 7.8 at energy 2.0; need >=2); far R>G>B={fm[0]>fm[1]>fm[2]}")
ln_lane, ln_soil = px(day, 620, 238), px(day, 581, 234)
le_lane, le_soil = px(day, 826, 365), px(day, 780, 386)
say(f"TC-06d lane_north(620,238)={ln_lane} vs soil(581,234)={ln_soil} maxdiff={maxdiff(ln_lane, ln_soil)} (loop-2: 19.6 PASS)")
say(f"TC-06d lane_east(826,365)={le_lane} vs soil(780,386)={le_soil} maxdiff={maxdiff(le_lane, le_soil)} (loop-2 FAIL: 5.0; impl expects 9-12; need >=8)")
soil_lum = lum(patch(day, 581, 234, 0))
say(f"TC-06e soil(581,234) lum={soil_lum:.1f} (loop-2: 101.7 fog-on / 61.4 fog-off; need [40,200])")

# ---- TC-06b control (fog OFF) ----
bgf = px(nofog, 5, 5)
say(f"TC-06b ctl bg(5,5)={bgf} R-B={bgf[0]-bgf[2]} (loop-2: 51; need >=12)")
le_lane_f, le_soil_f = px(nofog, 826, 365), px(nofog, 780, 386)
say(f"TC-06b ctl lane_east fog-off diff={maxdiff(le_lane_f, le_soil_f)} lane={le_lane_f} soil={le_soil_f} (loop-2: exactly 8.0; impl expects 12-13; need >=8)")
soil_lum_f = lum(px(nofog, 581, 234))
say(f"TC-06b ctl soil lum={soil_lum_f:.1f} (loop-2: 61.4)")

# ---- TC-07 (same day frame) ----
vn = patch(day, 647, 138, 2)
ve = patch(day, 1022, 387, 2)
say(f"TC-07a vent_north 5x5={tuple(round(v,1) for v in vn)} R-G={vn[0]-vn[1]:.1f}; vent_east 5x5={tuple(round(v,1) for v in ve)} R-G={ve[0]-ve[1]:.1f} (loop-2: 41.4/68.4; impl expects ~+20; need R>G+8)")
soil_ref = px(day, 608, 134)
rb_ref = soil_ref[0] - soil_ref[2]
cnt = 0
for dx in range(-12, 13):
    for dy in range(-12, 13):
        p = px(day, 647 + dx, 138 + dy)
        if p[0] - p[2] >= rb_ref + 6:
            cnt += 1
say(f"TC-07b bloom ring px count={cnt} (soil baseline (608,134)={soil_ref} R-B={rb_ref}; loop-2: 181 px; need >=3)")
side = px(day, 544, 530)
top = px(day, 551, 490)
say(f"TC-07c side(544,530)={side} vs top(551,490)={top} maxdiff={maxdiff(side, top)} (loop-2: 35; need >=6)")
seam1 = patch(day, 547, 502, 1)
c1 = lum(patch(day, 551, 490, 0)); c2 = lum(patch(day, 544, 515, 0))
centre = (c1 + c2) / 2
say(f"TC-07d seam(547,502) 3x3 lum={lum(seam1):.1f} vs tile-centre mean {centre:.1f} -> delta={lum(seam1)-centre:.1f} (loop-2 FAIL: 1.8; need <= -2)")
seam2 = patch(day, 620, 510, 1)
c3 = lum(patch(day, 624, 498, 0)); c4 = lum(patch(day, 617, 522, 0))
centre2 = (c3 + c4) / 2
say(f"TC-07d seam2(620,510) 3x3 lum={lum(seam2):.1f} vs tile-centre mean {centre2:.1f} -> delta={lum(seam2)-centre2:.1f} (loop-2 FAIL: 1.8)")
# column seam: between tiles (11,7)/(12,7) ~ x at seam; column pitch (1,0)->(+39.05,+4.43); seam x ~ 178.6+39.05*11.5-6.88*7 = ?
import math
sx = 178.6 + 39.05 * 11.5 - 6.88 * 7
sy = 84.9 + 4.43 * 11.5 + 25.10 * 7
col_seam = patch(day, int(round(sx)), int(round(sy)), 1)
cc1 = lum(patch(day, int(round(sx - 20)), int(round(sy)), 0))
cc2 = lum(patch(day, int(round(sx + 20)), int(round(sy)), 0))
centre3 = (cc1 + cc2) / 2
say(f"TC-07d column seam({int(round(sx))},{int(round(sy))}) lum={lum(col_seam):.1f} vs sides mean {centre3:.1f} -> delta={lum(col_seam)-centre3:.1f} (loop-2: 0.0)")
ring_e = patch(day, 1039, 387, 1)
ring_w = patch(day, 1003, 387, 1)
soil_base = patch(day, 780, 386, 2)
say(f"TC-07d2 vent_east ring E(1039,387) 3x3 lum={lum(ring_e):.1f} vs soil(780,386) 5x5 lum={lum(soil_base):.1f} -> delta={lum(ring_e)-lum(soil_base):.1f} (loop-2 FAIL: +62.3; impl expects 88-96 vs 98.7; need <= soil-2)")
say(f"TC-07d2 west ring(1003,387) lum={lum(ring_w):.1f} (reference only)")
# fog-off control for d2
ring_e_f = patch(nofog, 1039, 387, 1)
soil_base_f = patch(nofog, 780, 386, 2)
say(f"TC-07d2 ctl fog-off ring E lum={lum(ring_e_f):.1f} vs soil lum={lum(soil_base_f):.1f} -> delta={lum(ring_e_f)-lum(soil_base_f):.1f} (loop-2: -0.3; impl expects 66-72 vs 74.8; need <= -2)")
hw_f = patch(day, 592, 339, 2)
rt_f = patch(day, 560, 309, 2)
soil_h = patch(day, 581, 234, 2)
say(f"TC-07e heartwood fog-on G-R={hw_f[1]-hw_f[0]:.1f} (loop-2 FAIL: -2; impl expects +8-9; need >+6); fog-off:")
hw_nf = patch(nofog, 592, 339, 2)
rt_nf = patch(nofog, 560, 309, 2)
soil_nf = patch(nofog, 581, 234, 2)
say(f"TC-07e heartwood fog-off G-R={hw_nf[1]-hw_nf[0]:.1f} (loop-2: +10; impl expects +13-14)")
say(f"TC-07e root fog-on G-R={rt_f[1]-rt_f[0]:.1f} (loop-2 FAIL: -21; impl expects +7-9; need >+3)")
say(f"TC-07e root fog-off G-R={rt_nf[1]-rt_nf[0]:.1f} (loop-2 FAIL: -11; impl expects +12-16)")
soil_soil = patch(day, 521, 305, 2)
say(f"TC-07e root lum={lum(rt_f):.1f} vs adjacent soil(521,305)={tuple(round(v,1) for v in soil_soil)} lum={lum(soil_soil):.1f} delta={lum(rt_f)-lum(soil_soil):.1f} (loop-2: 21.3 PASS; need >=5)")
say(f"TC-07e soil(581,234) 5x5={tuple(round(v,1) for v in soil_h)} R-G={soil_h[0]-soil_h[1]:.1f} (loop-2 FAIL: 43.0; impl expects 4-6; need <8)")

open(f"{E}/TC-06-07.pil.txt", "w").write("\n".join(out) + "\n")