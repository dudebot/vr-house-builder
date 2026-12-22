#!/usr/bin/env python3
"""Clearance check and plan drawing of a layout.   plan.py LAYOUT.json [PLAN.png] [--quiet]
Exit code 1 when a room, a door or a piece of furniture cannot be used. Needs numpy, scipy and (to draw) Pillow.
Walkways: 900 mm from the entry (upstairs: the stair) to every door and into every room, 600 mm to the last piece."""
import json, math, sys
import numpy as np
from scipy import ndimage as nd

C = 25          # mm per cell
M = 600         # margin round the house
FRONT = dict(stove=1000, fridge=900, sink=750, toilet=530, shower=610, wardrobe=800, cabinet=800, washer=900, dryer=900, dishwasher=800,
             waterheater=760, bookshelf=700, armchair=450, sofa=400, tv=600, bath=610)
FLAT = {'rug'}  # one walks on it
WET = ('sink', 'toilet', 'shower', 'bath', 'washer', 'waterheater', 'dishwasher')
NAME = dict(waterheater='water heater', coffeetable='coffee table', nightstand='night stand')

def rad(a): return math.cos(math.radians(a)), math.sin(math.radians(a))

def rect(cx, cy, face, w, d):
    c, s = rad(face)
    return [(cx + c * f - s * l, cy + s * f + c * l) for f, l in ((-d / 2, -w / 2), (d / 2, -w / 2), (d / 2, w / 2), (-d / 2, w / 2))]

class Level:
    def __init__(s, d, lv):
        s.lv = lv
        def pick(k): return [r for r in d.get(k, []) if r['level'] == lv['id']]
        s.walls, s.opens, s.floors, s.stairs, s.items, s.elec = (pick(k) for k in ('walls', 'openings', 'floors', 'stairs', 'furniture', 'electrical'))
        xs = [v for w in s.walls for v in (w['x0'], w['x1'])]; ys = [v for w in s.walls for v in (w['y0'], w['y1'])]
        s.x0, s.y0 = min(xs) - M, min(ys) - M; s.nx, s.ny = (max(xs) + M - s.x0) // C, (max(ys) + M - s.y0) // C
        s.X, s.Y = np.meshgrid(s.x0 + (np.arange(s.nx) + .5) * C, s.y0 + (np.arange(s.ny) + .5) * C)
        s.byid = {w['id']: w for w in s.walls}
        none = np.zeros(s.X.shape, bool)
        s.inside, s.void, s.wall, s.stair, s.solid, s.own = none.copy(), none.copy(), none.copy(), none.copy(), none.copy(), np.zeros(s.X.shape, int)
        for f in s.floors:
            m = (s.X > f['x0']) & (s.X < f['x1']) & (s.Y > f['y0']) & (s.Y < f['y1'])
            if f['type'] == 'void': s.void |= m
            else: s.inside |= m
        for w in s.walls: s.wall |= s.poly(s.span(w, -w['thickness'] / 2, s.length(w) + w['thickness'] / 2, w['thickness'] / 2, -w['thickness'] / 2))
        s.shut = s.wall.copy()   # with every door shut: rooms
        s.doors = [o for o in s.opens if o['type'] != 'window']
        for o in s.doors:
            w = s.byid[o['wall']]; s.wall &= ~s.poly(s.span(w, o['offset'], o['offset'] + o['width'], w['thickness'] / 2 + 1, -w['thickness'] / 2 - 1))
        for t in s.stairs:
            c, n = rad(t['direction'])
            s.stair |= s.poly(rect(t['x'] + c * t['run'] / 2, t['y'] + n * t['run'] / 2, t['direction'], t['width'], t['run']))
        for f in s.items:
            if f['type'] in FLAT: continue
            m = s.poly(s.box(f)); s.solid |= m; s.own[m] = f['id']
        s.free = s.inside & ~s.wall & ~s.stair & ~s.void & ~s.solid
    def poly(s, p):
        m = np.ones(s.X.shape, bool); q = p[1:] + p[:1]; turn = 1 if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(p, q)) > 0 else -1
        for (ax, ay), (bx, by) in zip(p, q): m &= ((bx - ax) * (s.Y - ay) - (by - ay) * (s.X - ax)) * turn > 0
        return m
    def length(s, w): return math.hypot(w['x1'] - w['x0'], w['y1'] - w['y0'])
    def at(s, w, along, left):
        n = s.length(w); ux, uy = (w['x1'] - w['x0']) / n, (w['y1'] - w['y0']) / n
        return (w['x0'] + ux * along - uy * left, w['y0'] + uy * along + ux * left)
    def span(s, w, a, b, l, r): return [s.at(w, a, r), s.at(w, b, r), s.at(w, b, l), s.at(w, a, l)]
    def box(s, f): return rect(f['x'], f['y'], f['facing'], f['width'], f['depth'])
    def zone(s, f, l0, l1, a, b):
        """Ground beside a piece: l0..l1 across, a..b ahead of its middle."""
        c, n = rad(f['facing'])
        return s.poly([(f['x'] + c * u - n * v, f['y'] + n * u + c * v) for u, v in ((a, l0), (b, l0), (b, l1), (a, l1))])
    def leaf(s, o):
        """Hinge, closed tip and open tip of a door. Bit 0 of the hinge: at the far end; bit 1: swings to the right of the wall."""
        w = s.byid[o['wall']]; h = ['start', 'end', 'startfar', 'endfar'].index(o.get('hinge', 'start')); end, side = h & 1, -1 if h >> 1 else 1
        a, b = o['offset'], o['offset'] + o['width']; t = side * w['thickness'] / 2
        return s.at(w, b if end else a, t), s.at(w, a if end else b, t), s.at(w, b if end else a, t + side * o['width'])
    def swing(s, o):
        h, p, q = s.leaf(o); r = math.dist(h, p); X, Y = s.X - h[0], s.Y - h[1]
        return (X * X + Y * Y < r * r) & (X * (p[0] - h[0]) + Y * (p[1] - h[1]) > 0) & (X * (q[0] - h[0]) + Y * (q[1] - h[1]) > 0)
    def cell(s, p): return min(s.ny - 1, max(0, int((p[1] - s.y0) / C))), min(s.nx - 1, max(0, int((p[0] - s.x0) / C)))

