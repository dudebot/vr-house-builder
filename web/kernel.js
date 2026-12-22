// Generated from unity/Assets/HouseBuilder/Core by tools/kernel2js. Do not edit: change the C# and run web/build.sh.
const copy = (s, so, d, dst, n) => { d.set(s.subarray(so, so + n), dst); };

export const HBAdvice = {
  Blocked(t, level, ax, ay, bx, by, skipWall, doors) {
    let end = HBStore.At(t[0]);
    let rx = (bx - ax), ry = (by - ay);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if ((((t[(w + 1 | 0)] !== 2) || (t[(w + 2 | 0)] !== level)) || (t[w] === skipWall))) continue;
      let wx = t[(w + 3 | 0)], wy = t[(w + 4 | 0)], sx = (t[(w + 5 | 0)] - wx), sy = (t[(w + 6 | 0)] - wy);
      let d = ((rx * sy) - (ry * sx));
      if ((d === 0)) continue;
      let u = ((((((wx - ax)) * sy) - (((wy - ay)) * sx))) / d), v = ((((((wx - ax)) * ry) - (((wy - ay)) * rx))) / d);
      if (((((u < 0) || (u > 1)) || (v < 0)) || (v > 1))) continue;
      let at = (v * HBStore.WallLength(t, w));
      let open = false;
      for (let o = 8; ((o < end) && !open); o = (o + 12 | 0)) {
        if (((t[(o + 1 | 0)] !== 3) || (t[(o + 3 | 0)] !== t[w]))) continue;
        let type = t[(o + 8 | 0)];
        if (((type !== 4) && !(((doors === 1) && (type === 0))))) continue;
        if (((at >= t[(o + 4 | 0)]) && (at <= (t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0)))) open = true;
      }
      if (!open) return true;
    }
    return false;
  },
  OpeningMid(t, o, p) {
    let w = HBStore.Find(t, t[(o + 3 | 0)]);
    let len = HBStore.WallLength(t, w);
    let ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    let s = (t[(o + 4 | 0)] + (t[(o + 5 | 0)] * 0.5));
    p[0] = (t[(w + 3 | 0)] + (ux * s));
    p[1] = (t[(w + 4 | 0)] + (uy * s));
    p[2] = (-uy);
    p[3] = ux;
  },
  LSTRIDE: 6,
  RushLines(t, level, list) {
    let n = 0, end = HBStore.At(t[0]);
    let a = new Float64Array(4), b = new Float64Array(4);
    for (let e = 8; (e < end); e = (e + 12 | 0)) {
      if ((((t[(e + 1 | 0)] !== 3) || (t[(e + 2 | 0)] !== level)) || (t[(e + 8 | 0)] !== 1))) continue;
      HBAdvice.OpeningMid(t, e, a);
      for (let o = 8; (o < end); o = (o + 12 | 0)) {
        if ((((t[(o + 1 | 0)] !== 3) || (t[(o + 2 | 0)] !== level)) || (t[(o + 3 | 0)] === t[(e + 3 | 0)]))) continue;
        let type = t[(o + 8 | 0)];
        if (((type !== 3) && (type !== 2))) continue;
        HBAdvice.OpeningMid(t, o, b);
        let dx = (b[0] - a[0]), dy = (b[1] - a[1]), len = Math.sqrt(((dx * dx) + (dy * dy)));
        let square = (Math.abs(((dx * a[2]) + (dy * a[3]))) / len);
        if ((square < 0.86)) continue;
        let k = (((0.5 * t[(HBStore.Find(t, t[(o + 3 | 0)]) + 8 | 0)]) / len) + 0.01);
        let j = (((0.5 * t[(HBStore.Find(t, t[(e + 3 | 0)]) + 8 | 0)]) / len) + 0.01);
        if (HBAdvice.Blocked(t, level, (a[0] + (dx * j)), (a[1] + (dy * j)), (b[0] - (dx * k)), (b[1] - (dy * k)), 0, 1)) continue;
        if ((Math.imul(((n + 1 | 0)), 6) > list.length)) return n;
        let p = Math.imul(n, 6);
        list[p] = t[e];
        list[(p + 1 | 0)] = t[o];
        list[(p + 2 | 0)] = HBGrid.Round(a[0]);
        list[(p + 3 | 0)] = HBGrid.Round(a[1]);
        list[(p + 4 | 0)] = HBGrid.Round(b[0]);
        list[(p + 5 | 0)] = HBGrid.Round(b[1]);
        n++;
      }
    }
    return n;
  },
  SEES_DOOR: 1,
  OUT_OF_LINE: 2,
  WALL_BEHIND: 4,
  NOT_BACK_TO_DOOR: 8,
  ALL: 15,
  Judged(type) {
    return (((type === 0) || (type === 1)) || (type === 2));
  },
  Commanding(t, o) {
    let type = t[(o + 6 | 0)], level = t[(o + 2 | 0)];
    let c = HBStore.Cos(t[(o + 5 | 0)]), s = HBStore.Sin(t[(o + 5 | 0)]);
    let half = (t[(o + 8 | 0)] * 0.5);
    let at = ((type === 0) ? ((-half) + 300) : ((type === 1) ? ((-half) - 350) : (half + 350)));
    let lookX = ((type === 2) ? (-c) : c), lookY = ((type === 2) ? (-s) : s);
    let px = (t[(o + 3 | 0)] + (c * at)), py = (t[(o + 4 | 0)] + (s * at));
    let flags = 0;
    let back = ((type === 0) ? 750 : ((type === 1) ? 1300 : ((half * 2) + 750)));
    let qx = (px - (c * back)), qy = (py - (s * back));
    if (HBAdvice.SolidBetween(t, level, px, py, qx, qy)) flags = (flags | 4);
    let end = HBStore.At(t[0]);
    let sees = false, inLine = false, backTo = false;
    let d = new Float64Array(4);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((t[(q + 1 | 0)] !== 3) || (t[(q + 2 | 0)] !== level)) || (t[(q + 8 | 0)] === 3))) continue;
      HBAdvice.OpeningMid(t, q, d);
      let vx = (d[0] - px), vy = (d[1] - py), dist = Math.sqrt(((vx * vx) + (vy * vy)));
      if ((dist < 1)) continue;
      let stop = (1 - Math.min(0.5, ((((t[(HBStore.Find(t, t[(q + 3 | 0)]) + 8 | 0)] * 0.5) + 20)) / dist)));
      if (HBAdvice.Blocked(t, level, px, py, (px + (vx * stop)), (py + (vy * stop)), t[(q + 3 | 0)], 0)) continue;
      let ahead = ((((vx * lookX) + (vy * lookY))) / dist);
      if ((ahead > (-0.25))) sees = true;
      if ((ahead < (-0.7))) backTo = true;
      let off = (((vx * d[3]) * (-1)) + (vy * d[2]));
      if ((Math.abs(off) < ((t[(q + 5 | 0)] * 0.5) + 150))) inLine = true;
    }
    if (sees) flags = (flags | 1);
    if (!inLine) flags = (flags | 2);
    if (!backTo) flags = (flags | 8);
    return flags;
  },
  SolidBetween(t, level, ax, ay, bx, by) {
    let end = HBStore.At(t[0]);
    let rx = (bx - ax), ry = (by - ay);
    let solid = false;
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if (((t[(w + 1 | 0)] !== 2) || (t[(w + 2 | 0)] !== level))) continue;
      let wx = t[(w + 3 | 0)], wy = t[(w + 4 | 0)], sx = (t[(w + 5 | 0)] - wx), sy = (t[(w + 6 | 0)] - wy);
      let d = ((rx * sy) - (ry * sx));
      if ((d === 0)) continue;
      let u = ((((((wx - ax)) * sy) - (((wy - ay)) * sx))) / d), v = ((((((wx - ax)) * ry) - (((wy - ay)) * rx))) / d);
      if (((((u < 0) || (u > 1)) || (v < 0)) || (v > 1))) continue;
      solid = true;
      let at = (v * HBStore.WallLength(t, w));
      for (let o = 8; (o < end); o = (o + 12 | 0)) if (((((t[(o + 1 | 0)] === 3) && (t[(o + 3 | 0)] === t[w])) && (at >= t[(o + 4 | 0)])) && (at <= (t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0)))) return false;
    }
    return solid;
  },
  CommandText(flag, good) {
    if ((flag === 1)) return (good ? "sees the door" : "cannot see the door");
    if ((flag === 2)) return (good ? "out of the door\u0027s straight line" : "directly in line with the door");
    if ((flag === 4)) return (good ? "solid wall behind" : "no solid wall behind");
    if ((flag === 8)) return (good ? "back is not to the door" : "back is to the door");
    return "";
  },
};

export const HBEdit = {
  OP_PUT: 1,
  OP_DELETE: 2,
  OP_GRID: 3,
  OPSTRIDE: 13,
  MAX_OPS: 200,
  NewBatch(max) {
    return new Int32Array((1 + Math.imul(max, 13) | 0));
  },
  OpAt(i) {
    return (1 + Math.imul(i, 13) | 0);
  },
  Add(ops, op, id, kind, level) {
    let p = (1 + Math.imul(ops[0], 13) | 0);
    if (((p + 13 | 0) > ops.length)) return (-1);
    for (let i = 0; (i < 13); i++) ops[(p + i | 0)] = 0;
    ops[p] = op;
    ops[(p + 1 | 0)] = id;
    ops[(p + 2 | 0)] = kind;
    ops[(p + 3 | 0)] = level;
    ops[0] = (ops[0] + 1 | 0);
    return (p + 1 | 0);
  },
  AddWall(ops, id, level, x0, y0, x1, y1, height, thick, role) {
    let r = HBEdit.Add(ops, 1, id, 2, level);
    if ((r < 0)) return;
    ops[(r + 3 | 0)] = x0;
    ops[(r + 4 | 0)] = y0;
    ops[(r + 5 | 0)] = x1;
    ops[(r + 6 | 0)] = y1;
    ops[(r + 7 | 0)] = height;
    ops[(r + 8 | 0)] = thick;
    ops[(r + 9 | 0)] = role;
  },
  AddOpening(ops, id, level, wall, offset, width, height, sill, type) {
    let r = HBEdit.Add(ops, 1, id, 3, level);
    if ((r < 0)) return;
    ops[(r + 3 | 0)] = wall;
    ops[(r + 4 | 0)] = offset;
    ops[(r + 5 | 0)] = width;
    ops[(r + 6 | 0)] = height;
    ops[(r + 7 | 0)] = sill;
    ops[(r + 8 | 0)] = type;
  },
  AddCopy(ops, t, id) {
    let o = HBStore.Find(t, id);
    if ((o < 0)) return (-1);
    let r = HBEdit.Add(ops, 1, id, 0, 0);
    if ((r >= 0)) copy(t, o, ops, r, 12);
    return r;
  },
  AddDelete(ops, t, id) {
    let end = HBStore.At(t[0]);
    for (let p = 8; (p < end); p = (p + 12 | 0)) if (((t[(p + 1 | 0)] === 3) && (t[(p + 3 | 0)] === id))) if ((HBEdit.Add(ops, 2, t[p], 0, 0) < 0)) return false;
    return (HBEdit.Add(ops, 2, id, 0, 0) >= 0);
  },
  Raw(t, ops) {
    for (let i = 0; (i < ops[0]); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if ((ops[p] === 1)) HBStore.Put(t, ops, (p + 1 | 0));
      else if ((ops[p] === 2)) HBStore.Delete(t, ops[(p + 1 | 0)]);
      else {
        t[3] = ops[((p + 1 | 0) + 3 | 0)];
        t[4] = ops[((p + 2 | 0) + 3 | 0)];
      }
    }
  },
  Apply(t, ops, undo) {
    let n = ops[0];
    if (((((n < 1) || (n > 200)) || ((1 + Math.imul(n, 13) | 0) > ops.length)) || ((1 + Math.imul(n, 13) | 0) > undo.length))) return 15;
    let next = t[1];
    let code = 0;
    for (let i = 0; (i < n); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if (((ops[p] < 1) || (ops[p] > 3))) {
        t[1] = next;
        return 15;
      }
      let id = ops[(p + 1 | 0)];
      if ((ops[p] !== 1)) continue;
      if ((id > 0)) {
        let was = HBStore.Find(t, id);
        if (((id >= next) || (((was >= 0) && (t[(was + 1 | 0)] !== ops[((p + 1 | 0) + 1 | 0)]))))) {
          t[1] = next;
          return ((id >= next) ? 13 : 15);
        }
        continue;
      }
      if ((t[1] > 65000)) {
        t[1] = next;
        return 12;
      }
      let fresh = t[1];
      t[1] = (fresh + 1 | 0);
      ops[(p + 1 | 0)] = fresh;
      if ((id < 0)) for (let j = 0; (j < n); j++) {
        let q = (1 + Math.imul(j, 13) | 0);
        if ((ops[q] !== 1)) continue;
        if ((ops[((q + 1 | 0) + 2 | 0)] === id)) ops[((q + 1 | 0) + 2 | 0)] = fresh;
        if (((ops[((q + 1 | 0) + 1 | 0)] === 3) && (ops[((q + 1 | 0) + 3 | 0)] === id))) ops[((q + 1 | 0) + 3 | 0)] = fresh;
      }
    }
    undo[0] = n;
    let done = 0;
    for (let i = 0; ((i < n) && (code === 0)); i++) {
      let p = (1 + Math.imul(i, 13) | 0), u = (1 + Math.imul((((n - 1 | 0) - i | 0)), 13) | 0);
      for (let k = 0; (k < 13); k++) undo[(u + k | 0)] = 0;
      if ((ops[p] === 3)) {
        let gk = ops[((p + 1 | 0) + 3 | 0)], gs = ops[((p + 2 | 0) + 3 | 0)];
        if (((((gk < 0) || (gk > 1)) || (gs < 10)) || (gs > 2000))) {
          code = 10;
          break;
        }
        undo[u] = 3;
        undo[((u + 1 | 0) + 3 | 0)] = t[3];
        undo[((u + 2 | 0) + 3 | 0)] = t[4];
        t[3] = gk;
        t[4] = gs;
        done++;
        continue;
      }
      let id = ops[(p + 1 | 0)];
      let o = HBStore.Find(t, id);
      if (((ops[p] === 2) && (o < 0))) {
        code = 13;
        break;
      }
      if ((o >= 0)) {
        undo[u] = 1;
        copy(t, o, undo, (u + 1 | 0), 12);
      }
      else {
        undo[u] = 2;
        undo[(u + 1 | 0)] = id;
      }
      if ((ops[p] === 2)) HBStore.Delete(t, id);
      else if (!HBStore.Put(t, ops, (p + 1 | 0))) {
        code = 12;
        break;
      }
      done++;
    }
    for (let i = 0; ((i < n) && (code === 0)); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if ((ops[p] === 3)) continue;
      let id = ops[(p + 1 | 0)];
      let o = HBStore.Find(t, id);
      if ((o < 0)) {
        if (HBRules.InUse(t, id)) code = 11;
        continue;
      }
      code = HBRules.CheckRecord(t, o);
      let kind = t[(o + 1 | 0)];
      if (((code === 0) && (kind === 2))) {
        let end = HBStore.At(t[0]);
        for (let w = 8; ((w < end) && (code === 0)); w = (w + 12 | 0)) if (((t[(w + 1 | 0)] === 3) && (t[(w + 3 | 0)] === id))) code = HBRules.CheckRecord(t, w);
      }
      else if ((((code === 0) && (kind !== 1)) && HBRules.InUse(t, id))) code = 11;
    }
    if ((code !== 0)) {
      for (let i = (n - done | 0); (i < n); i++) {
        let u = (1 + Math.imul(i, 13) | 0);
        if ((undo[u] === 1)) HBStore.Put(t, undo, (u + 1 | 0));
        else if ((undo[u] === 2)) HBStore.Delete(t, undo[(u + 1 | 0)]);
        else {
          t[3] = undo[((u + 1 | 0) + 3 | 0)];
          t[4] = undo[((u + 2 | 0) + 3 | 0)];
        }
      }
      t[1] = next;
      return code;
    }
    t[2] = (t[2] + 1 | 0);
    return 0;
  },
  Expect(t, ops) {
    let e = HBEdit.NewBatch(Math.max(1, ops[0]));
    for (let i = 0; (i < ops[0]); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if (((ops[p] !== 3) && (ops[(p + 1 | 0)] > 0))) HBEdit.AddCopy(e, t, ops[(p + 1 | 0)]);
    }
    return e;
  },
  Untouched(t, ops) {
    for (let i = 0; (i < ops[0]); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      let last = true;
      for (let j = (i + 1 | 0); (j < ops[0]); j++) if (((ops[((1 + Math.imul(j, 13) | 0) + 1 | 0)] === ops[(p + 1 | 0)]) && (((ops[(1 + Math.imul(j, 13) | 0)] === 3)) === ((ops[p] === 3))))) last = false;
      if (!last) continue;
      if ((ops[p] === 3)) {
        if (((t[3] !== ops[((p + 1 | 0) + 3 | 0)]) || (t[4] !== ops[((p + 2 | 0) + 3 | 0)]))) return false;
        continue;
      }
      let o = HBStore.Find(t, ops[(p + 1 | 0)]);
      if ((ops[p] === 2)) {
        if ((o >= 0)) return false;
      }
      else if (((o < 0) || !HBStore.Same(t, o, ops, (p + 1 | 0)))) return false;
    }
    return true;
  },
  ToBytes(ops) {
    let n = ops[0];
    let b = new Uint8Array((2 + Math.imul(n, 53) | 0));
    let pos = HBPack.WriteInt(b, 0, n);
    for (let i = 0; (i < n); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      b[pos] = (ops[p] & 255);
      pos++;
      if ((ops[p] === 1)) pos = HBPack.WriteRecord(b, pos, ops, (p + 1 | 0), 0);
      else if ((ops[p] === 2)) pos = HBPack.WriteInt(b, pos, ops[(p + 1 | 0)]);
      else {
        pos = HBPack.WriteInt(b, pos, ops[((p + 1 | 0) + 3 | 0)]);
        pos = HBPack.WriteInt(b, pos, ops[((p + 2 | 0) + 3 | 0)]);
      }
    }
    let exact = new Uint8Array(pos);
    copy(b, 0, exact, 0, pos);
    return exact;
  },
  FromBytes(b) {
    let none = new Int32Array(1);
    let r = new Int32Array(1);
    let pos = HBPack.ReadInt(b, 0, r);
    if ((((pos < 0) || (r[0] < 1)) || (r[0] > 200))) return none;
    let n = r[0];
    let ops = HBEdit.NewBatch(n);
    for (let i = 0; (i < n); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if ((pos >= b.length)) return none;
      ops[p] = b[pos];
      pos++;
      if ((ops[p] === 1)) {
        pos = HBPack.ReadRecord(b, pos, ops, (p + 1 | 0), 0, r);
        if ((pos < 0)) return none;
      }
      else if ((ops[p] === 2)) {
        pos = HBPack.ReadInt(b, pos, r);
        if ((pos < 0)) return none;
        ops[(p + 1 | 0)] = r[0];
      }
      else if ((ops[p] === 3)) {
        pos = HBPack.ReadInt(b, pos, r);
        if ((pos < 0)) return none;
        ops[((p + 1 | 0) + 3 | 0)] = r[0];
        pos = HBPack.ReadInt(b, pos, r);
        if ((pos < 0)) return none;
        ops[((p + 2 | 0) + 3 | 0)] = r[0];
      }
      else return none;
    }
    if ((pos !== b.length)) return none;
    ops[0] = n;
    return ops;
  },
};

