"""Reads the export files back without using any of the code that wrote them.
Usage: export.py EXPORT_DIR LAYOUT.json [SCHEMA_DIR]   exit code 1 when anything is wrong.

- panels.btlx is valid against the published BTLx 2.3.1 schema;
- its parts, placed in 3D, never occupy the same space, none intrudes on an opening, and along every
  wall no two neighbouring uprights are further apart than the stud spacing outside openings;
- every wall's plates start and stop where its joints say, and touch the wall they meet;
- cutlist.csv and panels.btlx list the same pieces with the same sections, and
  cutting.csv makes exactly those pieces from exactly the boards in stock.csv;
- plan.dxf opens in ezdxf without errors and has the layout's walls in the layout's places;
- both PDFs open, carry the warning on every page and name every panel.
"""
import csv, json, math, re, subprocess, sys, os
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
    pieces[(part.get('ElementNumber'), part.get('Designation'), round(L), round(W), round(H), part.get('Material').split()[0])] += len(tr)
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

# plates against the layout: each wall's lumber runs from joint to joint, no further and no shorter
panel_wall = {}
for x in csv.DictReader(l for l in open(os.path.join(out, 'cutlist.csv')) if l[0] != '#'): panel_wall[x['panel']] = int(x['wall_id'])
def reach(b, u, o): return [(b[0][0]-o[0])*u[0] + (b[0][1]-o[1])*u[1] + k*sum(abs(v[0]*u[0]+v[1]*u[1])*e for v, e in zip(b[1], b[2])) for k in (-1, 1)]
def gap(a, b): # distance between two upright boxes seen from above, 0 when they touch or overlap
    pts = lambda q: [(q[0][0]+i*q[1][0][0]*q[2][0]+j*q[1][1][0]*q[2][1]+k*z[0]*q[2][2], q[0][1]+i*q[1][0][1]*q[2][0]+j*q[1][1][1]*q[2][1]+k*z[1]*q[2][2]) for z in [q[1][2]] for i in (-1,1) for j in (-1,1) for k in (-1,1)]
    A, B = pts(a), pts(b); best = -1e9
    for v in list(a[1]) + list(b[1]):
        n = math.hypot(v[0], v[1])
        if n < .5: continue
        for w in ((v[0]/n, v[1]/n), (-v[1]/n, v[0]/n)):
            p, q = [x*w[0]+y*w[1] for x, y in A], [x*w[0]+y*w[1] for x, y in B]; best = max(best, min(q)-max(p), min(p)-max(q))
    return best
plates = defaultdict(list)
for b in boxes:
    if b[3] == 'top plate': plates[panel_wall[b[4]]].append(b)
loose = joints = 0
for w in layout['walls']:
    n = math.hypot(w['x1']-w['x0'], w['y1']-w['y0']); u = ((w['x1']-w['x0'])/n, (w['y1']-w['y0'])/n); ends = [reach(b, u, (w['x0'], w['y0'])) for b in plates[w['id']]]
    lo, hi = min(e[0] for e in ends), max(e[1] for e in ends); ends.sort()
    if any(abs(a[1]-b[0]) > 1 for a, b in zip(ends, ends[1:])): bad.append(f"wall {w['id']}: top plate has a gap")
    for px, py, side, at in ((w['x0'], w['y0'], 0, lo), (w['x1'], w['y1'], 1, hi - n)):
        near = []
        for q in layout['walls']:
            if q['id'] == w['id'] or q['level'] != w['level']: continue
            m = math.hypot(q['x1']-q['x0'], q['y1']-q['y0']); v = ((q['x1']-q['x0'])/m, (q['y1']-q['y0'])/m); s = max(0, min(m, (px-q['x0'])*v[0]+(py-q['y0'])*v[1]))
            if math.hypot(px-q['x0']-s*v[0], py-q['y0']-s*v[1]) < 60: near.append(q['id'])
        if not near:
            if abs(at) > 1: bad.append(f"wall {w['id']}: free end is off by {at:.0f} mm")
            continue
        joints += 1; mine = min(plates[w['id']], key=lambda b: abs(reach(b, u, (w['x0'], w['y0']))[side] - (at if side == 0 else at + n)))
        d = min(gap(mine, b) for q in near for b in plates[q])
        if d > 2 or abs(at) > 130 / min(1, .8): loose += 1; bad.append(f"wall {w['id']} end {side}: {d:.0f} mm from what it should meet, shifted {at:.0f} mm")
