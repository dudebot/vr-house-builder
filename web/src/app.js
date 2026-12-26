// The page: keys, wheel, bar, tag, House items. The rules are docs/UX.md; the numbers in brackets are its sections.
import * as K from '../kernel.js';
import { writeLayout } from '../layout.js';
import * as V from './scene.js';
import * as Q from './tools.js';
import * as Chi from './flow.js';
import * as P from './pointer.js';
import * as Menu from './menu.js';
import { example, hexagon } from '../node_modules/.samples.js'; // written by build.sh
const { HBSchema: S, HBRules: R, HBPack, HBRoom, HBServices: W, HBMenu: M } = K, { H, say, kind, inStroke, levels, refresh, AWAY, PRESSED, DRAGGING, PINNED } = P, S3 = V.S3, $ = id => document.getElementById(id);
const EMPTY = { format: 'vr-house-layout', version: 1, units: 'mm', name: 'My house', grid: { kind: 'square', size: 100 }, levels: [{ id: 1, elevation: 0, height: 2440, floorDepth: 300 }] };
const node = (n, p) => Object.assign(document.createElement(n), p);
let slots = 0, slot = 0, ask = null, group = 0, toolUntil = 0, actions = 0, run = null, lookedDown = false;
/// One action: a press, a key, or a run of the wheel or of E and Q. [WALKTHROUGH 1]
function count(what) { H.rest = null; const t = performance.now(); if (!what || run?.what !== what || t - run.at > 900) actions++; run = what ? { what, at: t } : null; }

// ---------- the tag [11] ----------
/// For something that stands there: what a click and the keys do with it. [DECISIONS 18 B]
function standing(o) { if (o?.corner) return 'Drag: draw from this wall. Click: menu.'; if (o?.do === 'spot') return o.hole ? 'Click: menu.' : 'Click: furniture, a wall or a room here.'; return o?.id && P.GRABS.includes(o.do) ? `Click: menu. X: delete.${Menu.turns(H.table, o.id) ? ' T: turn.' : ''}` : ''; }
/// Right after something was made: how to be rid of it, which nobody should have to look for.
const undo = o => 'U takes it back.' + (o.corner || P.GRABS.includes(o.do) ? ' Click: menu.' : '') + (o.del ? ' X: delete.' : '');
function hint() {
  if (S3.view === 'walk' && H.lifted && V.walker.pitch < -1.047) return 'Step back to reach what is below you.'; // from 60 degrees down; 70 is the end
  if (H.tool === M.T_BUILD && !lookedDown && H.table[S.COUNT] < 2) return 'F: look from above';
  return (H.did[H.tool] ?? 0) >= 2 ? '' : ['', ['Hold and drag a room. Straight = wall.', 'Hold and drag, any direction.', 'Drag corner to corner.', 'Drag corner to corner.'][kind()], 'Click a wall. Drag = wider.', 'Click a wall. Drag = wider.', M.SetOf(kind()) >= 0 ? 'Click to furnish this room.' : 'Click to place.', 'Click, or drag the way up.', 'Click what should go.', 'Click to do it.'][H.tool];
}
let timer = 0, said = 0;
H.onTag = () => {
  if (!H.table) return; const t = performance.now(), el = $('tag'), live = H.message && t < H.messageUntil, p = H.plan, o = H.over; let a, b = '', bad = false;
  clearTimeout(timer); const next = [H.messageUntil, toolUntil].filter(u => u > t); if (next.length) timer = setTimeout(H.onTag, Math.min(...next) - t + 20);
  if (H.state === AWAY) a = live ? H.message : ''; else {
    a = t < toolUntil && !inStroke() && !H.menu ? `Tool: ${M.ToolName(H.tool)}${M.Kinds(H.tool) > 1 ? ', ' + M.KindName(H.tool, kind()) : ''}` : p?.text || o?.text || ''; bad = !!p?.bad || (live && H.messageBad);
    const f = Chi.state.on && o?.id && !inStroke() && H.found.find(f => f.ids.includes(o.id)); b = live ? H.message : p?.why && (p.bad || H.moved) ? p.why : p?.note !== undefined ? p.note : P.waiting() ? P.waiting() : inStroke() || H.menu ? '' : o?.no ?? (H.untouched && performance.now() < 20000 ? '0: start with an empty plot' : f && [M.T_CHANGE, M.T_BUILD, M.T_HOUSE].includes(H.tool) ? f.tip : H.rest ? undo(o) : standing(o) || hint() || f?.tip || ''); if (!a) { a = b; b = ''; } if (H.outside && !inStroke() && !live) a = '';
  }
  el.hidden = !a; el.className = bad ? 'bad' : ''; el.replaceChildren(node('b', { textContent: a }), node('span', { textContent: b === a ? '' : b }));
  if (H.said !== said) { said = H.said; el.animate([{ outline: '4px solid #ffd257' }, { outline: '0 solid #ffd25700' }], 350); } // the same words again still answer the press
  let [x, y] = P.spot(); const on = H.menu?.boxes[H.menu.over]; if (on) { x = on.x; y = on.y + on.h / 2 - 16; } // not over the words of the tile
  el.style.left = Math.max(170, Math.min(innerWidth - 170, x)) + 'px'; el.style.top = Math.min(innerHeight - 270, y) + 'px'; $('count').textContent = `${actions} actions since the page opened. ${H.table[S.COUNT]} parts.`;
};

