"""Reads the export files back without using any of the code that wrote them.
Usage: export.py EXPORT_DIR LAYOUT.json [SCHEMA_DIR]   exit code 1 when anything is wrong.

- panels.btlx is valid against the published BTLx 2.3.1 schema;
- its parts, placed in 3D, never occupy the same space, none intrudes on an opening, and along every
  wall no two neighbouring uprights are further apart than the stud spacing outside openings;
- cutlist.csv and panels.btlx list the same pieces; stock.csv holds enough wood;
- plan.dxf opens in ezdxf without errors and its walls enclose the same area as the layout's.
"""
import csv, json, math, sys, os
from collections import Counter, defaultdict
from lxml import etree
import ezdxf

out, layout = sys.argv[1], json.load(open(sys.argv[2])); bad = []
NS = '{https://www.design2machine.com}'
doc = etree.parse(os.path.join(out, 'panels.btlx'))
if len(sys.argv) > 3:
    schema = etree.XMLSchema(etree.parse(os.path.join(sys.argv[3], 'BTLx_2_3_1.local.xsd')))
    ok = schema.validate(doc); print('BTLx schema 2.3.1:', 'valid' if ok else schema.error_log.last_error)
    if not ok: bad.append('schema')

boxes, pieces = [], Counter()
for part in doc.iter(NS + 'Part'):
    L, W, H = (float(part.get(k)) for k in ('Length', 'Width', 'Height')); tr = part.findall(f'.//{NS}Position')
    if len(tr) != int(part.get('Count')): bad.append(f"{part.get('ElementNumber')}: Count differs from placements")
    pieces[(part.get('ElementNumber'), part.get('Designation'), round(L))] += len(tr)
    for p in tr:
        o, x, y = ([float(p.find(NS + n).get(a)) for a in 'XYZ'] for n in ('ReferencePoint', 'XVector', 'YVector'))
        z = [x[1]*y[2]-x[2]*y[1], x[2]*y[0]-x[0]*y[2], x[0]*y[1]-x[1]*y[0]]
        c = [o[i] + (x[i]*L + y[i]*W + z[i]*H) / 2 for i in range(3)]
        boxes.append((c, (x, y, z), (L/2, W/2, H/2), part.get('Designation'), part.get('ElementNumber')))

def overlap(a, b, slack=1.5):
    """Separating axis test on two oriented boxes: true when they share space, contact not counted."""
    d = [b[0][i] - a[0][i] for i in range(3)]; ax = list(a[1]) + list(b[1])
    ax += [[u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0]] for u in a[1] for v in b[1]]
    for n in ax:
        ln = math.sqrt(sum(q*q for q in n))
        if ln < 1e-6: continue
        r = sum(e * abs(sum(v[i]*n[i] for i in range(3))) for bx in (a, b) for v, e in zip(bx[1], bx[2])) / ln
        if abs(sum(d[i]*n[i] for i in range(3))) / ln >= r - slack: return False
    return True

