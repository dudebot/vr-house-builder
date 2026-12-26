// The one open house: its table, what is selected, undo, and who wants to know. No drawing, no page elements.
// Every change goes through commit(), so the rules of Core decide and undo always works. See docs/EDITOR.md.
import * as K from '../kernel.js';
import { readLayout, writeLayout, records, CAPACITY } from '../layout.js';
const { HBSchema: S, HBStore, HBEdit, HBRules, HBPack, HBGeom } = K;

const listeners = new Map();
/// Events: 'doc' the house changed, 'sel' selection or hover, 'view' level, layers, mode, 'tool', 'say' {text, bad}, 'menu' {x, y, id, at: [mm, mm]}.
export function on(event, fn) { if (!listeners.has(event)) listeners.set(event, new Set()); listeners.get(event).add(fn); return () => listeners.get(event).delete(fn); }
export function emit(event, data) { for (const fn of listeners.get(event) ?? []) fn(data); }

export const store = {
  table: null, name: '', level: 0, version: 0,          // version goes up with every change of the house
  sel: new Set(), hover: 0,                             // ids
  tool: { name: 'select' },                             // {name, ...what it places}: 'select' | 'room' | 'wall' | 'door' | 'window' | 'furniture' | 'stair' | 'floor' | 'hole' | 'label' | 'measure'
  layers: { furniture: true, dims: true, wiring: false, pipes: false, labels: true, grid: true, below: false },
  mode: '2d',                                           // '2d' | '3d' | 'split'
  analysis: null,                                       // id of the overlay that is on, or null
  units: 'ft',                                          // 'ft' | 'm', for showing; the house is always in mm
  undo: [], redo: [],
};

export const say = (text, bad = false) => emit('say', { text, bad });

// ---------- reading ----------
const NAMES = Array.from({ length: S.KINDS }, (_, k) => S.FieldNames(k).split(',').filter(Boolean));
/// A record as an object with the field names of the JSON file; enums stay numbers. null when it is gone.
export function rec(id, t = store.table) { const o = HBStore.Find(t, id); return o < 0 ? null : at(o, t); }
export function at(o, t = store.table) {
  const r = { id: t[o], kind: t[o + S.KIND], level: t[o + S.LEVEL], auto: t[o + S.KIND] >= S.K_FURNITURE ? t[o + S.R_AUTO] : 0 };
  NAMES[r.kind].forEach((n, f) => { r[n] = t[o + S.F + f]; }); return r;
}
/// Records of a kind, on the open level unless another is given; level 0 is the whole house.
export const list = (kind, level = store.level, t = store.table) => records(t, kind, level).map(o => at(o, t));
export const levels = (t = store.table) => list(S.K_LEVEL, 0, t).sort((a, b) => a.elevation - b.elevation);
/// Direction and length of a wall: { len, ux, uy, nx, ny }; n points to its left.
export function along(w) { const dx = w.x1 - w.x0, dy = w.y1 - w.y0, len = Math.hypot(dx, dy) || 1, ux = dx / len, uy = dy / len; return { len, ux, uy, nx: -uy, ny: ux }; }