// ---------- commands ----------
function chose() { ask = null; H.rest = null; H.turned = 0; H.message = ''; toolUntil = performance.now() + 1000; bar(); refresh(); }
const free = () => { Menu.close(); if (H.state === PINNED) P.end(); return !inStroke() && H.state !== AWAY; };
function setTool(n) { if (!free()) return; H.tool = n; H.size = null; slots = 0; chose(); }
function setKind(n) { if (!free()) return; if (slots) slot = n; else H.kinds[H.tool] = n; H.size = null; chose(); }
// Furniture has three rows over the same rooms: lists, pieces, sets. E and Q stay inside the row. [3]
const ROWS = [0, 1, 2].map(r => Array.from({ length: M.RowLength(r) }, (_, i) => M.RowFirst(r) + i)), ROOM = Array.from({ length: M.LISTS }, (_, r) => Array.from({ length: M.FirstPiece(r + 1) - M.FirstPiece(r) }, (_, i) => M.PieceOf(M.FirstPiece(r) + i)));
const rowOf = k => M.RowOf(k), roomOf = k => M.RoomOf(k), choices = () => slots ? Array.from({ length: slots + 2 }, (_, i) => i) : H.tool === M.T_FURNITURE ? ROWS[rowOf(kind())] : Array.from({ length: M.Kinds(H.tool) }, (_, i) => i).filter(i => H.tool !== M.T_HOUSE || i !== M.H_WHO); // nobody else is here to ask who builds
function nextKind(d) { const l = choices(); setKind(l[(l.indexOf(slots ? slot : kind()) + d + l.length) % l.length]); }
function toRow(r) { setKind(M.KindIn(r, roomOf(kind()))); }
function again(n) { if (slots || P.lent()) return setTool(n); if (n === M.T_FURNITURE) toRow((rowOf(kind()) + 1) % 3); else setKind(0); }
H.onSame = id => same(id); H.onFurnish = () => { setTool(M.T_FURNITURE); P.deafen(); say('Click to place it. E and Q: others.'); };
function same(id = H.menu?.on.id ?? H.over?.id) { if (!free()) return; const s = id ? Q.sameAs(H.table, id) : null; if (!s) return say('Point at something first.'); H.tool = s.tool; H.kinds[s.tool] = s.kind; slots = 0; chose(); H.size = s.size ?? null; refresh(); }
function floor(d) {
  Menu.close();  if (H.state === PINNED) P.end(); if (inStroke()) return; const l = levels(), i = l.indexOf(H.level) + d; if (i < 0) return say('This is the lowest floor.');
  if (i >= l.length) { if (sure('copy', 'No floor above. Again: copy this one up.')) copyUp(); return; } P.goLevel(l[i]); say(`Floor ${i + 1}.`);
}
function above() { Menu.close(); if (inStroke() && H.state !== PINNED) return; lookedDown = true; if (S3.view === 'walk') { H.lifted = !H.lifted; V.walker.pitch = H.lifted ? -1.1 : -0.15; return refresh(); } view(S3.view === 'top' ? '3d' : 'top'); }
function view(v) {
  Menu.close();  if (H.state === PINNED) P.end(); V.setView(v); H.lifted = false; if (v !== 'walk' && P.locked()) document.exitPointerLock(); for (const b of $('views').children) b.setAttribute('aria-pressed', b.dataset.v === v);
  $('camera').innerHTML = v === 'walk' ? '<kbd>W A S D</kbd> walk. Click the house: the mouse looks around and the circle points, <kbd>Esc</kbd> lets go. Or hold the right button to look.' : (v === 'top' ? 'Hold the right button' : 'Hold the right button to turn, the middle one or arrow keys') + ' to move. <kbd>Ctrl</kbd> + wheel or <kbd>+</kbd> <kbd>−</kbd> to zoom. The left button builds.'; cross(); P.rebuild(); bar(); refresh();
}
const cross = () => { $('cross').hidden = !(S3.view === 'walk' && P.locked()); };
/// 0: while nobody has changed the example yet, straight to an empty plot, without asking. [DECISIONS 18 D]
function startEmpty() { if (inStroke()) return; if (!H.untouched) return say('Empty plot: House.'); Menu.close(); P.load(EMPTY); say('An empty plot. The example house: House.'); }
function away() { Menu.close(); if (inStroke()) P.cancel(); P.forget(); H.state = H.state === AWAY ? P.IDLE : AWAY; H.message = ''; P.rebuild(); bar(); refresh(); }
function sure(what, text = 'Replaces the whole house. Press again.') { const t = performance.now(), d = ask?.what === what ? t - ask.at : 1e9; if (d > 700 && d < 4000) { ask = null; return true; } if (d >= 4000) ask = { what, at: t }; say(text); return false; }
const key = i => 'house-builder-slot-' + i, read = i => { try { return localStorage.getItem(key(i)); } catch { return null; } };
function house(k) { if (slots) slotDo(); else item(k); bar(); refresh(); }
H.onHouse = house;
function copyUp() { const ops = Q.batch(), at = levels().indexOf(H.level), code = HBRoom.CopyUp(H.table, ops, H.level, 1); if (code) return say(R.Text(code), true); if (P.commit(ops, 'floor copied up')) return; P.goLevel(levels()[at + 1]); say(`Copied. This is floor ${at + 2}.`); }
function item(k) {
  switch (k) {
    case M.H_FLOW: Chi.state.on = !Chi.state.on; panel(); return say(Chi.state.on ? 'Chi flow is on.' : 'Chi flow is off.');
    case M.H_INSIDE: H.inside = !H.inside; P.rebuild(); return say(H.inside ? 'Walls are see-through.' : 'Walls are solid again.');
    case M.H_STUDS: H.studs = !H.studs; P.rebuild(); return say(H.studs ? 'Studs are shown.' : 'Studs are hidden.');
    case M.H_COPYUP: return copyUp(); case M.H_SERVICES: return services();
    case M.H_SAVE: slots = 1; slot = 0; return say('Choose a place, then press.'); case M.H_LOAD: slots = 2; slot = 0; return say('Choose a house, then press.');
    case M.H_REMOVE: { if (levels().length < 2) return say('The last floor cannot go.'); if (!sure('remove', 'Removes this whole floor. Press again.')) return; const ops = Q.batch(), code = HBRoom.Delete(H.table, ops, H.level); if (code) return say(R.Text(code), true); if (!P.commit(ops, 'floor removed')) say('Floor removed.'); return; }
    case M.H_EXAMPLE: if (sure('example')) { P.load(example); say('This is the example house.'); } return; case M.H_EMPTY: if (sure('empty')) { P.load(EMPTY); say('An empty plot. The old house: Load, Before last change.'); }
  }
}
function slotDo() {
  if (slots === 1) { if (read(slot) && !sure('save' + slot, 'Something is saved here. Press again.')) return; try { localStorage.setItem(key(slot), writeLayout(H.table, H.name)); say(`Saved as ${slot + 1}.`); } catch { say('This browser keeps nothing. Use Save at the left.', true); } slots = 0; return; }
  const j = slot === 3 ? H.former : read(slot); if (!j) return say(slot === 3 ? 'There is no earlier house.' : 'Nothing is saved here.'); if (!sure('load' + slot)) return; slots = 0; P.load(j); say('Here it is.');
}
let work = null;
/// Pipes first, then wiring around them: one press, one undo. [DECISIONS 18 C]
function services() {
  const g = ++group, ops = Q.batch(), said = []; let n = 0, bad = ''; work ??= W.New();
  for (const what of [W.PLUMBING, W.ELECTRIC]) {
    W.Begin(H.table, work, what, 0); let r, m = 0; while ((r = W.Step(H.table, work, 4000)) === W.WORKING); if (r < 0) { bad = W.Text(r); continue; }
    for (ops[0] = 0; W.NextBatch(work, ops) > 0; ops[0] = 0) { if (P.commit(ops, 'wiring and pipes', g)) return; m++; } n += m; if (m) said.push(W.Summary(work).split('. ')[0] + '.');
  }
  H.routed = 1; H.stale = 0; if (n) { H.insideUntil = performance.now() + 5000; P.rebuild(); setTimeout(() => { P.rebuild(); refresh(); }, 5050); } if (n) said.push('A picture for learning, not a design to build from.'); say([...said, bad].filter(Boolean).join(' ') || 'Already up to date.', !n && !!bad);
}

