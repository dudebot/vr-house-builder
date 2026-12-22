// The JavaScript half of `hb digest`: same work, same lines. See src/hb/Digest.cs.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import * as K from '../web/kernel.js';
import { readLayout, writeLayout, Flow } from '../web/layout.js';
const { HBSchema: S, HBStore, HBPack, HBRules, HBGeom, HBFrame, HBAdvice, HBFlow, HBEdit, HBGrid } = K;
const P = (n, a) => console.log(n, createHash('sha256').update(new Uint8Array(a.buffer, a.byteOffset, a.byteLength)).digest('hex').slice(0, 16));
const src = readFileSync(process.argv[2], 'utf8'), { table: t, name } = readLayout(src);
console.log('json', writeLayout(t, name) === src ? 'same' : 'differs');
const b = HBPack.Pack(t); P('pack', b);
const text = HBPack.ToText(b, 0, b.length); P('text', new TextEncoder().encode(text)); P('untext', HBPack.FromText(text));
const list = new Int32Array(4000); let n = HBRules.Audit(t, list); P('audit', list.subarray(0, n * 2));
const boxes = new Int32Array(HBGeom.BSTRIDE * 6000); n = HBGeom.LevelBoxes(t, 0, boxes); P('boxes', boxes.subarray(0, n * HBGeom.BSTRIDE));
const members = new Int32Array(HBFrame.MSTRIDE * 600), info = new Int32Array(HBFrame.INFO);
for (let i = 0; i < t[0]; i++) {
  const o = HBStore.At(i);
  if (t[o + 1] === S.K_WALL) { n = HBFrame.FrameWall(t, o, members, info); P(`frame${t[o]}`, members.subarray(0, n * HBFrame.MSTRIDE)); P(`seams${t[o]}`, info); const c = HBFrame.StudBoxes(t, o, members, n, boxes, 0); P(`studs${t[o]}`, boxes.subarray(0, c * HBGeom.BSTRIDE)); }
  if (t[o + 1] === S.K_FURNITURE) console.log(`command${t[o]} ${HBAdvice.Commanding(t, o)}`);
  if (t[o + 1] === S.K_LEVEL) { n = HBAdvice.RushLines(t, t[o], list); P(`rush${t[o]}`, list.subarray(0, n * HBAdvice.LSTRIDE)); }
}
for (let i = 0; i < t[0]; i++) {
  const o = HBStore.At(i); if (t[o + 1] !== S.K_LEVEL) continue;
  const r = new Flow(), L = t[o];
  const run = () => { while (r.step(t, 700) !== HBFlow.DONE); };
  r.begin(t, L); HBFlow.Draft(r.m, 10); run(); P(`draft${L}`, r.speed);
  while (!r.settled) { HBFlow.Refine(r.m, 30); run(); }
  P(`phi${L}`, r.phi); P(`speed${L}`, r.speed); P(`class${L}`, r.cls); P(`meta${L}`, r.m);
  P(`trace${L}`, r.trace(r.m[HBFlow.OX] + 6000, r.m[HBFlow.OY] + 1000, 200));
}
let seed = 12345; const Rnd = m => { seed = (Math.imul(seed, 1103515245) + 12345) >>> 0; return (seed >>> 16) % m; };
const undo = HBEdit.NewBatch(HBEdit.MAX_OPS); let ok = 0;
const tl = [], al = new Float64Array(1), xy0 = new Int32Array(2), { HBTools } = K;
for (let k = 0; k < 300; k++) {
  const o = HBStore.At(Rnd(t[0])), lv = t[o + 1] === S.K_LEVEL ? t[o] : t[o + 2], px = Rnd(14000) - 1000, py = Rnd(10000) - 1000;
  HBTools.SnapPoint(t, lv, px, py, 300, xy0); tl.push(...xy0); HBTools.SnapWallEnd(t, lv, xy0[0], xy0[1], px + Rnd(3000), py + Rnd(3000), 300, xy0); tl.push(...xy0);
  const st = HBEdit.NewBatch(4); HBTools.AddStair(t, st, lv, xy0[0], xy0[1], Rnd(24) * 15); tl.push(...st, HBTools.EmptyAt(t, lv, px, py)); const w = HBTools.NearestWall(t, lv, px, py, 2000, al); tl.push(w);
  if (w >= 0) { tl.push(HBTools.FitOpening(t, w, al[0], 813)); const ops = HBEdit.NewBatch(60); HBTools.MoveWall(t, ops, t[w], 100 * (Rnd(5) - 2), 100 * (Rnd(5) - 2)); tl.push(ops[0] === 0 ? -1 : HBEdit.Apply(t, ops, undo)); }
}
P('tools', new Int32Array(tl));
for (let k = 0; k < 400 && t[0] > 3; k++) {
  const o = HBStore.At(Rnd(t[0])), ops = HBEdit.NewBatch(40);
  if (Rnd(12) === 0) HBEdit.AddDelete(ops, t, t[o]);
  else { const r = HBEdit.AddCopy(ops, t, t[o]); const f = r + 3 + Rnd(7); ops[f] += Rnd(600) - 300; if (Rnd(4) === 0) ops[r] = 0; }
  if (HBEdit.Apply(t, HBEdit.FromBytes(HBEdit.ToBytes(ops)), undo) === 0) { ok++; if (Rnd(3) === 0) HBEdit.Apply(t, HBEdit.FromBytes(HBEdit.ToBytes(undo)), HBEdit.NewBatch(HBEdit.MAX_OPS)); }
}
P('edits', HBPack.Pack(t)); console.log(`accepted ${ok}`);
const xy = new Int32Array(2), g = new Int32Array(2000);
for (let k = 0; k < 500; k++) { const q = k * 4; HBGrid.Snap(k & 1, 100 + Rnd(500), Rnd(20000) - 10000, Rnd(20000) - 10000, xy); g.set(xy, q); HBGrid.SnapEnd(k & 1, 500, 0, 0, Rnd(9000) - 4500, Rnd(9000) - 4500, xy); g.set(xy, q + 2); }
P('grid', g);
