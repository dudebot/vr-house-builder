// What there is to place, by name and group. Names, looks and sizes come from HBCatalog; the tables here only step in where it says nothing.
import * as K from '../kernel.js';
import { store, at } from './store.js';
const { HBSchema: S, HBCatalog: C } = K;

export const TYPES = S.FURNITURE_TYPES;
const NAMES = 'Bed,Desk,Stove,Sofa,Table,Base cabinet,Fridge,Sink,Toilet,Shower,Bathtub,Wardrobe,Water heater,Washer,Dryer,Dishwasher,Nightstand,Bookshelf,Armchair,Chair,Coffee table,TV,Floor lamp,Plant,Rug,Bunk bed,Crib,Dresser,Ottoman,Sectional sofa,Stool,Bench,Kitchen island,Upper cabinet,Microwave,Range hood,Furnace,Heat pump,Radiator,Fireplace,Ceiling fan,Mirror,Piano,Office chair,Console table,Coat rack,Car,Workbench,Treadmill,Pool table'.split(',');
const GROUPS = [['Bedroom', [0, 25, 26, 16, 11, 27, 41]], ['Living', [3, 29, 18, 28, 20, 21, 17, 24, 23, 22, 39, 42]], ['Kitchen', [5, 33, 32, 7, 2, 35, 6, 15, 34]], ['Dining', [4, 19, 30, 31]], ['Bathroom', [8, 9, 10]], ['Study', [1, 43]], ['Hall', [44, 45]], ['Laundry and utility', [13, 14, 12]], ['Heating and air', [36, 37, 38, 40]], ['Garage and play', [46, 47, 48, 49]]];
// other words people look for
const ALSO = { 0: 'double queen king single twin', 1: 'office work', 2: 'cooker oven range hob gas', 3: 'couch settee loveseat', 4: 'dining', 5: 'counter kitchen drawers', 6: 'refrigerator freezer', 7: 'basin vanity washbasin', 8: 'wc loo lavatory', 10: 'tub bathtub', 11: 'closet armoire', 12: 'boiler tank hot water', 13: 'washing machine laundry', 14: 'tumble laundry', 16: 'bedside', 17: 'books shelves', 18: 'easy chair recliner', 21: 'television screen', 22: 'light', 26: 'baby cot nursery', 27: 'chest of drawers', 28: 'pouf footstool', 29: 'couch corner', 30: 'bar', 32: 'counter', 33: 'wall cupboard', 35: 'extractor vent', 36: 'heating hvac', 37: 'AC unit ac hvac', 38: 'heating', 40: 'air', 46: 'vehicle garage', 48: 'gym exercise', 49: 'billiards snooker' };
const words = type => `${ALSO[type] ?? ''} ${groupName(groupOf(type))}`;
const value = v => typeof v === 'function' ? v.call(C) : v;

export const nameOfType = type => C.Name?.(type) || NAMES[type] || 'Furniture';
const own = !!(C.Group && C.GroupName && value(C.Groups));
export const groupCount = own ? value(C.Groups) : GROUPS.length;
export const groupName = i => own ? C.GroupName(i) : GROUPS[i]?.[0] ?? 'Other';
export const groupOf = type => own ? C.Group(type) : Math.max(0, GROUPS.findIndex(g => g[1].includes(type)));
export const typesIn = i => own ? Array.from({ length: TYPES }, (_, t) => t).filter(t => C.InGroup(t, i)) : GROUPS[i][1].filter(t => t < TYPES);
export const styles = type => Array.from({ length: Math.max(1, C.Styles(type)) }, (_, i) => ({ style: i, name: C.StyleName(type, i), preset: C.PresetOf(type, i), size: { width: C.SizeOf(type, i, 0), depth: C.SizeOf(type, i, 1), height: C.SizeOf(type, i, 2) } }));
export const presets = type => Array.from({ length: Math.max(1, C.Presets(type)) }, (_, i) => ({ preset: i, look: C.PresetLook(type, i), name: C.PresetName(type, i), width: C.PresetSize(type, i, 0), depth: C.PresetSize(type, i, 1), height: C.PresetSize(type, i, 2) }));
export const openingStyles = type => Array.from({ length: Math.max(1, C.OpeningStyles(type)) }, (_, i) => ({ style: i, name: C.OpeningStyleName(type, i) }));
/// Types that fit a search, best first. Finds looks and sizes by name as well.
export function search(text) {
  const q = text.trim().toLowerCase().split(/\s+/).filter(Boolean); if (!q.length) return null; const out = [];
  for (let t = 0; t < TYPES; t++) { const name = nameOfType(t).toLowerCase(), all = [name, words(t), ...styles(t).map(s => s.name), ...presets(t).map(p => p.name)].join(' ').toLowerCase(); if (q.every(w => all.includes(w))) out.push([name.startsWith(q[0]) ? 0 : q.every(w => name.includes(w)) ? 1 : 2, t]); }
  return out.sort((a, b) => a[0] - b[0] || a[1] - b[1]).map(e => e[1]);
}

export const OPENINGS = ['Room door', 'Front door', 'Back door', 'Window', 'Open doorway'], USES = ['No name', 'Bedroom', 'Bathroom', 'Kitchen', 'Living room', 'Dining room', 'Study', 'Utility room', 'Hall', 'Closet', 'Garage', 'Nursery'];
/// The set of HBSets that furnishes a room of this use, or -1.
export const setFor = use => [-1, 0, 1, 2, 3, 4, 5, 6][use] ?? -1;
const DEVICES = ['Cable', 'Outlet', 'Switch', 'Light', 'Breaker panel'], PIPES = ['Cold water pipe', 'Hot water pipe', 'Drain', 'Vent pipe'];
/// What a record is called.
export function nameOf(r) {
  switch (r?.kind) {
    case S.K_WALL: return r.role ? 'Outer wall' : 'Inner wall'; case S.K_OPENING: return OPENINGS[r.type]; case S.K_FLOOR: return r.type ? 'Hole in the floor' : 'Floor'; case S.K_STAIR: return 'Stairs';
    case S.K_FURNITURE: return nameOfType(r.type); case S.K_ELECTRICAL: return DEVICES[r.type]; case S.K_PLUMBING: return PIPES[r.type]; case S.K_ROOM: return USES[r.use]; case S.K_LEVEL: return levelName(r.id); default: return 'Nothing';
  }
}
/// Names of the storeys follow from how high they lie.
export function levelName(id, t = store.table) {
  const all = []; for (let i = 0; i < t[S.COUNT]; i++) { const o = K.HBStore.At(i); if (t[o + 1] === S.K_LEVEL) all.push(at(o, t)); } all.sort((a, b) => a.elevation - b.elevation);
  const ground = Math.max(0, all.findIndex(l => l.elevation >= -500)), k = all.findIndex(l => l.id === id) - ground; return k === 0 ? 'Ground floor' : k === -1 ? 'Basement' : k < 0 ? `Basement ${-k}` : k === 1 ? 'Upper floor' : `Floor ${k + 1}`;
}