// ---------- the bar [9] ----------
const I = d => `<svg viewBox="0 0 32 32" fill="none" stroke="#fff" stroke-width="2" stroke-linejoin="round" stroke-linecap="round">${d}</svg>`;
const ICON = ['<path d="M4 4h14v10M4 4v14h7" stroke-opacity=".6"/><path d="M13 11l15 7-7 2-2 7z" fill="#fff"/>', '<path d="M4 10h24v16H4zM4 10l5-5h19v5"/><path d="M16 10v16" stroke-opacity=".6"/>', '<path d="M9 28V4h14v24M5 28h22"/><circle cx="19" cy="17" r="1.3" fill="#fff"/>', '<path d="M5 6h22v20H5zM16 6v20M5 16h22"/>', '<path d="M5 15v-3a3 3 0 0 1 3-3h16a3 3 0 0 1 3 3v3M3 16h4v5h18v-5h4v9H3zM6 25v3M26 25v3"/>', '<path d="M4 27h6v-5h6v-5h6v-5h6V7"/>', '<path d="M6 9h20M12 9V5h8v4M8 9l2 19h12l2-19M14 14v9M18 14v9"/>', '<path d="M4 16L16 5l12 11M7 14v14h18V14M13 28v-8h6v8"/>'].map(I);
const KICON = { [M.T_BUILD]: [ICON[M.T_BUILD], I('<path d="M5 26L27 6" stroke-width="5"/>'), I('<path d="M3 20l10-9h16l-10 9z" fill="#fff5"/>'), I('<path d="M3 21l11-11h15L18 21z"/><path d="M12 18l4-4h5l-4 4z" fill="#000"/>')], [M.T_DOOR]: [ICON[M.T_DOOR], I('<path d="M8 28V4h16v24M4 28h4M24 28h4"/>')], [M.T_WINDOW]: [ICON[M.T_WINDOW], I('<path d="M4 6h24v9H4zM16 6v9"/><path d="M4 28h24" stroke-opacity=".5"/>')],
  [M.T_HOUSE]: { [M.H_FLOW]: I('<path d="M4 11c5-6 9 5 14 0s7-2 10 0M4 20c5-6 9 5 14 0s7-2 10 0"/>'), [M.H_INSIDE]: I('<path d="M5 6h22v20H5z" stroke-dasharray="3 3"/><path d="M5 20h9v-9h13"/>'), [M.H_STUDS]: I('<path d="M5 5h22v22H5zM12 5v22M20 5v22"/>'), [M.H_COPYUP]: I('<path d="M6 18h20v9H6zM6 5h20v8H6zM16 18v-5M12 16l4-3 4 3"/>'), [M.H_SERVICES]: I('<path d="M12 3L4 16h6l-2 10 9-14h-6zM18 6h5a4 4 0 0 1 4 4v18M18 11h4v17"/>'), [M.H_SAVE]: I('<path d="M6 5h16l5 5v17H6zM11 5v7h9V5M10 27v-9h12v9"/>'), [M.H_LOAD]: I('<path d="M4 9h9l3 3h12v15H4z"/>'), [M.H_EXAMPLE]: ICON[M.T_HOUSE], [M.H_REMOVE]: I('<path d="M6 17h20v10H6zM6 5h20v7H6z" stroke-opacity=".6"/><path d="M8 3l16 11M24 3L8 14"/>'), [M.H_EMPTY]: I('<path d="M4 24L10 10h20l-6 14z" stroke-dasharray="3 3"/>') } };