def name(f): return f"{NAME.get(f['type'], f['type'])} #{f['id']}"

def top(t, more): c, n = rad(t['direction']); return t['x'] + c * (t['run'] + more), t['y'] + n * (t['run'] + more)

def check(d):
    out, L = [], []
    for k, lv in enumerate(sorted(d['levels'], key=lambda l: l['elevation'])):
        s = Level(d, lv); L.append(s)
        def say(t): out.append((k, t))
        def bad(m): return (m & ~s.free).sum()
        def need(m, text):
            if bad(m) > .03 * max(1, m.sum()): say(text)
        seen = {}
        for f in s.items:
            if f['type'] in FLAT: continue
            m = s.poly(s.box(f))
            if (m & (s.wall | s.stair | s.void | ~s.inside)).sum() > 2: say(f"{name(f)} stands in a wall, on the stair or in its hole")
            for g, q in seen.items():
                if (m & q).sum() > 2: say(f"{name(f)} overlaps #{g}")
            seen[f['id']] = m
        for i, o in enumerate(s.doors):
            w = s.byid[o['wall']]; t = w['thickness'] / 2
            if o['type'] != 'passage':
                m = s.swing(o); near = s.poly(s.span(w, 0, s.length(w), t + 30, -t - 30))
                if (m & (s.solid | s.stair | s.wall) & ~near).sum() > 4: say(f"{o['type']} #{o['id']} hits something when it opens")
                for p in s.doors[i + 1:]:
                    if p['type'] != 'passage' and (m & s.swing(p)).sum() > 4: say(f"doors #{o['id']} and #{p['id']} hit each other")
            for side in (1, -1):
                need(s.poly(s.span(w, o['offset'] + 30, o['offset'] + o['width'] - 30, side * t, side * (t + 800))) & s.inside, f"{o['type']} #{o['id']} opens onto something less than 800 mm away")
        use = {}
        for f in s.items:
            t, hw, hd = f['type'], f['width'] / 2, f['depth'] / 2
            if t in FLAT or t in ('nightstand', 'lamp', 'plant', 'chair', 'coffeetable'): continue
            if t == 'bed':
                side = [s.zone(f, a, b, -hd + 450, hd) for a, b in ((hw, hw + 600), (-hw - 600, -hw))]; ok = [bad(m) <= .03 * m.sum() for m in side]
                if sum(ok) < (2 if f['width'] >= 1350 else 1): say(f"{name(f)}: less than 600 mm beside it")
                need(s.zone(f, -hw, hw, hd, hd + 750), f"{name(f)}: less than 750 mm at the foot"); use[f['id']] = side[0 if ok[0] else 1]; continue
            if t == 'desk': m, text = s.zone(f, -hw, hw, -hd - 850, -hd), 'less than 850 mm for the chair'  # the person sits at the back
            elif t == 'table':
                m, text = s.zone(f, -hw, hw, hd, hd + 900), 'less than 900 mm along one side'; need(s.zone(f, -hw, hw, -hd - 900, -hd), f"{name(f)}: {text}")
            elif t == 'bath': m, text = min((s.zone(f, hw, hw + 610, -hd, hd), s.zone(f, -hw - 610, -hw, -hd, hd)), key=bad), 'less than 610 mm along it'
            else: m, text = s.zone(f, -hw * .95, hw * .95, hd, hd + FRONT.get(t, 600)), f"less than {FRONT.get(t, 600)} mm in front"
            if t == 'toilet': need(s.zone(f, -380, 380, -hd + 30, hd) & (s.own != f['id']), f"{name(f)}: less than 380 mm from its middle to the side")
            need(m, f"{name(f)}: {text}"); use[f['id']] = m
        for e in s.elec:
            if e['type'] == 'panel' and min(bad(m) / m.sum() for m in (s.zone(dict(x=e['x0'], y=e['y0'], facing=a), k - 380, k + 380, 60, 970) for a in (0, 90, 180, 270) for k in (-175, 0, 175))) > .1: say('panel: no 760 x 910 mm free in front')
        # Walkways: where the middle of a disc can go. A door counts as wide enough when its own width is free.
        def walk(width):
            ok = nd.distance_transform_edt(np.pad(s.free, 1))[1:-1, 1:-1] * C > width / 2 - C / 2
            for o in s.doors:
                w = s.byid[o['wall']]; mid = o['offset'] + o['width'] / 2; t = w['thickness'] / 2
                if (s.poly(s.span(w, mid - 340, mid + 340, t + 350, -t - 350)) & s.inside & ~s.free).sum() <= 6: ok |= s.poly(s.span(w, mid - 60, mid + 60, t + 520, -t - 520)) & s.inside & s.free
            return nd.label(ok)[0]
        starts = [top(t, 500) for t in L[k - 1].stairs] if k else [s.at(w, o['offset'] + o['width'] / 2, v) for o in s.doors if o['type'] == 'entry' for w in (s.byid[o['wall']],) for v in (400, -400)]
        starts = [s.cell(p) for p in starts]; starts = [c for c in starts if s.inside[c]]
        def reach(width): m = walk(width); return np.isin(m, [m[c] for c in starts if m[c]])
        wide, slim = reach(890), reach(600)
        if not wide.any(): say('no 900 mm of room where one comes in')
        s.rooms, n = nd.label(s.inside & ~s.shut); s.sizes = {}
        for r in range(1, n + 1):
            m = s.rooms == r; area = m.sum() * C * C / 1e6
            if area < .5: continue
            yy, xx = np.nonzero(m); s.sizes[r] = area; here = f"room at {s.X[0, int(xx.mean())] / 1000:.1f}, {s.Y[int(yy.mean()), 0] / 1000:.1f} m"
            if not (m & wide).any(): say(f"{here}: no way in 900 mm wide")
            by = nd.binary_dilation(m, iterations=int(200 / C))
            glass = sum(o['width'] * o['height'] / 1e6 for o in s.opens if o['type'] == 'window' and (by & s.poly(s.span(s.byid[o['wall']], o['offset'], o['offset'] + o['width'], 60, -60))).any())
            if {f['type'] for f in s.items if m[s.cell((f['x'], f['y']))]} & {'bed', 'sofa', 'desk', 'table'} and glass < .08 * area: say(f"{here}: {glass:.1f} m2 of window for {area:.1f} m2 of floor, 8 % wanted")
        flat = [('foot', top(dict(t, run=0), -450)) for t in s.stairs] + [('top', top(t, 450)) for t in (L[k - 1].stairs if k else [])]
        for end, p in flat:
            m = s.poly(rect(*p, 0, 880, 880))
            for o in s.doors:
                if o['type'] != 'passage' and (m & s.swing(o)).sum() * C * C > 1e5: say(f"{o['type']} #{o['id']} swings over the {end} of the stair")
        for t in s.stairs: need(s.poly(rect(t['x'] - rad(t['direction'])[0] * 450, t['y'] - rad(t['direction'])[1] * 450, 0, 880, 880)), 'stair: less than 900 mm at the foot')
        for t in L[k - 1].stairs if k else []: need(s.poly(rect(*top(t, 450), 0, 880, 880)), 'stair: less than 900 mm at the top')
        for f in s.items:
            if f['id'] in use and not (nd.binary_dilation(use[f['id']], iterations=2) & slim).any(): say(f"{name(f)}: no way to it 600 mm wide")
        hob = next((f for f in s.items if f['type'] == 'stove'), None)
        tri = [hob and min((f for f in s.items if f['type'] == t), key=lambda f: math.hypot(f['x'] - hob['x'], f['y'] - hob['y']), default=None) for t in ('fridge', 'sink', 'stove')]
        if all(tri):
            p = [(f['x'] + rad(f['facing'])[0] * f['depth'] / 2, f['y'] + rad(f['facing'])[1] * f['depth'] / 2) for f in tri]; a = [math.dist(p[i], p[(i + 1) % 3]) for i in range(3)]
            s.tri = a
            if not 3600 <= sum(a) <= 7900 or min(a) < 1200 or max(a) > 2750: say(f"kitchen triangle {', '.join(f'{v / 1000:.1f}' for v in a)} m, wanted 1.2 to 2.7 each")
    wet = [[f for f in s.items if f['type'] in WET] for s in L]
    for k in range(1, len(L)):
        for f in wet[k]:
            if min([math.hypot(f['x'] - g['x'], f['y'] - g['y']) for g in wet[k - 1]] or [9e9]) > 1500: out.append((k, f"{name(f)}: nothing wet within 1.5 m below it"))
    return L, out