export const HBFlow = {
  MAX_SIDE: 64,
  MAX_CELLS: 4096,
  CELL: 250,
  NX: 0,
  NY: 1,
  OX: 2,
  OY: 3,
  SIZE: 4,
  LEVEL: 5,
  PHASE: 6,
  CURSOR: 7,
  LIVE: 8,
  SWEEPS: 9,
  HEAD: 10,
  SOURCES: 11,
  SINKS: 12,
  REACHED: 13,
  SEALED: 14,
  DEAD: 15,
  RUSH: 16,
  SUBCURSOR: 17,
  SINK_TAIL: 18,
  LIMIT: 19,
  SETTLED_YET: 20,
  ROW: 21,
  META: 24,
  IDLE: 0,
  LINKS: 1,
  WALLS: 2,
  THINGS: 3,
  INDEX: 4,
  REACH: 5,
  OUTSIDE: 6,
  SOLVE: 7,
  SPEED: 8,
  DONE: 9,
  MAX_SWEEPS: 400,
  F_CHANGE: 0,
  F_ENTRY: 1,
  F_ENTRYW: 2,
  FMETA: 4,
  C_OUT: 0,
  C_SEALED: 1,
  C_DEAD: 2,
  C_CALM: 3,
  C_LIVELY: 4,
  C_RUSH: 5,
  DEAD_BELOW: 0.12,
  LIVELY_ABOVE: 1,
  RUSH_ABOVE: 3,
  WINDOW_PULL: 0.08,
  STAIR_PULL: 0.3,
  OVER_RELAX: 1.88,
  SETTLED: 0.0002,
  NewMeta() {
    return new Int32Array(24);
  },
  Begin(t, level, m, phi) {
    let x0 = 0, y0 = 0, x1 = 0, y1 = 0;
    let any = false;
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      let k = t[(o + 1 | 0)];
      if (((k !== 4) || (t[(o + 2 | 0)] !== level))) continue;
      let left = Math.min(t[(o + 3 | 0)], (t[(o + 3 | 0)] + t[(o + 8 | 0)] | 0)), rightmost = Math.max(t[(o + 5 | 0)], (t[(o + 5 | 0)] + t[(o + 9 | 0)] | 0));
      if ((!any || (left < x0))) x0 = left;
      if ((!any || (t[(o + 4 | 0)] < y0))) y0 = t[(o + 4 | 0)];
      if ((!any || (rightmost > x1))) x1 = rightmost;
      if ((!any || (t[(o + 6 | 0)] > y1))) y1 = t[(o + 6 | 0)];
      any = true;
    }
    let span = Math.max((x1 - x0 | 0), (y1 - y0 | 0));
    let size = Math.max(250, ((((span + 750 | 0)) / 61 | 0) + 1 | 0));
    let ox = ((x0 - size | 0) - 7 | 0), oy = ((y0 - size | 0) - 7 | 0);
    let nx = (any ? ((((x1 - ox | 0)) / size | 0) + 2 | 0) : 0), ny = (any ? ((((y1 - oy | 0)) / size | 0) + 2 | 0) : 0);
    if (((((((nx !== m[0]) || (ny !== m[1])) || (ox !== m[2])) || (oy !== m[3])) || (size !== m[4])) || (level !== m[5]))) for (let i = 0; (i < phi.length); i++) phi[i] = 0.5;
    m[0] = nx;
    m[1] = ny;
    m[2] = ox;
    m[3] = oy;
    m[4] = size;
    m[5] = level;
    m[7] = 0;
    m[17] = 0;
    m[21] = 0;
    m[8] = 0;
    m[9] = 0;
    m[11] = 0;
    m[12] = 0;
    m[13] = 0;
    m[14] = 0;
    m[15] = 0;
    m[16] = 0;
    m[19] = 400;
    m[20] = (any ? 0 : 1);
    m[6] = (any ? 1 : 9);
  },
  Draft(m, sweeps) {
    m[19] = sweeps;
  },
  Refine(m, sweeps) {
    if (((m[20] === 1) || (m[6] !== 9))) return;
    m[19] = Math.min(400, (m[9] + sweeps | 0));
    HBFlow.Next(m, 7);
  },
  CentreX(m, i) {
    return (m[2] + ((((i % m[0] | 0) + 0.5)) * m[4]));
  },
  CentreY(m, i) {
    return (m[3] + ((((i / m[0] | 0) + 0.5)) * m[4]));
  },
  CellAt(m, x, y) {
    let ix = (Math.trunc(Math.floor((((x - m[2])) / m[4]))) | 0), iy = (Math.trunc(Math.floor((((y - m[3])) / m[4]))) | 0);
    if (((((ix < 0) || (iy < 0)) || (ix >= m[0])) || (iy >= m[1]))) return (-1);
    return (Math.imul(iy, m[0]) + ix | 0);
  },
  Step(t, m, f, cls, right, up, fix, pull, phi, speed, list, budget) {
    while ((((budget > 0) && (m[6] !== 9)) && (m[6] !== 0))) {
      let ph = m[6];
      if ((ph === 1)) budget = (budget - HBFlow.StepLinks(t, m, cls, right, up, fix, pull, speed, budget) | 0);
      else if ((ph === 2)) budget = (budget - HBFlow.StepWalls(t, m, f, cls, right, up, fix, pull) | 0);
      else if ((ph === 3)) budget = (budget - HBFlow.StepThings(t, m, cls, right, up, fix, pull) | 0);
      else if ((ph === 4)) budget = (budget - HBFlow.StepIndex(m, cls, right, up, fix, speed, list, budget) | 0);
      else if ((ph === 5)) budget = (budget - HBFlow.StepReach(m, cls, right, up, list, budget) | 0);
      else if ((ph === 6)) budget = (budget - HBFlow.StepOutside(m, cls, right, up, speed, list, budget) | 0);
      else if ((ph === 7)) budget = (budget - HBFlow.StepSolve(m, f, right, up, fix, pull, phi, list, budget) | 0);
      else budget = (budget - HBFlow.StepSpeed(m, f, cls, right, up, fix, pull, phi, speed, list) | 0);
    }
    return m[6];
  },
  Next(m, phase) {
    m[6] = phase;
    m[7] = 0;
    m[17] = 0;
    m[21] = 0;
  },
  StepLinks(t, m, cls, right, up, fix, pull, speed, budget) {
    let n = Math.imul(m[0], m[1]);
    if ((m[17] === 0)) {
      let stop0 = Math.min(n, (m[7] + budget | 0));
      for (let i = m[7]; (i < stop0); i++) {
        cls[i] = 0;
        right[i] = 1;
        up[i] = 1;
        fix[i] = 0;
        pull[i] = 0;
        speed[i] = 0;
      }
      let used = (stop0 - m[7] | 0);
      m[7] = stop0;
      if ((stop0 >= n)) {
        m[7] = 8;
        m[17] = 1;
      }
      return (used + 1 | 0);
    }
    let end = HBStore.At(t[0]);
    let pass = m[17], o = m[7];
    let want = ((pass === 1) ? 0 : 1);
    while (((o < end) && !((((t[(o + 1 | 0)] === 4) && (t[(o + 2 | 0)] === m[5])) && (t[(o + 7 | 0)] === want))))) o = (o + 12 | 0);
    if ((o >= end)) {
      if ((pass === 1)) {
        m[17] = 2;
        m[7] = 8;
        return 10;
      }
      HBFlow.Next(m, 2);
      m[7] = 8;
      return 10;
    }
    let nx = m[0], size = m[4], cells = 0;
    let ay = HBFlow.Clamp((((t[(o + 4 | 0)] - m[3] | 0)) / size | 0), 0, (m[1] - 1 | 0)), by = HBFlow.Clamp((((t[(o + 6 | 0)] - m[3] | 0)) / size | 0), 0, (m[1] - 1 | 0));
    let row = Math.max(ay, m[21]);
    for (; ((row <= by) && (cells < budget)); row++) {
      let y = row;
      let cy = (m[3] + (((y + 0.5)) * size));
      if (((cy < t[(o + 4 | 0)]) || (cy > t[(o + 6 | 0)]))) continue;
      let left = HBGeom.FloorEdge(t, o, 0, cy), rightmost = HBGeom.FloorEdge(t, o, 1, cy);
      let ax = HBFlow.Clamp((Math.trunc(((((left - m[2])) / size))) | 0), 0, (nx - 1 | 0)), bx = HBFlow.Clamp((Math.trunc(((((rightmost - m[2])) / size))) | 0), 0, (nx - 1 | 0));
      for (let x = ax; (x <= bx); x++) {
        let cx = (m[2] + (((x + 0.5)) * size));
        if (((cx < left) || (cx > rightmost))) continue;
        let i = (Math.imul(y, nx) + x | 0);
        cells++;
        if ((pass === 2)) {
          cls[i] = 0;
          right[i] = 0;
          up[i] = 0;
          right[(i - 1 | 0)] = 0;
          up[(i - nx | 0)] = 0;
          continue;
        }
        cls[i] = 1;
      }
    }
    if ((row <= by)) {
      m[21] = row;
      m[7] = o;
      return (cells + 5 | 0);
    }
    m[21] = 0;
    m[7] = (o + 12 | 0);
    return (cells + 5 | 0);
  },
  Clamp(v, lo, hi) {
    return ((v < lo) ? lo : ((v > hi) ? hi : v));
  },
  StepWalls(t, m, f, cls, right, up, fix, pull) {
    if ((m[7] === 8)) {
      f[2] = 0;
      f[1] = 0;
    }
    let end = HBStore.At(t[0]);
    let o = m[7];
    while (((o < end) && !(((t[(o + 1 | 0)] === 2) && (t[(o + 2 | 0)] === m[5]))))) o = (o + 12 | 0);
    if ((o >= end)) {
      HBFlow.Next(m, 3);
      m[7] = 8;
      return 10;
    }
    m[7] = (o + 12 | 0);
    let len = HBStore.WallLength(t, o);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)];
    let ux = (((t[(o + 5 | 0)] - x)) / len), uy = (((t[(o + 6 | 0)] - y)) / len);
    let e = ((t[(o + 8 | 0)] * 0.5) + 5);
    let cost = HBFlow.Cut(m, right, up, (x - (ux * e)), (y - (uy * e)), (x + (ux * ((len + e)))), (y + (uy * ((len + e)))), 0, 0, 0, cls, fix, pull);
    let ops = new Int32Array(32);
    let n = HBGeom.WallOpenings(t, t[o], ops);
    for (let i = 0; (i < n); i++) {
      let p = ops[i];
      let a = t[(p + 4 | 0)], w = t[(p + 5 | 0)];
      let ax = (x + (ux * a)), ay = (y + (uy * a)), bx = (x + (ux * ((a + w)))), by = (y + (uy * ((a + w))));
      let hits = HBFlow.Cut(m, right, up, ax, ay, bx, by, 1, 0, 0, cls, fix, pull);
      cost = (cost + (Math.imul(hits, 2) + 10 | 0) | 0);
      if ((hits === 0)) continue;
      let type = t[(p + 8 | 0)];
      let mx = (((ax + bx)) * 0.5), my = (((ay + by)) * 0.5), off = ((t[(o + 8 | 0)] * 0.5) + 300);
      let leftIn = HBGeom.OnFloor(t, m[5], (mx - (uy * off)), (my + (ux * off))), rightIn = HBGeom.OnFloor(t, m[5], (mx + (uy * off)), (my - (ux * off)));
      if ((!leftIn && !rightIn)) continue;
      let side = ((leftIn && rightIn) ? 0 : (leftIn ? 1 : (-1)));
      if (((side === 0) && (type === 3))) continue;
      let share = (w / ((m[4] * hits)));
      let value = ((type === 1) ? 1 : 0);
      let g = ((type === 3) ? 0.08 : 1);
      HBFlow.Cut(m, right, up, ax, ay, bx, by, ((side === 0) ? 2 : ((side === 1) ? 3 : 4)), (share * g), value, cls, fix, pull);
      if ((side === 0)) continue;
      if ((type === 1)) {
        m[11] = (m[11] + 1 | 0);
        f[2] = (f[2] + (w / m[4]));
      }
      else m[12] = (m[12] + 1 | 0);
    }
    return (cost + 20 | 0);
  },
  Cut(m, right, up, ax, ay, bx, by, mode, g, value, cls, fix, pull) {
    let nx = m[0], ny = m[1], size = m[4], hits = 0;
    let ox = (m[2] + (size * 0.5)), oy = (m[3] + (size * 0.5));
    ax = (ax + 0.013);
    bx = (bx + 0.013);
    let dx = (bx - ax), dy = (by - ay);
    let lox = Math.min(ax, bx), hix = Math.max(ax, bx), loy = Math.min(ay, by), hiy = Math.max(ay, by);
    if (((hix > lox) || (hiy > loy))) {
      let r0 = HBFlow.Clamp((Math.trunc(Math.ceil((((loy - oy)) / size))) | 0), 0, ny), r1 = HBFlow.Clamp((Math.trunc(Math.floor((((hiy - oy)) / size))) | 0), (-1), (ny - 1 | 0));
      if ((dy !== 0)) for (let r = r0; (r <= r1); r++) {
        let cx = (ax + (((((oy + Math.imul(r, size)) - ay)) / dy) * dx));
        let c = (Math.trunc(Math.floor((((cx - ox)) / size))) | 0);
        if (((c < 0) || (c >= (nx - 1 | 0)))) continue;
        hits++;
        let i = (Math.imul(r, nx) + c | 0);
        if ((mode === 0)) right[i] = 0;
        else if ((mode === 2)) right[i] = g;
        else if ((mode > 2)) HBFlow.Tie(cls, fix, pull, ((((dy > 0)) === ((mode === 3))) ? i : (i + 1 | 0)), g, value);
      }
      let c0 = HBFlow.Clamp((Math.trunc(Math.ceil((((lox - ox)) / size))) | 0), 0, nx), c1 = HBFlow.Clamp((Math.trunc(Math.floor((((hix - ox)) / size))) | 0), (-1), (nx - 1 | 0));
      if ((dx !== 0)) for (let c = c0; (c <= c1); c++) {
        let cy = (ay + (((((ox + Math.imul(c, size)) - ax)) / dx) * dy));
        let r = (Math.trunc(Math.floor((((cy - oy)) / size))) | 0);
        if (((r < 0) || (r >= (ny - 1 | 0)))) continue;
        hits++;
        let i = (Math.imul(r, nx) + c | 0);
        if ((mode === 0)) up[i] = 0;
        else if ((mode === 2)) up[i] = g;
        else if ((mode > 2)) HBFlow.Tie(cls, fix, pull, ((((dx > 0)) === ((mode === 3))) ? (i + nx | 0) : i), g, value);
      }
    }
    return hits;
  },
  Tie(cls, fix, pull, k, g, value) {
    if ((cls[k] === 0)) return;
    pull[k] = (pull[k] + g);
    fix[k] = (fix[k] + (g * value));
  },
  StepThings(t, m, cls, right, up, fix, pull) {
    let end = HBStore.At(t[0]);
    let o = m[7], nx = m[0], size = m[4];
    while ((((o < end) && (t[(o + 1 | 0)] !== 6)) && (t[(o + 1 | 0)] !== 5))) o = (o + 12 | 0);
    if ((o >= end)) {
      HBFlow.Next(m, 4);
      return 10;
    }
    m[7] = (o + 12 | 0);
    let here = (t[(o + 2 | 0)] === m[5]);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)], halfW, halfD, keep = 1;
    let stair = (t[(o + 1 | 0)] === 5);
    let c, s;
    if (stair) {
      let above = HBGeom.LevelAbove(t, t[(o + 2 | 0)]);
      if ((!here && !(((above >= 0) && (t[above] === m[5]))))) return 10;
      c = HBStore.Cos(t[(o + 5 | 0)]);
      s = HBStore.Sin(t[(o + 5 | 0)]);
      halfW = (t[(o + 6 | 0)] * 0.5);
      halfD = size;
      let at = (here ? ((-halfD) * 0.5) : (t[(o + 7 | 0)] + (halfD * 0.5)));
      x = (x + (c * at));
      y = (y + (s * at));
    }
    else {
      if (!here) return 5;
      c = HBStore.Cos(t[(o + 5 | 0)]);
      s = HBStore.Sin(t[(o + 5 | 0)]);
      halfW = (t[(o + 7 | 0)] * 0.5);
      halfD = (t[(o + 8 | 0)] * 0.5);
      keep = ((t[(o + 9 | 0)] >= 1200) ? 0.05 : 0.45);
    }
    let reach = (halfW + halfD);
    let ax = HBFlow.Clamp((Math.trunc(Math.floor(((((x - reach) - m[2])) / size))) | 0), 0, (nx - 1 | 0)), bx = HBFlow.Clamp((Math.trunc(Math.floor(((((x + reach) - m[2])) / size))) | 0), 0, (nx - 1 | 0));
    let ay = HBFlow.Clamp((Math.trunc(Math.floor(((((y - reach) - m[3])) / size))) | 0), 0, (m[1] - 1 | 0)), by = HBFlow.Clamp((Math.trunc(Math.floor(((((y + reach) - m[3])) / size))) | 0), 0, (m[1] - 1 | 0));
    let hit = 0;
    for (let iy = ay; (iy <= by); iy++) for (let ix = ax; (ix <= bx); ix++) {
      let px = ((m[2] + (((ix + 0.5)) * size)) - x), py = ((m[3] + (((iy + 0.5)) * size)) - y);
      let a = ((px * c) + (py * s)), b = ((py * c) - (px * s));
      if (((((a < (-halfD)) || (a > halfD)) || (b < (-halfW))) || (b > halfW))) continue;
      let i = (Math.imul(iy, nx) + ix | 0);
      if ((cls[i] === 0)) continue;
      hit++;
      if (stair) {
        pull[i] = (pull[i] + 0.15);
        if (!here) fix[i] = (fix[i] + 0.15);
        continue;
      }
      right[i] = (right[i] * keep);
      up[i] = (up[i] * keep);
      if ((ix > 0)) right[(i - 1 | 0)] = (right[(i - 1 | 0)] * keep);
      if ((iy > 0)) up[(i - nx | 0)] = (up[(i - nx | 0)] * keep);
    }
    if ((stair && (hit > 0))) {
      if (here) m[12] = (m[12] + 1 | 0);
      else m[11] = (m[11] + 1 | 0);
    }
    return (Math.imul((((bx - ax | 0) + 1 | 0)), (((by - ay | 0) + 1 | 0))) + 10 | 0);
  },
  StepIndex(m, cls, right, up, fix, speed, list, budget) {
    let nx = m[0], n = Math.imul(nx, m[1]);
    let stop = Math.min(n, (m[7] + budget | 0));
    for (let i = m[7]; (i < stop); i++) {
      if ((cls[i] === 0)) {
        if (((right[i] > 0) && (cls[(i + 1 | 0)] !== 0))) speed[(i + 1 | 0)] = 1;
        if (((up[i] > 0) && (cls[(i + nx | 0)] !== 0))) speed[(i + nx | 0)] = 1;
        right[i] = 0;
        up[i] = 0;
        continue;
      }
      if ((cls[(i + 1 | 0)] === 0)) {
        if ((right[i] > 0)) speed[i] = 1;
        right[i] = 0;
      }
      if ((cls[(i + nx | 0)] === 0)) {
        if ((up[i] > 0)) speed[i] = 1;
        up[i] = 0;
      }
      if ((fix[i] > 0)) {
        cls[i] = 3;
        list[m[8]] = i;
        m[8] = (m[8] + 1 | 0);
      }
    }
    let used = (stop - m[7] | 0);
    m[7] = stop;
    if ((stop >= n)) HBFlow.Next(m, 5);
    return (used + 1 | 0);
  },
  StepReach(m, cls, right, up, list, budget) {
    let nx = m[0], c = m[7], live = m[8], used = 0;
    while (((c < live) && (used < budget))) {
      let i = list[c];
      c++;
      used++;
      if (((right[i] > 0) && (cls[(i + 1 | 0)] === 1))) {
        cls[(i + 1 | 0)] = 3;
        list[live] = (i + 1 | 0);
        live++;
      }
      if (((up[i] > 0) && (cls[(i + nx | 0)] === 1))) {
        cls[(i + nx | 0)] = 3;
        list[live] = (i + nx | 0);
        live++;
      }
      if ((((i > 0) && (right[(i - 1 | 0)] > 0)) && (cls[(i - 1 | 0)] === 1))) {
        cls[(i - 1 | 0)] = 3;
        list[live] = (i - 1 | 0);
        live++;
      }
      if ((((i >= nx) && (up[(i - nx | 0)] > 0)) && (cls[(i - nx | 0)] === 1))) {
        cls[(i - nx | 0)] = 3;
        list[live] = (i - nx | 0);
        live++;
      }
    }
    m[8] = live;
    m[7] = c;
    if ((c >= live)) {
      m[13] = live;
      HBFlow.Next(m, 6);
    }
    return (used + 1 | 0);
  },
  StepOutside(m, cls, right, up, speed, list, budget) {
    let nx = m[0], n = Math.imul(nx, m[1]);
    if ((m[17] === 0)) {
      let stop = Math.min(n, (m[7] + budget | 0)), used0 = (stop - m[7] | 0), tail = m[18];
      if ((m[7] === 0)) tail = m[8];
      for (let i = m[7]; (i < stop); i++) {
        if ((cls[i] === 1)) {
          if ((speed[i] > 0)) {
            cls[i] = 0;
            list[tail] = i;
            tail++;
          }
          else m[14] = (m[14] + 1 | 0);
        }
        speed[i] = 0;
      }
      m[18] = tail;
      m[7] = stop;
      if ((stop >= n)) {
        m[17] = 1;
        m[7] = m[8];
      }
      return (used0 + 1 | 0);
    }
    let c = m[7], end = m[18], used = 0, first = end;
    while (((c < end) && (used < budget))) {
      let i = list[c];
      c++;
      used++;
      if (((right[i] > 0) && (cls[(i + 1 | 0)] === 1))) {
        cls[(i + 1 | 0)] = 0;
        list[end] = (i + 1 | 0);
        end++;
      }
      if (((up[i] > 0) && (cls[(i + nx | 0)] === 1))) {
        cls[(i + nx | 0)] = 0;
        list[end] = (i + nx | 0);
        end++;
      }
      if ((((i > 0) && (right[(i - 1 | 0)] > 0)) && (cls[(i - 1 | 0)] === 1))) {
        cls[(i - 1 | 0)] = 0;
        list[end] = (i - 1 | 0);
        end++;
      }
      if ((((i >= nx) && (up[(i - nx | 0)] > 0)) && (cls[(i - nx | 0)] === 1))) {
        cls[(i - nx | 0)] = 0;
        list[end] = (i - nx | 0);
        end++;
      }
    }
    m[7] = c;
    m[18] = end;
    m[14] = (m[14] - ((end - first | 0)) | 0);
    if ((c >= end)) HBFlow.Next(m, 7);
    return (used + 1 | 0);
  },
  StepSolve(m, f, right, up, fix, pull, phi, list, budget) {
    let nx = m[0], live = m[8], c = m[7];
    let stop = Math.min(live, (c + budget | 0));
    let used = (stop - c | 0);
    let worst = ((c === 0) ? 0 : f[0]);
    for (; (c < stop); c++) {
      let i = list[c];
      let r = right[i], u = up[i], l = right[(i - 1 | 0)], d = up[(i - nx | 0)], old = phi[i];
      let sum = ((((r + u) + l) + d) + pull[i]);
      if ((sum <= 0)) continue;
      let v = (((((((r * phi[(i + 1 | 0)]) + (u * phi[(i + nx | 0)])) + (l * phi[(i - 1 | 0)])) + (d * phi[(i - nx | 0)])) + fix[i])) / sum);
      let step = (((v - old)) * 1.88);
      phi[i] = (old + step);
      if ((step < 0)) step = (-step);
      if ((step > worst)) worst = step;
    }
    f[0] = worst;
    m[7] = c;
    if ((c >= live)) {
      m[7] = 0;
      m[9] = (m[9] + 1 | 0);
      if (((worst < 0.0002) || (m[9] >= 400))) m[20] = 1;
      if (((m[20] === 1) || (m[9] >= m[19]))) HBFlow.Next(m, 8);
    }
    return (used + 1 | 0);
  },
  StepSpeed(m, f, cls, right, up, fix, pull, phi, speed, list) {
    let nx = m[0], live = m[8], c = m[7];
    let stop = Math.min(live, (c + 200 | 0)), used = (stop - c | 0);
    if ((m[17] === 0)) {
      if ((c === 0)) {
        f[1] = 0;
        m[15] = 0;
        m[16] = 0;
      }
      for (; (c < stop); c++) {
        let i = list[c];
        let p = phi[i];
        let a = (right[i] * ((p - phi[(i + 1 | 0)]))), b = (right[(i - 1 | 0)] * ((phi[(i - 1 | 0)] - p)));
        let g = (up[i] * ((p - phi[(i + nx | 0)]))), h = (up[(i - nx | 0)] * ((phi[(i - nx | 0)] - p)));
        let x = (((a + b)) * 0.5), y = (((g + h)) * 0.5);
        let s = Math.sqrt(((x * x) + (y * y)));
        let through = ((pull[i] * p) - fix[i]);
        if ((through < 0)) {
          f[1] = (f[1] - through);
          through = (-through);
        }
        speed[i] = Math.max(s, (through * 0.5));
      }
      m[7] = c;
      if ((c >= live)) {
        m[7] = 0;
        m[17] = 1;
      }
      return (used + 1 | 0);
    }
    let even = (f[1] / Math.sqrt(Math.max(1, m[13])));
    for (; (c < stop); c++) {
      let i = list[c];
      let s = ((even > 1E-07) ? (speed[i] / even) : 0);
      speed[i] = s;
      cls[i] = ((s < 0.12) ? 2 : ((s < 1) ? 3 : ((s < 3) ? 4 : 5)));
      if ((s < 0.12)) m[15] = (m[15] + 1 | 0);
      if ((s >= 3)) m[16] = (m[16] + 1 | 0);
    }
    m[7] = c;
    if ((c >= live)) m[6] = 9;
    return (used + 1 | 0);
  },
  Trace(m, cls, right, up, phi, x, y, path) {
    let nx = m[0], n = 0, max = (path.length / 2 | 0);
    let step = (m[4] * 0.5);
    while ((n < max)) {
      path[Math.imul(n, 2)] = HBGrid.Round(x);
      path[(Math.imul(n, 2) + 1 | 0)] = HBGrid.Round(y);
      n++;
      let i = HBFlow.CellAt(m, x, y);
      if (((i < 0) || (cls[i] < 2))) break;
      let p = phi[i];
      let tx = ((((x - m[2])) / m[4]) - (i % nx | 0)), ty = ((((y - m[3])) / m[4]) - (i / nx | 0));
      let vx = (((right[i] * ((p - phi[(i + 1 | 0)]))) * tx) + ((right[(i - 1 | 0)] * ((phi[(i - 1 | 0)] - p))) * ((1 - tx))));
      let vy = (((up[i] * ((p - phi[(i + nx | 0)]))) * ty) + ((up[(i - nx | 0)] * ((phi[(i - nx | 0)] - p))) * ((1 - ty))));
      let s = Math.sqrt(((vx * vx) + (vy * vy)));
      if ((s < 1E-07)) break;
      x = (x + ((vx / s) * step));
      y = (y + ((vy / s) * step));
      let j = HBFlow.CellAt(m, x, y);
      if (((j < 0) || (cls[j] < 2))) break;
    }
    return n;
  },
};