const TAP = { [M.TAP_DOOR]: ICON[M.T_DOOR], [M.TAP_WINDOW]: ICON[M.T_WINDOW], [M.TAP_FURNISH]: ICON[M.T_FURNITURE], [M.TAP_ROOM]: ICON[M.T_BUILD], [M.TAP_WALL]: I('<path d="M4 24L28 12M4 24V14L28 3v9"/>'), [M.TAP_MOVE]: I('<path d="M16 4v24M4 16h24M12 8l4-4 4 4M12 24l4 4 4-4M8 12l-4 4 4 4M24 12l4 4-4 4"/>'), [M.TAP_DRAW]: I('<path d="M6 3v26" stroke-width="4"/><path d="M6 25h10l12-14-4-4-10 12-1 6"/>'), [M.TAP_LOOK]: I('<path d="M16 5a11 11 0 1 0 0 22c3 0 1-4 3-5s8 1 8-6S22 5 16 5z"/><circle cx="11" cy="13" r="1.5" fill="#fff"/><circle cx="17" cy="10" r="1.5" fill="#fff"/><circle cx="11" cy="20" r="1.5" fill="#fff"/>'), [M.TAP_TURN]: I('<path d="M26 16a10 10 0 1 1-4-8M22 3v6h-6"/>'), [M.TAP_SAME]: I('<path d="M5 5h14v14H5zM12 23v4h15V12h-4"/>'), [M.TAP_DELETE]: ICON[M.T_DELETE] }; H.icon = i => TAP[i];
let thumbs = [];
function tile(html, on, fn, cls = '') { const b = node('button', { className: 'tile ' + cls, innerHTML: html, tabIndex: -1 }); b.setAttribute('aria-pressed', !!on); b.onpointerdown = e => { if (e.button) return; e.preventDefault(); count(); fn(); }; return b; }
const img = p => `<img alt="" src="${thumbs[p] ?? ''}">`, pic = i => `<span class="pic">${M.PieceOf(i) >= 0 ? img(M.PieceOf(i)) : ROOM[roomOf(i)].slice(0, 2).map(img).join('')}</span>`; // a room is shown by its first two pieces
function bar() {
  if (!H.table) return; const tool = H.tool, k = slots ? slot : kind(), on = H.state !== AWAY, kt = $('kinds'), f = tool === M.T_FURNITURE && !slots, own = tool === M.T_HOUSE && !slots, l = choices();
  $('tools').hidden = !on; $('tools').replaceChildren(...ICON.map((c, i) => tile(`<kbd>${i + 1}</kbd>${c}${M.ToolName(i)}`, i === tool, () => i === tool ? again(i) : setTool(i))), ...(H.untouched ? [tile('<kbd>0</kbd>' + KICON[M.T_HOUSE][M.H_EMPTY] + 'Start empty', false, startEmpty)] : [])); kt.hidden = !on || l.length < 2;
  if (l.length > 1) {
    const wide = f ? 8 : 11, at = Math.max(0, Math.min(l.length - wide, l.indexOf(k) - (wide >> 1))), lit = i => own && ((i === M.H_FLOW && Chi.state.on) || (i === M.H_INSIDE && H.inside) || (i === M.H_STUDS && H.studs)), due = i => own && i === M.H_SERVICES && H.stale ? 'dot' : '';
    const face = i => slots ? (i < 3 ? I(`<text x="16" y="24" font-size="22" text-anchor="middle" fill="#fff" stroke="none">${i + 1}</text>`) + (read(i) ? 'Full' : 'Free') : I('<path d="M26 16a10 10 0 1 1-4-8M22 3v6h-6"/>') + 'Before last change') : (f ? pic(i) : KICON[tool][i]) + M.KindName(tool, i) + (lit(i) ? ' ✓' : '');
    const row = l.slice(at, at + wide).map(i => tile(face(i), i === k, () => { setKind(i); if (own || slots) house(kind()); }, due(i))); if (at + wide < l.length) row.push(node('i', { textContent: '›' })); if (at) row.unshift(node('i', { textContent: '‹' }));
    row.unshift(tile('Q', 0, () => nextKind(-1), 'arrow')); row.push(tile('E', 0, () => nextKind(1), 'arrow')); if (f) { const tabs = node('div', { className: 'tabs' }); tabs.append(...['Rooms', 'Pieces', 'Sets'].map((s, r) => tile(s, rowOf(k) === r, () => toRow(r)))); row.unshift(tabs); } kt.replaceChildren(...row);
  }
  const lv = levels(), t = (h, fn) => tile(h, 0, fn); $('also').replaceChildren(...(on ? [t('<kbd>U</kbd>Undo', P.undo), t('<kbd>⇧U</kbd>Redo', P.redo), t('<kbd>PgDn</kbd>Down', () => floor(-1)), node('div', { textContent: `Floor ${lv.indexOf(H.level) + 1} of ${lv.length}`, className: 'now' }), t('<kbd>PgUp</kbd>Up', () => floor(1)), t('<kbd>F</kbd>From above', above)] : []), t(`<kbd>B</kbd>${on ? 'Put away' : 'Build'}`, away), ...(on ? [node('div', { innerHTML: 'Pointed at: <kbd>X</kbd> delete <kbd>T</kbd> turn <kbd>G</kbd> same again', className: 'now' })] : []));
}