// ---------- changing ----------
/// Tries a planner without changing anything. make(t, ops) fills ops (HBPlace, HBRoom, HBEdit) and may return a rule code.
/// Gives { code, why, ops, table }, where table is the house as it would be, for a ghost.
export function attempt(make) {
  const ops = HBEdit.NewBatch(HBEdit.MAX_OPS), t = store.table; let code = make(t, ops) ?? 0;
  if (!code && !ops[0]) return { code: HBRules.NOTHING, why: '', ops, table: t };
  if (code) return { code, why: HBRules.Text(code), ops, table: t };
  const table = new Int32Array(t.length); code = HBEdit.Try(t, ops, table, HBEdit.NewBatch(HBEdit.MAX_OPS), HBEdit.NewBatch(HBEdit.MAX_OPS));
  return { code, why: code ? HBRules.Text(code) : '', ops, table: code ? t : table };
}
/// Applies a batch as one undo step. Batches with the same group (not 0) undo together. Returns the ids put in place, or null when refused.
export function commit(ops, text, group = 0) {
  if (!ops[0]) return []; const back = HBEdit.NewBatch(ops[0]), code = HBEdit.Apply(store.table, ops, back);
  if (code) { say(HBRules.Text(code), true); return null; }
  store.undo.push({ ops: ops.slice(0, 1 + ops[0] * HBEdit.OPSTRIDE), back, text, group }); store.redo = [];
  const ids = new Int32Array(HBEdit.MAX_OPS), n = HBEdit.Touched(ops, ids); changed(); return [...ids.subarray(0, n)];
}
/// attempt and commit in one: run('Bed placed', (t, ops) => HBPlace.Furniture(t, ops, ...)).
export function run(text, make, group = 0) { const p = attempt(make); if (p.code) { if (p.why) say(p.why, true); return null; } return commit(p.ops, text, group); }
/// Changes fields of records by name: set([12, 13], { style: 2 }, 'Look changed').
export function set(ids, fields, text = 'Changed') {
  return run(text, (t, ops) => { for (const id of [ids].flat()) { const r = HBEdit.AddCopy(ops, t, id); if (r < 0) return HBRules.NO_SUCH_ID; const names = NAMES[ops[r + S.KIND]]; for (const [n, v] of Object.entries(fields)) { const f = names.indexOf(n); if (f >= 0) ops[r + S.F + f] = Math.round(v); } } });
}
/// Changes what belongs to the whole house: { north, wants, grid, size }.
export function setHouse(h, text = 'House changed', group = 0) { return run(text, (t, ops) => HBEdit.AddHeader(ops, h.grid ?? t[S.GRID_KIND], h.size ?? t[S.GRID_SIZE], h.north ?? t[S.NORTH], h.wants ?? t[S.WANTS]), group); }
function step(from, to, word) {
  if (!from.length) return say(`Nothing to ${word}.`); let e;
  do {
    e = from.pop(); const ops = e.back.slice(), back = HBEdit.NewBatch(ops[0]), code = HBEdit.Apply(store.table, ops, back);
    if (code) { say(HBRules.Text(code), true); break; } to.push({ ...e, ops, back });
  } while (e.group && from.at(-1)?.group === e.group);
  changed(); say(`${word === 'undo' ? 'Undone' : 'Done again'}: ${e.text}`);
}
export const undo = () => step(store.undo, store.redo, 'undo'), redo = () => step(store.redo, store.undo, 'redo');
let groups = 0; export const newGroup = () => ++groups;

function changed() {
  store.version++; const t = store.table;
  for (const id of store.sel) if (HBStore.Find(t, id) < 0) store.sel.delete(id);
  if (store.hover && HBStore.Find(t, store.hover) < 0) store.hover = 0;
  if (HBStore.Find(t, store.level) < 0) { store.level = HBGeom.LowestLevel(t); emit('view'); }
  emit('doc'); emit('sel');
}

// ---------- selection, level, tool ----------
export function select(ids, add = false) { if (!add) store.sel.clear(); for (const id of [ids].flat()) if (id) add && store.sel.has(id) ? store.sel.delete(id) : store.sel.add(id); emit('sel'); }
export function hover(id) { if (id !== store.hover) { store.hover = id; emit('sel'); } }
export function goLevel(id) { if (id === store.level || HBStore.Find(store.table, id) < 0) return; store.level = id; store.sel.clear(); store.hover = 0; emit('view'); emit('sel'); }
export function setTool(name, what = {}) { store.tool = { name, ...what }; if (name !== 'select') { store.sel.clear(); emit('sel'); } emit('tool'); }
export function setView(patch) { Object.assign(store, patch); emit('view'); }

// ---------- in and out ----------
export const EMPTY = { format: 'vr-house-layout', version: 1, units: 'mm', name: 'My house', grid: { kind: 'square', size: 50 }, levels: [{ id: 1, elevation: 0, height: 2440, floorDepth: 300 }] };
/// Opens a house: JSON text or object. Throws with a reason when it is not one. Undo starts over.
export function open(json, name) { const r = readLayout(json); adopt(r.table, r.name || name || 'My house'); }
export function adopt(table, name) { store.table = table; store.name = name; store.undo = []; store.redo = []; store.sel.clear(); store.hover = 0; store.level = HBGeom.LowestLevel(table); changed(); emit('view'); emit('open'); }
export const toJson = () => writeLayout(store.table, store.name);
/// The code to paste into VRChat, and back. exact: also every line of wiring and pipes instead of having the world draw them again.
export function toCode(exact = false) {
  if (K.HBCode) return K.HBCode.Write(store.table, exact ? 1 : 0);
  const b = HBPack.Pack(store.table); return HBPack.ToText(b, 0, b.length);
}
/// Returns '' when the code was opened, or why not.
export function openCode(text) {
  const t = HBStore.Create(CAPACITY, 0, 100), code = K.HBCode ? K.HBCode.Read(text, t) : HBPack.Unpack(HBPack.FromText(text), t);
  if (code) return code === HBPack.TOO_BIG ? 'This house has too many parts.' : 'That is not a complete house code. Copy all of it.';
  if (!HBRules.CheckAll(t)) return 'That code holds a house that breaks the rules.'; adopt(t, 'House from a code'); return '';
}
