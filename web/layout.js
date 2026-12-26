// Reading and writing the layout JSON, and running the flow. Field names come from the kernel.
import { HBSchema as S, HBStore, HBRules, HBGrid, HBFlow, HBAdvice } from './kernel.js';

export const FORMAT = 'vr-house-layout', CAPACITY = 2000;

export function readLayout(json) {
  const d = typeof json === 'string' ? JSON.parse(json) : json;
  if (d.format !== FORMAT) throw new Error('not a ' + FORMAT + ' file');
  if (d.version !== 1) throw new Error('unknown version');
  if ((d.units ?? 'mm') !== 'mm') throw new Error('lengths must be in mm, not ' + d.units);
  if (d.grid.kind !== 'square' && d.grid.kind !== 'hex') throw new Error('unknown grid kind');
  if (!(Number.isInteger(d.grid.size) && d.grid.size >= 10 && d.grid.size <= 2000)) throw new Error('grid size out of range');
  const whole = v => Number.isInteger(v) && v === (v | 0); // must survive the trip into an Int32Array
  const t = HBStore.Create(CAPACITY, d.grid.kind === 'hex' ? HBGrid.HEX : HBGrid.SQUARE, d.grid.size);
  if (d.north !== undefined) { if (!(Number.isInteger(d.north) && d.north >= 0 && d.north < 360)) throw new Error('north must be 0 to 359'); t[S.NORTH] = d.north; }
  if (d.services !== undefined) t[S.WANTS] = d.services & 3;
  const rec = new Int32Array(S.STRIDE);
  let top = 0;
  for (let k = 1; k < S.KINDS; k++) {
    const names = S.FieldNames(k).split(',');
    for (const e of d[S.KindName(k)] ?? []) {
      rec.fill(0); rec[0] = e.id; rec[1] = k; rec[2] = k === S.K_LEVEL ? 0 : e.level;
      names.forEach((name, f) => {
        const words = S.EnumNames(k, S.F + f), v = words ? words.split(',').indexOf(e[name]) : e[name] ?? (S.Optional(k, S.F + f) ? 0 : undefined);
        if (!whole(v) || (words && v < 0)) throw new Error(`${S.KindName(k)} ${e.id}: bad ${name}`);
        rec[S.F + f] = v;
      });
      if (k >= S.K_FURNITURE) rec[S.R_AUTO] = e.auto === 1 ? 1 : 0; // drawn by Wiring or Pipes
      if (!whole(e.id) || (k !== S.K_LEVEL && !whole(e.level))) throw new Error(`${S.KindName(k)}: bad id or level`);
      if (!(e.id >= 1 && e.id <= 65000) || HBStore.Find(t, e.id) >= 0) throw new Error(`${S.KindName(k)}: id ${e.id} is out of range or used twice`);
      if (!HBStore.Put(t, rec, 0)) throw new Error('too many records');
      top = Math.max(top, e.id);
    }
  }
  t[S.NEXT_ID] = top + 1;
  for (let i = 0; i < t[S.COUNT]; i++) {
    const o = HBStore.At(i), c = HBRules.CheckRecord(t, o);
    if (c) throw new Error(`${S.KindName(t[o + 1])} ${t[o]}: ${HBRules.Text(c)}`);
  }
  return { table: t, name: d.name ?? '' };
}

export function writeLayout(t, name) {
  let s = `{\n  "format": "${FORMAT}",\n  "version": 1,\n  "units": "mm",\n  "name": ${JSON.stringify(name)},\n`;
  s += `  "grid": { "kind": "${t[S.GRID_KIND] === HBGrid.HEX ? 'hex' : 'square'}", "size": ${t[S.GRID_SIZE]} },\n`;
  if (t[S.NORTH]) s += `  "north": ${t[S.NORTH]},\n`;
  if (t[S.WANTS]) s += `  "services": ${t[S.WANTS]},\n`;
  for (let k = 1; k < S.KINDS; k++) {
    const names = S.FieldNames(k).split(','), rows = [];
    for (const o of records(t, k)) {
      let r = `    { "id": ${t[o]}` + (k === S.K_LEVEL ? '' : `, "level": ${t[o + 2]}`);
      names.forEach((name, f) => { const w = S.EnumNames(k, S.F + f), v = t[o + S.F + f]; if (v || !S.Optional(k, S.F + f)) r += `, "${name}": ${w ? `"${w.split(',')[v]}"` : v}`; });
      if (k >= S.K_FURNITURE && t[o + S.R_AUTO] === 1) r += ', "auto": 1';
      rows.push(r + ' }');
    }
    s += `  "${S.KindName(k)}": [` + (rows.length ? '\n' + rows.join(',\n') + '\n  ]' : ']') + (k < S.KINDS - 1 ? ',\n' : '\n');
  }
  return s + '}\n';
}

/// Offsets of the records of one kind, on one level if given.
export function records(t, kind, level = 0) {
  const out = [];
  for (let i = 0; i < t[S.COUNT]; i++) { const o = HBStore.At(i); if (t[o + 1] === kind && (!level || t[o + 2] === level)) out.push(o); }
  return out;
}

export class Flow {
  constructor() {
    this.m = HBFlow.NewMeta();
    this.cls = new Int32Array(HBFlow.MAX_CELLS); this.list = new Int32Array(HBFlow.MAX_CELLS); this.f = new Float64Array(HBFlow.FMETA);
    for (const a of ['right', 'up', 'fix', 'pull', 'phi', 'speed']) this[a] = new Float64Array(HBFlow.MAX_CELLS);
  }
  begin(t, level) { HBFlow.Begin(t, level, this.m, this.phi); }
  step(t, budget) { return HBFlow.Step(t, this.m, this.f, this.cls, this.right, this.up, this.fix, this.pull, this.phi, this.speed, this.list, budget); }
  finish(t) { while (this.step(t, 1000) !== HBFlow.DONE); }
  /// The feng shui rules, once the picture is done; paints straight runs into it. Returns { rule, sev, id, other, line }, worst first.
  advise(t) {
    this.job ??= HBAdvice.NewJob(); this.tmp ??= HBAdvice.NewTmp(); this.found ??= HBAdvice.NewFound();
    HBAdvice.Begin(this.m[HBFlow.LEVEL], this.job); while (!HBAdvice.Step(t, this.m, this.f, this.pull, this.job, this.tmp, this.found));
    HBAdvice.PaintRuns(this.job, this.found, this.m, this.cls, this.right, this.up, this.speed);
    return Array.from({ length: HBAdvice.Count(this.job) }, (_, k) => { const [rule, sev, id, other, ...line] = this.found.subarray(k * HBAdvice.FSTRIDE, (k + 1) * HBAdvice.FSTRIDE); return { rule, sev, id, other, line }; });
  }
  get settled() { return this.m[HBFlow.SETTLED_YET] === 1; }
  /// The way into a room (1..m[ROOMS]; 0 the foot of the stair) as x, y pairs in mm; empty when there is none.
  route(room, max = 200) { const p = new Int32Array(max * 2), n = HBFlow.Route(this.m, this.f, this.pull, this.phi, room, p); return p.subarray(0, n * 2); }
}
