"""Draws the wiring and pipes of a layout: python services-picture.py LAYOUT.json OUT.png [level index] [electric|plumbing|both]
Left: plan. Right: seen from the south-west above, walls as thin outlines."""
import json, math, sys
import matplotlib; matplotlib.use("Agg")
import matplotlib.pyplot as plt
d = json.load(open(sys.argv[1])); lv = int(sys.argv[3]) if len(sys.argv) > 3 else -1; what = sys.argv[4] if len(sys.argv) > 4 else "both"
levels = sorted(d["levels"], key=lambda l: l["elevation"]); Z = {l["id"]: l["elevation"] for l in levels}; H = {l["id"]: l["height"] for l in levels}
show = {levels[lv]["id"]} if lv >= 0 else set(Z)
PIPE = {"cold": "#1f6fd6", "hot": "#d6302a", "drain": "#4d5a45", "vent": "#9aa7ad"}
HUES = ["#1f6fd6", "#d1491b", "#168a4d", "#9a3cc4", "#b97409", "#0f8498", "#c0287a", "#4f861f"]; wire = lambda c: HUES[(c * 5 + c // 10) % len(HUES)]
fig = plt.figure(figsize=(22, 10)); a = fig.add_subplot(1, 2, 1); b = fig.add_subplot(1, 2, 2)
def iso(x, y, z, t=math.radians(28)): return (x * math.cos(t) - y * math.sin(t), (x * math.sin(t) + y * math.cos(t)) * .5 + z * .87)
def line3(p, q, **k): (x0, y0), (x1, y1) = iso(*p), iso(*q); b.plot([x0, x1], [y0, y1], **k)
for w in d["walls"]:
    if w["level"] not in show: continue
    a.plot([w["x0"], w["x1"]], [w["y0"], w["y1"]], color="#e3ddd2", lw=w["thickness"] / 22, solid_capstyle="butt", zorder=1)
    z = Z[w["level"]]; A, B = (w["x0"], w["y0"]), (w["x1"], w["y1"])
    for h in (z, z + w["height"]): line3((*A, h), (*B, h), color="#cfc8ba", lw=.8)
    for p in (A, B): line3((*p, z), (*p, z + w["height"]), color="#cfc8ba", lw=.8)
    L = math.dist(A, B)
    for o in d["openings"]:
        if o["wall"] != w["id"]: continue
        P = [tuple(A[i] + (B[i] - A[i]) * s / L for i in (0, 1)) for s in (o["offset"], o["offset"] + o["width"])]
        a.plot([P[0][0], P[1][0]], [P[0][1], P[1][1]], color="#8fc4e8" if o["type"] == "window" else "#ffffff", lw=5, solid_capstyle="butt", zorder=2)
        lo, hi = z + o["sill"], z + o["sill"] + o["height"]
        for p, q in (((*P[0], lo), (*P[0], hi)), ((*P[1], lo), (*P[1], hi)), ((*P[0], lo), (*P[1], lo)), ((*P[0], hi), (*P[1], hi))): line3(p, q, color="#9ccbe8", lw=.9)
for f in d["furniture"]:
    if f["level"] not in show: continue
    c, s = math.cos(math.radians(f["facing"])), math.sin(math.radians(f["facing"])); hd, hw = f["depth"] / 2, f["width"] / 2
    q = [(f["x"] + i * hd * c - j * hw * s, f["y"] + i * hd * s + j * hw * c) for i, j in ((1, 1), (1, -1), (-1, -1), (-1, 1), (1, 1))]
    a.plot(*zip(*q), color="#b9b0a0", lw=1, zorder=2); a.text(f["x"], f["y"], f["type"], fontsize=6, ha="center", color="#8a8172")
    if f["type"] in ("sink", "toilet", "shower", "bath", "washer", "dishwasher", "waterheater", "stove"):
        for h in (0, f["height"]):
            for p, r in zip(q, q[1:]): line3((*p, Z[f["level"]] + h), (*r, Z[f["level"]] + h), color="#b9b0a0", lw=.7)
for kind in ("electrical", "plumbing"):
    if what != "both" and not kind.startswith(what[:5]): continue
    for e in d[kind]:
        if e["level"] not in show: continue
        z = Z[e["level"]]; p, q = (e["x0"], e["y0"], z + e["z0"]), (e["x1"], e["y1"], z + e["z1"])
        if kind == "plumbing" or e["type"] == "cable":
            col, w = (PIPE[e["type"]], e["diameter"] / 26) if kind == "plumbing" else (wire(e["circuit"]), 1)
            off = {"cold": 25, "hot": -25}.get(e["type"], 0)
            a.plot([p[0] + off, q[0] + off], [p[1] + off, q[1] + off], color=col, lw=w, zorder=3); line3(p, q, color=col, lw=w)
            if p[:2] == q[:2]: a.plot(p[0] + off, p[1] + off, ".", color=col, ms=3 + w, zorder=3)
        else:
            m, col = {"outlet": ("s", "#222222"), "switch": ("^", "#0b8a5a"), "light": ("o", "#c9b400"), "panel": ("D", "#b0208a")}[e["type"]]
            if e["type"] == "switch" and e["z1"] - e["z0"] == 40: a.text(p[0], p[1], " 3", fontsize=8, color=col, zorder=6) # one of two switches of a light
            a.plot(p[0], p[1], m, color=col, ms=6, zorder=5); x, y = iso(*p); b.plot(x, y, m, color=col, ms=4, zorder=5)
for ax in (a, b): ax.set_aspect("equal"); ax.axis("off")
plt.tight_layout(); plt.savefig(sys.argv[2], dpi=75)
