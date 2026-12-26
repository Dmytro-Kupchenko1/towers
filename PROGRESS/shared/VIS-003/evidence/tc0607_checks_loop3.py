#!/usr/bin/env python3
"""VIS-003 QA loop-3 FINAL TC-06/TC-07 pixel checks (REV 4 plan).
Frame 150, seed 1234, viewport 1152x648. Fog-on = TC-06.day.png, fog-off = TC-06b.day-nofog.png."""
from PIL import Image

E = "/Users/admin/Development/software/AI/towers/towers/PROGRESS/shared/VIS-003/evidence"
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
say(f"TC-06a bg(5,5)={bg} R>G>B={bg[0]>bg[1]>bg[2]} R-B={bg[0]-bg[2]} (loop-2-final: (184,144,94) R-B=90; impl expects ~82; need R>G>B, R-B>=12; slab margin 96 must not leak into corner)")
hw = patch(day, 592, 339, 2)
say(f"TC-06b heartwood 5x5={tuple(round(v,1) for v in hw)} |diff vs bg|={maxdiff(hw, bg):.1f} (loop-2-final: 53; need >=10)")
far_strip = [px(day, x, y) for x in range(257, 336) for y in range(90, 99)]
near_strip = [px(day, x, y) for x in range(160, 318) for y in range(441, 450)]
fm = tuple(sum(p[c] for p in far_strip) / len(far_strip) for c in range(3))
nm = tuple(sum(p[c] for p in near_strip) / len(near_strip) for c in range(3))
say(f"TC-06c far strip mean={tuple(round(v,1) for v in fm)} lum={lum(fm):.1f}; near strip mean={tuple(round(v,1) for v in nm)} lum={lum(nm):.1f}")
say(f"TC-06c far-near lum delta={lum(fm)-lum(nm):.1f} (loop-2-final: 3.6; impl expects ~3.6 preserved by construction; need >=2); far R>G>B={fm[0]>fm[1]>fm[2]}")
ln_lane, ln_soil = px(day, 620, 238), px(day, 581, 234)
le_lane, le_soil = px(day, 826, 365), px(day, 780, 386)
say(f"TC-06d lane_north(620,238)={ln_lane} vs soil(581,234)={ln_soil} maxdiff={maxdiff(ln_lane, ln_soil)} (loop-2-final: 45; impl expects preserved ~45; need >=8)")
say(f"TC-06d lane_east(826,365)={le_lane} vs soil(780,386)={le_soil} maxdiff={maxdiff(le_lane, le_soil)} (loop-2-final: 19; impl expects preserved ~19; need >=8)")
soil_lum = lum(px(day, 581, 234))
say(f"TC-06e soil(581,234) lum={soil_lum:.1f} (loop-2-final: 96.2 fog-on / 88.2 fog-off; need [40,200])")

# ---- TC-06b control (fog OFF) ----
bgf = px(nofog, 5, 5)
say(f"TC-06b ctl bg(5,5)={bgf} R-B={bgf[0]-bgf[2]} (loop-2-final: 51; need >=12)")
le_lane_f, le_soil_f = px(nofog, 826, 365), px(nofog, 780, 386)
say(f"TC-06b ctl lane_east fog-off diff={maxdiff(le_lane_f, le_soil_f)} lane={le_lane_f} soil={le_soil_f} (loop-2-final: 23; need >=8)")
soil_lum_f = lum(px(nofog, 581, 234))
say(f"TC-06b ctl soil lum={soil_lum_f:.1f} (loop-2-final: 88.2)")

# ---- TC-07 (same day frame) ----
crop = day.crop((647 - 48, 138 - 48, 647 + 48, 138 + 48))
crop.save(f"{E}/TC-07.vent.png")
vn = patch(day, 647, 138, 2)
ve = patch(day, 1022, 387, 2)
say(f"TC-07a vent_north 5x5={tuple(round(v,1) for v in vn)} R-G={vn[0]-vn[1]:.1f}; vent_east 5x5={tuple(round(v,1) for v in ve)} R-G={ve[0]-ve[1]:.1f} (loop-2-final: 24.2/22.7; impl expects ~+23.5; need R>G+8)")
soil_ref = px(day, 608, 134)
rb_ref = soil_ref[0] - soil_ref[2]
cnt = 0
for dx in range(-12, 13):
    for dy in range(-12, 13):
        p = px(day, 647 + dx, 138 + dy)
        if p[0] - p[2] >= rb_ref + 6:
            cnt += 1
say(f"TC-07b bloom ring px count={cnt} (soil baseline (608,134)={soil_ref} R-B={rb_ref}; loop-2-final: 181 px; need >=3)")
side = px(day, 544, 530)
top = px(day, 551, 490)
say(f"TC-07c side(544,530)={side} vs top(551,490)={top} maxdiff={maxdiff(side, top)} (loop-2-final: 45; need >=6)")