// ---------- feng shui panel ----------
$('legend').innerHTML = Chi.KEY.map(([c, s]) => `<div class="key"><i style="background:${c}"></i>${s}</div>`).join('');
function panel() {
  const f = H.found; $('right').hidden = !Chi.state.on; $('found').replaceChildren(...(f.length ? f.slice(0, 3) : [{ text: !Chi.state.ready ? 'Looking...' : Chi.flow.m[K.HBFlow.NX] ? Chi.flow.m[K.HBFlow.SOURCES] ? 'Nothing against the rules on this floor.' : 'Give it a front door first.' : 'Nothing to judge yet: draw a room.' }]).map((f, i) => { const li = node('li', {}); li.append(f.ids ? node('button', { className: 'sev' + f.sev, innerHTML: `<b>${f.text}</b><br>${f.fix}`, title: f.why, onpointerenter: () => { H.looked = i; refresh(); }, onpointerleave: () => { H.looked = -1; refresh(); } }) : f.text); return li; }));
  $('more').textContent = f.length > 3 ? `and ${f.length - 3} more` : ''; $('flowText').innerHTML = Chi.numbers().map(s => `<p>${s}</p>`).join('');
}
H.onChange = () => { panel(); bar(); };

// ---------- events [7] ----------
const el = V.el; let moving = false;
el.addEventListener('pointerdown', e => {
  if (!P.locked()) H.mouse = [e.clientX, e.clientY];
  if (S3.view === 'walk' && !P.locked() && e.button === 0 && !window.house.noLock) { el.requestPointerLock?.()?.catch?.(() => { window.house.noLock = true; }); return; }
  if (e.button === 0) { toolUntil = 0; if (H.state !== AWAY) count(); P.press(); if (!P.locked()) try { el.setPointerCapture(e.pointerId); } catch { } }
}, true);
// a second button while the first is down does not come as a pointerdown, so cancel listens to mousedown
el.addEventListener('mousedown', e => { if (e.button === 2 && Menu.close()) { V.controls.enabled = false; refresh(); } else if (e.button === 2 && inStroke()) { P.cancel(); V.controls.enabled = false; } if (e.button === 1) e.preventDefault(); }, true);
addEventListener('mouseup', e => { if (e.button === 2) V.controls.enabled = S3.view !== 'walk'; if (e.button) return; moving = false; if (inStroke()) P.motion(); P.release(); });
el.addEventListener('pointermove', e => {
  const w = V.walker, clamp = v => Math.max(-1.2217, Math.min(1.3963, v)); // 70 degrees down, 80 up, as VRChat's desktop player
  if (P.locked()) { w.yaw -= e.movementX * 0.0022; w.pitch = clamp(w.pitch - e.movementY * 0.0022); }
  else { if (S3.view === 'walk' && e.buttons & 2) { w.yaw += (e.clientX - H.mouse[0]) * 0.004; w.pitch = clamp(w.pitch + (e.clientY - H.mouse[1]) * 0.004); } H.mouse = [e.clientX, e.clientY]; } moving = true;
});
// over the bar or a panel there is nothing to build: no ghost, no words left behind
addEventListener('pointermove', e => { const out = e.target !== el && !P.locked(); if (out !== H.outside) { H.outside = out; refresh(); } }, true);
el.addEventListener('pointercancel', () => { P.cancel(); P.forget(); }); el.addEventListener('contextmenu', e => e.preventDefault());
document.addEventListener('pointerlockchange', () => { cross(); P.cancel(); P.forget(); refresh(); });
let sum = 0, wheelAt = 0, stepAt = 0;
addEventListener('wheel', e => {
  if (e.target.closest?.('.panel')) return; e.preventDefault(); const t = performance.now(), d = (e.deltaY || e.deltaX) * (e.deltaMode ? 40 : 1);
  if (e.ctrlKey || e.metaKey) { V.zoom(Math.exp(Math.sign(d) * Math.min(0.12, Math.abs(d) / 400))); return refresh(); }
  if (t - wheelAt > 300) sum = 0; sum += d; wheelAt = t; if (Math.abs(sum) < 50 || t - stepAt < 60) return; const s = Math.sign(sum); sum = 0; stepAt = t; if (H.state === PRESSED || H.state === DRAGGING || H.state === AWAY) return; count('wheel' + e.shiftKey);
  if (e.shiftKey) nextKind(-s); else setTool((H.tool - s + M.TOOLS) % M.TOOLS); // away from you (up) is next; the list wraps
}, { passive: false });
const held = new Set(); let kindKey = null;
addEventListener('keyup', e => { held.delete(e.code); if (e.code === kindKey?.code) kindKey = null; }); addEventListener('blur', () => { held.clear(); kindKey = null; });
addEventListener('keydown', e => {
  const c = e.code, cam = { ArrowLeft: () => V.pan(-0.5, 0), ArrowRight: () => V.pan(0.5, 0), ArrowUp: () => V.pan(0, 0.5), ArrowDown: () => V.pan(0, -0.5), Equal: () => V.zoom(0.88), NumpadAdd: () => V.zoom(0.88), Minus: () => V.zoom(1.14), NumpadSubtract: () => V.zoom(1.14) }[c];
  if (e.altKey) return; if (e.ctrlKey || e.metaKey) { if (c === 'KeyZ' && !e.repeat) { e.preventDefault(); count(); e.shiftKey ? P.redo() : P.undo(); } return; } if (cam) { if (S3.view !== 'walk' || !c.startsWith('Arrow')) cam(); return refresh(); }
  if (e.repeat) return; held.add(c); const n = /^(Digit|Numpad)[1-8]$/.test(c) ? +c.at(-1) - 1 : -1; if (c === 'KeyV') return view(S3.view === 'walk' ? '3d' : 'walk'); if (c === 'Escape') { if (Menu.close()) return refresh(); P.cancel(); P.forget(); return; }
  if (H.state === AWAY && n < 0 && c !== 'KeyB') return; if (n >= 0) { count(e.shiftKey ? 'kind' : ''); if (H.state === AWAY) { away(); return setTool(n); } if (e.shiftKey) { if (n !== H.tool) setTool(n); return nextKind(1); } return n === H.tool ? again(n) : setTool(n); }
  if (c === 'Digit0' || c === 'Numpad0') { count(); return startEmpty(); }
  const act = { KeyT: P.turnKey, KeyX: P.deleteKey, Delete: P.deleteKey, KeyG: () => same(), KeyU: e.shiftKey ? P.redo : P.undo, Backspace: P.undo, KeyF: above, PageUp: () => floor(1), PageDown: () => floor(-1), KeyB: away }[c]; if (act) { e.preventDefault(); count(); return act(); }
  if (c === 'KeyQ' || c === 'KeyE') { const d = c === 'KeyE' ? 1 : -1; count('kind'); nextKind(d); kindKey = { code: c, d, wait: 0.35 }; }
});
for (const b of $('views').children) b.onclick = () => { view(b.dataset.v); b.blur(); };
const click = (id, fn) => { $(id).onclick = () => { fn(); $(id).blur(); refresh(); }; }; click('in', () => V.zoom(0.85)); click('out', () => V.zoom(1.18)); click('fit', () => V.lookAt(H.table, H.level));
click('save', () => { const a = node('a', { href: URL.createObjectURL(new Blob([writeLayout(H.table, H.name)], { type: 'application/json' })), download: (H.name || 'house').toLowerCase().replace(/[^a-z0-9]+/g, '-') + '.json' }); a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 5000); });
click('open', () => $('file').click()); click('hex', () => { P.load(hexagon); say('The old house: Load, Before last change.'); });
$('file').onchange = async e => { const f = e.target.files[0]; if (!f) return; try { P.load(await f.text(), f.name); say('Opened ' + f.name + '.'); } catch (x) { say('Cannot open it: ' + x.message, true); } e.target.value = ''; };
V.controls.addEventListener('end', refresh);