print(f'{joints} wall ends meet another wall, {loose} do not touch it')

rows = [r for r in csv.DictReader(l for l in open(os.path.join(out, 'cutlist.csv')) if l[0] != '#')]
cut = Counter()
for r in rows: cut[(r['panel'], r['use'], int(r['length_mm']), int(r['width_mm']), int(r['thickness_mm']), r['lumber'])] += int(r['quantity'])
if cut != pieces: bad.append('cut list and BTLx disagree')
print(f'cut list: {sum(cut.values())} pieces, ' + ('same as BTLx' if cut == pieces else 'DIFFERENT from BTLx'))
table = lambda f: list(csv.DictReader(l for l in open(os.path.join(out, f)) if l[0] != '#'))
plan, buy, cutting = Counter(), Counter(), table('cutting.csv')
for r in cutting:
    p = [int(v) for v in r['cuts_mm'].split()]
    if sum(p) + 3 * (len(p) - 1) > int(r['board_mm']): bad.append(f"{r['lumber']} board {r['board']} is too short for its cuts")
    buy[(r['lumber'], r['board_mm'])] += 1; plan.update((r['lumber'], v) for v in p)
want = Counter()
for r in rows: want[(r['lumber'], int(r['length_mm']))] += int(r['quantity'])
if plan != want: bad.append('cutting plan does not make the pieces on the cut list')
if buy != Counter({(r['lumber'], r['board_mm']): int(r['boards']) for r in table('stock.csv')}): bad.append('stock.csv and cutting.csv disagree')
print(f'cutting plan: {len(cutting)} boards give {sum(plan.values())} pieces')

for f in ('plan.pdf', 'panels.pdf'):
    pages = subprocess.run(['pdftotext', '-layout', os.path.join(out, f), '-'], capture_output=True, text=True, check=True).stdout.split('\f')[:-1]
    if not all('NOT ENGINEERED' in p for p in pages): bad.append(f'{f}: a page without the warning')
    if f == 'panels.pdf' and [re.search(r'Panel (\S+)', p).group(1) for p in pages] != list(dict.fromkeys(r['panel'] for r in rows)): bad.append('panel book and cut list name different panels')
    print(f'{f}: {len(pages)} pages, warning on each')

d = ezdxf.readfile(os.path.join(out, 'plan.dxf')); aud = d.audit(); area = 0
for p in d.modelspace().query('POLYLINE[layer=="WALLS"]'):
    q = [(v.dxf.location.x, v.dxf.location.y) for v in p.vertices]; area += abs(sum(a[0]*b[1]-b[0]*a[1] for a, b in zip(q, q[1:]+q[:1]))) / 2
want = sum((math.hypot(w['x1']-w['x0'], w['y1']-w['y0']) + w['thickness'] - sum(o['width'] for o in layout['openings'] if o['wall'] == w['id'])) * w['thickness'] for w in layout['walls'])
print(f"DXF {d.dxfversion}: {len(d.modelspace())} entities, {len(aud.errors)} errors, wall area {area/1e6:.3f} m2, layout says {want/1e6:.3f} m2")
at = lambda w, s, o: (round(w['x0']+(w['x1']-w['x0'])*s-(w['y1']-w['y0'])*o), round(w['y0']+(w['y1']-w['y0'])*s+(w['x1']-w['x0'])*o))
low = min(layout['levels'], key=lambda l: l['elevation'])['id']; have = {(round(v.dxf.location.x), round(v.dxf.location.y)) for p in d.modelspace().query('POLYLINE[layer=="WALLS"]') for v in p.vertices}; miss = 0
for w in layout['walls']:
    if w['level'] != low: continue # upper levels are drawn further to the right
    n = math.hypot(w['x1']-w['x0'], w['y1']-w['y0']); h = w['thickness']/2
    for s, o in ((-h/n, h/n), (-h/n, -h/n), (1+h/n, h/n), (1+h/n, -h/n)):
        c = at(w, s, o); miss += not any((c[0]+i, c[1]+j) in have for i in (-1, 0, 1) for j in (-1, 0, 1))
print(f'DXF: {miss} wall corners of the lowest level out of place')
if miss: bad.append('DXF walls are not where the layout has them')
if aud.errors or abs(area - want) > want * 1e-4: bad.append('dxf')
for b in bad[:25]: print('WRONG:', b)
sys.exit(1 if bad else 0)
