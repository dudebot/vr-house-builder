// Small houses to start from, built with the same planners as a drag on the plan, so they obey the same rules.
import * as K from '../kernel.js';
import { readLayout, CAPACITY } from '../layout.js';
import { EMPTY } from './store.js';
const { HBSchema: S, HBEdit, HBRoom, HBPlace, HBSets, HBRules, HBGeom } = K;

function build(steps) {
  const { table: t } = readLayout(EMPTY), level = HBGeom.LowestLevel(t), wrong = [];
  const go = (what, make) => { const ops = HBEdit.NewBatch(HBEdit.MAX_OPS), code = make(ops) || HBEdit.Apply(t, ops, HBEdit.NewBatch(HBEdit.MAX_OPS)); if (code) wrong.push(`${what}: ${HBRules.Text(code)}`); return ops; };
  const m = v => Math.round(v * 1000);
  steps({
    room: (x0, y0, x1, y1) => go('room', o => HBRoom.Room(t, o, level, m(x0), m(y0), m(x1), m(y1))),
    door: (x, y, type = -1, width = 0) => go('door', o => HBPlace.OpeningSized(t, o, level, m(x), m(y), type, width, 0, -1)), window: (x, y, width = 0) => go('window', o => HBPlace.OpeningSized(t, o, level, m(x), m(y), S.OP_WINDOW, width, 0, -1)),
    name: (x, y, use) => go('name', o => { const r = HBEdit.Add(o, HBEdit.OP_PUT, 0, S.K_ROOM, level); o.set([m(x), m(y), use], r + S.F); return 0; }), furnish: (x, y, set) => go('set', o => HBSets.Furnish(t, o, level, set, m(x), m(y))),
    piece: (type, x, y, rot, w = 0, d = 0) => go('piece ' + type, o => HBPlace.Furniture(t, o, level, type, m(x), m(y), rot ?? -370, w, d)),
  });
  t[S.REVISION] = 0; return { table: t, wrong };
}
export const studio = () => build(b => {
  b.room(0, 0, 6.6, 5); b.room(4.4, 0, 6.6, 2.4); b.door(5.2, 5); b.door(4.4, 1.2); b.window(0, 1.5, 1500); b.window(2.2, 0, 1500); b.window(5.9, 0, 600);
  b.name(2, 2.5, S.USE_LIVING); b.name(5.5, 1.2, S.USE_BATHROOM); b.furnish(5.9, 0.4, HBSets.BATHROOM);
  b.piece(S.FU_BED, 1.2, 1.2); b.piece(S.FU_NIGHTSTAND, 2.6, 0.4); b.piece(S.FU_FRIDGE, 0.6, 4.6); b.piece(S.FU_CABINET, 1.8, 4.7, null, 1400); b.piece(S.FU_SINK, 2.9, 4.7); b.piece(S.FU_STOVE, 3.7, 4.7); b.piece(S.FU_TABLE, 3, 2.7, 0, 1000, 700);
});
export const oneBed = () => build(b => {
  b.room(0, 0, 5.4, 7.2); b.room(5.4, 0, 9.6, 3.9); b.room(5.4, 3.9, 9.6, 5.1); b.room(5.4, 5.1, 9.6, 7.2);
  b.door(2.7, 0); b.door(5.4, 4.5, S.OP_PASSAGE, 900); b.door(6.2, 3.9); b.door(8.6, 5.1); b.window(0, 1.8, 1800); b.window(0, 5.5, 1500); b.window(3.2, 7.2, 1200); b.window(7.5, 0, 1800); b.window(9.6, 6.6, 600);
  b.name(2.5, 2.5, S.USE_LIVING); b.name(7.5, 2, S.USE_BEDROOM); b.name(7.5, 4.5, S.USE_HALL); b.name(6.5, 6.2, S.USE_BATHROOM);
  b.furnish(9.3, 2, HBSets.BEDROOM); b.furnish(6, 7, HBSets.BATHROOM);
  b.piece(S.FU_FRIDGE, 0.6, 6.8); b.piece(S.FU_CABINET, 2, 6.9, null, 1500); b.piece(S.FU_SINK, 3.2, 6.9); b.piece(S.FU_STOVE, 4.1, 6.9); b.piece(S.FU_TABLE, 3.2, 4.8, 90, 1400, 800); b.piece(S.FU_SOFA, 5, 2, null); b.piece(S.FU_COFFEE_TABLE, 3.7, 2, 0); b.piece(S.FU_TV, 0.4, 2.4, 0); b.piece(S.FU_PLANT, 0.6, 0.5);
});
