// The JavaScript half of `hb digest`: same work, same lines. See src/hb/Digest.cs.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import * as K from '../web/kernel.js';
import { runHouse } from '../web/editor/analysis/topo.js';
const { HBSchema: S, HBStore, HBPack, HBRules, HBGeom, HBFrame, HBAdvice, HBFlow, HBEdit, HBGrid, HBDraft, HBDraftAir, HBCode } = K;
import { readLayout, writeLayout, Flow, CAPACITY } from '../web/layout.js';
const P = (n, a) => console.log(n, createHash('sha256').update(new Uint8Array(a.buffer, a.byteOffset, a.byteLength)).digest('hex').slice(0, 16));
const src = readFileSync(process.argv[2], 'utf8'), { table: t, name } = readLayout(src);
console.log('json', writeLayout(t, name).replaceAll('\r', '') === src.replaceAll('\r', '') ? 'same' : 'differs');
const b = HBPack.Pack(t); P('pack', b);
const text = HBPack.ToText(b, 0, b.length); P('text', new TextEncoder().encode(text)); P('untext', HBPack.FromText(text));
for (const exact of [0, 1]) { const code = HBCode.Write(t, exact), u = HBStore.Create(CAPACITY, 0, 100); console.log(`code${exact} ${code} ${HBCode.Read(code, u)}`); P(`house${exact}`, u); console.log(`cut ${HBCode.Read(code.slice(0, -3), u)} ${HBCode.Read(code.replaceAll(code[9], 'Q'), u)} ${HBCode.Read(text, u)}`); }
const list = new Int32Array(4000); let n = HBRules.Audit(t, list); P('audit', list.subarray(0, n * 2));
const boxes = new Int32Array(HBGeom.BSTRIDE * 6000); n = HBGeom.LevelBoxes(t, 0, boxes); P('boxes', boxes.subarray(0, n * HBGeom.BSTRIDE));
const { HBServices, HBWiring } = K, u = t.slice(), sw = HBServices.New(), sm = HBWiring.New(), press = (what, clear, budget) => {
  HBServices.Begin(u, sw, what, clear); let c; while ((c = HBServices.Step(u, sw, budget)) === HBServices.WORKING); if (c !== HBServices.READY) return HBServices.Text(c);
  const say = HBServices.Summary(sw), ops = HBEdit.NewBatch(40); while (HBServices.NextBatch(sw, ops) > 0) if (HBEdit.Apply(u, ops, HBEdit.NewBatch(40))) throw new Error('refused'); return say;
};
for (const what of [HBServices.PLUMBING, HBServices.ELECTRIC]) { press(what, 1, 400); console.log(`service${what} ${press(what, 0, 300)}`); P(`service${what}`, HBPack.Pack(u)); }
HBWiring.Begin(u, sw, sm); while (!HBWiring.Step(u, sw, sm, 500)); P('measured', sm.subarray(0, 3100));
for (let k = 0; k < 100; k++) if (HBWiring.Circuit(sm, k, HBWiring.C_LINES) > 0) console.log(`circuit ${k} ${HBWiring.CircuitText(u, sw, sm, k)}`); for (let k = 0; k < sm[HBWiring.WARNINGS]; k++) console.log('warning ' + HBWiring.WarningText(sm, k));
const members = new Int32Array(HBFrame.MSTRIDE * 600), info = new Int32Array(HBFrame.INFO);
for (let i = 0; i < t[0]; i++) {
  const o = HBStore.At(i);
  if (t[o + 1] === S.K_WALL) { n = HBFrame.FrameWall(t, o, members, info); P(`frame${t[o]}`, members.subarray(0, n * HBFrame.MSTRIDE)); P(`seams${t[o]}`, info); const c = HBFrame.StudBoxes(t, o, members, n, boxes, 0); P(`studs${t[o]}`, boxes.subarray(0, c * HBGeom.BSTRIDE)); }
}
for (let i = 0; i < t[0]; i++) {
  const o = HBStore.At(i); if (t[o + 1] !== S.K_LEVEL) continue;
  const r = new Flow(), L = t[o];
  r.begin(t, L); while (r.step(t, 700) !== HBFlow.DONE);
  P(`phi${L}`, r.phi); P(`rooms${L}`, r.pull); P(`links${L}`, r.right); P(`meta${L}`, r.m); P(`roomlist${L}`, r.f);
  r.advise(t); P(`advice${L}`, r.found.subarray(0, HBAdvice.Count(r.job) * HBAdvice.FSTRIDE)); P(`speed${L}`, r.speed); P(`class${L}`, r.cls);
  for (let q = 0; q <= r.m[HBFlow.ROOMS]; q++) P(`route${L}.${q}`, r.route(q));
}
const net = await runHouse(t); P('net', net.g); P('streams', net.q); for (const [L, r] of net.on) { P(`netadvice${L}`, r.found.subarray(0, HBAdvice.Count(r.job) * HBAdvice.FSTRIDE)); P(`netspeed${L}`, r.speed); } console.log(`score ${net.score}`);
for (let k = 0; k < 2; k++) {
  const s = HBDraft.NewSettings(), m = HBDraft.NewInts(), d = HBDraft.NewDoubles(), c = HBDraft.NewCells(), f = HBDraftAir.NewDoubles(), found = HBDraftAir.NewFound();
  if (k === 1) HBDraft.SummerNight(s); else { s[HBDraft.S_FANS] = 1; s[HBDraft.S_FIRE] = 1; s[HBDraft.S_HOUR] = 10; }
  HBDraft.Begin(t, s, m, d); while (HBDraft.Step(t, s, m, d, c, f, found, 700) !== HBDraft.DONE);
  P(`draft${k}`, d); P(`draftair${k}`, f); P(`draftjob${k}`, m); P(`draftcells${k}`, c); P(`draftadvice${k}`, found.subarray(0, m[HBDraft.M_FOUND] * HBDraftAir.FSTRIDE));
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
// every look of the catalogue, as in src/hb/Looks.cs
const { HBCatalog: C, HBProps, HBSymbol: Y } = K, parts = [], symbols = [], sizes = [], sh = new Int32Array(HBProps.SHAPE), pb = new Int32Array(HBProps.MAX_PARTS * HBGeom.BSTRIDE), sb = new Int32Array(Y.STRIDE * Y.MAX); let names = '';
const draw = () => { parts.push(...pb.subarray(0, HBProps.Parts(sh, pb) * HBGeom.BSTRIDE)); symbols.push(...sb.subarray(0, Y.Draw(sh[0], sh[1], sh[0] === S.K_OPENING ? sh[5] >> 2 : sh[5], sh[2], sh[3], sh[5], sb) * Y.STRIDE)); };
for (let type = 0; type < S.FURNITURE_TYPES; type++) {
  for (let p = 0; p < C.Presets(type); p++) for (let k = 0; k < 3; k++) sizes.push(C.PresetSize(type, p, k));
  for (let l = 0; l < C.Styles(type); l++) { sh.set([S.K_FURNITURE, type, C.SizeOf(type, l, 0), C.SizeOf(type, l, 1), C.SizeOf(type, l, 2), l]); draw(); sizes.push(C.MountOf(type, l, sh[4], 2440), C.Needs(type, l)); }
  for (let k = 0; k < 3; k++) sizes.push(C.Clearance(type, k));
  names += C.Name(type); for (let l = 0; l < C.Styles(type); l++) names += ',' + C.StyleName(type, l); for (let p = 0; p < C.Presets(type); p++) names += ';' + C.PresetName(type, p);
}
for (let type = 0; type <= S.OP_PASSAGE; type++) for (let l = 0; l < C.OpeningStyles(type); l++) for (let swing = 0; swing < 4; swing++) { sh.set([S.K_OPENING, type, C.OpeningSizeOf(type, l, 0), 170, C.OpeningSizeOf(type, l, 1), swing + 4 * l]); draw(); }
P('shapes', new Int32Array(parts)); P('symbols', new Int32Array(symbols)); P('catalogue', new Int32Array(sizes)); P('names', new TextEncoder().encode(names));
