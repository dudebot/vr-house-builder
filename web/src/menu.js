// The tap menu: a tap on something that stands there, or with Change on the floor, opens up to five tiles in the world, above the spot.
// It keeps what was tapped and where; its tiles use that and never aim again.
import * as K from '../kernel.js';
import * as V from './scene.js';
import * as Q from './tools.js';
import * as P from './pointer.js';
import { H } from './pointer.js';
const { HBSchema: S, HBStore, HBRules: R, HBGeom: G, HBMenu: M } = K, box = () => document.getElementById('menu');
const WIDE = 315, HIGH = 260, GAP = 52, AT = 3000, LIFE = 10000, DOUBLE = 350; // mm at 3 m; ms
let timer = 0, beside = null;
export function turns(t, id) { const o = HBStore.Find(t, id), k = t[o + 1]; return k === S.K_FURNITURE || k === S.K_STAIR || (k === S.K_OPENING && t[o + S.O_TYPE] !== S.OP_WINDOW && t[o + S.O_TYPE] !== S.OP_PASSAGE); }
/// g: what the tap took hold of, as target() gave it.
export function open(g) {
  const wall = Q.kindOf(H.table, g.id) === S.K_WALL, on = { ...g, do: 'open', wall: g.id };
  if (wall) { const f = Q.wallFrame(H.table, g.id), [s] = Q.along(H.table, g.id, g.x, g.y); Object.assign(on, { from: s, x: f.x + f.ux * s, y: f.y + f.uy * s }); } // the spot itself, on the wall's middle line
  if (g.do === 'spot') { on.id = g.spot; on.ground = true; } const o = on.id ? HBStore.Find(H.table, on.id) : -1, some = (is, tile) => is ? [tile] : [];
  const items = g.do === 'spot' ? [...(g.hole ? [] : [M.TAP_FURNISH, M.TAP_WALL, M.TAP_ROOM]), ...some(on.id, M.TAP_DELETE)] : wall ? [M.TAP_DOOR, M.TAP_WINDOW, M.TAP_MOVE, M.TAP_DRAW, M.TAP_DELETE]
    : [M.TAP_MOVE, ...some(turns(H.table, g.id), M.TAP_TURN), ...some(M.Looks(H.table, o) > 1, M.TAP_LOOK), ...some(H.table[o + 1] !== S.K_ELECTRICAL, M.TAP_SAME), M.TAP_DELETE];
  P.beam(); show({ at: performance.now(), on, items, over: -1, down: -1, stand: [V.walker.x, V.walker.y], frame: V.billboard(P.spot(), items.length, WIDE, HIGH, GAP, AT, g.dist) });
}
function show(m) {
  H.menu = m; H.message = ''; clearTimeout(timer); timer = setTimeout(() => { if (close()) P.refresh(); }, LIFE - (performance.now() - m.at));
  const e = box(); e.innerHTML = '<svg><line/></svg>'; for (const i of m.items) e.append(Object.assign(document.createElement('div'), { innerHTML: H.icon(i) + `<span>${M.TapName(i)}</span>` })); P.refresh();
}
export function close() { if (!H.menu) return false; H.menu = null; clearTimeout(timer); box().replaceChildren(); return true; }
/// The tiles stay where they were put in the world; only their picture on the screen follows the view.
export function place() {
  const m = H.menu, e = box(), l = e.querySelector('line'), s = V.screen(H.table, H.level, m.on.x, m.on.y, m.on.z), b = m.boxes = m.frame.map(V.boxOf), side = b[0].y < s[1] ? 0.5 : -0.5, mid = { x: (b[0].x + b.at(-1).x) / 2, y: (b[0].y + b.at(-1).y) / 2 + side * b[0].h };
  b.forEach((q, i) => { const d = e.children[i + 1]; d.hidden = q.behind; Object.assign(d.style, { left: q.x - q.w / 2 + 'px', top: q.y - q.h / 2 + 'px', width: q.w + 'px', height: q.h + 'px', fontSize: Math.min(17, q.w * 0.135) + 'px' }); });
  l.setAttribute('x1', s[0]); l.setAttribute('y1', s[1]); l.setAttribute('x2', mid.x); l.setAttribute('y2', mid.y); l.style.display = b[0].behind || Math.abs(s[2]) > 1 ? 'none' : '';
}
/// Which tile the pointer is on, by arithmetic; -1 none.
function hit() { P.beam(); place(); if (H.outside) return -1; const [x, y] = P.spot(); return H.menu.boxes.findIndex(b => !b.behind && Math.abs(x - b.x) < b.w / 2 && Math.abs(y - b.y) < b.h / 2); }
const opening = what => Q.plan(H.table, H.level, what === M.TAP_DOOR ? M.T_DOOR : M.T_WINDOW, 0, H.menu.on, H.menu.on, false, { turn: 0, dir: 0 });
/// Someone may have deleted it, or the player walked off.
function lost() {
  const m = H.menu, gone = m.on.id && HBStore.Find(H.table, m.on.id) < 0; if (!gone && !(V.S3.view === 'walk' && Math.hypot(V.walker.x - m.stand[0], V.walker.y - m.stand[1]) > 2000)) return false;
  close(); if (gone) P.say(R.Text(R.NO_SUCH_ID), true); P.refresh(); return true;
}
export function refresh() {
  if (lost()) return; const m = H.menu, id = m.on.id, n = Q.nameOf(H.table, id), at = HBStore.Find(H.table, id); m.over = hit(); const what = m.over < 0 ? -1 : m.items[m.over]; H.over = null;
  if (what === M.TAP_DOOR || what === M.TAP_WINDOW) P.preview(H.plan = opening(what)); else if (what === M.TAP_TURN) P.preview(H.plan = { ...Q.turn(H.table, id), text: 'Turn ' + n });
  else { // Look shows no ghost: the thing itself changes with each press
    const then = { [M.TAP_MOVE]: 'Then click where it should go.', [M.TAP_WALL]: 'Then click its other end.', [M.TAP_ROOM]: 'Then click the other corner.', [M.TAP_DRAW]: 'A room or a wall. Then click the other corner.', [M.TAP_FURNISH]: 'Choose on the bar, then click.', [M.TAP_LOOK]: 'Click: the next one.', [-1]: 'Click beside it to close.' };
    V.ghost(null); H.plan = { text: what === M.TAP_DELETE ? Q.deleteText(H.table, [id]) : what === M.TAP_SAME ? `Another ${n}` : what === M.TAP_MOVE ? 'Move ' + n : what === M.TAP_LOOK ? `Look: ${M.LookName(H.table, at)}, ${M.LookOf(H.table, at) + 1} of ${M.Looks(H.table, at)}` : what >= 0 ? M.TapName(what) : m.on.ground ? m.on.hole ? 'Hole in the floor' : 'What goes here?' : n[0].toUpperCase() + n.slice(1), note: then[what] ?? '' };
  }
  // no tint behind the ghost of an opening
  V.mark(H.table, !id ? [{ point: [m.on.x, m.on.y, G.Elevation(H.table, H.level) + 40] }] : [{ id, look: what === M.TAP_DELETE ? 'bad' : what === M.TAP_DOOR || what === M.TAP_WINDOW ? 'thin' : 'hover' }]); [...box().children].slice(1).forEach((e, i) => e.classList.toggle('on', i === m.over)); H.onTag();
}
/// A press on a tile acts when it is let go on the same tile; dragged off it, it is nothing. False: beside the tiles, the
/// menu has closed and the press is a normal one from the start. [DECISIONS 20, 22]
export function press() { if (lost()) return true; H.menu.down = hit(); if (H.menu.down < 0) { beside = H.menu; close(); return false; } P.refresh(); return true; }
/// The press beside it ended as a tap: the second half of a double click leaves the menu standing.
export function tapped() { const m = beside; beside = null; if (!m || performance.now() - m.at > DOUBLE || (m.on.id && HBStore.Find(H.table, m.on.id) < 0)) return; show(m); }
export function release() { const d = H.menu.down; H.menu.down = -1; if (lost()) return; if (d >= 0 && hit() === d) act(H.menu.items[d]); else P.refresh(); }
/// X and T while it is open mean the thing the menu belongs to: what the aim is on now is a tile.
export function key(what) { if (!H.menu) return false; if (lost()) return true; if (H.menu.items.includes(what)) act(what); else { P.say(what === M.TAP_TURN ? 'This does not turn.' : 'Nothing here to delete.', true); P.refresh(); } return true; }
/// Worked out and tried first; only what succeeds closes the menu, a refusal stays in it with its reason.
function act(what) {
  const id = H.menu.on.id, n = Q.nameOf(H.table, id); if (what === M.TAP_SAME) { close(); H.onSame(id); return P.refresh(); }
  if (what === M.TAP_MOVE) { close(); return P.carry(id); } if (what === M.TAP_FURNISH) { close(); return H.onFurnish(); }
  if (what === M.TAP_WALL || what === M.TAP_ROOM || what === M.TAP_DRAW) { const { x, y } = H.menu.on; close(); return P.drawFrom(x, y, { [M.TAP_WALL]: 'wall', [M.TAP_ROOM]: 'room' }[what]); }
  if (what === M.TAP_LOOK) { const m = H.menu, ops = Q.batch(), code = M.NextLook(H.table, ops, id); if (code) P.say(R.Text(code), true); else if (!P.commit(ops, n + ' looks different')) { m.at = performance.now(); show(m); } return P.refresh(); } // stays open, for the next look
  const p = what === M.TAP_DELETE ? Q.remove(H.table, [id]) : what === M.TAP_TURN ? Q.turn(H.table, id) : opening(what), code = p.code || Q.trial(H.table, p.ops).code; if (code) { P.say(p.why || R.Text(code), true); return P.refresh(); }
  if (what === M.TAP_DELETE) P.remove([id]); else if (!P.commit(p.ops, p.text ?? n + ' turned') && p.text) P.rest(p.text); P.refresh();
}