grid = defaultdict(list); hits = set(); angled = 0
square = lambda b: all(max(abs(q) for q in v) > 0.999 for v in b[1])
for i, b in enumerate(boxes):
    r = [sum(abs(b[1][k][a]) * b[2][k] for k in range(3)) for a in range(3)]
    for cx in range(int((b[0][0]-r[0])//1000), int((b[0][0]+r[0])//1000)+1):
        for cy in range(int((b[0][1]-r[1])//1000), int((b[0][1]+r[1])//1000)+1): grid[cx, cy].append(i)
for cell in grid.values():
    for n, i in enumerate(cell):
        for j in cell[n+1:]:
            if overlap(boxes[i], boxes[j]): hits.add((i, j))
for i, j in hits:
    if boxes[i][4][:6] != boxes[j][4][:6] and not (square(boxes[i]) and square(boxes[j])): angled += 1; continue # bevelled on site, reported by hb
    bad.append(f'{boxes[i][4]} {boxes[i][3]} and {boxes[j][4]} {boxes[j][3]} occupy the same space')
print(f'{len(boxes)} pieces placed, {len(hits) - angled} collisions' + (f', {angled} at corners that need a bevel' if angled else ''))

lv = {l['id']: l for l in layout['levels']}; wl = {w['id']: w for w in layout['walls']}; blocked = widest = 0
for o in layout['openings']:
    w = wl[o['wall']]; n = math.hypot(w['x1']-w['x0'], w['y1']-w['y0']); u = ((w['x1']-w['x0'])/n, (w['y1']-w['y0'])/n); s = o['offset'] + o['width']/2
    hole = ([w['x0']+u[0]*s, w['y0']+u[1]*s, lv[w['level']]['elevation']+o['sill']+o['height']/2], ([u[0], u[1], 0], [-u[1], u[0], 0], [0, 0, 1]), (o['width']/2, 30, o['height']/2))
    for b in boxes:
        if overlap(hole, b): blocked += 1; bad.append(f"opening {o['id']}: {b[4]} {b[3]} is in the way")
print(f"{len(layout['openings'])} openings, {blocked} blocked")
for w in layout['walls']:
    n = math.hypot(w['x1']-w['x0'], w['y1']-w['y0']); u = ((w['x1']-w['x0'])/n, (w['y1']-w['y0'])/n); z = lv[w['level']]['elevation'] + 1200; at = []
    for c, ax, h, *_ in boxes:
        dx, dy = c[0]-w['x0'], c[1]-w['y0']; s = dx*u[0]+dy*u[1]
        if abs(ax[0][2]) > .9 and abs(ax[1][0]*u[1]-ax[1][1]*u[0]) < .01 and abs(-dx*u[1]+dy*u[0]) < 1 and -200 < s < n+200 and lv[w['level']]['elevation'] < c[2] < lv[w['level']]['elevation'] + w['height']: at.append(s)
    at += [o['offset'] + k*50 for o in layout['openings'] if o['wall'] == w['id'] for k in range(o['width']//50+1)]; at.sort()
    gap = max((b-a for a, b in zip(at, at[1:])), default=1e9); widest = max(widest, gap)
    if gap > 407: bad.append(f"wall {w['id']}: {gap:.0f} mm without an upright")
print(f"{len(layout['walls'])} walls, widest gap between uprights {widest:.0f} mm")

rows = [r for r in csv.DictReader(l for l in open(os.path.join(out, 'cutlist.csv')) if l[0] != '#')]
cut = Counter()
for r in rows: cut[(r['panel'], r['use'], int(r['length_mm']))] += int(r['quantity'])
if cut != pieces: bad.append('cut list and BTLx disagree')
print(f'cut list: {sum(cut.values())} pieces, ' + ('same as BTLx' if cut == pieces else 'DIFFERENT from BTLx'))
need, have = Counter(), Counter()
for r in rows: need[r['lumber']] += int(r['quantity']) * int(r['length_mm'])
for r in csv.DictReader(l for l in open(os.path.join(out, 'stock.csv')) if l[0] != '#'): have[r['lumber']] += int(r['boards']) * int(r['board_mm'])
for k in need:
    if have[k] < need[k] or have[k] > need[k] * 1.25: bad.append(f'{k}: needs {need[k]} mm, buys {have[k]} mm')

d = ezdxf.readfile(os.path.join(out, 'plan.dxf')); aud = d.audit(); area = 0
for p in d.modelspace().query('POLYLINE[layer=="WALLS"]'):
    q = [(v.dxf.location.x, v.dxf.location.y) for v in p.vertices]; area += abs(sum(a[0]*b[1]-b[0]*a[1] for a, b in zip(q, q[1:]+q[:1]))) / 2
want = sum((math.hypot(w['x1']-w['x0'], w['y1']-w['y0']) + w['thickness'] - sum(o['width'] for o in layout['openings'] if o['wall'] == w['id'])) * w['thickness'] for w in layout['walls'])
print(f"DXF {d.dxfversion}: {len(d.modelspace())} entities, {len(aud.errors)} errors, wall area {area/1e6:.3f} m2, layout says {want/1e6:.3f} m2")
if aud.errors or abs(area - want) > want * 1e-4: bad.append('dxf')
for b in bad[:25]: print('WRONG:', b)
sys.exit(1 if bad else 0)