// for the headless test and the console
window.house = { H, V, get table() { return H.table; }, get level() { return H.level; }, get actions() { return actions; }, set actions(n) { actions = n; H.onTag(); }, get tool() { return [H.tool, kind()]; }, get plan() { const p = H.plan; return p && { code: p.code, text: p.text, why: p.why, bad: p.bad, n: p.ops?.[0] }; }, get settled() { return !Chi.state.on || Chi.state.ready; }, flow: Chi.flow, walker: V.walker, kernel: K, json: () => writeLayout(H.table, H.name), bytes: () => HBPack.Pack(H.table), screen: (x, y, z = 0) => { P.beam(); return V.screen(H.table, H.level, x, y, z); }, load: P.load, changed: P.changed, refresh, empty: () => P.load(EMPTY), start: example };
thumbs = V.thumbnails(S.FURNITURE_TYPES); P.load(example); H.untouched = true; view('3d');
// With "reduce motion" on, nothing drifts across the floor and the page draws only when something changed.
const calm = matchMedia('(prefers-reduced-motion: reduce)'); let last = 0;
V.renderer.setAnimationLoop(t => {
  const dt = Math.min(0.1, (t - last) / 1000); last = t; if (kindKey && (kindKey.wait -= Math.min(dt, 0.04)) <= 0) { count('kind'); nextKind(kindKey.d); kindKey.wait += 0.12; } // a hitch in the picture is not a long press
  if (S3.view === 'walk') { const f = held.has('KeyW') - held.has('KeyS'), r = held.has('KeyD') - held.has('KeyA'), w = V.walker, v = 3500 * dt; if (f || r) { w.x += (Math.cos(w.yaw) * f + Math.sin(w.yaw) * r) * v; w.y += (Math.sin(w.yaw) * f - Math.cos(w.yaw) * r) * v; moving = true; } }
  if (moving) { moving = false; P.motion(); } if (Chi.state.on && Chi.work(calm.matches ? 14 : 6)) { H.found = Chi.findings(H.table, H.level); panel(); if (!inStroke()) refresh(); }
  if (calm.matches && !S3.dirty) return; S3.dirty = false; if (H.menu) Menu.place(); Chi.draw(calm.matches ? 0 : t); V.renderer.render(V.scene, S3.camera);
});
