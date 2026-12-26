// What can be done with what is selected: the same list for the menu at the pointer, the keys and the properties.
import * as K from '../kernel.js';
import { store, rec, run, set, select, setTool, say, along, emit } from './store.js';
import * as H from './house.js';
import { nameOf, nameOfType, styles, presets, openingStyles, USES, OPENINGS, setFor } from './catalog.js';
import { picture } from './thumbs.js';
import { footprint } from './ui.js';
const { HBSchema: S, HBRoom, HBPlace } = K, DOORS = [S.OP_DOOR, S.OP_ENTRY, S.OP_BACKDOOR];

const all = (l, f) => l.every(r => r[f] === l[0][f]);
/// Some looks come in a size of their own, so Core changes both and sees that it still fits.
export function setStyle(ids, style) { const group = ids.length > 1 ? H.newGroup() : 0; let ok = null; for (const id of ids) ok = run('Look changed', (t, ops) => t[K.HBStore.Find(t, id) + S.KIND] === S.K_OPENING ? HBPlace.OpeningStyle(t, ops, id, style) : HBPlace.FurnitureStyle(t, ops, id, style), group) ?? ok; return ok; }
export function setSize(ids, p) {
  const group = ids.length > 1 ? H.newGroup() : 0; let ok = null;
  for (const id of ids) ok = run(`Size: ${p.name}`, (t, ops) => HBPlace.FurnitureSize(t, ops, id, p.width, p.depth, p.height), group) ?? ok; return ok;
}
export const lookItems = (ids, r) => (r.kind === S.K_OPENING ? openingStyles(r.type) : styles(r.type)).map(s => ({ id: 'style-' + s.style, label: s.name, on: s.style === r.style, picture: r.kind === S.K_OPENING ? picture({ opening: r.type, style: s.style, hinge: r.hinge }) : picture({ type: r.type, style: s.style, width: r.width, depth: r.depth, height: r.height }), run: () => setStyle(ids, s.style) }));
export const sizeItems = (ids, r) => presets(r.type).filter(p => p.look < 0 || p.look === r.style).map(p => ({ id: 'size-' + p.preset, label: p.name, note: footprint(p.width, p.depth), on: p.width === r.width && p.depth === r.depth && p.height === r.height, run: () => setSize(ids, p) }));
/// The tool that places one more like this.
export function sameTool(r) {
  if (r.kind === S.K_FURNITURE) return setTool('furniture', { type: r.type, style: r.style, width: r.width, depth: r.depth, height: r.height }); if (r.kind === S.K_WALL) return setTool('wall', { role: r.role }); if (r.kind === S.K_STAIR) return setTool('stair'); if (r.kind === S.K_FLOOR) return setTool(r.type ? 'hole' : 'floor');
  if (r.kind === S.K_OPENING) return setTool(r.type === S.OP_WINDOW ? 'window' : 'door', { type: r.type, style: r.style, width: r.width, height: r.height, sill: r.sill });
}
export const useItems = room => USES.map((n, use) => ({ id: 'use-' + use, label: use ? n : 'No name', on: use === room.use, run: () => H.nameRoom(room, use) }));
/// What to do with a room at a point: also offered on its floor.
function roomActions(room, at) {
  const kind = setFor(room.use), stuff = H.inRoom(room), out = [{ id: 'name', label: room.use ? 'Rename this room' : 'Name this room', icon: 'label', sub: () => useItems(room) }];
  if (kind >= 0) out.push({ id: 'furnish', label: `Furnish as ${USES[room.use].toLowerCase()}`, icon: 'furniture', run: () => { const ids = H.furnish({ ...room, x: Math.round(at?.[0] ?? room.x), y: Math.round(at?.[1] ?? room.y) }, kind); if (ids) select(ids); } });
  else out.push({ id: 'furnish', label: 'Furnish as', icon: 'furniture', sub: () => [1, 2, 3, 4, 5, 6, 7].map(u => ({ id: 'furnish-' + u, label: USES[u], run: () => { const ids = H.furnish(room, setFor(u)); if (ids) select(ids); } })) });
  if (stuff.length) out.push({ id: 'selectroom', label: 'Select what is in it', note: H.many(stuff.length, 'piece'), icon: 'bulk', run: () => select(stuff) }); return out;
}
/// ids: what it is about, none for a bare spot. at: where in the house, [x, y] in mm.
export function actionsFor(ids, at = null) {
  ids = ids.filter(i => rec(i)); const l = ids.map(i => rec(i)), r = l[0], out = [], one = l.length === 1; const room = at && (!r || r.kind === S.K_FLOOR || r.kind === S.K_ROOM) ? H.roomAt(...at) : r?.kind === S.K_ROOM ? H.roomAt(r.x, r.y) : null;
  if (!r) { if (room) out.push(...roomActions(room, at)); out.push({ id: 'paste', label: 'Paste here', icon: 'copy', key: 'Ctrl V', disabled: !clipboard.what, run: () => paste(at) }); return out; }
  const kinds = new Set(l.map(x => x.kind)), furn = kinds.size === 1 && r.kind === S.K_FURNITURE, sameType = kinds.size === 1 && all(l, 'type'), wall = one && r.kind === S.K_WALL, open = kinds.size === 1 && r.kind === S.K_OPENING;
  if (wall) {
    const a = along(r), p = at ?? [(r.x0 + r.x1) / 2, (r.y0 + r.y1) / 2], s = Math.max(0, Math.min(a.len, (p[0] - r.x0) * a.ux + (p[1] - r.y0) * a.uy)), x = r.x0 + a.ux * s, y = r.y0 + a.uy * s;
    out.push({ id: 'door', label: 'Add door here', icon: 'door', run: () => H.placeOpening(-1, x, y) }, { id: 'window', label: 'Add window here', icon: 'window', run: () => H.placeOpening(S.OP_WINDOW, x, y) }, { id: 'passage', label: 'Add open doorway', icon: 'split', run: () => H.placeOpening(S.OP_PASSAGE, x, y) }, '-',
      { id: 'split', label: 'Split wall here', icon: 'split', run: () => H.splitWall(r.id, s) }, { id: 'role', label: r.role ? 'Make it an inner wall' : 'Make it an outer wall', icon: r.role ? 'inner' : 'outer', run: () => set(r.id, { role: r.role ? 0 : 1, thickness: r.role ? HBRoom.INNER : HBRoom.OUTER }, r.role ? 'Now an inner wall' : 'Now an outer wall') });
  } else if (kinds.size === 1 && r.kind === S.K_WALL) out.push({ id: 'inner', label: 'Make them inner walls', icon: 'inner', run: () => set(ids, { role: 0, thickness: HBRoom.INNER }, 'Now inner walls') }, { id: 'outer', label: 'Make them outer walls', icon: 'outer', run: () => set(ids, { role: 1, thickness: HBRoom.OUTER }, 'Now outer walls') });
  if (furn || open) {
    if (sameType && (open ? openingStyles(r.type) : styles(r.type)).length > 1) out.push({ id: 'look', label: 'Change look', icon: 'look', wide: true, sub: () => lookItems(ids, r) }); if (furn && sameType && presets(r.type).length > 1) out.push({ id: 'size', label: 'Change size', icon: 'size', sub: () => sizeItems(ids, r) });
    if (open && one) { out.push({ id: 'type', label: 'Turn it into', icon: 'same', sub: () => OPENINGS.map((n, type) => ({ id: 'type-' + type, label: n, on: type === r.type, run: () => changeType(r, type) })) }); if (DOORS.includes(r.type)) out.push({ id: 'swing', label: 'Swing', icon: 'door', key: 'R', wide: true, sub: () => swingItems(r) }, { id: 'flip', label: 'Flip', icon: 'flip', key: 'Q', run: () => set(r.id, { hinge: r.hinge ^ 1 }, 'Door hangs on the other side') }); }
  }
  if (furn || (one && r.kind === S.K_STAIR)) out.push({ id: 'turn', label: 'Turn', icon: 'turn', key: 'R', run: () => H.turn(ids, -90) }, { id: 'flip', label: 'Turn around', icon: 'flip', run: () => H.turn(ids, 180) });
  if (furn && one) out.push({ id: 'towall', label: 'Back to the nearest wall', icon: 'back', run: () => run('Moved to the wall', (t, ops) => HBPlace.FurnitureMove(t, ops, r.id, r.x, r.y, -(100 + r.facing))) });
  if (one && r.kind === S.K_LEVEL) return []; if (room) out.push(...roomActions(room, at)); if (out.length) out.push('-');
  if (l.some(x => [S.K_FURNITURE, S.K_ELECTRICAL].includes(x.kind)) || (open && one)) out.push({ id: 'duplicate', label: 'Duplicate', icon: 'copy', key: 'Ctrl D', run: () => H.duplicate(ids) });
  if (one && [S.K_FURNITURE, S.K_OPENING, S.K_WALL, S.K_STAIR].includes(r.kind)) out.push({ id: 'same', label: 'Same again', icon: 'same', run: () => sameTool(r) });
  if (r.kind !== S.K_ROOM) out.push({ id: 'move', label: 'Move', icon: 'move', note: 'Drag it, or use the arrow keys', run: () => say('Drag it on the plan, or use the arrow keys. Shift moves further.') });
  if (one && r.kind === S.K_WALL && at) { const a = along(r), s = (at[0] - r.x0) * a.ux + (at[1] - r.y0) * a.uy; out.push({ id: 'section', label: 'Delete only this stretch', icon: 'trash', danger: true, run: () => run('Stretch of wall deleted', (t, ops) => HBRoom.DeleteSection(t, ops, r.id, s)) }); }
  out.push({ id: 'delete', label: one ? 'Delete' : `Delete ${l.length}`, note: wall ? withIt(r) : '', icon: 'trash', key: 'Del', danger: true, run: () => H.remove(ids) }); return out;
}
function withIt(w) { const t = store.table; let n = 0; for (let i = 0; i < t[S.COUNT]; i++) { const o = K.HBStore.At(i); if (t[o + 1] === S.K_OPENING && t[o + S.O_WALL] === w.id) n++; } return n > 1 ? `With its ${n} doors and windows` : n ? 'With what is in it' : ''; }
/// Another kind of opening of the size that is usual for it, about the same middle.
export function changeType(r, type) {
  if (type === r.type) return; const T = K.HBTools, w = rec(r.wall), max = HBPlace.OpeningLimit(type, 1), min = HBPlace.OpeningLimit(type, 0), door = type < S.OP_WINDOW || type === S.OP_PASSAGE, was = r.type < S.OP_WINDOW || r.type === S.OP_PASSAGE;
  const width = door === was ? Math.max(min, Math.min(max, r.width)) : T.OpeningSize(type, 0), height = door === was ? r.height : T.OpeningSize(type, 1), sill = door ? 0 : T.OpeningSize(type, 2), offset = Math.max(0, Math.min(Math.floor(along(w).len) - width, Math.round(r.offset + (r.width - width) / 2)));
  return set(r.id, { type, width, height, sill, offset, style: Math.min(r.style, openingStyles(type).length - 1) }, `Now: ${OPENINGS[type].toLowerCase()}`);
}
/// The ways a door can swing, as small drawings of the plan. A door in an outer wall may open inwards for two of the four numbers; then those are left out.
export function swingItems(r) {
  const w = rec(r.wall), a = along(w), out = K.HBProps.Outside(store.table, K.HBStore.Find(store.table, w.id)), turn = -Math.atan2(a.uy, a.ux) * 180 / Math.PI, right = h => h > 1 || (w.role === S.ROLE_EXTERIOR && out < 0), list = right(0) ? [0, 1] : [0, 1, 2, 3];
  return list.map(h => {
    const i = document.createElement('span'), side = right(h) ? 1 : -1; i.className = 'swing'; i.innerHTML = `<svg viewBox="-20 -20 40 40" width="40" height="40" fill="none" stroke="currentColor" aria-hidden="true"><g transform="rotate(${turn})"><path d="M-20 0h11M9 0h11" stroke-width="4"/><g transform="scale(${h & 1 ? -1 : 1} ${side})"><path d="M-9 0V18" stroke-width="2"/><path d="M-9 18A18 18 0 0 0 9 0" stroke-width="1" stroke-dasharray="2 2"/></g></g></svg>`;
    return { id: 'swing-' + h, label: `${out ? (side === out ? 'Opens out' : 'Opens in') : side < 0 ? 'One way' : 'Other way'}, hinge ${h & 1 ? 'B' : 'A'}`, picture: i, on: right(h) === right(r.hinge) && (h & 1) === (r.hinge & 1), run: () => set(r.id, { hinge: h }, 'Door swings another way') };
  });
}

// ---------- copy and paste within the house ----------
export const clipboard = { what: null, at: null };
export function copy(ids) { const w = H.lift(ids); if (!w) return null; clipboard.what = w; clipboard.at = null; say(`${H.many(w.pieces.length, 'piece')} copied.`); return w; }
/// Puts the copied pieces at a point, or a step further than the last time.
export function paste(at) { const w = clipboard.what; if (!w) return say('Nothing copied yet. Select furniture and press Ctrl+C.', true); const p = at ?? (clipboard.at = clipboard.at ? [clipboard.at[0] + 400, clipboard.at[1] - 400] : [w.x + 400, w.y - 400]); return H.drop(w, p[0], p[1]); }

/// Runs one of the actions by its id, as a key does.
export function act(id, ids = [...store.sel], at = null) { const a = actionsFor(ids, at).find(i => i.id === id); if (a?.run) a.run(); else emit('say', { text: 'That does not work on this.', bad: true }); return !!a; }