export const HBFrame = {
  PLY: 38,
  SPACING: 406,
  MAX_PANEL: 3658,
  MIN_PANEL: 610,
  R_BOTTOM: 0,
  R_TOP: 1,
  R_CAP: 2,
  R_STUD: 3,
  R_END: 4,
  R_KING: 5,
  R_JACK: 6,
  R_HEADER: 7,
  R_SILL: 8,
  R_CRIPPLE: 9,
  R_BACKER: 10,
  R_FLAT: 11,
  MSTRIDE: 10,
  M_PANEL: 0,
  M_ROLE: 1,
  M_X: 2,
  M_Z: 3,
  M_LEN: 4,
  M_LYING: 5,
  M_FACE: 6,
  M_DEPTH: 7,
  M_OPENING: 8,
  M_PLIES: 9,
  I_START: 0,
  I_END: 1,
  I_PANELS: 2,
  I_DEPTH: 3,
  I_STUD: 4,
  I_PROBLEM: 5,
  I_SEAMS: 8,
  INFO: 40,
  P_NONE: 0,
  P_HEADROOM: 1,
  P_ANGLE: 2,
  P_CROWDED: 4,
  P_LONG: 8,
  P_SHIM: 16,
  RoleName(role) {
    switch (role) {
      case 0:
        return "bottom plate";
      case 1:
        return "top plate";
      case 2:
        return "cap plate";
      case 3:
        return "stud";
      case 4:
        return "end stud";
      case 5:
        return "king stud";
      case 6:
        return "jack stud";
      case 7:
        return "header";
      case 8:
        return "sill";
      case 9:
        return "cripple";
      case 10:
        return "backer";
      case 11:
        return "header plate";
      default:
        return "";
    }
  },
  Depth(thickness) {
    return ((thickness >= 150) ? 140 : 89);
  },
  HeaderDepth(width) {
    return ((width <= 1200) ? 140 : ((width <= 1800) ? 184 : ((width <= 2400) ? 235 : 286)));
  },
  CarriesOn(t, o, px, py) {
    let len = HBStore.WallLength(t, o);
    let ux = (((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0)) / len), uy = (((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0)) / len);
    let end = HBStore.At(t[0]);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if ((((w === o) || (t[(w + 1 | 0)] !== 2)) || (t[(w + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      let wl = HBStore.WallLength(t, w);
      let sin = ((((ux * ((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0))) - (uy * ((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0))))) / wl);
      if (((sin > 0.05) || (sin < (-0.05)))) continue;
      for (let e = 0; (e < 2); e++) {
        let dx = (t[(w + (((e === 0) ? 3 : 5)) | 0)] - px | 0), dy = (t[(w + (((e === 0) ? 4 : 6)) | 0)] - py | 0);
        if (((((dx <= 10) && (dx >= (-10))) && (dy <= 10)) && (dy >= (-10)))) return t[w];
      }
    }
    return 0;
  },
  EndShift(t, o, which, info) {
    let px = t[(o + (((which === 0) ? 3 : 5)) | 0)], py = t[(o + (((which === 0) ? 4 : 6)) | 0)];
    let len = HBStore.WallLength(t, o), way = ((which === 0) ? (-1) : 1);
    let vx = ((way * ((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0))) / len), vy = ((way * ((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0))) / len);
    let end = HBStore.At(t[0]), shift = 0;
    let partner = HBFrame.CarriesOn(t, o, px, py);
    let rank = ((partner > 0) ? Math.min(partner, t[o]) : t[o]);
    let s = new Float64Array(1);
    let cut = false;
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if ((((w === o) || (t[(w + 1 | 0)] !== 2)) || (t[(w + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      let wl = HBStore.WallLength(t, w);
      let wx = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / wl), wy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / wl);
      let sin = ((vx * wy) - (vy * wx));
      if (((sin < 0.05) && (sin > (-0.05)))) continue;
      if ((HBRules.WallDistance(t, w, px, py, s) > ((HBFrame.Depth(t[(w + 8 | 0)]) * 0.5) + 1))) continue;
      let steep = Math.abs(sin);
      if ((steep < 0.99)) info[5] = (info[5] | 2);
      let ahead = ((((((t[(w + 3 | 0)] - px | 0)) * wy) - (((t[(w + 4 | 0)] - py | 0)) * wx))) / sin);
      let half = ((HBFrame.Depth(t[(w + 8 | 0)]) * 0.5) / steep);
      let through = false;
      if (((s[0] < 60) || (s[0] > (wl - 60)))) {
        let e = ((s[0] < 60) ? 0 : 1);
        let other = HBFrame.CarriesOn(t, w, t[(w + (((e === 0) ? 3 : 5)) | 0)], t[(w + (((e === 0) ? 4 : 6)) | 0)]);
        if ((partner > 0)) through = ((other === 0) || (rank < Math.min(other, t[w])));
        else through = ((other === 0) && (t[o] < t[w]));
      }
      if (through) {
        if ((!cut && (partner === 0))) shift = Math.max(shift, HBGrid.Round((ahead + half)));
        continue;
      }
      let back = HBGrid.Round((ahead - half));
      shift = (cut ? Math.min(shift, back) : back);
      cut = true;
    }
    return shift;
  },
  Emit(m, n, panel, role, x, z, len, lying, face, depth, opening, plies) {
    let p = Math.imul(n, 10);
    if ((((p + 10 | 0) > m.length) || (len < 10))) return n;
    m[p] = panel;
    m[(p + 1 | 0)] = role;
    m[(p + 2 | 0)] = x;
    m[(p + 3 | 0)] = z;
    m[(p + 4 | 0)] = len;
    m[(p + 5 | 0)] = lying;
    m[(p + 6 | 0)] = face;
    m[(p + 7 | 0)] = depth;
    m[(p + 8 | 0)] = opening;
    m[(p + 9 | 0)] = plies;
    return (n + 1 | 0);
  },
  FrameWall(t, o, m, info) {
    for (let i = 0; (i < 40); i++) info[i] = 0;
    let height = t[(o + 7 | 0)], depth = HBFrame.Depth(t[(o + 8 | 0)]);
    let start = (-HBFrame.EndShift(t, o, 0, info) | 0);
    let stop = (HBGrid.Round(HBStore.WallLength(t, o)) + HBFrame.EndShift(t, o, 1, info) | 0);
    let stud = (height - 114 | 0), under = (height - 76 | 0);
    info[0] = start;
    info[1] = stop;
    info[3] = depth;
    info[4] = stud;
    let ops = new Int32Array(32);
    let count = HBGeom.WallOpenings(t, t[o], ops);
    let panels = HBFrame.Seams(t, ops, count, start, stop, info);
    info[2] = panels;
    let taken = new Int32Array(400);
    let used = 0, n = 0;
    for (let k = 0; (k < panels); k++) {
      let a = info[(8 + k | 0)], b = info[((8 + k | 0) + 1 | 0)];
      n = HBFrame.Emit(m, n, k, 1, a, under, (b - a | 0), 1, 38, depth, 0, 1);
      n = HBFrame.Emit(m, n, k, 4, a, 38, stud, 0, 38, depth, 0, 1);
      n = HBFrame.Emit(m, n, k, 4, (b - 38 | 0), 38, stud, 0, 38, depth, 0, 1);
      used = HBFrame.Take(taken, used, a, (a + 38 | 0));
      used = HBFrame.Take(taken, used, (b - 38 | 0), b);
      let from = a;
      for (let i = 0; (i < count); i++) {
        let p = ops[i], x = t[(p + 4 | 0)], w = t[(p + 5 | 0)];
        if ((((t[(p + 7 | 0)] > 0) || (x < a)) || ((x + w | 0) > b))) continue;
        n = HBFrame.Emit(m, n, k, 0, from, 0, (x - from | 0), 1, 38, depth, 0, 1);
        from = (x + w | 0);
      }
      n = HBFrame.Emit(m, n, k, 0, from, 0, (b - from | 0), 1, 38, depth, 0, 1);
    }
    let cap = start;
    while ((cap < stop)) {
      let to = (((stop - cap | 0) <= 3658) ? stop : (cap + 3658 | 0));
      for (let k = 1; (k < panels); k++) if (((Math.abs((info[(8 + k | 0)] - to | 0)) < 610) && (to !== stop))) to = (info[(8 + k | 0)] - 610 | 0);
      n = HBFrame.Emit(m, n, HBFrame.PanelAt(info, cap), 2, cap, (height - 38 | 0), (to - cap | 0), 1, 38, depth, 0, 1);
      cap = to;
    }
    for (let i = 0; (i < count); i++) {
      let p = ops[i], id = t[p], x = t[(p + 4 | 0)], w = t[(p + 5 | 0)];
      let sill = t[(p + 7 | 0)], head = (sill + t[(p + 6 | 0)] | 0), k = HBFrame.PanelAt(info, (x + (w / 2 | 0) | 0));
      let hd = HBFrame.HeaderDepth(w), room = (under - head | 0);
      if ((((x - 76 | 0) < info[(8 + k | 0)]) || (((x + w | 0) + 76 | 0) > info[((8 + k | 0) + 1 | 0)]))) info[5] = (info[5] | 4);
      if ((room < 89)) {
        info[5] = (info[5] | 1);
        hd = room;
      }
      else if ((room < hd)) {
        info[5] = (info[5] | 1);
        hd = 89;
      }
      n = HBFrame.Upright(m, n, taken, used, k, 5, (x - 76 | 0), 38, stud, depth, id);
      n = HBFrame.Upright(m, n, taken, used, k, 5, ((x + w | 0) + 38 | 0), 38, stud, depth, id);
      used = HBFrame.Take(taken, used, (x - 76 | 0), ((x + w | 0) + 76 | 0));
      n = HBFrame.Emit(m, n, k, 6, (x - 38 | 0), 38, (head - 38 | 0), 0, 38, depth, id, 1);
      n = HBFrame.Emit(m, n, k, 6, (x + w | 0), 38, (head - 38 | 0), 0, 38, depth, id, 1);
      if ((hd >= 10)) n = HBFrame.Emit(m, n, k, 7, (x - 38 | 0), head, (w + 76 | 0), 1, hd, depth, id, ((depth > 100) ? 3 : 2));
      let above = (head + hd | 0);
      let plate = ((under - above | 0) >= 151);
      if (plate) {
        n = HBFrame.Emit(m, n, k, 11, (x - 38 | 0), above, (w + 76 | 0), 1, 38, depth, id, 1);
        above = (above + 38 | 0);
      }
      else while (((under - above | 0) >= 38)) {
        n = HBFrame.Emit(m, n, k, 11, (x - 38 | 0), above, (w + 76 | 0), 1, 38, depth, id, 1);
        above = (above + 38 | 0);
      }
      if ((!plate && (under > above))) info[5] = (info[5] | 16);
      let below = (sill > 86);
      if (below) n = HBFrame.Emit(m, n, k, 8, x, (sill - 38 | 0), w, 1, 38, depth, id, 1);
      for (let s = HBFrame.Layout(start, (x - 38 | 0)); (s < (x + w | 0)); s = (s + 406 | 0)) {
        if ((plate && (s >= x))) n = HBFrame.Emit(m, n, k, 9, s, above, (under - above | 0), 0, 38, depth, id, 1);
        if (((below && (s >= (x + 38 | 0))) && ((s + 76 | 0) <= (x + w | 0)))) n = HBFrame.Emit(m, n, k, 9, s, 38, (sill - 76 | 0), 0, 38, depth, id, 1);
      }
      if (below) {
        n = HBFrame.Emit(m, n, k, 9, x, 38, (sill - 76 | 0), 0, 38, depth, id, 1);
        n = HBFrame.Emit(m, n, k, 9, ((x + w | 0) - 38 | 0), 38, (sill - 76 | 0), 0, 38, depth, id, 1);
      }
    }
    for (let s = HBFrame.Layout(start, start); ((s + 38 | 0) <= stop); s = (s + 406 | 0)) {
      let at = s;
      for (let i = 0; (i < used); i++) {
        let a = taken[Math.imul(i, 2)], b = taken[(Math.imul(i, 2) + 1 | 0)];
        if (((s >= b) || (a >= (s + 38 | 0)))) continue;
        if ((s < a)) at = (a - 38 | 0);
        else if (((s + 38 | 0) > b)) at = b;
        if ((at !== s)) break;
      }
      if ((((at < start) || ((at + 38 | 0) > stop)) || !HBFrame.Free(taken, used, at, (at + 38 | 0)))) continue;
      n = HBFrame.Emit(m, n, HBFrame.PanelAt(info, (at + 19 | 0)), 3, at, 38, stud, 0, 38, depth, 0, 1);
      used = HBFrame.Take(taken, used, at, (at + 38 | 0));
    }
    return HBFrame.Backers(t, o, m, n, info, taken, used, stud, depth);
  },
  Layout(start, x) {
    let s = ((start + 406 | 0) - 19 | 0);
    while ((s < x)) s = (s + 406 | 0);
    return s;
  },
  Take(taken, used, a, b) {
    if (((Math.imul(used, 2) + 1 | 0) >= taken.length)) return used;
    taken[Math.imul(used, 2)] = a;
    taken[(Math.imul(used, 2) + 1 | 0)] = b;
    return (used + 1 | 0);
  },
  Free(taken, used, a, b) {
    for (let i = 0; (i < used); i++) if (((a < taken[(Math.imul(i, 2) + 1 | 0)]) && (taken[Math.imul(i, 2)] < b))) return false;
    return true;
  },
  Upright(m, n, taken, used, panel, role, x, z, len, depth, opening) {
    if (!HBFrame.Free(taken, used, x, (x + 38 | 0))) return n;
    return HBFrame.Emit(m, n, panel, role, x, z, len, 0, 38, depth, opening, 1);
  },
  PanelAt(info, x) {
    let k = 0;
    while (((k < (info[2] - 1 | 0)) && (x >= info[((8 + k | 0) + 1 | 0)]))) k++;
    return k;
  },
  Backers(t, o, m, n, info, taken, used, stud, depth) {
    let end = HBStore.At(t[0]);
    let len = HBStore.WallLength(t, o);
    let s = new Float64Array(1);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if ((((w === o) || (t[(w + 1 | 0)] !== 2)) || (t[(w + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      for (let e = 0; (e < 2); e++) {
        let d = HBRules.WallDistance(t, o, t[(w + (((e === 0) ? 3 : 5)) | 0)], t[(w + (((e === 0) ? 4 : 6)) | 0)], s);
        if ((((d > ((depth * 0.5) + 1)) || (s[0] < 60)) || (s[0] > (len - 60)))) continue;
        let half = (HBFrame.Depth(t[(w + 8 | 0)]) / 2 | 0);
        for (let side = 0; (side < 2); side++) {
          let x = (HBGrid.Round(s[0]) + (((side === 0) ? ((-half | 0) - 19 | 0) : (half - 19 | 0))) | 0);
          if ((((x < info[0]) || ((x + 38 | 0) > info[1])) || !HBFrame.Free(taken, used, x, (x + 38 | 0)))) continue;
          n = HBFrame.Emit(m, n, HBFrame.PanelAt(info, (x + 19 | 0)), 10, x, 38, stud, 0, 38, depth, 0, 1);
          used = HBFrame.Take(taken, used, x, (x + 38 | 0));
        }
      }
    }
    return n;
  },
  Seams(t, ops, count, start, stop, info) {
    let k = 0, a = start;
    info[8] = start;
    while ((((stop - a | 0) > 3658) && (k < 30))) {
      let b = (a + 3658 | 0);
      if (((stop - b | 0) < 610)) b = (stop - 610 | 0);
      for (let i = (count - 1 | 0); (i >= 0); i--) {
        let x = (t[(ops[i] + 4 | 0)] - 114 | 0), y = ((t[(ops[i] + 4 | 0)] + t[(ops[i] + 5 | 0)] | 0) + 114 | 0);
        if (((b > x) && (b < y))) b = x;
      }
      if (((b - a | 0) < 610)) {
        b = (a + 610 | 0);
        for (let i = 0; (i < count); i++) {
          let x = (t[(ops[i] + 4 | 0)] - 114 | 0), y = ((t[(ops[i] + 4 | 0)] + t[(ops[i] + 5 | 0)] | 0) + 114 | 0);
          if (((b > x) && (b < y))) b = y;
        }
      }
      if (((stop - b | 0) < 610)) break;
      if (((b - a | 0) > 3658)) info[5] = (info[5] | 8);
      k++;
      info[(8 + k | 0)] = b;
      a = b;
    }
    if (((stop - a | 0) > 3658)) info[5] = (info[5] | 8);
    k++;
    info[(8 + k | 0)] = stop;
    return k;
  },
  StudBoxes(t, o, m, members, b, n) {
    let len = HBStore.WallLength(t, o);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)];
    let ux = (((t[(o + 5 | 0)] - x)) / len), uy = (((t[(o + 6 | 0)] - y)) / len);
    let z = HBGeom.Elevation(t, t[(o + 2 | 0)]);
    for (let i = 0; (i < members); i++) {
      let q = Math.imul(i, 10), p = Math.imul(n, 11);
      if (((p + 11 | 0) > b.length)) return n;
      let along = ((m[(q + 5 | 0)] === 1) ? m[(q + 4 | 0)] : m[(q + 6 | 0)]), tall = ((m[(q + 5 | 0)] === 1) ? m[(q + 6 | 0)] : m[(q + 4 | 0)]);
      let a = m[(q + 2 | 0)], e = (a + along | 0);
      b[p] = 0;
      b[(p + 1 | 0)] = 2;
      b[(p + 2 | 0)] = t[o];
      b[(p + 3 | 0)] = HBGrid.Round((x + (ux * a)));
      b[(p + 4 | 0)] = HBGrid.Round((y + (uy * a)));
      b[(p + 5 | 0)] = (z + m[(q + 3 | 0)] | 0);
      b[(p + 6 | 0)] = HBGrid.Round((x + (ux * e)));
      b[(p + 7 | 0)] = HBGrid.Round((y + (uy * e)));
      b[(p + 8 | 0)] = ((z + m[(q + 3 | 0)] | 0) + tall | 0);
      b[(p + 9 | 0)] = m[(q + 7 | 0)];
      b[(p + 10 | 0)] = ((m[(q + 1 | 0)] === 7) ? 17 : ((m[(q + 5 | 0)] === 1) ? 18 : 16));
      n++;
    }
    return n;
  },
};

export const HBGeom = {
  BAR: 0,
  ROD: 1,
  BSTRIDE: 11,
  B_SHAPE: 0,
  B_KIND: 1,
  B_ID: 2,
  B_X0: 3,
  B_Y0: 4,
  B_Z0: 5,
  B_X1: 6,
  B_Y1: 7,
  B_Z1: 8,
  B_WIDTH: 9,
  B_MAT: 10,
  M_INTERIOR: 0,
  M_EXTERIOR: 1,
  M_FLOOR: 2,
  M_STAIR: 3,
  M_GLASS: 4,
  M_DOOR: 5,
  M_ENTRY: 6,
  M_FURNITURE: 7,
  M_CABLE: 8,
  M_DEVICE: 9,
  M_LIGHT: 10,
  M_PANEL: 11,
  M_COLD: 12,
  M_HOT: 13,
  M_DRAIN: 14,
  M_VENT: 15,
  M_STUD: 16,
  M_HEADER: 17,
  M_PLATE: 18,
  MATERIALS: 19,
  Emit(b, n, shape, kind, id, x0, y0, z0, x1, y1, z1, width, mat) {
    let p = Math.imul(n, 11);
    if (((p + 11 | 0) > b.length)) return n;
    b[p] = shape;
    b[(p + 1 | 0)] = kind;
    b[(p + 2 | 0)] = id;
    b[(p + 3 | 0)] = HBGrid.Round(x0);
    b[(p + 4 | 0)] = HBGrid.Round(y0);
    b[(p + 5 | 0)] = z0;
    b[(p + 6 | 0)] = HBGrid.Round(x1);
    b[(p + 7 | 0)] = HBGrid.Round(y1);
    b[(p + 8 | 0)] = z1;
    b[(p + 9 | 0)] = width;
    b[(p + 10 | 0)] = mat;
    return (n + 1 | 0);
  },
  Elevation(t, level) {
    let o = HBStore.Find(t, level);
    return ((o < 0) ? 0 : t[(o + 3 | 0)]);
  },
  LevelAbove(t, level) {
    let z = HBGeom.Elevation(t, level), best = (-1);
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if ((((t[(o + 1 | 0)] === 1) && (t[(o + 3 | 0)] > z)) && (((best < 0) || (t[(o + 3 | 0)] < t[(best + 3 | 0)]))))) best = o;
    return best;
  },
  LevelBelow(t, level) {
    let z = HBGeom.Elevation(t, level), best = (-1);
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if ((((t[(o + 1 | 0)] === 1) && (t[(o + 3 | 0)] < z)) && (((best < 0) || (t[(o + 3 | 0)] > t[(best + 3 | 0)]))))) best = o;
    return best;
  },
  LowestLevel(t) {
    let best = (-1), end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if (((t[(o + 1 | 0)] === 1) && (((best < 0) || (t[(o + 3 | 0)] < t[(best + 3 | 0)]))))) best = o;
    return ((best < 0) ? 0 : t[best]);
  },
  StairRise(t, o) {
    let up = HBGeom.LevelAbove(t, t[(o + 2 | 0)]);
    let here = HBStore.Find(t, t[(o + 2 | 0)]);
    if ((up >= 0)) return (t[(up + 3 | 0)] - t[(here + 3 | 0)] | 0);
    return (t[(here + 4 | 0)] + 300 | 0);
  },
  StairHasVoid(t, o) {
    let up = HBGeom.LevelAbove(t, t[(o + 2 | 0)]);
    if ((up < 0)) return true;
    let run = (t[(o + 7 | 0)] * 0.7);
    return !HBGeom.OnFloor(t, t[up], (t[(o + 3 | 0)] + (run * HBStore.Cos(t[(o + 5 | 0)]))), (t[(o + 4 | 0)] + (run * HBStore.Sin(t[(o + 5 | 0)]))));
  },
  FloorEdge(t, o, side, y) {
    let k = (((y - t[(o + 4 | 0)])) / ((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0)));
    return (t[(o + (((side === 0) ? 3 : 5)) | 0)] + (k * t[(o + (((side === 0) ? 8 : 9)) | 0)]));
  },
  OnFloor(t, level, x, y) {
    let on = false;
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if (((t[(o + 1 | 0)] !== 4) || (t[(o + 2 | 0)] !== level))) continue;
      if (((((y < t[(o + 4 | 0)]) || (y > t[(o + 6 | 0)])) || (x < HBGeom.FloorEdge(t, o, 0, y))) || (x > HBGeom.FloorEdge(t, o, 1, y)))) continue;
      if ((t[(o + 7 | 0)] === 1)) return false;
      on = true;
    }
    return on;
  },
  RecordBoxes(t, o, b, n) {
    let kind = t[(o + 1 | 0)], id = t[o];
    if (((kind === 1) || (kind === 3))) return n;
    let z = HBGeom.Elevation(t, t[(o + 2 | 0)]);
    if ((kind === 2)) return HBGeom.WallBoxes(t, o, b, n, z);
    if ((kind === 4)) return HBGeom.FloorBoxes(t, o, b, n, z);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)];
    if ((kind === 5)) {
      let steps = t[(o + 8 | 0)], rise = HBGeom.StairRise(t, o), run = t[(o + 7 | 0)];
      let c = HBStore.Cos(t[(o + 5 | 0)]), s = HBStore.Sin(t[(o + 5 | 0)]);
      let treads = (steps - 1 | 0);
      for (let i = 0; (i < treads); i++) {
        let a = ((run * i) / treads), e = ((run * ((i + 1 | 0))) / treads);
        let top = (z + (Math.imul(rise, ((i + 1 | 0))) / steps | 0) | 0);
        n = HBGeom.Emit(b, n, 0, kind, id, (x + (a * c)), (y + (a * s)), (((top - 180 | 0) < z) ? z : (top - 180 | 0)), (x + (e * c)), (y + (e * s)), top, t[(o + 6 | 0)], 3);
      }
      return n;
    }
    if ((kind === 6)) {
      let c = HBStore.Cos(t[(o + 5 | 0)]), s = HBStore.Sin(t[(o + 5 | 0)]), h = (t[(o + 8 | 0)] * 0.5);
      return HBGeom.Emit(b, n, 0, kind, id, (x - (h * c)), (y - (h * s)), z, (x + (h * c)), (y + (h * s)), (z + t[(o + 9 | 0)] | 0), t[(o + 7 | 0)], 7);
    }
    let type = t[(o + 9 | 0)], z0 = (z + t[(o + 5 | 0)] | 0);
    if (((kind === 7) && (type !== 0))) {
      let size = ((type === 4) ? 400 : ((type === 3) ? 200 : 90));
      let tall = ((type === 4) ? 700 : ((type === 3) ? 60 : 120));
      let mat = ((type === 4) ? 11 : ((type === 3) ? 10 : 9));
      return HBGeom.Emit(b, n, 0, kind, id, (x - (size * 0.5)), y, (z0 - (tall / 2 | 0) | 0), (x + (size * 0.5)), y, (z0 + (tall / 2 | 0) | 0), size, mat);
    }
    let width = ((kind === 7) ? 14 : t[(o + 10 | 0)]);
    let m = ((kind === 7) ? 8 : (12 + type | 0));
    return HBGeom.Emit(b, n, 1, kind, id, x, y, z0, t[(o + 6 | 0)], t[(o + 7 | 0)], (z + t[(o + 8 | 0)] | 0), width, m);
  },
  WallOpenings(t, wall, list) {
    let n = 0;
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if ((((t[(o + 1 | 0)] !== 3) || (t[(o + 3 | 0)] !== wall)) || (n >= list.length))) continue;
      let i = n;
      while (((i > 0) && (t[(list[(i - 1 | 0)] + 4 | 0)] > t[(o + 4 | 0)]))) {
        list[i] = list[(i - 1 | 0)];
        i--;
      }
      list[i] = o;
      n++;
    }
    return n;
  },
  WallBoxes(t, o, b, n, z) {
    let ops = new Int32Array(32);
    let id = t[o], count = HBGeom.WallOpenings(t, id, ops);
    let len = HBStore.WallLength(t, o);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)];
    let ux = (((t[(o + 5 | 0)] - x)) / len), uy = (((t[(o + 6 | 0)] - y)) / len);
    let thick = t[(o + 8 | 0)], top = (z + t[(o + 7 | 0)] | 0);
    let mat = ((t[(o + 9 | 0)] === 1) ? 1 : 0);
    let from = ((-thick | 0) * 0.5);
    for (let i = 0; (i < count); i++) {
      let p = ops[i];
      let a = t[(p + 4 | 0)], e = (a + t[(p + 5 | 0)]);
      let sill = (z + t[(p + 7 | 0)] | 0), head = (sill + t[(p + 6 | 0)] | 0);
      if ((a > from)) n = HBGeom.Emit(b, n, 0, 2, id, (x + (from * ux)), (y + (from * uy)), z, (x + (a * ux)), (y + (a * uy)), top, thick, mat);
      if ((sill > z)) n = HBGeom.Emit(b, n, 0, 2, id, (x + (a * ux)), (y + (a * uy)), z, (x + (e * ux)), (y + (e * uy)), sill, thick, mat);
      if ((head < top)) n = HBGeom.Emit(b, n, 0, 2, id, (x + (a * ux)), (y + (a * uy)), head, (x + (e * ux)), (y + (e * uy)), top, thick, mat);
      let type = t[(p + 8 | 0)];
      if ((type !== 4)) n = HBGeom.Emit(b, n, 0, 3, t[p], (x + (a * ux)), (y + (a * uy)), sill, (x + (e * ux)), (y + (e * uy)), head, ((type === 3) ? 24 : 44), ((type === 3) ? 4 : ((type === 0) ? 5 : 6)));
      from = e;
    }
    let to = (len + (thick * 0.5));
    return HBGeom.Emit(b, n, 0, 2, id, (x + (from * ux)), (y + (from * uy)), z, (x + (to * ux)), (y + (to * uy)), top, thick, mat);
  },
  FloorBoxes(t, o, b, n, z) {
    if ((t[(o + 7 | 0)] === 1)) return n;
    let slant = ((t[(o + 8 | 0)] !== 0) || (t[(o + 9 | 0)] !== 0));
    let y = t[(o + 4 | 0)], stop = t[(o + 6 | 0)];
    while ((y < stop)) {
      let to = ((slant && ((y + 250 | 0) < stop)) ? (y + 250 | 0) : stop);
      let mid = (((y + to | 0)) * 0.5);
      n = HBGeom.SlabBoxes(t, o, HBGrid.Round(HBGeom.FloorEdge(t, o, 0, mid)), y, HBGrid.Round(HBGeom.FloorEdge(t, o, 1, mid)), to, b, n, z);
      y = to;
    }
    return n;
  },
  SlabBoxes(t, o, sx0, sy0, sx1, sy1, b, n, z) {
    let r = new Int32Array(256);
    let count = 1;
    r[0] = sx0;
    r[1] = sy0;
    r[2] = sx1;
    r[3] = sy1;
    let end = HBStore.At(t[0]);
    for (let v = 8; (v < end); v = (v + 12 | 0)) {
      if ((((t[(v + 1 | 0)] !== 4) || (t[(v + 2 | 0)] !== t[(o + 2 | 0)])) || (t[(v + 7 | 0)] !== 1))) continue;
      let have = count;
      for (let i = 0; (i < have); i++) {
        let q = Math.imul(i, 4);
        let x0 = r[q], y0 = r[(q + 1 | 0)], x1 = r[(q + 2 | 0)], y1 = r[(q + 3 | 0)];
        let cx0 = Math.max(x0, t[(v + 3 | 0)]), cy0 = Math.max(y0, t[(v + 4 | 0)]);
        let cx1 = Math.min(x1, t[(v + 5 | 0)]), cy1 = Math.min(y1, t[(v + 6 | 0)]);
        if (((cx0 >= cx1) || (cy0 >= cy1))) continue;
        r[(q + 2 | 0)] = cx0;
        if (((count + 3 | 0) > 64)) continue;
        count = HBGeom.Rect(r, count, cx1, y0, x1, y1);
        count = HBGeom.Rect(r, count, cx0, y0, cx1, cy0);
        count = HBGeom.Rect(r, count, cx0, cy1, cx1, y1);
      }
    }
    let lv = HBStore.Find(t, t[(o + 2 | 0)]);
    let depth = Math.max(20, t[(lv + 5 | 0)]);
    for (let i = 0; (i < count); i++) {
      let q = Math.imul(i, 4);
      if (((r[(q + 2 | 0)] <= r[q]) || (r[(q + 3 | 0)] <= r[(q + 1 | 0)]))) continue;
      let mid = (((r[(q + 1 | 0)] + r[(q + 3 | 0)] | 0)) * 0.5);
      n = HBGeom.Emit(b, n, 0, 4, t[o], r[q], mid, (z - depth | 0), r[(q + 2 | 0)], mid, z, (r[(q + 3 | 0)] - r[(q + 1 | 0)] | 0), 2);
    }
    return n;
  },
  Rect(r, n, x0, y0, x1, y1) {
    if (((x0 >= x1) || (y0 >= y1))) return n;
    let q = Math.imul(n, 4);
    r[q] = x0;
    r[(q + 1 | 0)] = y0;
    r[(q + 2 | 0)] = x1;
    r[(q + 3 | 0)] = y1;
    return (n + 1 | 0);
  },
  LevelBoxes(t, level, b) {
    let n = 0;
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if (((level === 0) || (t[(o + 2 | 0)] === level))) n = HBGeom.RecordBoxes(t, o, b, n);
    return n;
  },
};

export const HBGrid = {
  SQUARE: 0,
  HEX: 1,
  ROW: 0.8660254037844386,
  Round(v) {
    return (Math.trunc(Math.floor((v + 0.5))) | 0);
  },
  Directions(grid) {
    return ((grid === 1) ? 6 : 4);
  },
  ToCell(grid, size, x, y, ab) {
    if ((grid !== 1)) {
      ab[0] = HBGrid.Round((x / size));
      ab[1] = HBGrid.Round((y / size));
      return;
    }
    let row = (Math.trunc(Math.floor((y / ((size * 0.8660254037844386))))) | 0);
    let best = (-1);
    for (let r = row; (r <= (row + 1 | 0)); r++) {
      let shift = (r * 0.5);
      let a = HBGrid.Round(((x / size) - shift));
      let dx = ((((a + shift)) * size) - x), dy = (((r * 0.8660254037844386) * size) - y);
      let d = ((dx * dx) + (dy * dy));
      if (((best < 0) || (d < best))) {
        best = d;
        ab[0] = a;
        ab[1] = r;
      }
    }
  },
  ToPoint(grid, size, a, b, xy) {
    if ((grid !== 1)) {
      xy[0] = Math.imul(a, size);
      xy[1] = Math.imul(b, size);
      return;
    }
    xy[0] = HBGrid.Round((((a + (b * 0.5))) * size));
    xy[1] = HBGrid.Round(((b * 0.8660254037844386) * size));
  },
  Step(grid, dir, ab) {
    if ((grid !== 1)) {
      ab[0] = ((dir === 0) ? 1 : ((dir === 2) ? (-1) : 0));
      ab[1] = ((dir === 1) ? 1 : ((dir === 3) ? (-1) : 0));
      return;
    }
    ab[0] = (((dir === 0) || (dir === 5)) ? 1 : (((dir === 2) || (dir === 3)) ? (-1) : 0));
    ab[1] = (((dir === 1) || (dir === 2)) ? 1 : (((dir === 4) || (dir === 5)) ? (-1) : 0));
  },
  Snap(grid, size, x, y, xy) {
    let ab = new Int32Array(2);
    HBGrid.ToCell(grid, size, x, y, ab);
    HBGrid.ToPoint(grid, size, ab[0], ab[1], xy);
  },
  SnapEnd(grid, size, x0, y0, x, y, xy) {
    let from = new Int32Array(2), step = new Int32Array(2), p = new Int32Array(2);
    HBGrid.ToCell(grid, size, x0, y0, from);
    let best = (-1);
    let dirs = HBGrid.Directions(grid);
    for (let d = 0; (d < dirs); d++) {
      HBGrid.Step(grid, d, step);
      HBGrid.ToPoint(grid, size, step[0], step[1], p);
      let len2 = ((p[0] * p[0]) + (p[1] * p[1]));
      let t = ((((((x - x0)) * p[0]) + (((y - y0)) * p[1]))) / len2);
      let n = HBGrid.Round(t);
      if ((n < 1)) continue;
      HBGrid.ToPoint(grid, size, (from[0] + Math.imul(step[0], n) | 0), (from[1] + Math.imul(step[1], n) | 0), p);
      let dx = (p[0] - x), dy = (p[1] - y), e = ((dx * dx) + (dy * dy));
      if (((best < 0) || (e < best))) {
        best = e;
        xy[0] = p[0];
        xy[1] = p[1];
      }
    }
    if ((best < 0)) {
      xy[0] = x0;
      xy[1] = y0;
    }
  },
};

export const HBPack = {
  VERSION: 1,
  HEAD: 18,
  OK: 0,
  BAD_MAGIC: 1,
  BAD_VERSION: 2,
  TRUNCATED: 3,
  BAD_SUM: 4,
  TOO_BIG: 5,
  BAD_RECORD: 6,
  WriteInt(b, pos, v) {
    let z = ((v >= 0) ? Math.imul(v, 2) : (Math.imul((-v | 0), 2) - 1 | 0));
    while ((z >= 128)) {
      b[pos] = (((((z & 127)) | 128)) & 255);
      pos++;
      z = (z >> 7);
    }
    b[pos] = (z & 255);
    return (pos + 1 | 0);
  },
  ReadInt(b, pos, r) {
    let z = 0, shift = 0;
    while (true) {
      if (((pos >= b.length) || (shift > 28))) return (-1);
      let c = b[pos];
      pos++;
      z = (z | ((((c & 127)) << shift)));
      if ((c < 128)) break;
      shift = (shift + 7 | 0);
    }
    if ((z < 0)) return (-1);
    r[0] = ((((z & 1)) === 0) ? (z >> 1) : (-((((z >> 1)) + 1 | 0)) | 0));
    return pos;
  },
  Base(kind, f) {
    if (((kind === 2) || (kind === 4))) return ((f === 5) ? 3 : ((f === 6) ? 4 : 0));
    if (((kind === 7) || (kind === 8))) return ((f === 6) ? 3 : ((f === 7) ? 4 : ((f === 8) ? 5 : 0)));
    return 0;
  },
  WriteRecord(b, pos, t, o, prevId) {
    let kind = t[(o + 1 | 0)];
    b[pos] = (kind & 255);
    pos++;
    pos = HBPack.WriteInt(b, pos, (t[o] - prevId | 0));
    pos = HBPack.WriteInt(b, pos, t[(o + 2 | 0)]);
    let end = (3 + HBSchema.FieldCount(kind) | 0);
    for (let f = 3; (f < end); f++) {
      let rel = HBPack.Base(kind, f);
      pos = HBPack.WriteInt(b, pos, ((rel === 0) ? t[(o + f | 0)] : (t[(o + f | 0)] - t[(o + rel | 0)] | 0)));
    }
    return pos;
  },
  ReadRecord(b, pos, t, o, prevId, r) {
    if ((pos >= b.length)) return (-1);
    let kind = b[pos];
    pos++;
    let n = HBSchema.FieldCount(kind);
    if ((n === 0)) return (-1);
    for (let f = 3; (f < 12); f++) t[(o + f | 0)] = 0;
    t[(o + 1 | 0)] = kind;
    pos = HBPack.ReadInt(b, pos, r);
    if ((pos < 0)) return (-1);
    t[o] = (prevId + r[0] | 0);
    pos = HBPack.ReadInt(b, pos, r);
    if ((pos < 0)) return (-1);
    t[(o + 2 | 0)] = r[0];
    for (let f = 3; (f < (3 + n | 0)); f++) {
      pos = HBPack.ReadInt(b, pos, r);
      if ((pos < 0)) return (-1);
      let rel = HBPack.Base(kind, f);
      t[(o + f | 0)] = ((rel === 0) ? r[0] : (r[0] + t[(o + rel | 0)] | 0));
    }
    return pos;
  },
  Sum(b, from, to, r) {
    let s1 = 1, s2 = 0;
    for (let i = from; (i < to); i++) {
      s1 = (((s1 + b[i] | 0)) % 65521 | 0);
      s2 = (((s2 + s1 | 0)) % 65521 | 0);
    }
    r[0] = s1;
    r[1] = s2;
  },
  W16(b, p, v) {
    b[p] = (((v & 255)) & 255);
    b[(p + 1 | 0)] = (((((v >> 8)) & 255)) & 255);
  },
  R16(b, p) {
    return (b[p] + Math.imul(b[(p + 1 | 0)], 256) | 0);
  },
  Pack(t) {
    let n = t[0];
    let b = new Uint8Array((18 + Math.imul(n, 52) | 0));
    b[0] = 72;
    b[1] = 66;
    b[2] = 1;
    b[3] = (t[3] & 255);
    HBPack.W16(b, 4, t[4]);
    HBPack.W16(b, 6, (t[5] & 65535));
    HBPack.W16(b, 8, (t[2] & 65535));
    HBPack.W16(b, 10, (((t[2] >> 16)) & 32767));
    HBPack.W16(b, 12, t[1]);
    let pos = 18, prev = 0;
    for (let i = 0; (i < n); i++) {
      let o = (8 + Math.imul(i, 12) | 0);
      pos = HBPack.WriteRecord(b, pos, t, o, prev);
      prev = t[o];
    }
    let r = new Int32Array(2);
    HBPack.Sum(b, 18, pos, r);
    for (let i = 0; (i < 14); i++) r[0] = (((r[0] + Math.imul(b[i], ((i + 1 | 0))) | 0)) % 65521 | 0);
    HBPack.W16(b, 14, r[0]);
    HBPack.W16(b, 16, r[1]);
    let exact = new Uint8Array(pos);
    copy(b, 0, exact, 0, pos);
    return exact;
  },
  Check(b) {
    if ((b.length < 18)) return 3;
    if (((b[0] !== 72) || (b[1] !== 66))) return 1;
    if ((b[2] !== 1)) return 2;
    let r = new Int32Array(2);
    HBPack.Sum(b, 18, b.length, r);
    for (let i = 0; (i < 14); i++) r[0] = (((r[0] + Math.imul(b[i], ((i + 1 | 0))) | 0)) % 65521 | 0);
    if (((HBPack.R16(b, 14) !== r[0]) || (HBPack.R16(b, 16) !== r[1]))) return 4;
    return 0;
  },
  BaselineOf(b) {
    return HBPack.R16(b, 6);
  },
  RevisionOf(b) {
    return (HBPack.R16(b, 8) + Math.imul(HBPack.R16(b, 10), 65536) | 0);
  },
  Unpack(b, t) {
    let code = HBPack.Check(b);
    if ((code !== 0)) return code;
    let cap = HBStore.Capacity(t);
    let n = new Int32Array(t.length);
    let r = new Int32Array(1);
    let pos = 18, prev = 0, count = 0;
    while ((pos < b.length)) {
      if ((count >= cap)) return 5;
      let o = (8 + Math.imul(count, 12) | 0);
      pos = HBPack.ReadRecord(b, pos, n, o, prev, r);
      if ((pos < 0)) return 6;
      if ((n[o] <= prev)) return 6;
      prev = n[o];
      count++;
    }
    n[0] = count;
    n[3] = b[3];
    n[4] = HBPack.R16(b, 4);
    n[5] = HBPack.R16(b, 6);
    n[2] = HBPack.RevisionOf(b);
    n[1] = HBPack.R16(b, 12);
    if ((((n[1] <= prev) || (n[4] < 1)) || (n[3] > 1))) return 6;
    copy(n, 0, t, 0, t.length);
    return 0;
  },
  DIGITS: "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_",
  ToText(b, from, len) {
    let s = "";
    let end = (from + len | 0);
    for (let i = from; (i < end); i = (i + 3 | 0)) {
      let v = ((Math.imul(b[i], 65536) + ((((i + 1 | 0) < end) ? Math.imul(b[(i + 1 | 0)], 256) : 0)) | 0) + ((((i + 2 | 0) < end) ? b[(i + 2 | 0)] : 0)) | 0);
      s = ((s + "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"[(((v >> 18)) & 63)]) + "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"[(((v >> 12)) & 63)]);
      if (((i + 1 | 0) < end)) s = (s + "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"[(((v >> 6)) & 63)]);
      if (((i + 2 | 0) < end)) s = (s + "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"[(v & 63)]);
    }
    return s;
  },
  Digit(c) {
    let v = c.charCodeAt(0);
    if (((v >= 65) && (v <= 90))) return (v - 65 | 0);
    if (((v >= 97) && (v <= 122))) return (v - 71 | 0);
    if (((v >= 48) && (v <= 57))) return (v + 4 | 0);
    if ((v === 45)) return 62;
    if ((v === 95)) return 63;
    return (-1);
  },
  FromText(s) {
    let n = 0, len = s.length;
    let d = new Int32Array(len);
    for (let i = 0; (i < len); i++) {
      let v = HBPack.Digit(s[i]);
      if ((v >= 0)) {
        d[n] = v;
        n++;
      }
    }
    let bytes = (Math.imul((n / 4 | 0), 3) + ((((n % 4 | 0) === 3) ? 2 : (((n % 4 | 0) === 2) ? 1 : 0))) | 0);
    let b = new Uint8Array(bytes);
    let k = 0;
    for (let i = 0; ((i + 1 | 0) < n); i = (i + 4 | 0)) {
      let v = (((Math.imul(d[i], 262144) + Math.imul(d[(i + 1 | 0)], 4096) | 0) + ((((i + 2 | 0) < n) ? Math.imul(d[(i + 2 | 0)], 64) : 0)) | 0) + ((((i + 3 | 0) < n) ? d[(i + 3 | 0)] : 0)) | 0);
      b[k] = (((((v >> 16)) & 255)) & 255);
      k++;
      if (((i + 2 | 0) < n)) {
        b[k] = (((((v >> 8)) & 255)) & 255);
        k++;
      }
      if (((i + 3 | 0) < n)) {
        b[k] = (((v & 255)) & 255);
        k++;
      }
    }
    return b;
  },
};

export const HBRules = {
  OK: 0,
  UNKNOWN_KIND: 1,
  NO_LEVEL: 2,
  OUT_OF_RANGE: 3,
  WALL_SHORT: 4,
  WALL_OVERLAP: 5,
  NO_WALL: 6,
  OPENING_OUTSIDE: 7,
  OPENING_OVERLAP: 8,
  BAD_TYPE: 9,
  BAD_SIZE: 10,
  IN_USE: 11,
  TABLE_FULL: 12,
  NO_SUCH_ID: 13,
  STALE: 14,
  BAD_EDIT: 15,
  OTHER_HOUSE: 16,
  BUSY: 17,
  WALL_FULL: 18,
  LIMIT: 30000,
  Text(code) {
    switch (code) {
      case 0:
        return "ok";
      case 1:
        return "unknown kind of object";
      case 2:
        return "that level does not exist";
      case 3:
        return "outside the 60 m plot";
      case 4:
        return "wall is shorter than 100 mm";
      case 5:
        return "a wall is already there";
      case 6:
        return "openings need a wall";
      case 7:
        return "the opening does not fit in the wall";
      case 8:
        return "openings overlap";
      case 9:
        return "unknown type";
      case 10:
        return "size out of range";
      case 11:
        return "something still depends on it";
      case 12:
        return "the house is full";
      case 13:
        return "it is already gone";
      case 14:
        return "someone changed it since";
      case 16:
        return "the house was replaced meanwhile";
      case 17:
        return "the house is changing hands, try again in a moment";
      case 18:
        return "that wall has too many openings";
      case 15:
        return "malformed edit";
      default:
        return "error";
    }
  },
  In(v, lo, hi) {
    return ((v >= lo) && (v <= hi));
  },
  Spot(t, o) {
    return (HBRules.In(t[o], (-30000), 30000) && HBRules.In(t[(o + 1 | 0)], (-30000), 30000));
  },
  CheckRecord(t, o) {
    let kind = t[(o + 1 | 0)];
    let n = HBSchema.FieldCount(kind);
    if ((n === 0)) return 1;
    for (let f = 3; (f < (3 + n | 0)); f++) {
      let c = HBSchema.EnumCount(kind, f);
      if (((c > 0) && !HBRules.In(t[(o + f | 0)], 0, (c - 1 | 0)))) return 9;
    }
    if ((kind === 1)) {
      if ((t[(o + 2 | 0)] !== 0)) return 2;
      if (((!HBRules.In(t[(o + 3 | 0)], (-10000), 20000) || !HBRules.In(t[(o + 4 | 0)], 2000, 6000)) || !HBRules.In(t[(o + 5 | 0)], 0, 1000))) return 10;
      return 0;
    }
    let lv = HBStore.Find(t, t[(o + 2 | 0)]);
    if (((lv < 0) || (t[(lv + 1 | 0)] !== 1))) return 2;
    if ((kind === 2)) return HBRules.CheckWall(t, o);
    if ((kind === 3)) return HBRules.CheckOpening(t, o);
    if (!HBRules.Spot(t, (o + 3 | 0))) return 3;
    if ((kind === 4)) {
      if (!HBRules.Spot(t, (o + 5 | 0))) return 3;
      if ((((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0) < 100) || ((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0) < 100))) return 10;
      let a = (t[(o + 3 | 0)] + t[(o + 8 | 0)] | 0), b = (t[(o + 5 | 0)] + t[(o + 9 | 0)] | 0);
      if ((((a > b) || !HBRules.In(a, (-30000), 30000)) || !HBRules.In(b, (-30000), 30000))) return 10;
    }
    else if ((kind === 5)) {
      if ((((t[(o + 5 | 0)] % 15 | 0) !== 0) || !HBRules.In(t[(o + 5 | 0)], 0, 345))) return 10;
      if (((!HBRules.In(t[(o + 6 | 0)], 600, 3000) || !HBRules.In(t[(o + 7 | 0)], 500, 10000)) || !HBRules.In(t[(o + 8 | 0)], 2, 40))) return 10;
    }
    else if ((kind === 6)) {
      if ((((t[(o + 5 | 0)] % 15 | 0) !== 0) || !HBRules.In(t[(o + 5 | 0)], 0, 345))) return 10;
      if (((!HBRules.In(t[(o + 7 | 0)], 100, 6000) || !HBRules.In(t[(o + 8 | 0)], 100, 6000)) || !HBRules.In(t[(o + 9 | 0)], 50, 4000))) return 10;
    }
    else {
      if (!HBRules.Spot(t, (o + 6 | 0))) return 3;
      if ((!HBRules.In(t[(o + 5 | 0)], (-2000), 8000) || !HBRules.In(t[(o + 8 | 0)], (-2000), 8000))) return 3;
      if (((kind === 7) && !HBRules.In(t[(o + 10 | 0)], 0, 99))) return 10;
      if (((kind === 8) && !HBRules.In(t[(o + 10 | 0)], 6, 200))) return 10;
    }
    return 0;
  },
  CheckWall(t, o) {
    if ((!HBRules.Spot(t, (o + 3 | 0)) || !HBRules.Spot(t, (o + 5 | 0)))) return 3;
    if ((!HBRules.In(t[(o + 7 | 0)], 300, 6000) || !HBRules.In(t[(o + 8 | 0)], 50, 500))) return 10;
    if ((HBStore.WallLength(t, o) < 100)) return 4;
    let end = HBStore.At(t[0]);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if ((((w === o) || (t[(w + 1 | 0)] !== 2)) || (t[(w + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      if ((HBRules.LiesAlong(t, o, w) || HBRules.LiesAlong(t, w, o))) return 5;
    }
    return 0;
  },
  LiesAlong(t, o, w) {
    let x0 = t[(o + 3 | 0)], y0 = t[(o + 4 | 0)];
    let dx = (t[(o + 5 | 0)] - x0 | 0), dy = (t[(o + 6 | 0)] - y0 | 0);
    let ax = (t[(w + 3 | 0)] - x0 | 0), ay = (t[(w + 4 | 0)] - y0 | 0);
    let len = Math.sqrt(((dx * dx) + (dy * dy)));
    let off = ((((dx * ay) - (dy * ax))) / len);
    if (((off > 40) || (off < (-40)))) return false;
    let bx = (t[(w + 5 | 0)] - x0 | 0), by = (t[(w + 6 | 0)] - y0 | 0);
    off = ((((dx * by) - (dy * bx))) / len);
    if (((off > 40) || (off < (-40)))) return false;
    let a = ((((ax * dx) + (ay * dy))) / len), b = ((((bx * dx) + (by * dy))) / len);
    return ((Math.min(len, Math.max(a, b)) - Math.max(0, Math.min(a, b))) > 45);
  },
  CheckOpening(t, o) {
    let w = HBStore.Find(t, t[(o + 3 | 0)]);
    if ((((w < 0) || (t[(w + 1 | 0)] !== 2)) || (t[(w + 2 | 0)] !== t[(o + 2 | 0)]))) return 6;
    let off = t[(o + 4 | 0)], wid = t[(o + 5 | 0)];
    if ((!HBRules.In(wid, 300, 6000) || !HBRules.In(t[(o + 6 | 0)], 300, 4000))) return 10;
    if ((((off < 0) || (t[(o + 7 | 0)] < 0)) || ((off + wid | 0) > HBStore.WallLength(t, w)))) return 7;
    if (((t[(o + 7 | 0)] + t[(o + 6 | 0)] | 0) > t[(w + 7 | 0)])) return 7;
    let end = HBStore.At(t[0]), others = 0;
    for (let p = 8; (p < end); p = (p + 12 | 0)) {
      if ((((p === o) || (t[(p + 1 | 0)] !== 3)) || (t[(p + 3 | 0)] !== t[(o + 3 | 0)]))) continue;
      others++;
      if ((others >= 32)) return 18;
      let a = t[(p + 4 | 0)];
      if (((off < (a + t[(p + 5 | 0)] | 0)) && (a < (off + wid | 0)))) return 8;
    }
    return 0;
  },
  CheckAll(t) {
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if ((HBRules.CheckRecord(t, o) !== 0)) return false;
    return true;
  },
  InUse(t, id) {
    let end = HBStore.At(t[0]);
    for (let p = 8; (p < end); p = (p + 12 | 0)) {
      if ((t[(p + 2 | 0)] === id)) return true;
      if (((t[(p + 1 | 0)] === 3) && (t[(p + 3 | 0)] === id))) return true;
    }
    return false;
  },
  A_OPEN_END: 1,
  A_CROSSING: 2,
  A_NO_ENTRY: 3,
  A_CORNER: 4,
  A_STEEP: 5,
  A_TREAD: 6,
  A_OFF_WALL: 7,
  A_NO_FLOOR: 8,
  A_FLOATING: 9,
  A_STAIR_VOID: 10,
  AdviceText(code) {
    switch (code) {
      case 1:
        return "wall end does not meet another wall";
      case 2:
        return "walls cross without a joint; split one of them";
      case 3:
        return "the house has no entry door";
      case 4:
        return "opening is within 115 mm of the wall end, no room for its framing";
      case 5:
        return "stair risers are taller than 196 mm";
      case 6:
        return "stair treads are shorter than 254 mm";
      case 7:
        return "outlet or switch is not on a wall";
      case 8:
        return "level has no floor";
      case 9:
        return "furniture stands in a wall";
      case 10:
        return "stair arrives under a floor with no opening";
      default:
        return "";
    }
  },
  WallDistance(t, w, x, y, along) {
    let len = HBStore.WallLength(t, w);
    let ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    let px = (x - t[(w + 3 | 0)]), py = (y - t[(w + 4 | 0)]);
    let s = ((px * ux) + (py * uy));
    let c = ((s < 0) ? 0 : ((s > len) ? len : s));
    let dx = (px - (c * ux)), dy = (py - (c * uy));
    along[0] = s;
    return Math.sqrt(((dx * dx) + (dy * dy)));
  },
  Note(list, n, code, id) {
    if (((Math.imul(n, 2) + 1 | 0) < list.length)) {
      list[Math.imul(n, 2)] = code;
      list[(Math.imul(n, 2) + 1 | 0)] = id;
    }
    return (n + 1 | 0);
  },
  Audit(t, list) {
    let n = 0;
    let end = HBStore.At(t[0]);
    let entry = false;
    let s = new Float64Array(1);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      let kind = t[(o + 1 | 0)], id = t[o], level = t[(o + 2 | 0)];
      if ((kind === 1)) {
        let has = false;
        for (let p = 8; (p < end); p = (p + 12 | 0)) if (((t[(p + 1 | 0)] === 4) && (t[(p + 2 | 0)] === id))) has = true;
        if (!has) n = HBRules.Note(list, n, 8, id);
      }
      else if ((kind === 2)) {
        let a = false, b = false, cross = false;
        let len = HBStore.WallLength(t, o);
        for (let w = 8; (w < end); w = (w + 12 | 0)) {
          if ((((w === o) || (t[(w + 1 | 0)] !== 2)) || (t[(w + 2 | 0)] !== level))) continue;
          let reach = ((t[(w + 8 | 0)] * 0.5) + 5);
          if ((HBRules.WallDistance(t, w, t[(o + 3 | 0)], t[(o + 4 | 0)], s) <= reach)) a = true;
          if ((HBRules.WallDistance(t, w, t[(o + 5 | 0)], t[(o + 6 | 0)], s) <= reach)) b = true;
          if (((t[w] > id) && HBRules.Crosses(t, o, w))) cross = true;
        }
        if ((!a || !b)) n = HBRules.Note(list, n, 1, id);
        if (cross) n = HBRules.Note(list, n, 2, id);
      }
      else if ((kind === 3)) {
        if ((t[(o + 8 | 0)] === 1)) entry = true;
        let w = HBStore.Find(t, t[(o + 3 | 0)]);
        let rest = ((HBStore.WallLength(t, w) - t[(o + 4 | 0)]) - t[(o + 5 | 0)]);
        if (((t[(o + 4 | 0)] < 115) || (rest < 115))) n = HBRules.Note(list, n, 4, id);
      }
      else if ((kind === 5)) {
        let steps = t[(o + 8 | 0)];
        if ((HBGeom.StairRise(t, o) > (196 * steps))) n = HBRules.Note(list, n, 5, id);
        if ((t[(o + 7 | 0)] < (254 * ((steps - 1 | 0))))) n = HBRules.Note(list, n, 6, id);
        if (!HBGeom.StairHasVoid(t, o)) n = HBRules.Note(list, n, 10, id);
      }
      else if (((kind === 6) || (((kind === 7) && (((t[(o + 9 | 0)] === 1) || (t[(o + 9 | 0)] === 2))))))) {
        let on = false;
        for (let w = 8; ((w < end) && !on); w = (w + 12 | 0)) if ((((t[(w + 1 | 0)] === 2) && (t[(w + 2 | 0)] === level)) && (HBRules.WallDistance(t, w, t[(o + 3 | 0)], t[(o + 4 | 0)], s) <= ((t[(w + 8 | 0)] * 0.5) + 30)))) on = true;
        if (((kind === 6) && on)) n = HBRules.Note(list, n, 9, id);
        if (((kind === 7) && !on)) n = HBRules.Note(list, n, 7, id);
      }
    }
    if (!entry) n = HBRules.Note(list, n, 3, 0);
    return n;
  },
  Crosses(t, a, b) {
    let ax = t[(a + 3 | 0)], ay = t[(a + 4 | 0)], rx = (t[(a + 5 | 0)] - ax), ry = (t[(a + 6 | 0)] - ay);
    let bx = t[(b + 3 | 0)], by = t[(b + 4 | 0)], sx = (t[(b + 5 | 0)] - bx), sy = (t[(b + 6 | 0)] - by);
    let d = ((rx * sy) - (ry * sx));
    if ((d === 0)) return false;
    let u = ((((((bx - ax)) * sy) - (((by - ay)) * sx))) / d), v = ((((((bx - ax)) * ry) - (((by - ay)) * rx))) / d);
    let la = HBStore.WallLength(t, a), lb = HBStore.WallLength(t, b);
    let ma = (100 / la), mb = (100 / lb);
    return ((((u > ma) && (u < (1 - ma))) && (v > mb)) && (v < (1 - mb)));
  },
};

export const HBSchema = {
  COUNT: 0,
  NEXT_ID: 1,
  REVISION: 2,
  GRID_KIND: 3,
  GRID_SIZE: 4,
  BASELINE: 5,
  HEADER: 8,
  STRIDE: 12,
  ID: 0,
  KIND: 1,
  LEVEL: 2,
  F: 3,
  FIELDS: 9,
  K_LEVEL: 1,
  K_WALL: 2,
  K_OPENING: 3,
  K_FLOOR: 4,
  K_STAIR: 5,
  K_FURNITURE: 6,
  K_ELECTRICAL: 7,
  K_PLUMBING: 8,
  KINDS: 9,
  LV_ELEV: 3,
  LV_HEIGHT: 4,
  LV_DEPTH: 5,
  X0: 3,
  Y0: 4,
  X1: 5,
  Y1: 6,
  W_HEIGHT: 7,
  W_THICK: 8,
  W_ROLE: 9,
  O_WALL: 3,
  O_OFFSET: 4,
  O_WIDTH: 5,
  O_HEIGHT: 6,
  O_SILL: 7,
  O_TYPE: 8,
  O_HINGE: 9,
  FL_TYPE: 7,
  FL_SKEW0: 8,
  FL_SKEW1: 9,
  S_DIR: 5,
  S_WIDTH: 6,
  S_RUN: 7,
  S_STEPS: 8,
  U_ROT: 5,
  U_TYPE: 6,
  U_W: 7,
  U_D: 8,
  U_H: 9,
  R_Z0: 5,
  R_X1: 6,
  R_Y1: 7,
  R_Z1: 8,
  R_TYPE: 9,
  R_SIZE: 10,
  ROLE_INTERIOR: 0,
  ROLE_EXTERIOR: 1,
  OP_DOOR: 0,
  OP_ENTRY: 1,
  OP_BACKDOOR: 2,
  OP_WINDOW: 3,
  OP_PASSAGE: 4,
  MAX_OPENINGS: 32,
  FLOOR_SOLID: 0,
  FLOOR_VOID: 1,
  FU_BED: 0,
  FU_DESK: 1,
  FU_STOVE: 2,
  FU_SOFA: 3,
  FU_TABLE: 4,
  FU_CABINET: 5,
  FU_FRIDGE: 6,
  FU_SINK: 7,
  FU_TOILET: 8,
  FU_SHOWER: 9,
  FU_BATH: 10,
  FU_WARDROBE: 11,
  EL_CABLE: 0,
  EL_OUTLET: 1,
  EL_SWITCH: 2,
  EL_LIGHT: 3,
  EL_PANEL: 4,
  PL_COLD: 0,
  PL_HOT: 1,
  PL_DRAIN: 2,
  PL_VENT: 3,
  FieldCount(kind) {
    switch (kind) {
      case 1:
        return 3;
      case 2:
        return 7;
      case 3:
        return 7;
      case 4:
        return 7;
      case 5:
        return 6;
      case 6:
        return 7;
      case 7:
        return 8;
      case 8:
        return 8;
      default:
        return 0;
    }
  },
  KindName(kind) {
    switch (kind) {
      case 1:
        return "levels";
      case 2:
        return "walls";
      case 3:
        return "openings";
      case 4:
        return "floors";
      case 5:
        return "stairs";
      case 6:
        return "furniture";
      case 7:
        return "electrical";
      case 8:
        return "plumbing";
      default:
        return "";
    }
  },
  FieldNames(kind) {
    switch (kind) {
      case 1:
        return "elevation,height,floorDepth";
      case 2:
        return "x0,y0,x1,y1,height,thickness,role";
      case 3:
        return "wall,offset,width,height,sill,type,hinge";
      case 4:
        return "x0,y0,x1,y1,type,skewLeft,skewRight";
      case 5:
        return "x,y,direction,width,run,steps";
      case 6:
        return "x,y,facing,type,width,depth,height";
      case 7:
        return "x0,y0,z0,x1,y1,z1,type,circuit";
      case 8:
        return "x0,y0,z0,x1,y1,z1,type,diameter";
      default:
        return "";
    }
  },
  EnumNames(kind, field) {
    if (((kind === 2) && (field === 9))) return "interior,exterior";
    if (((kind === 3) && (field === 8))) return "door,entry,backdoor,window,passage";
    if (((kind === 3) && (field === 9))) return "start,end";
    if (((kind === 4) && (field === 7))) return "solid,void";
    if (((kind === 6) && (field === 6))) return "bed,desk,stove,sofa,table,cabinet,fridge,sink,toilet,shower,bath,wardrobe";
    if (((kind === 7) && (field === 9))) return "cable,outlet,switch,light,panel";
    if (((kind === 8) && (field === 9))) return "cold,hot,drain,vent";
    return "";
  },
  EnumCount(kind, field) {
    if (((kind === 2) && (field === 9))) return 2;
    if (((kind === 3) && (field === 8))) return 5;
    if (((kind === 3) && (field === 9))) return 2;
    if (((kind === 4) && (field === 7))) return 2;
    if (((kind === 6) && (field === 6))) return 12;
    if (((kind === 7) && (field === 9))) return 5;
    if (((kind === 8) && (field === 9))) return 4;
    return 0;
  },
  FurnitureSize(type, which) {
    switch (type) {
      case 0:
        return ((which === 0) ? 1600 : ((which === 1) ? 2050 : 600));
      case 1:
        return ((which === 0) ? 1400 : ((which === 1) ? 700 : 750));
      case 2:
        return ((which === 0) ? 762 : ((which === 1) ? 650 : 914));
      case 3:
        return ((which === 0) ? 2100 : ((which === 1) ? 900 : 800));
      case 4:
        return ((which === 0) ? 1800 : ((which === 1) ? 900 : 750));
      case 5:
        return ((which === 0) ? 1800 : ((which === 1) ? 610 : 914));
      case 6:
        return ((which === 0) ? 910 : ((which === 1) ? 750 : 1780));
      case 7:
        return ((which === 0) ? 760 : ((which === 1) ? 560 : 860));
      case 8:
        return ((which === 0) ? 500 : ((which === 1) ? 710 : 780));
      case 9:
        return ((which === 0) ? 910 : ((which === 1) ? 910 : 2000));
      case 10:
        return ((which === 0) ? 760 : ((which === 1) ? 1520 : 560));
      case 11:
        return ((which === 0) ? 1500 : ((which === 1) ? 600 : 2100));
      default:
        return 1000;
    }
  },
};

export const HBStore = {
  Create(capacity, grid, gridSize) {
    let t = new Int32Array((8 + Math.imul(capacity, 12) | 0));
    t[1] = 1;
    t[3] = grid;
    t[4] = gridSize;
    return t;
  },
  Count(t) {
    return t[0];
  },
  Capacity(t) {
    return (((t.length - 8 | 0)) / 12 | 0);
  },
  At(i) {
    return (8 + Math.imul(i, 12) | 0);
  },
  Find(t, id) {
    let lo = 0, hi = (t[0] - 1 | 0);
    while ((lo <= hi)) {
      let mid = (((lo + hi | 0)) / 2 | 0);
      let o = (8 + Math.imul(mid, 12) | 0);
      let v = t[o];
      if ((v === id)) return o;
      if ((v < id)) lo = (mid + 1 | 0);
      else hi = (mid - 1 | 0);
    }
    return (-1);
  },
  Put(t, src, s) {
    let id = src[s];
    let o = HBStore.Find(t, id);
    if ((o < 0)) {
      let n = t[0];
      if ((n >= HBStore.Capacity(t))) return false;
      let i = n;
      while (((i > 0) && (t[(8 + Math.imul(((i - 1 | 0)), 12) | 0)] > id))) i--;
      o = (8 + Math.imul(i, 12) | 0);
      let len = Math.imul(((n - i | 0)), 12);
      if ((len > 0)) copy(t, o, t, (o + 12 | 0), len);
      t[0] = (n + 1 | 0);
    }
    copy(src, s, t, o, 12);
    return true;
  },
  Delete(t, id) {
    let o = HBStore.Find(t, id);
    if ((o < 0)) return false;
    let end = (8 + Math.imul(t[0], 12) | 0);
    let len = ((end - o | 0) - 12 | 0);
    if ((len > 0)) copy(t, (o + 12 | 0), t, o, len);
    for (let i = (end - 12 | 0); (i < end); i++) t[i] = 0;
    t[0] = (t[0] - 1 | 0);
    return true;
  },
  Same(a, ao, b, bo) {
    for (let i = 0; (i < 12); i++) if ((a[(ao + i | 0)] !== b[(bo + i | 0)])) return false;
    return true;
  },
  WallLength(t, w) {
    let dx = (t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0), dy = (t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0);
    return Math.sqrt(((dx * dx) + (dy * dy)));
  },
  Cos(deg) {
    let d = (deg % 360 | 0);
    if ((d < 0)) d = (d + 360 | 0);
    let k = ((((d + 7 | 0)) / 15 | 0) % 24 | 0);
    if ((k > 12)) k = (24 - k | 0);
    let s = 1;
    if ((k > 6)) {
      k = (12 - k | 0);
      s = (-1);
    }
    let c = 0;
    if ((k === 0)) c = 1;
    else if ((k === 1)) c = 0.9659258262890683;
    else if ((k === 2)) c = 0.8660254037844386;
    else if ((k === 3)) c = 0.7071067811865476;
    else if ((k === 4)) c = 0.5;
    else if ((k === 5)) c = 0.25881904510252074;
    return (s * c);
  },
  Sin(deg) {
    return HBStore.Cos((deg - 90 | 0));
  },
};

export const HBSync = {
  IGNORE: 0,
  APPLIED: 1,
  NEED_SNAPSHOT: 2,
  REJECTED: 3,
  UNDO_FLAG: 1,
  Newer(a, b) {
    let d = (((a - b | 0)) & 65535);
    return ((d > 0) && (d < 32768));
  },
  Accept(t, request, expect, result, undo) {
    let ops = HBEdit.FromBytes(request);
    if ((ops[0] === 0)) {
      result[0] = 15;
      return null;
    }
    if (((expect !== null) && (expect.length > 0))) {
      let was = HBEdit.FromBytes(expect);
      if (((was[0] === 0) || !HBEdit.Untouched(t, was))) {
        result[0] = 14;
        return null;
      }
    }
    result[0] = HBEdit.Apply(t, ops, undo);
    if ((result[0] !== 0)) return null;
    return HBEdit.ToBytes(ops);
  },
  Receive(t, baseline, revision, edit, undo) {
    if ((baseline !== t[5])) return (HBSync.Newer(baseline, t[5]) ? 2 : 0);
    let have = t[2];
    if ((revision <= have)) return 0;
    if ((revision !== (have + 1 | 0))) return 2;
    let ops = HBEdit.FromBytes(edit);
    if ((ops[0] === 0)) return 2;
    for (let i = 0; (i < ops[0]); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if (((ops[p] === 1) && (ops[(p + 1 | 0)] >= t[1]))) t[1] = (ops[(p + 1 | 0)] + 1 | 0);
    }
    return ((HBEdit.Apply(t, ops, undo) === 0) ? 1 : 2);
  },
  Snapshot(t, snap, first) {
    if ((HBPack.Check(snap) !== 0)) return 2;
    let b = HBPack.BaselineOf(snap);
    let take = ((first || HBSync.Newer(b, t[5])) || (((b === t[5]) && (HBPack.RevisionOf(snap) > t[2]))));
    if (!take) return 0;
    return ((HBPack.Unpack(snap, t) === 0) ? 1 : 2);
  },
  NewBaseline(t, seen) {
    let b = t[5];
    if (HBSync.Newer(seen, b)) b = seen;
    t[5] = (((b + 1 | 0)) & 65535);
  },
};

export const HBTools = {
  SnapPoint(t, level, x, y, reach, xy) {
    let best = (reach * reach);
    let found = false;
    let end = HBStore.At(t[0]);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if (((t[(w + 1 | 0)] !== 2) || (t[(w + 2 | 0)] !== level))) continue;
      for (let e = 0; (e < 2); e++) {
        let px = t[(w + (((e === 0) ? 3 : 5)) | 0)], py = t[(w + (((e === 0) ? 4 : 6)) | 0)];
        let dx = (px - x), dy = (py - y), d = ((dx * dx) + (dy * dy));
        if ((d < best)) {
          best = d;
          xy[0] = px;
          xy[1] = py;
          found = true;
        }
      }
    }
    if (!found) HBGrid.Snap(t[3], t[4], x, y, xy);
  },
  SnapWallEnd(t, level, x0, y0, x, y, reach, xy) {
    HBTools.SnapPoint(t, level, x, y, reach, xy);
    let dx = (xy[0] - x), dy = (xy[1] - y);
    let onEnd = false;
    let end = HBStore.At(t[0]);
    if ((((dx * dx) + (dy * dy)) <= (reach * reach))) for (let w = 8; ((w < end) && !onEnd); w = (w + 12 | 0)) if ((((t[(w + 1 | 0)] === 2) && (t[(w + 2 | 0)] === level)) && (((((t[(w + 3 | 0)] === xy[0]) && (t[(w + 4 | 0)] === xy[1]))) || (((t[(w + 5 | 0)] === xy[0]) && (t[(w + 6 | 0)] === xy[1]))))))) onEnd = true;
    if ((onEnd && (((xy[0] !== x0) || (xy[1] !== y0))))) return;
    let grid = t[3], size = t[4];
    let on = new Int32Array(2);
    HBGrid.Snap(grid, size, x0, y0, on);
    if (((on[0] === x0) && (on[1] === y0))) {
      HBGrid.SnapEnd(grid, size, x0, y0, x, y, xy);
      return;
    }
    HBGrid.SnapEnd(grid, size, 0, 0, (x - x0), (y - y0), xy);
    xy[0] = (xy[0] + x0 | 0);
    xy[1] = (xy[1] + y0 | 0);
  },
  NearestWall(t, level, x, y, reach, along) {
    let best = (-1);
    let s = new Float64Array(1);
    let end = HBStore.At(t[0]);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if (((t[(w + 1 | 0)] !== 2) || (t[(w + 2 | 0)] !== level))) continue;
      let d = HBRules.WallDistance(t, w, x, y, s);
      if ((d < reach)) {
        reach = d;
        best = w;
        along[0] = s[0];
      }
    }
    return best;
  },
  OpeningSize(type, which) {
    if ((type === 3)) return ((which === 0) ? 1200 : ((which === 1) ? 1200 : 900));
    if ((type === 4)) return ((which === 0) ? 1500 : ((which === 1) ? 2130 : 0));
    return ((which === 0) ? (((type === 0) ? 813 : 915)) : ((which === 1) ? 2080 : 0));
  },
  FitOpening(t, w, along, width) {
    let MARGIN = 115;
    let len = (Math.trunc(Math.floor(HBStore.WallLength(t, w))) | 0);
    if ((len < (width + 230 | 0))) return (-1);
    let at = Math.imul(HBGrid.Round((((along - (width * 0.5))) / 50)), 50);
    at = Math.max(115, Math.min(((len - width | 0) - 115 | 0), at));
    let ops = new Int32Array(32);
    let n = HBGeom.WallOpenings(t, t[w], ops);
    for (let i = 0; (i < n); i++) {
      let a = t[(ops[i] + 4 | 0)], b = (a + t[(ops[i] + 5 | 0)] | 0);
      if (((at < (b + 76 | 0)) && ((a - 76 | 0) < (at + width | 0)))) return (-1);
    }
    return at;
  },
  OpeningOutline(t, o, b, n) {
    let w = HBStore.Find(t, t[(o + 3 | 0)]), p = Math.imul(n, 11);
    if (((w < 0) || ((p + 11 | 0) > b.length))) return n;
    let len = HBStore.WallLength(t, w);
    let ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    let a = t[(o + 4 | 0)], e = (a + t[(o + 5 | 0)] | 0);
    let z = (HBGeom.Elevation(t, t[(o + 2 | 0)]) + t[(o + 7 | 0)] | 0);
    b[p] = 0;
    b[(p + 1 | 0)] = 3;
    b[(p + 2 | 0)] = t[o];
    b[(p + 3 | 0)] = HBGrid.Round((t[(w + 3 | 0)] + (ux * a)));
    b[(p + 4 | 0)] = HBGrid.Round((t[(w + 4 | 0)] + (uy * a)));
    b[(p + 5 | 0)] = z;
    b[(p + 6 | 0)] = HBGrid.Round((t[(w + 3 | 0)] + (ux * e)));
    b[(p + 7 | 0)] = HBGrid.Round((t[(w + 4 | 0)] + (uy * e)));
    b[(p + 8 | 0)] = (z + t[(o + 6 | 0)] | 0);
    b[(p + 9 | 0)] = (t[(w + 8 | 0)] + 20 | 0);
    b[(p + 10 | 0)] = 5;
    return (n + 1 | 0);
  },
  AddStair(t, ops, level, x, y, dir) {
    let WIDTH = 1000, TREAD = 260, RISER = 190, HEADROOM = 2050;
    let r = HBEdit.Add(ops, 1, 0, 5, level);
    let here = HBStore.Find(t, level);
    if (((r < 0) || (here < 0))) return;
    let up = HBGeom.LevelAbove(t, level);
    let rise = ((up >= 0) ? (t[(up + 3 | 0)] - t[(here + 3 | 0)] | 0) : (t[(here + 4 | 0)] + 300 | 0));
    let steps = ((((rise + 190 | 0) - 1 | 0)) / 190 | 0), run = Math.imul(((steps - 1 | 0)), 260);
    ops[(r + 3 | 0)] = x;
    ops[(r + 4 | 0)] = y;
    ops[(r + 5 | 0)] = dir;
    ops[(r + 6 | 0)] = 1000;
    ops[(r + 7 | 0)] = run;
    ops[(r + 8 | 0)] = steps;
    if (((up < 0) || ((dir % 90 | 0) !== 0))) return;
    let c = HBStore.Cos(dir), s = HBStore.Sin(dir);
    if (!HBGeom.OnFloor(t, t[up], (x + ((run * 0.7) * c)), (y + ((run * 0.7) * s)))) return;
    let low = 0;
    while (((low < (steps - 1 | 0)) && (((rise - t[(up + 5 | 0)] | 0) - (Math.imul(rise, ((low + 1 | 0))) / steps | 0) | 0) >= 2050))) low++;
    let from = (low * 260);
    let ax = (x + (from * c)), ay = (y + (from * s)), bx = (x + (run * c)), by = (y + (run * s)), half = 500;
    let sideX = (Math.abs(s) * half), sideY = (Math.abs(c) * half);
    let h = HBEdit.Add(ops, 1, 0, 4, t[up]);
    if ((h < 0)) return;
    ops[(h + 3 | 0)] = HBGrid.Round((Math.min(ax, bx) - sideX));
    ops[(h + 5 | 0)] = HBGrid.Round((Math.max(ax, bx) + sideX));
    ops[(h + 4 | 0)] = HBGrid.Round((Math.min(ay, by) - sideY));
    ops[(h + 6 | 0)] = HBGrid.Round((Math.max(ay, by) + sideY));
    ops[(h + 7 | 0)] = 1;
  },
  EmptyAt(t, level, x, y) {
    let end = HBStore.At(t[0]);
    let s = new Float64Array(1);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if ((t[(o + 2 | 0)] !== level)) continue;
      if (((t[(o + 1 | 0)] === 3) && (t[(o + 8 | 0)] === 4))) {
        let w = HBStore.Find(t, t[(o + 3 | 0)]);
        if ((((HBRules.WallDistance(t, w, x, y, s) < ((t[(w + 8 | 0)] * 0.5) + 150)) && (s[0] > t[(o + 4 | 0)])) && (s[0] < (t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0)))) return t[o];
      }
      else if (((((((t[(o + 1 | 0)] === 4) && (t[(o + 7 | 0)] === 1)) && (y > t[(o + 4 | 0)])) && (y < t[(o + 6 | 0)])) && (x > HBGeom.FloorEdge(t, o, 0, y))) && (x < HBGeom.FloorEdge(t, o, 1, y)))) return t[o];
    }
    return 0;
  },
  OnWall(t, w, x, y, s) {
    return (HBRules.WallDistance(t, w, x, y, s) < 2);
  },
  MoveWall(t, ops, id, dx, dy) {
    let o = HBStore.Find(t, id);
    if (((o < 0) || (((dx === 0) && (dy === 0))))) return true;
    let end = HBStore.At(t[0]), level = t[(o + 2 | 0)];
    let s = new Float64Array(1);
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if ((t[(w + 2 | 0)] !== level)) continue;
      if ((t[(w + 1 | 0)] === 2)) {
        let a = ((w === o) || HBTools.OnWall(t, o, t[(w + 3 | 0)], t[(w + 4 | 0)], s)), b = ((w === o) || HBTools.OnWall(t, o, t[(w + 5 | 0)], t[(w + 6 | 0)], s));
        if ((!a && !b)) continue;
        let r = HBEdit.AddCopy(ops, t, t[w]);
        if ((r < 0)) return false;
        if (a) {
          ops[(r + 3 | 0)] = (ops[(r + 3 | 0)] + dx | 0);
          ops[(r + 4 | 0)] = (ops[(r + 4 | 0)] + dy | 0);
        }
        if (b) {
          ops[(r + 5 | 0)] = (ops[(r + 5 | 0)] + dx | 0);
          ops[(r + 6 | 0)] = (ops[(r + 6 | 0)] + dy | 0);
        }
      }
      else if ((((t[(w + 1 | 0)] === 4) && (t[(w + 8 | 0)] === 0)) && (t[(w + 9 | 0)] === 0))) {
        let e = (-1);
        let x0 = t[(o + 3 | 0)], y0 = t[(o + 4 | 0)];
        if ((((x0 === t[(o + 5 | 0)]) && (dx !== 0)) && HBTools.Touches(t[(o + 4 | 0)], t[(o + 6 | 0)], t[(w + 4 | 0)], t[(w + 6 | 0)]))) e = ((x0 === t[(w + 3 | 0)]) ? 3 : ((x0 === t[(w + 5 | 0)]) ? 5 : (-1)));
        else if ((((y0 === t[(o + 6 | 0)]) && (dy !== 0)) && HBTools.Touches(t[(o + 3 | 0)], t[(o + 5 | 0)], t[(w + 3 | 0)], t[(w + 5 | 0)]))) e = ((y0 === t[(w + 4 | 0)]) ? 4 : ((y0 === t[(w + 6 | 0)]) ? 6 : (-1)));
        if ((e < 0)) continue;
        let r = HBEdit.AddCopy(ops, t, t[w]);
        if ((r < 0)) return false;
        ops[(r + e | 0)] = (ops[(r + e | 0)] + (((e === 3) || (e === 5)) ? dx : dy) | 0);
      }
    }
    return true;
  },
  Touches(a0, a1, b0, b1) {
    return ((Math.min(Math.max(a0, a1), b1) - Math.max(Math.min(a0, a1), b0) | 0) > 0);
  },
};