# (d) five seam probes: 3x3 seam patch vs adjacent tile-centre mean lum, delta <= -2
# row seams (loop-2 method): centres (551,490)/(544,515) for (547,502); (624,498)/(617,522) for (620,510)
seam1 = patch(day, 547, 502, 1)
centre = (lum(patch(day, 551, 490, 0)) + lum(patch(day, 544, 515, 0))) / 2
say(f"TC-07d row seam(547,502) 3x3 lum={lum(seam1):.1f} vs tile-centre mean {centre:.1f} -> delta={lum(seam1)-centre:.1f} (loop-2-final: -2.6 PASS; need <= -2)")
seam2 = patch(day, 620, 510, 1)
centre2 = (lum(patch(day, 624, 498, 0)) + lum(patch(day, 617, 522, 0))) / 2
say(f"TC-07d row seam2(620,510) 3x3 lum={lum(seam2):.1f} vs tile-centre mean {centre2:.1f} -> delta={lum(seam2)-centre2:.1f} (loop-2-final: -2.9 PASS; need <= -2)")
# column seams row 14: seams at x'=2.5/4.5/8.5 -> (180,447)/(258,456)/(415,474); centres +/-20 px in x
for (sx, sy, la, lb) in [(180, 447, (160, 445), (199, 450)),
                          (258, 456, (238, 454), (278, 458)),
                          (415, 474, (395, 472), (434, 476))]:
    sp = patch(day, sx, sy, 1)
    centre3 = (lum(patch(day, la[0], la[1], 0)) + lum(patch(day, lb[0], lb[1], 0))) / 2
    say(f"TC-07d column seam({sx},{sy}) 3x3 lum={lum(sp):.1f} vs tile-centre mean {centre3:.1f} -> delta={lum(sp)-centre3:.1f} (loop-2-final FAIL: +35.1/+35.6/+31.7; impl expects -25..-55; need <= -2)")

# (d2) vent_east base contact ring
ring_e = patch(day, 1039, 387, 1)
ring_w = patch(day, 1003, 387, 1)
soil_base = patch(day, 780, 386, 2)
say(f"TC-07d2 ring E(1039,387) 3x3 lum={lum(ring_e):.1f} vs soil(780,386) 5x5 lum={lum(soil_base):.1f} -> delta={lum(ring_e)-lum(soil_base):.1f} (loop-2-final FAIL: 135.5 vs 95.7 = +39.8; impl expects 40-55 vs ~95.7; need <= soil-2)")
say(f"TC-07d2 west ring(1003,387) lum={lum(ring_w):.1f} (reference; loop-2-final not recorded separately)")
ring_e_f = patch(nofog, 1039, 387, 1)
soil_base_f = patch(nofog, 780, 386, 2)
say(f"TC-07d2 ctl fog-off ring E lum={lum(ring_e_f):.1f} vs soil lum={lum(soil_base_f):.1f} -> delta={lum(ring_e_f)-lum(soil_base_f):.1f} (loop-2-final FAIL: 88.7 vs 88.2 = +0.6; impl expects 28-35 vs ~86.2; need <= -2)")

# (e) marker hue separation
hw_f = patch(day, 592, 339, 2)
rt_f = patch(day, 560, 309, 2)
soil_h = patch(day, 581, 234, 2)
say(f"TC-07e heartwood fog-on G-R={hw_f[1]-hw_f[0]:.1f} (loop-2-final: +25 PASS; impl expects ~+29; need >+6)")
hw_nf = patch(nofog, 592, 339, 2)
rt_nf = patch(nofog, 560, 309, 2)
soil_nf = patch(nofog, 581, 234, 2)
say(f"TC-07e heartwood fog-off G-R={hw_nf[1]-hw_nf[0]:.1f} (loop-2-final: +33; need positive)")
say(f"TC-07e root fog-on G-R={rt_f[1]-rt_f[0]:.1f} (loop-2-final: +11 PASS; impl expects ~+15; need >+3)")
say(f"TC-07e root fog-off G-R={rt_nf[1]-rt_nf[0]:.1f} (loop-2-final: +21; need positive)")
soil_soil = patch(day, 521, 305, 2)
say(f"TC-07e root lum={lum(rt_f):.1f} vs adjacent soil(521,305)={tuple(round(v,1) for v in soil_soil)} lum={lum(soil_soil):.1f} delta={lum(rt_f)-lum(soil_soil):.1f} (loop-2-final: +30.9 PASS; need >=5)")
say(f"TC-07e soil(581,234) 5x5={tuple(round(v,1) for v in soil_h)} R-G={soil_h[0]-soil_h[1]:.1f} (loop-2-final FAIL: 16.0; impl projects ~4.4 TIGHTEST MARGIN ~3.5 pts; need <8 — RECORD EXACT)")
say(f"TC-07e soil fog-off 5x5={tuple(round(v,1) for v in soil_nf)} R-G={soil_nf[0]-soil_nf[1]:.1f} (loop-2-final: 7.1 PASS; impl expects ~-0.4 G-dominant floor)")

open(f"{E}/TC-06-07.pil.txt", "w").write("\n".join(out) + "\n")