def draw(d, L, out, path):
    from PIL import Image, ImageDraw, ImageFont
    S, pad = .085, 60; big, small, tiny, head = (ImageFont.truetype(n, z) for n, z in (('arialbd.ttf', 20), ('arial.ttf', 15), ('arial.ttf', 13), ('arialbd.ttf', 30)))
    wide = [int(s.nx * C * S) for s in L]; h = int(max(s.ny for s in L) * C * S); foot = 60 + 22 * max([sum(o[0] == k for o in out) for k in range(len(L))] + [1])
    im = Image.new('RGB', (sum(wide) + pad * (len(L) + 1), h + 150 + foot), 'white'); g = ImageDraw.Draw(im); g.text((pad + M * S, 24), d.get('name', ''), font=head, fill='#222')
    left = pad
    def mid(p, t, font, fill, dy=0): g.text((p[0] - g.textlength(t, font=font) / 2, p[1] + dy), t, font=font, fill=fill)
    for k, s in enumerate(L):
        def P(p): return left + (p[0] - s.x0) * S, 110 + h - (p[1] - s.y0) * S
        def shape(p, **a): g.polygon([P(q) for q in p], **a)
        def corners(f): return [(f[a], f[b]) for a, b in (('x0', 'y0'), ('x1', 'y0'), ('x1', 'y1'), ('x0', 'y1'))]
        g.text((left + M * S, 80), ['Ground floor', 'Upper floor', 'Level 3', 'Level 4'][k], font=big, fill='#222')
        for f in sorted(s.floors, key=lambda f: f['type']):
            q = corners(f); hole = f['type'] == 'void'; shape(q, fill='#dcdcdc' if hole else '#f6f2ea')
            if hole: g.line([P(q[0]), P(q[2])], fill='#777'); g.line([P(q[1]), P(q[3])], fill='#777')
        for t in s.stairs:
            c, n = rad(t['direction']); N = t['steps'] - 1
            for i in range(N): u = (i + .5) * t['run'] / N; shape(rect(t['x'] + c * u, t['y'] + n * u, t['direction'], t['width'], t['run'] / N), fill='#e2cfae', outline='#8a744c')
            a, b = P((t['x'] + c * 100, t['y'] + n * 100)), P(top(t, -200)); g.line([a, b], fill='#6b4f1d', width=3); g.ellipse([b[0] - 6, b[1] - 6, b[0] + 6, b[1] + 6], fill='#6b4f1d'); g.text((a[0] + 6, a[1] - 20), 'up', font=small, fill='#6b4f1d')
        for f in sorted(s.items, key=lambda f: f['type'] not in FLAT):
            q = s.box(f); flat = f['type'] in FLAT; shape(q, fill='#efe3d3' if flat else '#cfe6f2' if f['type'] in WET else '#f6d2bd' if f['type'] == 'stove' else '#d5dfd0', outline='#555')
            if flat: continue
            g.line([P(q[1]), P(q[2])], fill='#222', width=3)
            if f['type'] == 'bed':
                c, n = rad(f['facing']); u = -f['depth'] / 2 + 260
                for v in (-f['width'] / 4, f['width'] / 4): shape(rect(f['x'] + c * u - n * v, f['y'] + n * u + c * v, f['facing'], f['width'] * .4, 350), fill='white', outline='#777')
        for w in s.walls: shape(s.span(w, -w['thickness'] / 2, s.length(w) + w['thickness'] / 2, w['thickness'] / 2, -w['thickness'] / 2), fill='#333')
        for o in s.opens:
            w = s.byid[o['wall']]; t = w['thickness'] / 2; shape(s.span(w, o['offset'], o['offset'] + o['width'], t + 6, -t - 6), fill='#7cc4ea' if o['type'] == 'window' else '#f6f2ea')
            if o['type'] in ('window', 'passage'): continue
            H, a, b = s.leaf(o); r = math.dist(H, a); t0 = math.atan2(a[1] - H[1], a[0] - H[0]); dt = (math.atan2(b[1] - H[1], b[0] - H[0]) - t0 + math.pi) % (2 * math.pi) - math.pi
            g.line([P((H[0] + r * math.cos(t0 + dt * i / 12), H[1] + r * math.sin(t0 + dt * i / 12))) for i in range(13)], fill='#b06a2c'); g.line([P(H), P(b)], fill='#8a4b14', width=4)
        for e in s.elec:
            if e['type'] == 'panel': p = P((e['x0'], e['y0'])); g.rectangle([p[0] - 6, p[1] - 17, p[0] + 6, p[1] + 17], fill='#e0b000', outline='#333'); g.text((p[0] - 46, p[1] - 8), 'panel', font=tiny, fill='#333')
        for f in s.items:
            t = [] if f['type'] in FLAT else NAME.get(f['type'], f['type']).split()
            for i, l in enumerate(t): mid(P((f['x'], f['y'])), l, tiny, '#222', -7 * len(t) + 14 * i)
        for r, a in s.sizes.items():
            m = nd.distance_transform_edt(np.pad((s.rooms == r) & s.free, 1))[1:-1, 1:-1]; y, x = np.unravel_index(m.argmax(), m.shape); mid(P((s.X[y, x], s.Y[y, x])), f"{a:.1f} m²", big, '#8a2be2', -10)
        y = 120 + h; bad = [t for q, t in out if q == k]
        for t in bad or ['Every door, walkway and piece of furniture has its clearance.']: g.text((left + M * S, y), ('- ' if bad else '') + t, font=small, fill='#b00020' if bad else '#1b6e33'); y += 22
        left += wide[k] + pad
    im.save(path)

if __name__ == '__main__':
    a = [v for v in sys.argv[1:] if v != '--quiet']; d = json.load(open(a[0], encoding='utf-8')); L, out = check(d)
    if '--quiet' not in sys.argv:
        for k, t in out: print(f"  level {k + 1}: {t}")
    print(f"{'WRONG' if out else 'ok   '} {a[0]}: {len(out)} clearance problems")
    if len(a) > 1: draw(d, L, out, a[1])
    sys.exit(1 if out else 0)
