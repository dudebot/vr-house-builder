// Generated from unity/Assets/HouseBuilder/Core by tools/kernel2js. Do not edit: change the C# and run web/build.sh.
const copy = (s, so, d, dst, n) => { d.set(s.subarray(so, so + n), dst); };

export const HBAdvice = {
  THROUGH_DOOR: 0,
  THROUGH_WINDOW: 1,
  STAIR_FACES: 2,
  BATH_FACES: 3,
  STOVE_SEEN: 4,
  NO_ARRIVAL: 5,
  DOOR_BLOCKED: 6,
  THREE_DOORS: 7,
  CENTRE_TAKEN: 8,
  CORNER_MISSING: 9,
  DOORS_FACE: 10,
  BED_IN_LINE: 11,
  BED_BATH_DOOR: 12,
  BED_NO_SIGHT: 13,
  BED_NO_WALL: 14,
  BED_WINDOW: 15,
  BED_TOILET_WALL: 16,
  BED_CORNER: 17,
  DESK_BACK: 18,
  DESK_IN_LINE: 19,
  DESK_NO_WALL: 20,
  SOFA_BACK: 21,
  SOFA_NO_WALL: 22,
  STOVE_BACK: 23,
  STOVE_IN_LINE: 24,
  STOVE_NO_WALL: 25,
  STOVE_WATER: 26,
  STOVE_FRIDGE: 27,
  BATH_ABOVE: 28,
  RULES: 29,
  FSTRIDE: 8,
  F_RULE: 0,
  F_SEV: 1,
  F_ID: 2,
  F_OTHER: 3,
  F_X0: 4,
  F_Y0: 5,
  F_X1: 6,
  F_Y1: 7,
  MAX_FOUND: 40,
  J_LEVEL: 0,
  J_PHASE: 1,
  J_AT: 2,
  J_FOUND: 3,
  J_WALLS: 4,
  J_OPENINGS: 5,
  J_THINGS: 6,
  J_FULL: 7,
  J_SUB: 9,
  J_OUTLINE: 10,
  WALLS_AT: 24,
  WS: 8,
  MAX_WALLS: 110,
  W_Y: 1,
  W_DX: 2,
  W_DY: 3,
  W_HALF: 4,
  W_LEN: 5,
  W_ID: 6,
  W_FIRST: 7,
  OPEN_AT: 904,
  OS: 12,
  MAX_OPENINGS: 160,
  O_Y: 1,
  O_WALL: 2,
  O_FROM: 3,
  O_TO: 4,
  O_TYPE: 5,
  O_ID: 6,
  O_NEXT: 7,
  O_LEFT: 8,
  O_RIGHT: 9,
  O_SILL: 10,
  THING_AT: 2824,
  TS: 8,
  MAX_THINGS: 140,
  T_TYPE: 1,
  T_X: 2,
  T_Y: 3,
  T_ROT: 4,
  T_HALFW: 5,
  T_HALFD: 6,
  T_TALL: 7,
  USES_AT: 3944,
  NINTHS_AT: 4008,
  JOB: 4020,
  TMP: 16,
  NewJob() {
    return new Int32Array(4020);
  },
  NewTmp() {
    return new Float64Array(16);
  },
  NewFound() {
    return new Int32Array(320);
  },
  Count(job) {
    return job[3];
  },
  TooBig(job) {
    return (job[7] === 1);
  },
  Begin(level, job) {
    for (let i = 0; (i < 24); i++) job[i] = 0;
    for (let i = 3944; (i < 4020); i++) job[i] = 0;
    job[0] = level;
    job[2] = 8;
  },
  Step(t, m, f, pull, job, tmp, found) {
    let ph = job[1];
    if ((ph === 0)) HBAdvice.StepWalls(t, job);
    else if ((ph === 1)) HBAdvice.StepOpenings(t, m, f, pull, job);
    else if ((ph === 2)) HBAdvice.StepThings(t, m, f, pull, job);
    else if ((ph === 3)) HBAdvice.StepOutline(m, f, pull, job, found);
    else if ((ph === 4)) HBAdvice.StepEntries(job, tmp, found);
    else if ((ph === 5)) HBAdvice.StepDoors(job, tmp, found);
    else if ((ph === 6)) HBAdvice.StepFurniture(m, f, pull, job, tmp, found);
    else if ((ph === 7)) HBAdvice.StepBelow(t, m, f, pull, job, found);
    return (job[1] > 7);
  },
  Next(job, at) {
    job[1] = (job[1] + 1 | 0);
    job[2] = at;
    job[9] = 0;
  },
  Add(job, found, rule, sev, id, other, x0, y0, x1, y1) {
    let n = job[3];
    if ((n === 40)) {
      if ((found[(Math.imul(((n - 1 | 0)), 8) + 1 | 0)] >= sev)) return;
      n--;
    }
    let i = n;
    while (((i > 0) && (found[(Math.imul(((i - 1 | 0)), 8) + 1 | 0)] < sev))) {
      copy(found, Math.imul(((i - 1 | 0)), 8), found, Math.imul(i, 8), 8);
      i--;
    }
    let p = Math.imul(i, 8);
    found[p] = rule;
    found[(p + 1 | 0)] = sev;
    found[(p + 2 | 0)] = id;
    found[(p + 3 | 0)] = other;
    found[(p + 4 | 0)] = HBGrid.Round(x0);
    found[(p + 5 | 0)] = HBGrid.Round(y0);
    found[(p + 6 | 0)] = HBGrid.Round(x1);
    found[(p + 7 | 0)] = HBGrid.Round(y1);
    job[3] = (n + 1 | 0);
  },
  StepWalls(t, job) {
    let end = HBStore.At(t[0]), o = job[2];
    for (let k = 0; ((k < 40) && (o < end)); k++) {
      let r = o;
      o = (o + 12 | 0);
      if (((t[(r + 1 | 0)] !== 2) || (t[(r + 2 | 0)] !== job[0]))) continue;
      let n = job[4];
      if ((n === 110)) {
        job[7] = 1;
        continue;
      }
      let w = (24 + Math.imul(n, 8) | 0);
      job[w] = t[(r + 3 | 0)];
      job[(w + 1 | 0)] = t[(r + 4 | 0)];
      job[(w + 2 | 0)] = (t[(r + 5 | 0)] - t[(r + 3 | 0)] | 0);
      job[(w + 3 | 0)] = (t[(r + 6 | 0)] - t[(r + 4 | 0)] | 0);
      job[(w + 4 | 0)] = (t[(r + 8 | 0)] / 2 | 0);
      job[(w + 5 | 0)] = HBGrid.Round(HBStore.WallLength(t, r));
      job[(w + 6 | 0)] = t[r];
      job[(w + 7 | 0)] = (-1);
      job[4] = (n + 1 | 0);
    }
    job[2] = o;
    if ((o >= end)) HBAdvice.Next(job, 8);
  },
  StepOpenings(t, m, f, pull, job) {
    let end = HBStore.At(t[0]), o = job[2];
    for (let k = 0; ((k < 40) && (o < end)); k++) {
      let r = o;
      o = (o + 12 | 0);
      if (((t[(r + 1 | 0)] !== 3) || (t[(r + 2 | 0)] !== job[0]))) continue;
      let n = job[5], w = 24, last = (24 + Math.imul(job[4], 8) | 0);
      while (((w < last) && (job[(w + 6 | 0)] !== t[(r + 3 | 0)]))) w = (w + 8 | 0);
      if (((w >= last) || (n === 160))) {
        job[7] = 1;
        continue;
      }
      let q = (904 + Math.imul(n, 12) | 0);
      let from = t[(r + 4 | 0)], to = (from + t[(r + 5 | 0)]), len = job[(w + 5 | 0)], ux = (job[(w + 2 | 0)] / len), uy = (job[(w + 3 | 0)] / len);
      let x = (job[w] + ((ux * ((from + to))) * 0.5)), y = (job[(w + 1 | 0)] + ((uy * ((from + to))) * 0.5)), off = (job[(w + 4 | 0)] + 250 | 0);
      job[q] = HBGrid.Round(x);
      job[(q + 1 | 0)] = HBGrid.Round(y);
      job[(q + 2 | 0)] = w;
      job[(q + 3 | 0)] = t[(r + 4 | 0)];
      job[(q + 4 | 0)] = HBGrid.Round(to);
      job[(q + 5 | 0)] = t[(r + 8 | 0)];
      job[(q + 6 | 0)] = t[r];
      job[(q + 10 | 0)] = t[(r + 7 | 0)];
      job[(q + 8 | 0)] = HBFlow.RoomAt(m, f, pull, (x - (uy * off)), (y + (ux * off)));
      job[(q + 9 | 0)] = HBFlow.RoomAt(m, f, pull, (x + (uy * off)), (y - (ux * off)));
      job[(q + 7 | 0)] = job[(w + 7 | 0)];
      job[(w + 7 | 0)] = q;
      job[5] = (n + 1 | 0);
      k = (k + 5 | 0);
    }
    job[2] = o;
    if ((o >= end)) HBAdvice.Next(job, 8);
  },
  StepThings(t, m, f, pull, job) {
    let end = HBStore.At(t[0]), o = job[2];
    for (let k = 0; ((k < 40) && (o < end)); k++) {
      let r = o, kind = t[(o + 1 | 0)];
      o = (o + 12 | 0);
      if ((((kind !== 6) && (kind !== 5)) || (t[(r + 2 | 0)] !== job[0]))) continue;
      let n = job[6], q = (2824 + Math.imul(n, 8) | 0);
      if ((n === 140)) {
        job[7] = 1;
        continue;
      }
      k = (k + 3 | 0);
      let x = t[(r + 3 | 0)], y = t[(r + 4 | 0)];
      job[q] = t[r];
      if ((kind === 5)) {
        let half = (t[(r + 7 | 0)] * 0.5);
        job[(q + 1 | 0)] = (-1);
        job[(q + 4 | 0)] = t[(r + 5 | 0)];
        job[(q + 5 | 0)] = (t[(r + 6 | 0)] / 2 | 0);
        job[(q + 6 | 0)] = HBGrid.Round(half);
        job[(q + 7 | 0)] = 0;
        x = (x + (HBStore.Cos(t[(r + 5 | 0)]) * half));
        y = (y + (HBStore.Sin(t[(r + 5 | 0)]) * half));
      }
      else {
        if ((t[(r + 9 | 0)] < 100)) continue;
        let type = t[(r + 6 | 0)], use = ((((type === 8) || (type === 9)) || (type === 10)) ? 1 : ((type === 0) ? 2 : ((type === 2) ? 4 : 0)));
        job[(q + 1 | 0)] = type;
        job[(q + 4 | 0)] = t[(r + 5 | 0)];
        job[(q + 5 | 0)] = (t[(r + 7 | 0)] / 2 | 0);
        job[(q + 6 | 0)] = (t[(r + 8 | 0)] / 2 | 0);
        job[(q + 7 | 0)] = ((t[(r + 9 | 0)] >= 1200) ? 1 : 0);
        let room = HBFlow.RoomAt(m, f, pull, x, y);
        if ((room > 0)) job[(3944 + room | 0)] = (job[(3944 + room | 0)] | use);
      }
      job[(q + 2 | 0)] = HBGrid.Round(x);
      job[(q + 3 | 0)] = HBGrid.Round(y);
      job[6] = (n + 1 | 0);
    }
    job[2] = o;
    if ((o >= end)) HBAdvice.Next(job, 0);
  },
  Bath(job, room) {
    return ((room > 0) && (((job[(3944 + room | 0)] & 1)) !== 0));
  },
  Clear(job, ax, ay, bx, by, open, tall, skipA, skipB) {
    let rx = (bx - ax), ry = (by - ay);
    let end = (24 + Math.imul(job[4], 8) | 0);
    for (let w = 24; (w < end); w = (w + 8 | 0)) {
      if (((w === skipA) || (w === skipB))) continue;
      let sx = job[(w + 2 | 0)], sy = job[(w + 3 | 0)], d = ((rx * sy) - (ry * sx));
      if ((d === 0)) continue;
      let qx = (job[w] - ax), qy = (job[(w + 1 | 0)] - ay), u = ((((qx * sy) - (qy * sx))) / d);
      if (((u < 0) || (u > 1))) continue;
      let v = ((((qx * ry) - (qy * rx))) / d);
      if (((v < 0) || (v > 1))) continue;
      if ((HBAdvice.OpeningAt(job, w, (v * job[(w + 5 | 0)]), open) < 0)) return false;
    }
    if (!tall) return true;
    end = (2824 + Math.imul(job[6], 8) | 0);
    for (let q = 2824; (q < end); q = (q + 8 | 0)) {
      if ((job[(q + 7 | 0)] === 0)) continue;
      let c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]), hx = job[(q + 6 | 0)], hy = job[(q + 5 | 0)];
      let px = (ax - job[(q + 2 | 0)]), py = (ay - job[(q + 3 | 0)]);
      let x = ((px * c) + (py * s)), y = ((py * c) - (px * s)), dx = ((rx * c) + (ry * s)), dy = ((ry * c) - (rx * s)), lo = 0, hi = 1;
      if ((dx === 0)) {
        if (((x < (-hx)) || (x > hx))) continue;
      }
      else {
        let g = ((((-hx) - x)) / dx), h = (((hx - x)) / dx);
        lo = Math.max(lo, Math.min(g, h));
        hi = Math.min(hi, Math.max(g, h));
      }
      if ((dy === 0)) {
        if (((y < (-hy)) || (y > hy))) continue;
      }
      else {
        let g = ((((-hy) - y)) / dy), h = (((hy - y)) / dy);
        lo = Math.max(lo, Math.min(g, h));
        hi = Math.min(hi, Math.max(g, h));
      }
      if ((lo < hi)) return false;
    }
    return true;
  },
  OpeningAt(job, w, at, open) {
    for (let o = job[(w + 7 | 0)]; (o >= 0); o = job[(o + 7 | 0)]) {
      if (((at < job[(o + 3 | 0)]) || (at > job[(o + 4 | 0)]))) continue;
      let type = job[(o + 5 | 0)];
      if ((((open === 2) || (type === 4)) || ((open === 1) && (type !== 3)))) return o;
    }
    return (-1);
  },
  OVERLAP: 200,
  Ahead(job, a, b, side, tall, tmp) {
    let wa = job[(a + 2 | 0)], wb = job[(b + 2 | 0)];
    if ((wa === wb)) return false;
    let la = job[(wa + 5 | 0)], lb = job[(wb + 5 | 0)], ux = (job[(wa + 2 | 0)] / la), uy = (job[(wa + 3 | 0)] / la), nx = ((-uy) * side), ny = (ux * side);
    let vx = (job[(wb + 2 | 0)] / lb), vy = (job[(wb + 3 | 0)] / lb), par = Math.abs(((ux * vx) + (uy * vy)));
    if ((par < 0.86)) return false;
    let dx = (job[b] - job[a] | 0), dy = (job[(b + 1 | 0)] - job[(a + 1 | 0)] | 0), far = ((dx * nx) + (dy * ny)), lat = ((dx * ux) + (dy * uy));
    if ((far < 300)) return false;
    let ha = (((job[(a + 4 | 0)] - job[(a + 3 | 0)] | 0)) * 0.5), hb = ((((job[(b + 4 | 0)] - job[(b + 3 | 0)] | 0)) * 0.5) * par);
    return HBAdvice.Lanes(job, job[a], job[(a + 1 | 0)], ux, uy, nx, ny, Math.max((-ha), (lat - hb)), Math.min(ha, (lat + hb)), (job[(wa + 4 | 0)] + 10 | 0), ((far - job[(wb + 4 | 0)]) - 10), 1, tall, wa, wb, tmp);
  },
  Lanes(job, x, y, ux, uy, nx, ny, lo, hi, from, to, open, tall, wa, wb, tmp) {
    if ((((hi - lo) < 200) || (to <= from))) return false;
    let clear = 0;
    let sum = 0;
    for (let k = 1; (k <= 3); k++) {
      let at = (lo + ((((hi - lo)) * 0.25) * k)), sx = (x + (ux * at)), sy = (y + (uy * at));
      if (!HBAdvice.Clear(job, (sx + (nx * from)), (sy + (ny * from)), (sx + (nx * to)), (sy + (ny * to)), open, tall, wa, wb)) continue;
      clear++;
      sum = (sum + at);
    }
    if ((clear < 2)) return false;
    sum = (sum / clear);
    tmp[0] = (x + (ux * sum));
    tmp[1] = (y + (uy * sum));
    tmp[2] = (tmp[0] + (nx * to));
    tmp[3] = (tmp[1] + (ny * to));
    tmp[4] = to;
    return true;
  },
  InStrip(job, a, q, side, tmp) {
    let wa = job[(a + 2 | 0)];
    let la = job[(wa + 5 | 0)], ux = (job[(wa + 2 | 0)] / la), uy = (job[(wa + 3 | 0)] / la), nx = ((-uy) * side), ny = (ux * side);
    let c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]), hd = job[(q + 6 | 0)], hw = job[(q + 5 | 0)];
    let dx = (job[(q + 2 | 0)] - job[a] | 0), dy = (job[(q + 3 | 0)] - job[(a + 1 | 0)] | 0);
    let far = ((dx * nx) + (dy * ny)), lat = ((dx * ux) + (dy * uy));
    let deep = ((Math.abs(((c * nx) + (s * ny))) * hd) + (Math.abs(((c * ny) - (s * nx))) * hw)), wide = ((Math.abs(((c * ux) + (s * uy))) * hd) + (Math.abs(((c * uy) - (s * ux))) * hw));
    let ha = (((job[(a + 4 | 0)] - job[(a + 3 | 0)] | 0)) * 0.5);
    if ((far <= 0)) return false;
    return HBAdvice.Lanes(job, job[a], job[(a + 1 | 0)], ux, uy, nx, ny, Math.max((-ha), (lat - wide)), Math.min(ha, (lat + wide)), (job[(wa + 4 | 0)] + 10 | 0), Math.max(((far - deep) - 10), (job[(wa + 4 | 0)] + 11 | 0)), 0, false, wa, (-1), tmp);
  },
  StepOutline(m, f, pull, job, found) {
    let nx = m[0], ny = m[1], row = job[2], sub = job[9];
    let bx0 = 10, by0 = 11, bx1 = 12, by1 = 13;
    if ((sub === 0)) {
      if ((row === 0)) {
        job[bx0] = nx;
        job[by0] = ny;
        job[bx1] = (-1);
        job[by1] = (-1);
      }
      for (let k = 0; ((k < 8) && (row < ny)); k++) {
        let a = Math.imul(row, nx), b = ((a + nx | 0) - 1 | 0), y = row;
        row++;
        while (((a <= b) && HBAdvice.NoRoom(f, pull, a))) a++;
        if ((a > b)) continue;
        while (HBAdvice.NoRoom(f, pull, b)) b--;
        job[bx0] = Math.min(job[bx0], (a - Math.imul(y, nx) | 0));
        job[bx1] = Math.max(job[bx1], (b - Math.imul(y, nx) | 0));
        job[by0] = Math.min(job[by0], y);
        job[by1] = y;
      }
      job[2] = row;
      if ((row >= ny)) {
        if ((job[bx1] < 0)) {
          HBAdvice.Next(job, 0);
          return;
        }
        job[2] = job[by0];
        job[9] = 1;
      }
      return;
    }
    let w = ((job[bx1] + 1 | 0) - job[bx0] | 0), h = ((job[by1] + 1 | 0) - job[by0] | 0), ox = (m[2] + (job[bx0] * m[4])), oy = (m[3] + (job[by0] * m[4]));
    let wmm = (w * m[4]), hmm = (h * m[4]);
    if ((sub === 1)) {
      for (let k = 0; ((k < 5) && (row <= job[by1])); k++) {
        let third = (Math.trunc(((((((row + 0.5) - job[by0])) * 3) / h))) | 0);
        for (let x = job[bx0]; (x <= job[bx1]); x++) {
          if (HBAdvice.NoRoom(f, pull, (Math.imul(row, nx) + x | 0))) continue;
          let c = ((4008 + Math.imul(third, 3) | 0) + (Math.trunc(((((((x + 0.5) - job[bx0])) * 3) / w))) | 0) | 0);
          job[c] = (job[c] + 1 | 0);
        }
        row++;
      }
      job[2] = row;
      if ((row > job[by1])) job[9] = 2;
      return;
    }
    let full = ((w * h) / 9), worst = 1;
    let gone = 0, which = 0;
    for (let k = 0; (k < 4); k++) {
      let have = (job[((4008 + (((k < 2) ? 0 : 6)) | 0) + ((((k % 2 | 0) === 0) ? 0 : 2)) | 0)] / full);
      if ((have > 0.62)) continue;
      gone++;
      if ((have < worst)) {
        worst = have;
        which = k;
      }
    }
    if ((((gone > 0) && (w > 5)) && (h > 5))) {
      let cx = (ox + ((((which % 2 | 0) === 0) ? 0 : wmm))), cy = (oy + (((which < 2) ? 0 : hmm)));
      HBAdvice.Add(job, found, 9, ((worst < 0.15) ? 2 : 1), 0, 0, cx, cy, (cx + (((((which % 2 | 0) === 0) ? wmm : (-wmm))) / 3)), (cy + ((((which < 2) ? hmm : (-hmm))) / 3)));
    }
    let mx = (ox + (wmm * 0.5)), my = (oy + (hmm * 0.5));
    let room = HBFlow.RoomAt(m, f, pull, mx, my), bath = (-1), stove = (-1), stair = (-1), sevS = 0, sevT = 0, end = (2824 + Math.imul(job[6], 8) | 0);
    for (let q = 2824; (q < end); q = (q + 8 | 0)) {
      let type = job[(q + 1 | 0)];
      let wet = (((type === 8) || (type === 9)) || (type === 10));
      let mid = (((Math.abs((job[(q + 2 | 0)] - mx)) * 6) < wmm) && ((Math.abs((job[(q + 3 | 0)] - my)) * 6) < hmm));
      if (((wet && (bath < 0)) && ((mid || (HBAdvice.Bath(job, room) && (HBFlow.RoomAt(m, f, pull, job[(q + 2 | 0)], job[(q + 3 | 0)]) === room)))))) bath = q;
      if (((type !== (-1)) && (type !== 2))) continue;
      let sev = (mid ? 2 : ((HBAdvice.InMiddle(job, q, mx, my, (wmm / 6), (hmm / 6)) >= 0.25) ? 1 : 0));
      if ((type === (-1))) {
        if ((sev > sevT)) {
          sevT = sev;
          stair = q;
        }
      }
      else if ((sev > sevS)) {
        sevS = sev;
        stove = q;
      }
    }
    if ((bath >= 0)) HBAdvice.Add(job, found, 8, (HBAdvice.Bath(job, room) ? 3 : 2), job[bath], 0, mx, my, job[(bath + 2 | 0)], job[(bath + 3 | 0)]);
    if ((stove >= 0)) HBAdvice.Add(job, found, 8, sevS, job[stove], 0, mx, my, job[(stove + 2 | 0)], job[(stove + 3 | 0)]);
    if ((stair >= 0)) HBAdvice.Add(job, found, 8, sevT, job[stair], 0, mx, my, job[(stair + 2 | 0)], job[(stair + 3 | 0)]);
    HBAdvice.Next(job, 0);
  },
  InMiddle(job, q, x, y, halfX, halfY) {
    let c = Math.abs(HBStore.Cos(job[(q + 4 | 0)])), s = Math.abs(HBStore.Sin(job[(q + 4 | 0)])), hx = ((c * job[(q + 6 | 0)]) + (s * job[(q + 5 | 0)])), hy = ((s * job[(q + 6 | 0)]) + (c * job[(q + 5 | 0)]));
    let w = (Math.min((x + halfX), (job[(q + 2 | 0)] + hx)) - Math.max((x - halfX), (job[(q + 2 | 0)] - hx))), h = (Math.min((y + halfY), (job[(q + 3 | 0)] + hy)) - Math.max((y - halfY), (job[(q + 3 | 0)] - hy)));
    return (((w <= 0) || (h <= 0)) ? 0 : ((w * h) / (((4 * hx) * hy))));
  },
  NoRoom(f, pull, cell) {
    let r = HBFlow.RoomOf(pull, cell);
    return ((r === 0) || (f[(Math.imul(r, 7) + 1 | 0)] > 0));
  },
  Indoors(job, o) {
    let l = (job[(o + 8 | 0)] > 0), r = (job[(o + 9 | 0)] > 0);
    return ((l === r) ? 0 : (l ? 1 : (-1)));
  },
  StepEntries(job, tmp, found) {
    let n = job[5], i = job[2];
    while (((i < n) && (job[((904 + Math.imul(i, 12) | 0) + 5 | 0)] !== 1))) i++;
    job[2] = i;
    if ((i >= n)) {
      HBAdvice.Next(job, 0);
      return;
    }
    let e = (904 + Math.imul(i, 12) | 0), sub = job[9], side = HBAdvice.Indoors(job, e), w = job[(e + 2 | 0)], opens = (904 + Math.imul(n, 12) | 0);
    if (((side === 0) || (sub > 3))) {
      job[2] = (i + 1 | 0);
      job[9] = 0;
      return;
    }
    job[9] = (sub + 1 | 0);
    let len = job[(w + 5 | 0)], ux = (job[(w + 2 | 0)] / len), uy = (job[(w + 3 | 0)] / len), nx = ((-uy) * side), ny = (ux * side), half = (((job[(e + 4 | 0)] - job[(e + 3 | 0)] | 0)) * 0.5);
    if ((sub === 0)) {
      let best = 0, wx0 = 0, wy0 = 0, wx1 = 0, wy1 = 0;
      let window = (-1);
      for (let o = 904; (o < opens); o = (o + 12 | 0)) {
        if (((o === e) || ((job[(o + 8 | 0)] > 0) && (job[(o + 9 | 0)] > 0)))) continue;
        if (!HBAdvice.Ahead(job, e, o, side, true, tmp)) continue;
        if ((job[(o + 5 | 0)] !== 3)) {
          HBAdvice.Add(job, found, 0, ((tmp[4] <= 12000) ? 3 : 2), job[(o + 6 | 0)], job[(e + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
          continue;
        }
        let score = ((job[(o + 4 | 0)] - job[(o + 3 | 0)] | 0) - Math.abs(((((job[o] - job[e] | 0)) * ux) + (((job[(o + 1 | 0)] - job[(e + 1 | 0)] | 0)) * uy))));
        if (((window >= 0) && (score <= best))) continue;
        window = o;
        best = score;
        wx0 = tmp[0];
        wy0 = tmp[1];
        wx1 = tmp[2];
        wy1 = tmp[3];
      }
      if ((window >= 0)) HBAdvice.Add(job, found, 1, ((job[(window + 10 | 0)] < 300) ? 2 : 1), job[(window + 6 | 0)], job[(e + 6 | 0)], wx0, wy0, wx1, wy1);
    }
    else if ((sub === 1)) {
      let end = (2824 + Math.imul(job[6], 8) | 0);
      let from = (job[(w + 4 | 0)] + 10 | 0);
      for (let q = 2824; (q < end); q = (q + 8 | 0)) {
        let type = job[(q + 1 | 0)];
        if ((type === (-1))) {
          let c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]);
          if ((((c * nx) + (s * ny)) < 0.86)) continue;
          let fx = ((job[(q + 2 | 0)] - (c * job[(q + 6 | 0)])) - job[e]), fy = ((job[(q + 3 | 0)] - (s * job[(q + 6 | 0)])) - job[(e + 1 | 0)]), far = ((fx * nx) + (fy * ny)), lat = ((fx * ux) + (fy * uy));
          if ((far > 6000)) continue;
          if (HBAdvice.Lanes(job, job[e], job[(e + 1 | 0)], ux, uy, nx, ny, Math.max((-half), (lat - job[(q + 5 | 0)])), Math.min(half, (lat + job[(q + 5 | 0)])), from, (far - 10), 1, true, w, (-1), tmp)) HBAdvice.Add(job, found, 2, ((far <= 4000) ? 3 : 2), job[q], job[(e + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
        }
        else if ((type === 2)) {
          let dx = (job[(q + 2 | 0)] - job[e] | 0), dy = (job[(q + 3 | 0)] - job[(e + 1 | 0)] | 0), dist = Math.sqrt(((dx * dx) + (dy * dy)));
          if ((((dx * nx) + (dy * ny)) < (0.7 * dist))) continue;
          if (HBAdvice.Clear(job, (job[e] + (nx * from)), (job[(e + 1 | 0)] + (ny * from)), job[(q + 2 | 0)], job[(q + 3 | 0)], 1, true, w, (-1))) HBAdvice.Add(job, found, 4, 2, job[q], job[(e + 6 | 0)], job[e], job[(e + 1 | 0)], job[(q + 2 | 0)], job[(q + 3 | 0)]);
        }
      }
    }
    else if ((sub === 2)) {
      for (let o = 904; (o < opens); o = (o + 12 | 0)) if (((((o !== e) && (job[(o + 5 | 0)] !== 3)) && (HBAdvice.Bath(job, job[(o + 8 | 0)]) !== HBAdvice.Bath(job, job[(o + 9 | 0)]))) && HBAdvice.Ahead(job, e, o, side, true, tmp))) HBAdvice.Add(job, found, 3, 2, job[(o + 6 | 0)], job[(e + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
    }
    else {
      let q = HBAdvice.Standing(job, e, side, 1000, 0);
      let x = job[e], y = job[(e + 1 | 0)], from = (job[(w + 4 | 0)] + 10 | 0);
      if ((q >= 0)) {
        HBAdvice.Add(job, found, 5, 2, job[q], job[(e + 6 | 0)], x, y, job[(q + 2 | 0)], job[(q + 3 | 0)]);
        return;
      }
      let hit = HBAdvice.FirstWall(job, (x + (nx * from)), (y + (ny * from)), (x + (nx * ((from + 1000)))), (y + (ny * ((from + 1000)))), w, tmp);
      if ((hit >= 0)) HBAdvice.Add(job, found, 5, 1, job[(hit + 6 | 0)], job[(e + 6 | 0)], x, y, (x + (nx * ((from + (1000 * tmp[5]))))), (y + (ny * ((from + (1000 * tmp[5]))))));
    }
  },
  Standing(job, o, side, reach, inset) {
    let w = job[(o + 2 | 0)], end = (2824 + Math.imul(job[6], 8) | 0);
    let len = job[(w + 5 | 0)], ux = (job[(w + 2 | 0)] / len), uy = (job[(w + 3 | 0)] / len), nx = ((-uy) * side), ny = (ux * side), half = ((((job[(o + 4 | 0)] - job[(o + 3 | 0)] | 0)) * 0.5) - inset);
    for (let q = 2824; (q < end); q = (q + 8 | 0)) {
      if ((job[(q + 1 | 0)] === (-1))) continue;
      let dx = (job[(q + 2 | 0)] - job[o] | 0), dy = (job[(q + 3 | 0)] - job[(o + 1 | 0)] | 0), far = ((dx * nx) + (dy * ny)), lat = Math.abs(((dx * ux) + (dy * uy)));
      if ((((far <= 0) || (far > (reach + 2500))) || (lat > (half + 2500)))) continue;
      let c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]), hd = job[(q + 6 | 0)], hw = job[(q + 5 | 0)];
      let deep = ((Math.abs(((c * nx) + (s * ny))) * hd) + (Math.abs(((c * ny) - (s * nx))) * hw)), wide = ((Math.abs(((c * ux) + (s * uy))) * hd) + (Math.abs(((c * uy) - (s * ux))) * hw));
      if ((((far - deep) < (job[(w + 4 | 0)] + reach)) && (lat < ((half + wide) - 50)))) return q;
    }
    return (-1);
  },
  FirstWall(job, ax, ay, bx, by, skip, tmp) {
    let rx = (bx - ax), ry = (by - ay), best = 2;
    let hit = (-1), end = (24 + Math.imul(job[4], 8) | 0);
    for (let w = 24; (w < end); w = (w + 8 | 0)) {
      if ((w === skip)) continue;
      let sx = job[(w + 2 | 0)], sy = job[(w + 3 | 0)], d = ((rx * sy) - (ry * sx));
      if ((d === 0)) continue;
      let qx = (job[w] - ax), qy = (job[(w + 1 | 0)] - ay), u = ((((qx * sy) - (qy * sx))) / d);
      if ((((u < 0) || (u > 1)) || (u >= best))) continue;
      let v = ((((qx * ry) - (qy * rx))) / d);
      if (((v < 0) || (v > 1))) continue;
      best = u;
      hit = w;
      tmp[5] = u;
      tmp[6] = (v * job[(w + 5 | 0)]);
    }
    return hit;
  },
  StepDoors(job, tmp, found) {
    let n = job[5], i = job[2];
    while (((i < n) && (job[((904 + Math.imul(i, 12) | 0) + 5 | 0)] === 3))) i++;
    job[2] = (i + 1 | 0);
    if ((i >= n)) {
      HBAdvice.Next(job, 0);
      return;
    }
    let a = (904 + Math.imul(i, 12) | 0), w = job[(a + 2 | 0)], end = (904 + Math.imul(n, 12) | 0);
    if ((job[(a + 5 | 0)] !== 1)) for (let side = (-1); (side <= 1); side = (side + 2 | 0)) {
      if ((HBAdvice.RoomBeside(job, a, side) === 0)) continue;
      let q = HBAdvice.Standing(job, a, side, 500, 100);
      if ((q >= 0)) HBAdvice.Add(job, found, 6, 2, job[q], job[(a + 6 | 0)], job[a], job[(a + 1 | 0)], job[(q + 2 | 0)], job[(q + 3 | 0)]);
    }
    if (HBAdvice.Gap(job, a)) return;
    let len = job[(w + 5 | 0)], nx = ((-job[(w + 3 | 0)] | 0) / len), ny = (job[(w + 2 | 0)] / len);
    let look = (((nx > 0.001) || ((nx > (-0.001)) && (ny > 0))) ? 1 : (-1)), last = a, count = 1;
    let x0 = 0, y0 = 0, x1 = 0, y1 = 0, had = 0;
    for (let b = 904; (b < end); b = (b + 12 | 0)) if (((((b !== a) && (job[(b + 5 | 0)] !== 3)) && !HBAdvice.Gap(job, b)) && HBAdvice.Ahead(job, a, b, (-look | 0), false, tmp))) return;
    for (let k = 0; (k < 6); k++) {
      let near = (-1);
      let best = 0;
      for (let b = 904; (b < end); b = (b + 12 | 0)) {
        if ((((b === a) || (job[(b + 5 | 0)] === 3)) || HBAdvice.Gap(job, b))) continue;
        let far = ((((((job[b] - job[a] | 0)) * nx) + (((job[(b + 1 | 0)] - job[(a + 1 | 0)] | 0)) * ny))) * look);
        if (((far <= (had + 300)) || ((near >= 0) && (far >= best)))) continue;
        if (!HBAdvice.Ahead(job, a, b, look, false, tmp)) continue;
        near = b;
        best = far;
        x0 = tmp[0];
        y0 = tmp[1];
        x1 = tmp[2];
        y1 = tmp[3];
      }
      if ((near < 0)) break;
      if ((((((count === 1) && (best <= 3000)) && !HBAdvice.Beds(job, a, look)) && HBAdvice.Beds(job, a, (-look | 0))) && HBAdvice.Beds(job, near, look))) HBAdvice.Add(job, found, 10, 1, job[(a + 6 | 0)], job[(near + 6 | 0)], x0, y0, x1, y1);
      last = near;
      had = best;
      count++;
    }
    if ((count >= 3)) HBAdvice.Add(job, found, 7, 2, job[(last + 6 | 0)], job[(a + 6 | 0)], x0, y0, x1, y1);
  },
  Gap(job, o) {
    return ((job[(o + 5 | 0)] === 4) && ((job[(o + 4 | 0)] - job[(o + 3 | 0)] | 0) > 1200));
  },
  RoomBeside(job, o, side) {
    return job[(o + (((side === 1) ? 8 : 9)) | 0)];
  },
  Beds(job, o, side) {
    let r = HBAdvice.RoomBeside(job, o, side);
    return ((r > 0) && (((job[(3944 + r | 0)] & 2)) !== 0));
  },
  NOTHING: 0,
  SOLID: 1,
  WINDOW: 2,
  Behind(job, q, reach, tmp) {
    let c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]), hd = job[(q + 6 | 0)], hw = job[(q + 5 | 0)];
    let solid = 0, window = 0;
    tmp[7] = (-1);
    tmp[8] = 0;
    for (let k = (-1); (k <= 1); k++) {
      let x = ((job[(q + 2 | 0)] - (c * ((hd - 60)))) - (((s * hw) * 0.7) * k)), y = ((job[(q + 3 | 0)] - (s * ((hd - 60)))) + (((c * hw) * 0.7) * k));
      let w = HBAdvice.FirstWall(job, x, y, (x - (c * ((reach + 60)))), (y - (s * ((reach + 60)))), (-1), tmp);
      if ((w < 0)) continue;
      let o = HBAdvice.OpeningAt(job, w, tmp[6], 2);
      if ((o < 0)) {
        solid++;
        tmp[7] = w;
      }
      else if ((job[(o + 5 | 0)] === 3)) {
        window++;
        tmp[7] = w;
        tmp[8] = job[(o + 6 | 0)];
      }
    }
    return ((window > 0) ? 2 : ((solid >= 2) ? 1 : 0));
  },
  Judged(type) {
    return ((((type === 0) || (type === 1)) || (type === 2)) || (type === 3));
  },
  StepFurniture(m, f, pull, job, tmp, found) {
    let n = job[6], i = job[2];
    while (((i < n) && !HBAdvice.Judged(job[((2824 + Math.imul(i, 8) | 0) + 1 | 0)]))) i++;
    job[2] = (i + 1 | 0);
    if ((i >= n)) {
      HBAdvice.Next(job, 8);
      return;
    }
    let q = (2824 + Math.imul(i, 8) | 0), type = job[(q + 1 | 0)], id = job[q];
    let x = job[(q + 2 | 0)], y = job[(q + 3 | 0)], c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]), hd = job[(q + 6 | 0)];
    let room = HBFlow.RoomAt(m, f, pull, x, y);
    if ((room === 0)) return;
    let bed = (type === 0), desk = (type === 1), stove = (type === 2);
    let at = (bed ? ((-hd) + 300) : (desk ? ((-hd) - 350) : (stove ? (hd + 350) : 0))), look = (stove ? (-1) : 1), px = (x + (c * at)), py = (y + (s * at));
    let doors = false, sees = false, line = false, wet = false;
    let back = (-1), end = (904 + Math.imul(job[5], 12) | 0);
    for (let o = 904; (o < end); o = (o + 12 | 0)) {
      if (((job[(o + 5 | 0)] === 3) || (job[(o + 8 | 0)] === job[(o + 9 | 0)]))) continue;
      let side = ((job[(o + 8 | 0)] === room) ? 1 : ((job[(o + 9 | 0)] === room) ? (-1) : 0));
      if ((side === 0)) continue;
      let bath = (HBAdvice.Bath(job, HBAdvice.RoomBeside(job, o, (-side | 0))) && !HBAdvice.Bath(job, room));
      let vx = (job[o] - px), vy = (job[(o + 1 | 0)] - py), dist = (Math.sqrt(((vx * vx) + (vy * vy))) + 1), ahead = (((((vx * c) + (vy * s))) * look) / dist);
      if (!bath) {
        doors = true;
        let visible = HBAdvice.Clear(job, px, py, job[o], job[(o + 1 | 0)], 0, false, job[(o + 2 | 0)], (-1));
        if ((visible && (ahead > (-0.25)))) sees = true;
        if ((visible && (ahead < (-0.7)))) back = o;
      }
      if ((((type === 3) || HBAdvice.Gap(job, o)) || !HBAdvice.InStrip(job, o, q, side, tmp))) continue;
      if ((bed && bath)) {
        if (!wet) HBAdvice.Add(job, found, 12, 2, id, job[(o + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
        wet = true;
      }
      else if ((!bath && !line)) {
        line = true;
        let wx = (job[o] - x), wy = (job[(o + 1 | 0)] - y), feet = ((((wx * c) + (wy * s))) / ((Math.sqrt(((wx * wx) + (wy * wy))) + 1)));
        if (bed) HBAdvice.Add(job, found, 11, ((feet > 0.8) ? 3 : 2), id, job[(o + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
        else if (desk) HBAdvice.Add(job, found, 19, 1, id, job[(o + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
        else HBAdvice.Add(job, found, 24, 2, id, job[(o + 6 | 0)], tmp[0], tmp[1], tmp[2], tmp[3]);
      }
    }
    let behind = HBAdvice.Behind(job, q, (desk ? 1500 : (stove ? 300 : 450)), tmp), wall = (Math.trunc(tmp[7]) | 0), window = (Math.trunc(tmp[8]) | 0);
    let bx = (x - (c * hd)), by = (y - (s * hd));
    if (bed) {
      if ((doors && !sees)) HBAdvice.Add(job, found, 13, 2, id, 0, px, py, (px + (c * 900)), (py + (s * 900)));
      if ((behind === 0)) HBAdvice.Add(job, found, 14, 2, id, 0, px, py, (bx - (c * 450)), (by - (s * 450)));
      if ((behind === 2)) HBAdvice.Add(job, found, 15, 2, id, window, px, py, (bx - (c * 200)), (by - (s * 200)));
      if ((behind !== 0)) HBAdvice.BathBehind(m, f, pull, job, found, q, wall, bx, by, c, s, room);
      HBAdvice.Corner(job, found, id, px, py);
    }
    else if (desk) {
      if ((doors && (((back >= 0) || !sees)))) HBAdvice.Add(job, found, 18, 2, id, ((back >= 0) ? job[(back + 6 | 0)] : 0), px, py, ((back >= 0) ? job[back] : (px - (c * 900))), ((back >= 0) ? job[(back + 1 | 0)] : (py - (s * 900))));
      else if ((behind !== 1)) HBAdvice.Add(job, found, 20, 1, id, window, px, py, (px - (c * 900)), (py - (s * 900)));
    }
    else if (stove) {
      if ((back >= 0)) HBAdvice.Add(job, found, 23, 1, id, job[(back + 6 | 0)], px, py, job[back], job[(back + 1 | 0)]);
      if ((behind !== 1)) HBAdvice.Add(job, found, 25, 1, id, window, px, py, bx, by);
      HBAdvice.Water(m, f, pull, job, found, q, room, c, s);
    }
    else if ((back >= 0)) HBAdvice.Add(job, found, 21, 1, id, job[(back + 6 | 0)], px, py, job[back], job[(back + 1 | 0)]);
    else if ((behind !== 1)) HBAdvice.Add(job, found, 22, 1, id, window, px, py, (bx - (c * 450)), (by - (s * 450)));
  },
  BathBehind(m, f, pull, job, found, bed, wall, bx, by, c, s, room) {
    let end = (2824 + Math.imul(job[6], 8) | 0), best = (-1), worst = 0;
    for (let q = 2824; (q < end); q = (q + 8 | 0)) {
      let type = job[(q + 1 | 0)], sev = ((type === 8) ? 2 : (((type === 10) || (type === 9)) ? 1 : 0));
      if ((sev <= worst)) continue;
      let dx = (job[(q + 2 | 0)] - bx), dy = (job[(q + 3 | 0)] - by), past = (-(((dx * c) + (dy * s)))), lat = Math.abs(((dy * c) - (dx * s)));
      let k = Math.abs(((HBStore.Cos(job[(q + 4 | 0)]) * c) + (HBStore.Sin(job[(q + 4 | 0)]) * s))), deep = ((k * job[(q + 6 | 0)]) + (((1 - k)) * job[(q + 5 | 0)])), wide = ((k * job[(q + 5 | 0)]) + (((1 - k)) * job[(q + 6 | 0)]));
      if ((((past < 0) || ((past - deep) > (Math.imul(2, job[(wall + 4 | 0)]) + 450 | 0))) || (lat > (job[(bed + 5 | 0)] + wide)))) continue;
      if ((HBFlow.RoomAt(m, f, pull, job[(q + 2 | 0)], job[(q + 3 | 0)]) === room)) continue;
      worst = sev;
      best = q;
    }
    if ((best >= 0)) HBAdvice.Add(job, found, 16, worst, job[bed], job[best], bx, by, job[(best + 2 | 0)], job[(best + 3 | 0)]);
  },
  Corner(job, found, id, px, py) {
    let walls = (24 + Math.imul(job[4], 8) | 0);
    for (let w = 24; (w < walls); w = (w + 8 | 0)) for (let k = 0; (k < 2); k++) {
      let ex = (job[w] + (k * job[(w + 2 | 0)])), ey = (job[(w + 1 | 0)] + (k * job[(w + 3 | 0)])), vx = (px - ex), vy = (py - ey), dist = Math.sqrt(((vx * vx) + (vy * vy)));
      if (((dist > 2500) || (dist < 200))) continue;
      let sx = 0, sy = 0, near = (job[(w + 4 | 0)] + 60 | 0);
      let count = 0;
      let other = false;
      for (let v = 24; ((v < walls) && !other); v = (v + 8 | 0)) {
        let ax = (job[v] - ex), ay = (job[(v + 1 | 0)] - ey), len = job[(v + 5 | 0)], ux = (job[(v + 2 | 0)] / len), uy = (job[(v + 3 | 0)] / len);
        let along = (-(((ax * ux) + (ay * uy)))), off = Math.abs(((ay * ux) - (ax * uy)));
        if ((((off > near) || (along < (-near))) || (along > (len + near)))) continue;
        if ((((along > near) && (along < (len - near))) || (v < w))) {
          other = true;
          continue;
        }
        let way = ((along <= near) ? 1 : (-1));
        sx = (sx + (ux * way));
        sy = (sy + (uy * way));
        count++;
      }
      let size = Math.sqrt(((sx * sx) + (sy * sy)));
      if ((((other || (count !== 2)) || (size < 1.3)) || (size > 1.6))) continue;
      if (((-(((vx * sx) + (vy * sy)))) < ((0.94 * dist) * size))) continue;
      if (!HBAdvice.Clear(job, (ex + (vx * 0.15)), (ey + (vy * 0.15)), px, py, 0, true, (-1), (-1))) continue;
      HBAdvice.Add(job, found, 17, 1, id, job[(w + 6 | 0)], ex, ey, px, py);
      return;
    }
    let end = (2824 + Math.imul(job[6], 8) | 0);
    for (let q = 2824; (q < end); q = (q + 8 | 0)) {
      if (((job[(q + 7 | 0)] === 0) || ((job[(q + 5 | 0)] + job[(q + 6 | 0)] | 0) < 600))) continue;
      let c = HBStore.Cos(job[(q + 4 | 0)]), s = HBStore.Sin(job[(q + 4 | 0)]);
      for (let k = 0; (k < 4); k++) {
        let a = ((k < 2) ? 1 : (-1)), b = (((k % 2 | 0) === 0) ? 1 : (-1)), ex = ((job[(q + 2 | 0)] + ((c * a) * job[(q + 6 | 0)])) - ((s * b) * job[(q + 5 | 0)])), ey = ((job[(q + 3 | 0)] + ((s * a) * job[(q + 6 | 0)])) + ((c * b) * job[(q + 5 | 0)]));
        let vx = (px - ex), vy = (py - ey), dist = Math.sqrt(((vx * vx) + (vy * vy))), aim = ((((vx * (((c * a) - (s * b)))) + (vy * (((s * a) + (c * b)))))) * 0.7071);
        if ((((dist > 1500) || (dist < 200)) || (aim < (0.96 * dist)))) continue;
        if (!HBAdvice.Clear(job, (ex + (vx * 0.05)), (ey + (vy * 0.05)), px, py, 0, false, (-1), (-1))) continue;
        HBAdvice.Add(job, found, 17, 1, id, job[q], ex, ey, px, py);
        return;
      }
    }
  },
  Water(m, f, pull, job, found, stove, room, c, s) {
    let end = (2824 + Math.imul(job[6], 8) | 0);
    for (let q = 2824; (q < end); q = (q + 8 | 0)) {
      let sink = (job[(q + 1 | 0)] === 7);
      if ((!sink && (job[(q + 1 | 0)] !== 6))) continue;
      let dx = (job[(q + 2 | 0)] - job[(stove + 2 | 0)] | 0), dy = (job[(q + 3 | 0)] - job[(stove + 3 | 0)] | 0);
      let k = Math.abs(((HBStore.Cos(job[(q + 4 | 0)]) * c) + (HBStore.Sin(job[(q + 4 | 0)]) * s))), deep = ((k * job[(q + 6 | 0)]) + (((1 - k)) * job[(q + 5 | 0)])), wide = ((k * job[(q + 5 | 0)]) + (((1 - k)) * job[(q + 6 | 0)]));
      let ahead = ((dx * c) + (dy * s)), lat = Math.abs(((dy * c) - (dx * s))), gapA = ((ahead - deep) - job[(stove + 6 | 0)]), gapL = ((lat - wide) - job[(stove + 5 | 0)]);
      let beside = (((gapL >= (-50)) && (Math.abs(ahead) < (deep + job[(stove + 6 | 0)]))) && (gapL < ((sink ? 590 : 290))));
      let facing = (((gapA >= 0) && (gapL < (-100))) && (gapA < ((sink ? 1200 : 1000))));
      if (((!beside && !facing) || (HBFlow.RoomAt(m, f, pull, job[(q + 2 | 0)], job[(q + 3 | 0)]) !== room))) continue;
      HBAdvice.Add(job, found, (sink ? 26 : 27), (sink ? 2 : 1), job[stove], job[q], job[(stove + 2 | 0)], job[(stove + 3 | 0)], job[(q + 2 | 0)], job[(q + 3 | 0)]);
    }
  },
  StepBelow(t, m, f, pull, job, found) {
    let below = HBGeom.LevelBelow(t, job[0]), end = HBStore.At(t[0]), o = job[2];
    if ((below < 0)) {
      HBAdvice.Next(job, 0);
      return;
    }
    for (let k = 0; ((k < 40) && (o < end)); k++) {
      let r = o, kind = t[(o + 1 | 0)];
      o = (o + 12 | 0);
      if ((t[(r + 2 | 0)] !== t[below])) continue;
      let x = t[(r + 3 | 0)], y = t[(r + 4 | 0)];
      if (((kind === 3) && (t[(r + 8 | 0)] === 1))) {
        let w = HBStore.Find(t, t[(r + 3 | 0)]);
        let len = HBStore.WallLength(t, w), ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len), at = (t[(r + 4 | 0)] + (t[(r + 5 | 0)] * 0.5));
        x = ((t[(w + 3 | 0)] + (ux * at)) - (uy * 500));
        y = ((t[(w + 4 | 0)] + (uy * at)) + (ux * 500));
        if (!HBGeom.OnFloor(t, t[below], x, y)) {
          x = (x + (uy * 1000));
          y = (y - (ux * 1000));
        }
      }
      else if (((kind !== 6) || ((t[(r + 6 | 0)] !== 0) && (t[(r + 6 | 0)] !== 2)))) continue;
      k = (k + 5 | 0);
      let room = HBFlow.RoomAt(m, f, pull, x, y), best = (-1), things = (2824 + Math.imul(job[6], 8) | 0);
      if (!HBAdvice.Bath(job, room)) continue;
      for (let q = 2824; ((q < things) && (best < 0)); q = (q + 8 | 0)) {
        let type = job[(q + 1 | 0)];
        if ((((((type === 8) || (type === 10)) || (type === 9))) && (HBFlow.RoomAt(m, f, pull, job[(q + 2 | 0)], job[(q + 3 | 0)]) === room))) best = q;
      }
      if ((best >= 0)) HBAdvice.Add(job, found, 28, 2, job[best], t[r], job[(best + 2 | 0)], job[(best + 3 | 0)], x, y);
    }
    job[2] = o;
    if ((o >= end)) HBAdvice.Next(job, 0);
  },
  IsRun(rule) {
    return ((((rule === 0) || (rule === 1)) || (rule === 2)) || (rule === 7));
  },
  PaintRuns(job, found, m, cls, right, up, speed) {
    for (let k = 0; (k < job[3]); k++) if (HBAdvice.IsRun(found[Math.imul(k, 8)])) HBFlow.Rush(m, cls, right, up, speed, found[(Math.imul(k, 8) + 4 | 0)], found[(Math.imul(k, 8) + 5 | 0)], found[(Math.imul(k, 8) + 6 | 0)], found[(Math.imul(k, 8) + 7 | 0)]);
  },
  Severity(sev) {
    return ((sev >= 3) ? "serious" : ((sev === 2) ? "worth fixing" : "minor"));
  },
  Name(rule) {
    switch (rule) {
      case 0:
        return "Front door looks at the back door";
      case 1:
        return "Front door looks out of a window";
      case 2:
        return "Stairs face the front door";
      case 3:
        return "Bathroom faces the front door";
      case 4:
        return "Stove in view of the front door";
      case 5:
        return "No room to arrive";
      case 6:
        return "Something stands in a doorway";
      case 7:
        return "Three doors in a row";
      case 8:
        return "Middle of the house not kept free";
      case 9:
        return "Missing corner";
      case 10:
        return "Bedroom doors face each other";
      case 11:
        return "Bed in line with the door";
      case 12:
        return "Bed faces the bathroom door";
      case 13:
        return "Cannot see the door from bed";
      case 14:
        return "No wall behind the bed";
      case 15:
        return "Bed under a window";
      case 16:
        return "Bathroom behind the bed\u0027s head";
      case 17:
        return "Sharp corner points at the bed";
      case 18:
        return "Back to the door at the desk";
      case 19:
        return "Desk in line with the door";
      case 20:
        return "Nothing solid behind the desk";
      case 21:
        return "Sofa has its back to the door";
      case 22:
        return "Nothing solid behind the sofa";
      case 23:
        return "Back to the door at the stove";
      case 24:
        return "Stove in line with the door";
      case 25:
        return "No solid wall behind the stove";
      case 26:
        return "Stove and sink too close";
      case 27:
        return "Stove and fridge too close";
      case 28:
        return "Bathroom above door, stove or bed";
      default:
        return "";
    }
  },
  Says(rule) {
    switch (rule) {
      case 0:
        return "Qi comes in and is gone again before it reaches the rooms.";
      case 1:
        return "Qi heads straight for the glass instead of the rooms. Milder than a back door.";
      case 2:
        return "Qi races up, or down and out of the door, and passes the ground floor by.";
      case 3:
        return "The first thing qi meets is the room where things drain away.";
      case 4:
        return "The stove stands for the household\u0027s wealth and should not be on show.";
      case 5:
        return "Qi needs an open spot inside the front door to gather before it moves on.";
      case 6:
        return "Qi cannot get into the room properly, and goes stale.";
      case 7:
        return "Qi speeds up along a straight line of doors.";
      case 8:
        return "The middle is the heart of the house. Drains, fire and stairs unsettle it.";
      case 9:
        return "A full rectangle is whole; a big bite out of it leaves a part of life without a place.";
      case 10:
        return "Doors mouth to mouth are said to make people quarrel.";
      case 11:
        return "The sleeper lies in the stream from the door. Feet towards the door is the worst.";
      case 12:
        return "Damp, used-up qi flows out towards the sleeper.";
      case 13:
        return "You rest better when you can see who comes in.";
      case 14:
        return "A solid wall at the head gives support.";
      case 15:
        return "Glass gives the head no support, and rest leaks away.";
      case 16:
        return "Drains run behind the sleeper\u0027s head.";
      case 17:
        return "A sharp edge sends a cutting line at the sleeper.";
      case 18:
        return "You cannot see who comes in, so you are never at ease.";
      case 19:
        return "You sit in the stream from the door.";
      case 20:
        return "A solid wall behind you gives support.";
      case 21:
        return "People on it cannot see who comes in.";
      case 22:
        return "A solid wall behind gives support.";
      case 23:
        return "The cook cannot see who comes in.";
      case 24:
        return "The stream from the door disturbs the fire.";
      case 25:
        return "The fire has no backing, and its gain blows away.";
      case 26:
        return "Water and fire clash.";
      case 27:
        return "The fridge counts as cold and water, and clashes with fire.";
      case 28:
        return "Water drains down onto the entrance, the fire or the sleeper.";
      default:
        return "";
    }
  },
  Fix(rule) {
    switch (rule) {
      case 0:
        return "Put a wall or tall shelf in between.";
      case 1:
        return "Put a wall or tall shelf in between.";
      case 2:
        return "Turn the stairs, or screen them off.";
      case 3:
        return "Move its door, or keep it shut.";
      case 4:
        return "Move the stove, or screen it off.";
      case 5:
        return "Keep a metre clear inside the door.";
      case 6:
        return "Move it half a metre from the door.";
      case 7:
        return "Move one door aside by its width.";
      case 8:
        return "Move it towards an outside wall.";
      case 9:
        return "Build in the corner, or plant a tree.";
      case 10:
        return "Move one door along, or keep them shut.";
      case 11:
        return "Slide it out of the doorway\u0027s strip.";
      case 12:
        return "Move the bed, or keep that door shut.";
      case 13:
        return "Turn the bed, or hang a mirror.";
      case 14:
        return "Push its head against a wall.";
      case 15:
        return "Use another wall, or a high headboard.";
      case 16:
        return "Put its head against another wall.";
      case 17:
        return "Move the bed, or put a plant there.";
      case 18:
        return "Turn the desk, with a wall behind you.";
      case 19:
        return "Slide it out of the doorway\u0027s strip.";
      case 20:
        return "Put your back to a wall, no window.";
      case 21:
        return "Turn it, or put a low cabinet behind.";
      case 22:
        return "Push it against a wall, no window.";
      case 23:
        return "Move it, or hang a mirror by the stove.";
      case 24:
        return "Slide it out of the doorway\u0027s strip.";
      case 25:
        return "Put it on a wall without a window.";
      case 26:
        return "Leave 60 cm of worktop between.";
      case 27:
        return "Put a cupboard between them.";
      case 28:
        return "Swap it with another room upstairs.";
      default:
        return "";
    }
  },
  Who(rule) {
    switch (rule) {
      case 0:
        return "Most schools.";
      case 1:
        return "Most schools; some call it minor.";
      case 2:
        return "Many; milder when the stairs are further off.";
      case 3:
        return "Common in Chinese and Western practice.";
      case 4:
        return "Chinese house feng shui.";
      case 5:
        return "Common practice; the one metre is ours.";
      case 6:
        return "Common practice; the half metre is ours.";
      case 7:
        return "Popular practice.";
      case 8:
        return "Chinese house feng shui and Western practice.";
      case 9:
        return "Most schools, but they disagree on how much must be missing.";
      case 10:
        return "Chinese folk practice; many ignore it.";
      case 11:
        return "Most schools.";
      case 12:
        return "Chinese and Western practice.";
      case 13:
        return "The commanding position of Western practice.";
      case 14:
        return "Most schools.";
      case 15:
        return "Popular practice.";
      case 16:
        return "Popular practice; some say it is out of date.";
      case 17:
        return "Popular practice (poison arrows).";
      case 18:
        return "The commanding position of Western practice.";
      case 19:
        return "The commanding position of Western practice.";
      case 20:
        return "The commanding position of Western practice.";
      case 21:
        return "Popular practice.";
      case 22:
        return "Popular practice.";
      case 23:
        return "Western practice.";
      case 24:
        return "Popular practice.";
      case 25:
        return "Popular practice.";
      case 26:
        return "Common; they disagree on the distance.";
      case 27:
        return "Some; others do not count a fridge as water.";
      case 28:
        return "Popular practice.";
      default:
        return "";
    }
  },
};

export const HBEdit = {
  OP_PUT: 1,
  OP_DELETE: 2,
  OP_GRID: 3,
  OPSTRIDE: 13,
  MAX_OPS: 400,
  MAX_BYTES: 14500,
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
  Named(named, names, id) {
    for (let i = 0; (i < names); i++) if ((named[Math.imul(i, 2)] === id)) return named[(Math.imul(i, 2) + 1 | 0)];
    return id;
  },
  Try(t, ops, scratch, tmp, undo) {
    copy(t, 0, scratch, 0, t.length);
    let len = (1 + Math.imul(ops[0], 13) | 0);
    if ((len > tmp.length)) return 24;
    copy(ops, 0, tmp, 0, len);
    return HBEdit.Apply(scratch, tmp, undo);
  },
  Touched(ops, ids) {
    return HBEdit.Ids(ops, 1, ids);
  },
  Gone(ops, ids) {
    return HBEdit.Ids(ops, 2, ids);
  },
  Ids(ops, op, ids) {
    let n = 0;
    for (let i = 0; ((i < ops[0]) && (n < ids.length)); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if ((ops[p] === op)) {
        ids[n] = ops[(p + 1 | 0)];
        n++;
      }
    }
    return n;
  },
  TooBig(t, ops) {
    if ((ops[0] > 400)) return true;
    if ((Math.imul(Math.imul(ops[0], 2), 53) <= 14500)) return false;
    let e = HBEdit.Expect(t, ops);
    return (((HBEdit.ToBytes(ops).length + HBEdit.ToBytes(e).length | 0) + Math.imul(4, ((ops[0] - e[0] | 0))) | 0) > 14500);
  },
  Apply(t, ops, undo) {
    let n = ops[0];
    if (((((n < 1) || (n > 400)) || ((1 + Math.imul(n, 13) | 0) > ops.length)) || ((1 + Math.imul(n, 13) | 0) > undo.length))) return 15;
    let next = t[1];
    let code = 0;
    let named = new Int32Array(Math.imul(n, 2));
    let names = 0;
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
      if ((id < 0)) {
        named[Math.imul(names, 2)] = id;
        named[(Math.imul(names, 2) + 1 | 0)] = fresh;
        names++;
      }
    }
    for (let i = 0; ((i < n) && (names > 0)); i++) {
      let p = (1 + Math.imul(i, 13) | 0);
      if ((ops[p] !== 1)) continue;
      if ((ops[((p + 1 | 0) + 2 | 0)] < 0)) ops[((p + 1 | 0) + 2 | 0)] = HBEdit.Named(named, names, ops[((p + 1 | 0) + 2 | 0)]);
      if (((ops[((p + 1 | 0) + 1 | 0)] === 3) && (ops[((p + 1 | 0) + 3 | 0)] < 0))) ops[((p + 1 | 0) + 3 | 0)] = HBEdit.Named(named, names, ops[((p + 1 | 0) + 3 | 0)]);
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
        let gone = undo[(((1 + Math.imul((((n - 1 | 0) - i | 0)), 13) | 0) + 1 | 0) + 1 | 0)];
        if (((((gone === 1) || (gone === 2))) && HBRules.InUse(t, id))) code = 11;
        continue;
      }
      code = HBRules.CheckRecord(t, o);
      let kind = t[(o + 1 | 0)];
      if (((code === 0) && (kind === 2))) {
        let end = HBStore.At(t[0]);
        for (let w = 8; ((w < end) && (code === 0)); w = (w + 12 | 0)) if (((t[(w + 1 | 0)] === 3) && (t[(w + 3 | 0)] === id))) code = HBRules.CheckRecord(t, w);
      }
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
    if ((((pos < 0) || (r[0] < 1)) || (r[0] > 400))) return none;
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

export const HBFixtures = {
  BAR: 0,
  OVAL: 2,
  SOFT: 3,
  BALL: 4,
  WOOD: 19,
  WALNUT: 20,
  WHITE: 21,
  STEEL: 22,
  BLACK: 23,
  CHROME: 24,
  CERAMIC: 29,
  WATER: 30,
  STONE: 31,
  PAINT: 32,
  SCREEN: 33,
  GLOW: 34,
  LEAF2: 47,
  HOT: 37,
  COLD: 38,
  BRASS: 41,
  TANK: 42,
  SHADOW: 44,
  YELLOW: 45,
  PANEL: 48,
  GLASS: 4,
  Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1) {
    return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1);
  },
  Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick) {
    return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick);
  },
  Parts(type, w, d, h, b) {
    switch (type) {
      case 2:
        return HBFixtures.Stove(b, w, d, h);
      case 5:
        return HBFixtures.Cabinet(b, w, d, h);
      case 6:
        return HBFixtures.Fridge(b, w, d, h);
      case 7:
        return HBFixtures.Sink(b, w, d, h);
      case 8:
        return HBFixtures.Toilet(b, w, d, h);
      case 9:
        return HBFixtures.Shower(b, w, d, h);
      case 10:
        return HBFixtures.Bath(b, w, d, h);
      case 12:
        return HBFixtures.WaterHeater(b, w, d, h);
      case 13:
        return HBFixtures.Washer(b, w, d, h, false);
      case 14:
        return HBFixtures.Washer(b, w, d, h, true);
      case 15:
        return HBFixtures.Dishwasher(b, w, d, h);
      default:
        return HBFixtures.Box(b, 0, 0, 7, ((-d | 0) / 2 | 0), ((-w | 0) / 2 | 0), 0, (d / 2 | 0), (w / 2 | 0), h);
    }
  },
  Tap(b, n, x, z, tall, reach) {
    n = HBFixtures.Rod(b, n, 24, x, 0, z, x, 0, (z + tall | 0), 34);
    n = HBFixtures.Rod(b, n, 24, (x - 14 | 0), 0, (z + tall | 0), (x + reach | 0), 0, (z + tall | 0), 30);
    n = HBFixtures.Rod(b, n, 24, ((x + reach | 0) - 12 | 0), 0, (z + tall | 0), ((x + reach | 0) - 12 | 0), 0, ((z + tall | 0) - 60 | 0), 28);
    n = HBFixtures.Box(b, n, 2, 37, (x - 22 | 0), (-122), z, (x + 22 | 0), (-78), (z + 50 | 0));
    return HBFixtures.Box(b, n, 2, 38, (x - 22 | 0), 78, z, (x + 22 | 0), 122, (z + 50 | 0));
  },
  Stove(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFixtures.Box(b, n, 0, 23, ((-D | 0) + 20 | 0), ((-W | 0) + 10 | 0), 0, (D - 60 | 0), (W - 10 | 0), 90);
    n = HBFixtures.Box(b, n, 0, 22, (-D | 0), (-W | 0), 80, (D - 30 | 0), W, (h - 20 | 0));
    n = HBFixtures.Box(b, n, 0, 23, (-D | 0), (-W | 0), (h - 20 | 0), (D - 10 | 0), W, h);
    n = HBFixtures.Box(b, n, 0, 22, (-D | 0), (-W | 0), h, ((-D | 0) + 50 | 0), W, (h + 170 | 0));
    n = HBFixtures.Box(b, n, 0, 33, ((-D | 0) + 45 | 0), (-110), (h + 50 | 0), ((-D | 0) + 56 | 0), 110, (h + 130 | 0));
    for (let i = 0; (i < 4); i++) {
      let x = ((i < 2) ? (((-D | 0) / 2 | 0) + 50 | 0) : ((D / 2 | 0) - 20 | 0)), y = (((i % 2 | 0) === 0) ? ((-W | 0) / 2 | 0) : (W / 2 | 0)), r = (((i === 0) || (i === 3)) ? 95 : 120);
      n = HBFixtures.Box(b, n, 2, 22, (x - r | 0), (y - r | 0), h, (x + r | 0), (y + r | 0), (h + 8 | 0));
      n = HBFixtures.Box(b, n, 2, 23, ((x - r | 0) + 14 | 0), ((y - r | 0) + 14 | 0), h, ((x + r | 0) - 14 | 0), ((y + r | 0) - 14 | 0), (h + 12 | 0));
      n = HBFixtures.Box(b, n, 2, 37, (x - (r / 2 | 0) | 0), (y - (r / 2 | 0) | 0), h, (x + (r / 2 | 0) | 0), (y + (r / 2 | 0) | 0), (h + 15 | 0));
    }
    for (let i = 0; (i < 5); i++) {
      let y = ((-W | 0) + (Math.imul(w, ((Math.imul(i, 2) + 1 | 0))) / 10 | 0) | 0);
      n = HBFixtures.Rod(b, n, 23, (D - 30 | 0), y, (h - 75 | 0), (D + 8 | 0), y, (h - 75 | 0), 52);
    }
    n = HBFixtures.Box(b, n, 0, 24, (D - 32 | 0), ((-W | 0) + 12 | 0), 270, (D - 8 | 0), (W - 12 | 0), (h - 140 | 0));
    n = HBFixtures.Box(b, n, 0, 33, (D - 12 | 0), ((-W | 0) + 90 | 0), 350, (D - 3 | 0), (W - 90 | 0), (h - 270 | 0));
    n = HBFixtures.Rod(b, n, 21, (D + 28 | 0), ((-W | 0) + 60 | 0), (h - 190 | 0), (D + 28 | 0), (W - 60 | 0), (h - 190 | 0), 32);
    return HBFixtures.Box(b, n, 0, 24, (D - 32 | 0), ((-W | 0) + 12 | 0), 105, (D - 8 | 0), (W - 12 | 0), 255);
  },
  Cabinet(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, count = HBGrid.Round((w / 480));
    if ((count < 1)) count = 1;
    let kitchen = ((d >= 500) && (h < 1200));
    let front = (D - ((kitchen ? 40 : 20)) | 0), skin = (kitchen ? 32 : 19), side = (kitchen ? 32 : 20);
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 10 | 0), 0, (front - 50 | 0), (W - 10 | 0), 100);
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 1 | 0), 95, (front - 5 | 0), (W - 1 | 0), (h - 38 | 0));
    n = HBFixtures.Box(b, n, 0, side, (-D | 0), (-W | 0), 95, (front - 8 | 0), ((-W | 0) + 16 | 0), (h - 38 | 0));
    n = HBFixtures.Box(b, n, 0, side, (-D | 0), (W - 16 | 0), 95, (front - 8 | 0), W, (h - 38 | 0));
    n = HBFixtures.Box(b, n, 0, (kitchen ? 31 : 20), (-D | 0), (-W | 0), (h - 40 | 0), D, W, h);
    if ((h > 1200)) return HBFurniture.Fronts(b, n, skin, front, (-W | 0), W, 105, (h - 50 | 0), count, true);
    let split = (h - 220 | 0);
    n = HBFurniture.Fronts(b, n, skin, front, (-W | 0), W, 105, (split - 8 | 0), count, false);
    for (let i = 0; (i < count); i++) {
      let a = (((-W | 0) + (Math.imul(w, i) / count | 0) | 0) + 6 | 0), e = (((-W | 0) + (Math.imul(w, ((i + 1 | 0))) / count | 0) | 0) - 6 | 0), z = ((((split + h | 0) - 46 | 0)) / 2 | 0);
      n = HBFixtures.Box(b, n, 0, skin, (front - 5 | 0), a, (split + 4 | 0), (front + 14 | 0), e, (h - 50 | 0));
      n = HBFixtures.Rod(b, n, 24, (front + 32 | 0), ((((a + e | 0)) / 2 | 0) - 80 | 0), z, (front + 32 | 0), ((((a + e | 0)) / 2 | 0) + 80 | 0), z, 18);
    }
    return n;
  },
  Fridge(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), split = (Math.imul(h, 36) / 100 | 0), n = 0;
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 4 | 0), 0, (D - 60 | 0), (W - 4 | 0), (h - 6 | 0));
    n = HBFixtures.Box(b, n, 0, 22, (-D | 0), (-W | 0), 40, (D - 80 | 0), W, h);
    n = HBFixtures.Box(b, n, 0, 24, (D - 64 | 0), ((-W | 0) + 4 | 0), (split + 6 | 0), D, (-5), h);
    n = HBFixtures.Box(b, n, 0, 24, (D - 64 | 0), 5, (split + 6 | 0), D, (W - 4 | 0), h);
    n = HBFixtures.Box(b, n, 0, 24, (D - 64 | 0), ((-W | 0) + 4 | 0), 70, D, (W - 4 | 0), (split - 6 | 0));
    n = HBFixtures.Rod(b, n, 31, (D + 40 | 0), (-50), (split + 120 | 0), (D + 40 | 0), (-50), (h - 200 | 0), 30);
    n = HBFixtures.Rod(b, n, 31, (D + 40 | 0), 50, (split + 120 | 0), (D + 40 | 0), 50, (h - 200 | 0), 30);
    n = HBFixtures.Rod(b, n, 31, (D + 40 | 0), ((-W | 0) + 120 | 0), (split - 90 | 0), (D + 40 | 0), (W - 120 | 0), (split - 90 | 0), 30);
    n = HBFixtures.Box(b, n, 0, 33, (D - 5 | 0), ((-W | 0) + 110 | 0), (Math.imul(h, 58) / 100 | 0), (D + 4 | 0), ((-W | 0) + 300 | 0), (Math.imul(h, 76) / 100 | 0));
    n = HBFixtures.Box(b, n, 0, 30, D, ((-W | 0) + 130 | 0), (Math.imul(h, 71) / 100 | 0), (D + 7 | 0), ((-W | 0) + 280 | 0), (Math.imul(h, 74) / 100 | 0));
    n = HBFixtures.Box(b, n, 0, 45, (D - 5 | 0), (W - 190 | 0), (Math.imul(h, 74) / 100 | 0), (D + 3 | 0), (W - 110 | 0), (Math.imul(h, 79) / 100 | 0));
    return HBFixtures.Box(b, n, 0, 21, (D - 5 | 0), (W - 270 | 0), (Math.imul(h, 60) / 100 | 0), (D + 3 | 0), (W - 130 | 0), (Math.imul(h, 71) / 100 | 0));
  },
  Dishwasher(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 10 | 0), 0, (D - 90 | 0), (W - 10 | 0), 105);
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 1 | 0), 95, (D - 45 | 0), (W - 1 | 0), (h - 38 | 0));
    n = HBFixtures.Box(b, n, 0, 31, (-D | 0), (-W | 0), (h - 40 | 0), D, W, h);
    n = HBFixtures.Box(b, n, 0, 24, (D - 48 | 0), ((-W | 0) + 6 | 0), 110, (D - 26 | 0), (W - 6 | 0), (h - 160 | 0));
    n = HBFixtures.Box(b, n, 0, 33, (D - 48 | 0), ((-W | 0) + 6 | 0), (h - 152 | 0), (D - 26 | 0), (W - 6 | 0), (h - 48 | 0));
    n = HBFixtures.Rod(b, n, 22, (D + 12 | 0), ((-W | 0) + 60 | 0), (h - 200 | 0), (D + 12 | 0), (W - 60 | 0), (h - 200 | 0), 34);
    for (let i = 0; (i < 4); i++) n = HBFixtures.Box(b, n, 0, ((i === 0) ? 47 : 21), (D - 30 | 0), ((W - 190 | 0) + Math.imul(i, 38) | 0), (h - 112 | 0), (D - 22 | 0), ((W - 170 | 0) + Math.imul(i, 38) | 0), (h - 92 | 0));
    n = HBFixtures.Rod(b, n, 21, (D - 28 | 0), (-60), (Math.imul(h, 42) / 100 | 0), (D - 20 | 0), (-60), (Math.imul(h, 42) / 100 | 0), 190);
    n = HBFixtures.Rod(b, n, 30, (D - 28 | 0), (-60), (Math.imul(h, 42) / 100 | 0), (D - 16 | 0), (-60), (Math.imul(h, 42) / 100 | 0), 120);
    return HBFixtures.Box(b, n, 0, 30, (D - 28 | 0), 80, (Math.imul(h, 34) / 100 | 0), (D - 18 | 0), 150, (Math.imul(h, 50) / 100 | 0));
  },
  Sink(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    let DEEP = 150, T = 40;
    let kitchen = (w > 700);
    let skin = (kitchen ? 32 : 19), top = (kitchen ? 31 : 29), bowl = (kitchen ? 24 : 29);
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 10 | 0), 0, (D - 90 | 0), (W - 10 | 0), 100);
    n = HBFixtures.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 1 | 0), 95, (D - 45 | 0), (W - 1 | 0), ((h - 150 | 0) - 20 | 0));
    n = HBFixtures.Box(b, n, 0, skin, (-D | 0), (-W | 0), 95, (D - 48 | 0), ((-W | 0) + 16 | 0), (h - 38 | 0));
    n = HBFixtures.Box(b, n, 0, skin, (-D | 0), (W - 16 | 0), 95, (D - 48 | 0), W, (h - 38 | 0));
    n = HBFixtures.Box(b, n, 0, skin, (D - 50 | 0), ((-W | 0) + 6 | 0), (h - 165 | 0), (D - 26 | 0), (W - 6 | 0), (h - 46 | 0));
    n = HBFurniture.Fronts(b, n, skin, (D - 40 | 0), (-W | 0), W, 105, (h - 175 | 0), ((w < 500) ? 1 : 2), false);
    let half = (((w - 160 | 0) < 560) ? (((w - 160 | 0)) / 2 | 0) : 280), x0 = ((-D | 0) + 130 | 0), x1 = (D - 70 | 0), low = (h - 150 | 0), mid = (((x0 + x1 | 0)) / 2 | 0), tap = ((-D | 0) + 60 | 0);
    n = HBFixtures.Box(b, n, 0, top, (-D | 0), (-W | 0), (h - 40 | 0), x0, W, h);
    n = HBFixtures.Box(b, n, 0, top, x1, (-W | 0), (h - 40 | 0), D, W, h);
    n = HBFixtures.Box(b, n, 0, top, x0, (-W | 0), (h - 40 | 0), x1, (-half | 0), h);
    n = HBFixtures.Box(b, n, 0, top, x0, half, (h - 40 | 0), x1, W, h);
    n = HBFixtures.Box(b, n, 0, bowl, x0, (-half | 0), (low - 15 | 0), x1, half, low);
    n = HBFixtures.Box(b, n, 0, bowl, (x0 - 14 | 0), ((-half | 0) - 14 | 0), low, x0, (half + 14 | 0), (h + 10 | 0));
    n = HBFixtures.Box(b, n, 0, bowl, x1, ((-half | 0) - 14 | 0), low, (x1 + 14 | 0), (half + 14 | 0), (h + 10 | 0));
    n = HBFixtures.Box(b, n, 0, bowl, x0, ((-half | 0) - 14 | 0), low, x1, (-half | 0), (h + 10 | 0));
    n = HBFixtures.Box(b, n, 0, bowl, x0, half, low, x1, (half + 14 | 0), (h + 10 | 0));
    n = HBFixtures.Box(b, n, 2, 44, (mid - 30 | 0), (-30), low, (mid + 30 | 0), 30, (low + 5 | 0));
    n = HBFixtures.Tap(b, n, tap, h, 230, (mid - tap | 0));
    if (kitchen) return HBFixtures.Rod(b, n, 47, ((-D | 0) + 60 | 0), (half - 10 | 0), h, ((-D | 0) + 60 | 0), (half - 10 | 0), (h + 170 | 0), 55);
    n = HBFixtures.Box(b, n, 0, 19, (-D | 0), ((-W | 0) + 20 | 0), (h + 300 | 0), ((-D | 0) + 22 | 0), (W - 20 | 0), (h + 1000 | 0));
    n = HBFixtures.Box(b, n, 0, 30, ((-D | 0) + 18 | 0), ((-W | 0) + 55 | 0), (h + 335 | 0), ((-D | 0) + 26 | 0), (W - 55 | 0), (h + 965 | 0));
    return HBFixtures.Rod(b, n, 34, ((-D | 0) + 60 | 0), ((-W | 0) + 80 | 0), (h + 1050 | 0), ((-D | 0) + 60 | 0), (W - 80 | 0), (h + 1050 | 0), 50);
  },
  Toilet(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), seat = (Math.imul(h, 54) / 100 | 0), bowl = (Math.imul(W, 80) / 100 | 0), n = 0;
    n = HBFixtures.Box(b, n, 3, 29, (-D | 0), ((-W | 0) + 15 | 0), (seat - 60 | 0), ((-D | 0) + 190 | 0), (W - 15 | 0), (h - 25 | 0));
    n = HBFixtures.Box(b, n, 3, 29, (-D | 0), (-W | 0), (h - 45 | 0), ((-D | 0) + 200 | 0), W, h);
    n = HBFixtures.Box(b, n, 2, 24, ((-D | 0) + 65 | 0), (-30), (h - 5 | 0), ((-D | 0) + 125 | 0), 30, (h + 12 | 0));
    n = HBFixtures.Box(b, n, 2, 29, ((-D | 0) + 170 | 0), (Math.imul((-bowl | 0), 65) / 100 | 0), 0, (D - 110 | 0), (Math.imul(bowl, 65) / 100 | 0), (seat - 120 | 0));
    n = HBFixtures.Box(b, n, 0, 29, ((-D | 0) + 60 | 0), (Math.imul((-bowl | 0), 50) / 100 | 0), 0, 0, (Math.imul(bowl, 50) / 100 | 0), (seat - 60 | 0));
    n = HBFixtures.Box(b, n, 2, 29, ((-D | 0) + 170 | 0), (-bowl | 0), (seat - 150 | 0), D, bowl, (seat - 28 | 0));
    n = HBFixtures.Box(b, n, 2, 22, ((-D | 0) + 185 | 0), ((-bowl | 0) + 14 | 0), (seat - 30 | 0), (D - 14 | 0), (bowl - 14 | 0), (seat - 20 | 0));
    n = HBFixtures.Box(b, n, 2, 29, ((-D | 0) + 180 | 0), ((-bowl | 0) + 4 | 0), (seat - 20 | 0), (D - 4 | 0), (bowl - 4 | 0), seat);
    n = HBFixtures.Box(b, n, 2, 22, ((-D | 0) + 240 | 0), (Math.imul((-bowl | 0), 62) / 100 | 0), (seat - 5 | 0), (D - 75 | 0), (Math.imul(bowl, 62) / 100 | 0), (seat + 3 | 0));
    n = HBFixtures.Box(b, n, 2, 30, ((-D | 0) + 262 | 0), (Math.imul((-bowl | 0), 52) / 100 | 0), (seat - 5 | 0), (D - 95 | 0), (Math.imul(bowl, 52) / 100 | 0), (seat + 5 | 0));
    return HBFixtures.Rod(b, n, 21, ((-D | 0) + 200 | 0), 0, (seat + (Math.imul(bowl, 95) / 100 | 0) | 0), ((-D | 0) + 222 | 0), 0, (seat + (Math.imul(bowl, 95) / 100 | 0) | 0), (Math.imul(bowl, 2) - 20 | 0));
  },
  Shower(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, valve = (h / 2 | 0);
    n = HBFixtures.Box(b, n, 0, 29, (-D | 0), (-W | 0), 0, D, W, 90);
    n = HBFixtures.Box(b, n, 0, 22, ((-D | 0) + 60 | 0), ((-W | 0) + 60 | 0), 85, (D - 60 | 0), (W - 60 | 0), 94);
    n = HBFixtures.Box(b, n, 2, 44, (-50), (-50), 90, 50, 50, 98);
    n = HBFixtures.Box(b, n, 0, 30, (-D | 0), (-W | 0), 90, ((-D | 0) + 20 | 0), W, h);
    for (let i = 1; (i < 5); i++) n = HBFixtures.Box(b, n, 0, 21, ((-D | 0) + 15 | 0), (-W | 0), (90 + (Math.imul(((h - 90 | 0)), i) / 5 | 0) | 0), ((-D | 0) + 24 | 0), W, (98 + (Math.imul(((h - 90 | 0)), i) / 5 | 0) | 0));
    n = HBFixtures.Box(b, n, 0, 21, ((-D | 0) + 15 | 0), (((-W | 0) / 3 | 0) - 4 | 0), 90, ((-D | 0) + 24 | 0), (((-W | 0) / 3 | 0) + 4 | 0), h);
    n = HBFixtures.Box(b, n, 0, 21, ((-D | 0) + 15 | 0), ((W / 3 | 0) - 4 | 0), 90, ((-D | 0) + 24 | 0), ((W / 3 | 0) + 4 | 0), h);
    n = HBFixtures.Rod(b, n, 24, (D - 18 | 0), ((-W | 0) + 18 | 0), 90, (D - 18 | 0), ((-W | 0) + 18 | 0), h, 36);
    n = HBFixtures.Rod(b, n, 24, (D - 18 | 0), (W - 18 | 0), 90, (D - 18 | 0), (W - 18 | 0), h, 36);
    n = HBFixtures.Rod(b, n, 24, (D - 18 | 0), ((-W | 0) + 18 | 0), (h - 18 | 0), (D - 18 | 0), (W - 18 | 0), (h - 18 | 0), 36);
    n = HBFixtures.Rod(b, n, 24, (-D | 0), ((-W | 0) + 18 | 0), (h - 18 | 0), (D - 18 | 0), ((-W | 0) + 18 | 0), (h - 18 | 0), 36);
    n = HBFixtures.Rod(b, n, 24, (-D | 0), (W - 18 | 0), (h - 18 | 0), (D - 18 | 0), (W - 18 | 0), (h - 18 | 0), 36);
    n = HBFixtures.Box(b, n, 0, 4, (D - 24 | 0), ((-W | 0) + 30 | 0), 95, (D - 14 | 0), (W - 30 | 0), (h - 30 | 0));
    n = HBFixtures.Box(b, n, 0, 4, ((-D | 0) + 25 | 0), ((-W | 0) + 12 | 0), 95, (D - 30 | 0), ((-W | 0) + 22 | 0), (h - 30 | 0));
    n = HBFixtures.Box(b, n, 0, 4, ((-D | 0) + 25 | 0), (W - 22 | 0), 95, (D - 30 | 0), (W - 12 | 0), (h - 30 | 0));
    n = HBFixtures.Rod(b, n, 23, (D + 20 | 0), (W / 2 | 0), (Math.imul(h, 40) / 100 | 0), (D + 20 | 0), (W / 2 | 0), (Math.imul(h, 60) / 100 | 0), 28);
    n = HBFixtures.Rod(b, n, 24, ((-D | 0) + 50 | 0), 0, valve, ((-D | 0) + 50 | 0), 0, (h - 90 | 0), 30);
    n = HBFixtures.Rod(b, n, 24, ((-D | 0) + 50 | 0), 0, (h - 90 | 0), ((-D | 0) + 300 | 0), 0, (h - 90 | 0), 28);
    n = HBFixtures.Box(b, n, 2, 24, ((-D | 0) + 190 | 0), (-115), (h - 135 | 0), ((-D | 0) + 420 | 0), 115, (h - 100 | 0));
    n = HBFixtures.Rod(b, n, 24, ((-D | 0) + 20 | 0), 0, valve, ((-D | 0) + 70 | 0), 0, valve, 110);
    n = HBFixtures.Box(b, n, 4, 37, ((-D | 0) + 60 | 0), (-80), (valve - 25 | 0), ((-D | 0) + 110 | 0), (-30), (valve + 25 | 0));
    return HBFixtures.Box(b, n, 4, 38, ((-D | 0) + 60 | 0), 30, (valve - 25 | 0), ((-D | 0) + 110 | 0), 80, (valve + 25 | 0));
  },
  Bath(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, water = (h - 130 | 0);
    let RIM = 70;
    n = HBFixtures.Box(b, n, 0, 48, ((-D | 0) + 12 | 0), ((-W | 0) + 12 | 0), 0, (D - 12 | 0), ((-W | 0) + 70 | 0), (h - 40 | 0));
    n = HBFixtures.Box(b, n, 0, 48, ((-D | 0) + 12 | 0), (W - 70 | 0), 0, (D - 12 | 0), (W - 12 | 0), (h - 40 | 0));
    n = HBFixtures.Box(b, n, 0, 48, ((-D | 0) + 12 | 0), ((-W | 0) + 70 | 0), 0, ((-D | 0) + 70 | 0), (W - 70 | 0), (h - 40 | 0));
    n = HBFixtures.Box(b, n, 0, 48, (D - 70 | 0), ((-W | 0) + 70 | 0), 0, (D - 12 | 0), (W - 70 | 0), (h - 40 | 0));
    n = HBFixtures.Box(b, n, 0, 29, (-D | 0), (-W | 0), (h - 50 | 0), D, (((-W | 0) + 70 | 0) + 8 | 0), h);
    n = HBFixtures.Box(b, n, 0, 29, (-D | 0), ((W - 70 | 0) - 8 | 0), (h - 50 | 0), D, W, h);
    n = HBFixtures.Box(b, n, 0, 29, (-D | 0), ((-W | 0) + 70 | 0), (h - 50 | 0), (((-D | 0) + 70 | 0) + 60 | 0), (W - 70 | 0), h);
    n = HBFixtures.Box(b, n, 0, 29, ((D - 70 | 0) - 20 | 0), ((-W | 0) + 70 | 0), (h - 50 | 0), D, (W - 70 | 0), h);
    n = HBFixtures.Box(b, n, 0, 29, ((-D | 0) + 70 | 0), ((-W | 0) + 70 | 0), (water - 60 | 0), (((-D | 0) + 70 | 0) + 60 | 0), (W - 70 | 0), (h - 40 | 0));
    n = HBFixtures.Box(b, n, 0, 29, ((D - 70 | 0) - 20 | 0), ((-W | 0) + 70 | 0), (water - 60 | 0), (D - 70 | 0), (W - 70 | 0), (h - 40 | 0));
    n = HBFixtures.Box(b, n, 0, 30, (((-D | 0) + 70 | 0) + 60 | 0), ((-W | 0) + 70 | 0), (water - 40 | 0), ((D - 70 | 0) - 20 | 0), (W - 70 | 0), water);
    n = HBFixtures.Box(b, n, 4, 21, (D - 420 | 0), (-170), (water - 60 | 0), (D - 130 | 0), 90, (water + 60 | 0));
    n = HBFixtures.Box(b, n, 4, 21, (D - 330 | 0), (-40), (water - 60 | 0), (D - 110 | 0), 200, (water + 40 | 0));
    n = HBFixtures.Box(b, n, 4, 45, 60, 40, (water - 10 | 0), 150, 110, (water + 70 | 0));
    n = HBFixtures.Box(b, n, 4, 45, 115, 52, (water + 45 | 0), 170, 98, (water + 105 | 0));
    return HBFixtures.Tap(b, n, ((-D | 0) + 65 | 0), (h - 5 | 0), 190, 180);
  },
  WaterHeater(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, top = (Math.imul(h, 86) / 100 | 0);
    n = HBFurniture.Legs(b, n, 44, (Math.imul((-D | 0), 6) / 10 | 0), (Math.imul((-W | 0), 6) / 10 | 0), (Math.imul(D, 6) / 10 | 0), (Math.imul(W, 6) / 10 | 0), 80, 50);
    n = HBFixtures.Box(b, n, 2, 44, ((-D | 0) + 15 | 0), ((-W | 0) + 15 | 0), 60, (D - 15 | 0), (W - 15 | 0), 110);
    n = HBFixtures.Box(b, n, 2, 42, (-D | 0), (-W | 0), 105, D, W, (top - 40 | 0));
    n = HBFixtures.Box(b, n, 4, 42, (-D | 0), (-W | 0), (top - 130 | 0), D, W, (top + 50 | 0));
    n = HBFixtures.Box(b, n, 2, 22, ((-D | 0) - 6 | 0), ((-W | 0) - 6 | 0), (Math.imul(h, 24) / 100 | 0), (D + 6 | 0), (W + 6 | 0), ((Math.imul(h, 24) / 100 | 0) + 30 | 0));
    n = HBFixtures.Box(b, n, 2, 22, ((-D | 0) - 6 | 0), ((-W | 0) - 6 | 0), (Math.imul(h, 68) / 100 | 0), (D + 6 | 0), (W + 6 | 0), ((Math.imul(h, 68) / 100 | 0) + 30 | 0));
    n = HBFixtures.Rod(b, n, 37, 0, ((-W | 0) / 2 | 0), (top - 40 | 0), 0, ((-W | 0) / 2 | 0), (h + 120 | 0), 50);
    n = HBFixtures.Rod(b, n, 38, 0, (W / 2 | 0), (top - 40 | 0), 0, (W / 2 | 0), (h + 120 | 0), 50);
    n = HBFixtures.Box(b, n, 2, 41, (-36), (((-W | 0) / 2 | 0) - 36 | 0), (h - 60 | 0), 36, (((-W | 0) / 2 | 0) + 36 | 0), (h - 20 | 0));
    n = HBFixtures.Box(b, n, 2, 41, (-36), ((W / 2 | 0) - 36 | 0), (h - 60 | 0), 36, ((W / 2 | 0) + 36 | 0), (h - 20 | 0));
    n = HBFixtures.Box(b, n, 0, 23, (D - 60 | 0), (-90), (Math.imul(h, 30) / 100 | 0), (D + 45 | 0), 90, (Math.imul(h, 43) / 100 | 0));
    n = HBFixtures.Rod(b, n, 21, (D + 40 | 0), 20, (Math.imul(h, 37) / 100 | 0), (D + 62 | 0), 20, (Math.imul(h, 37) / 100 | 0), 95);
    n = HBFixtures.Rod(b, n, 37, (D + 40 | 0), (-60), (Math.imul(h, 40) / 100 | 0), (D + 55 | 0), (-60), (Math.imul(h, 40) / 100 | 0), 28);
    n = HBFixtures.Box(b, n, 0, 45, (D - 40 | 0), (-80), (Math.imul(h, 50) / 100 | 0), (D + 6 | 0), 80, (Math.imul(h, 62) / 100 | 0));
    n = HBFixtures.Box(b, n, 0, 37, (D - 40 | 0), (-65), (Math.imul(h, 58) / 100 | 0), (D + 9 | 0), 65, (Math.imul(h, 60) / 100 | 0));
    n = HBFixtures.Rod(b, n, 41, (D - 40 | 0), 0, 190, (D + 70 | 0), 0, 190, 36);
    n = HBFixtures.Rod(b, n, 41, 0, (W - 20 | 0), (Math.imul(h, 78) / 100 | 0), 0, (W + 45 | 0), (Math.imul(h, 78) / 100 | 0), 36);
    return HBFixtures.Rod(b, n, 41, 0, (W + 45 | 0), (Math.imul(h, 78) / 100 | 0), 0, (W + 45 | 0), 160, 32);
  },
  Washer(b, w, d, h, dryer) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, z = (Math.imul(h, 45) / 100 | 0), across = (Math.imul(w, 66) / 100 | 0);
    n = HBFixtures.Box(b, n, 0, 44, ((-D | 0) + 20 | 0), ((-W | 0) + 20 | 0), 0, (D - 40 | 0), (W - 20 | 0), 60);
    n = HBFixtures.Box(b, n, 0, 21, (-D | 0), (-W | 0), 40, (D - 20 | 0), W, h);
    n = HBFixtures.Box(b, n, 0, 44, (D - 25 | 0), ((-W | 0) + 8 | 0), (h - 170 | 0), (D - 12 | 0), (W - 8 | 0), (h - 15 | 0));
    n = HBFixtures.Rod(b, n, 24, (D - 20 | 0), 0, (h - 92 | 0), (D + 20 | 0), 0, (h - 92 | 0), 95);
    n = HBFixtures.Box(b, n, 0, 30, (D - 20 | 0), (W / 3 | 0), (h - 125 | 0), (D - 8 | 0), (W - 60 | 0), (h - 60 | 0));
    n = HBFixtures.Rod(b, n, (dryer ? 22 : 24), (D - 30 | 0), 0, z, (D + 8 | 0), 0, z, across);
    n = HBFixtures.Rod(b, n, (dryer ? 21 : 33), (D - 20 | 0), 0, z, (D + 20 | 0), 0, z, (Math.imul(across, 7) / 10 | 0));
    n = HBFixtures.Rod(b, n, 23, (D + 15 | 0), (Math.imul(across, 43) / 100 | 0), (z - 60 | 0), (D + 15 | 0), (Math.imul(across, 43) / 100 | 0), (z + 60 | 0), 24);
    if (!dryer) {
      n = HBFixtures.Box(b, n, 0, 21, (D - 20 | 0), ((-W | 0) + 30 | 0), (h - 150 | 0), (D - 5 | 0), ((-W | 0) / 3 | 0), (h - 35 | 0));
      return HBFixtures.Rod(b, n, 30, D, 0, (z - (across / 9 | 0) | 0), (D + 24 | 0), 0, (z - (across / 9 | 0) | 0), (Math.imul(across, 42) / 100 | 0));
    }
    for (let i = 0; (i < 3); i++) n = HBFixtures.Box(b, n, 0, 44, (D - 22 | 0), ((-W | 0) + 90 | 0), (75 + Math.imul(i, 22) | 0), (D - 15 | 0), (W - 90 | 0), (84 + Math.imul(i, 22) | 0));
    for (let i = 0; (i < 3); i++) n = HBFixtures.Box(b, n, 0, 37, (D - 20 | 0), (((-W | 0) + 60 | 0) + Math.imul(i, 45) | 0), (h - 130 | 0), (D - 6 | 0), (((-W | 0) + 80 | 0) + Math.imul(i, 45) | 0), (h - 55 | 0));
    n = HBFixtures.Rod(b, n, 22, ((-D | 0) + 80 | 0), 0, (h - 30 | 0), ((-D | 0) + 80 | 0), 0, (h + 420 | 0), 120);
    for (let i = 0; (i < 4); i++) n = HBFixtures.Box(b, n, 2, 24, ((-D | 0) + 14 | 0), (-66), ((h + 40 | 0) + Math.imul(i, 100) | 0), ((-D | 0) + 146 | 0), 66, ((h + 70 | 0) + Math.imul(i, 100) | 0));
    return n;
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
  HEAD: 9,
  SOURCES: 10,
  REACHED: 11,
  SEALED: 12,
  DEAD: 13,
  RUSH: 14,
  SUBCURSOR: 15,
  ROW: 16,
  SETTLED_YET: 17,
  ROOMS: 18,
  TAIL: 19,
  STAIR_CELL: 20,
  VISITS: 21,
  META: 24,
  IDLE: 0,
  LINKS: 1,
  WALLS: 2,
  FIND_ROOMS: 3,
  DOORS: 4,
  THINGS: 5,
  CLEAR: 6,
  SPREAD: 7,
  COLLECT: 8,
  POOL: 9,
  WAYS: 10,
  DONE: 11,
  C_OUT: 0,
  C_SEALED: 1,
  C_DEAD: 2,
  C_CALM: 3,
  C_LIVELY: 4,
  C_RUSH: 5,
  C_QUEUED: 9,
  DEAD_BELOW: 0.12,
  LIVELY_ABOVE: 1,
  RUSH_ABOVE: 3,
  TALL: 1200,
  FLAT: 100,
  OVER: 1000000,
  MAX_ROOMS: 60,
  FR_ROW: 7,
  FR_AREA: 0,
  FR_OPEN: 1,
  FR_X: 2,
  FR_Y: 3,
  FR_CENTRE: 4,
  FR_BEST: 5,
  FR_WIDE: 6,
  FMETA: 427,
  PACK: 8192,
  NewMeta() {
    return new Int32Array(24);
  },
  RoomOf(pull, cell) {
    return ((cell < 0) ? 0 : (Math.trunc(((pull[cell] / 8192))) | 0));
  },
  ParentOf(pull, cell) {
    return ((Math.trunc(((pull[cell] - ((Math.trunc(((pull[cell] / 8192))) | 0) * 8192)))) | 0) - 1 | 0);
  },
  RoomAt(m, f, pull, x, y) {
    let r = HBFlow.RoomOf(pull, HBFlow.CellAt(m, x, y));
    return (((r > 0) && (f[(Math.imul(r, 7) + 1 | 0)] > 0)) ? 0 : r);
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
    m[0] = nx;
    m[1] = ny;
    m[2] = ox;
    m[3] = oy;
    m[4] = size;
    m[5] = level;
    HBFlow.Next(m, (any ? 1 : 11));
    m[8] = 0;
    m[9] = 0;
    m[19] = 0;
    m[10] = 0;
    m[11] = 0;
    m[12] = 0;
    m[13] = 0;
    m[14] = 0;
    m[18] = 0;
    m[20] = (-1);
    m[21] = 0;
    m[17] = (any ? 0 : 1);
  },
  CentreX(m, i) {
    return (m[2] + ((((i % m[0] | 0) + 0.5)) * m[4]));
  },
  CentreY(m, i) {
    return (m[3] + ((((i / m[0] | 0) + 0.5)) * m[4]));
  },
  CellAt(m, x, y) {
    if ((m[0] === 0)) return (-1);
    let ix = (Math.trunc(Math.floor((((x - m[2])) / m[4]))) | 0), iy = (Math.trunc(Math.floor((((y - m[3])) / m[4]))) | 0);
    if (((((ix < 0) || (iy < 0)) || (ix >= m[0])) || (iy >= m[1]))) return (-1);
    return (Math.imul(iy, m[0]) + ix | 0);
  },
  Step(t, m, f, cls, right, up, fix, pull, phi, speed, list, budget) {
    while ((((budget > 0) && (m[6] !== 11)) && (m[6] !== 0))) {
      let ph = m[6];
      if ((ph === 1)) budget = (budget - HBFlow.StepLinks(t, m, f, cls, right, up, fix, pull, phi, speed, budget) | 0);
      else if ((ph === 2)) budget = (budget - HBFlow.StepWalls(t, m, right, up) | 0);
      else if ((ph === 3)) budget = (budget - HBFlow.StepRooms(m, f, cls, right, up, pull, list, budget) | 0);
      else if ((ph === 4)) budget = (budget - HBFlow.StepDoors(t, m, f, right, up, fix, pull) | 0);
      else if ((ph === 5)) budget = (budget - HBFlow.StepThings(t, m, cls, fix) | 0);
      else if ((ph === 6)) budget = (budget - HBFlow.StepClear(m, f, cls, right, up, fix, pull, phi, speed, list, budget) | 0);
      else if ((ph === 7)) budget = (budget - HBFlow.StepSpread(m, cls, right, up, fix, pull, phi, speed, list, budget) | 0);
      else if ((ph === 8)) budget = (budget - HBFlow.StepCollect(m, f, cls, fix, pull, phi, speed, list, budget) | 0);
      else if ((ph === 9)) budget = (budget - HBFlow.StepPool(m, f, cls, pull, phi, speed, list, budget) | 0);
      else budget = (budget - HBFlow.StepWays(m, f, cls, right, up, pull, phi, speed) | 0);
    }
    return m[6];
  },
  Next(m, phase) {
    m[6] = phase;
    m[7] = 0;
    m[15] = 0;
    m[16] = 0;
  },
  StepLinks(t, m, f, cls, right, up, fix, pull, phi, speed, budget) {
    let n = Math.imul(m[0], m[1]);
    if ((m[15] === 0)) {
      if ((m[7] === 0)) for (let i = 0; (i < 427); i++) f[i] = 0;
      let stop0 = Math.min(n, (m[7] + budget | 0));
      for (let i = m[7]; (i < stop0); i++) {
        cls[i] = 0;
        right[i] = 1;
        up[i] = 1;
        fix[i] = 0;
        pull[i] = 0;
        phi[i] = (-1);
        speed[i] = 0;
      }
      let used = (stop0 - m[7] | 0);
      m[7] = stop0;
      if ((stop0 >= n)) {
        m[7] = 8;
        m[15] = 1;
      }
      return (used + 1 | 0);
    }
    let end = HBStore.At(t[0]);
    let pass = m[15], o = m[7];
    let want = ((pass === 1) ? 0 : 1);
    while (((o < end) && !((((t[(o + 1 | 0)] === 4) && (t[(o + 2 | 0)] === m[5])) && (t[(o + 7 | 0)] === want))))) o = (o + 12 | 0);
    if ((o >= end)) {
      if ((pass === 1)) {
        m[15] = 2;
        m[7] = 8;
        return 10;
      }
      HBFlow.Next(m, 2);
      m[7] = 8;
      return 10;
    }
    let nx = m[0], size = m[4], cells = 0;
    let ay = HBFlow.Clamp((((t[(o + 4 | 0)] - m[3] | 0)) / size | 0), 0, (m[1] - 1 | 0)), by = HBFlow.Clamp((((t[(o + 6 | 0)] - m[3] | 0)) / size | 0), 0, (m[1] - 1 | 0));
    let row = Math.max(ay, m[16]);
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
      m[16] = row;
      m[7] = o;
      return (cells + 5 | 0);
    }
    m[16] = 0;
    m[7] = (o + 12 | 0);
    return (cells + 5 | 0);
  },
  Clamp(v, lo, hi) {
    return ((v < lo) ? lo : ((v > hi) ? hi : v));
  },
  StepWalls(t, m, right, up) {
    let end = HBStore.At(t[0]);
    let o = m[7];
    while (((o < end) && !(((t[(o + 1 | 0)] === 2) && (t[(o + 2 | 0)] === m[5]))))) o = (o + 12 | 0);
    if ((o >= end)) {
      HBFlow.Next(m, 3);
      return 10;
    }
    m[7] = (o + 12 | 0);
    let len = HBStore.WallLength(t, o);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)];
    let ux = (((t[(o + 5 | 0)] - x)) / len), uy = (((t[(o + 6 | 0)] - y)) / len);
    let e = ((t[(o + 8 | 0)] * 0.5) + 5);
    return (HBFlow.Cut(m, right, up, (x - (ux * e)), (y - (uy * e)), (x + (ux * ((len + e)))), (y + (uy * ((len + e)))), 0) + 20 | 0);
  },
  Cut(m, right, up, ax, ay, bx, by, g) {
    let nx = m[0], ny = m[1], size = m[4], hits = 0;
    let ox = (m[2] + (size * 0.5)), oy = (m[3] + (size * 0.5));
    ax = (ax + 0.013);
    bx = (bx + 0.013);
    let dx = (bx - ax), dy = (by - ay);
    let lox = Math.min(ax, bx), hix = Math.max(ax, bx), loy = Math.min(ay, by), hiy = Math.max(ay, by);
    let r0 = HBFlow.Clamp((Math.trunc(Math.ceil((((loy - oy)) / size))) | 0), 0, ny), r1 = HBFlow.Clamp((Math.trunc(Math.floor((((hiy - oy)) / size))) | 0), (-1), (ny - 1 | 0));
    if ((dy !== 0)) for (let r = r0; (r <= r1); r++) {
      let c = (Math.trunc(Math.floor(((((ax + (((((oy + Math.imul(r, size)) - ay)) / dy) * dx)) - ox)) / size))) | 0);
      if (((c < 0) || (c >= (nx - 1 | 0)))) continue;
      hits++;
      right[(Math.imul(r, nx) + c | 0)] = g;
    }
    let c0 = HBFlow.Clamp((Math.trunc(Math.ceil((((lox - ox)) / size))) | 0), 0, nx), c1 = HBFlow.Clamp((Math.trunc(Math.floor((((hix - ox)) / size))) | 0), (-1), (nx - 1 | 0));
    if ((dx !== 0)) for (let c = c0; (c <= c1); c++) {
      let r = (Math.trunc(Math.floor(((((ay + (((((ox + Math.imul(c, size)) - ax)) / dx) * dy)) - oy)) / size))) | 0);
      if (((r < 0) || (r >= (ny - 1 | 0)))) continue;
      hits++;
      up[(Math.imul(r, nx) + c | 0)] = g;
    }
    return hits;
  },
  StepRooms(m, f, cls, right, up, pull, list, budget) {
    let nx = m[0], n = Math.imul(nx, m[1]), head = m[9], tail = m[19], room = m[18], used = 0;
    while ((used < budget)) {
      if ((head === tail)) {
        let i0 = m[7], stop = Math.min(n, ((i0 + budget | 0) - used | 0)), from = i0;
        while (((i0 < stop) && (((cls[i0] === 0) || (pull[i0] > 0))))) i0++;
        m[7] = i0;
        used = (used + ((i0 - from | 0) + 1 | 0) | 0);
        if ((i0 >= n)) {
          m[9] = 0;
          m[19] = 0;
          m[18] = room;
          HBFlow.Next(m, 4);
          m[7] = 8;
          return used;
        }
        if ((i0 >= stop)) break;
        if ((room < 60)) room++;
        head = 0;
        tail = 1;
        list[0] = i0;
        pull[i0] = (room * 8192);
      }
      let i = list[head], q = Math.imul(room, 7);
      head++;
      used = (used + 2 | 0);
      let tag = (room * 8192);
      f[q] = (f[q] + 1);
      f[(q + 2 | 0)] = (f[(q + 2 | 0)] + (i % nx | 0));
      f[(q + 3 | 0)] = (f[(q + 3 | 0)] + (i / nx | 0));
      if ((right[i] > 0)) {
        if ((cls[(i + 1 | 0)] === 0)) {
          f[(q + 1 | 0)] = 1;
          right[i] = 0;
        }
        else if ((pull[(i + 1 | 0)] === 0)) {
          pull[(i + 1 | 0)] = tag;
          list[tail] = (i + 1 | 0);
          tail++;
        }
      }
      if ((up[i] > 0)) {
        if ((cls[(i + nx | 0)] === 0)) {
          f[(q + 1 | 0)] = 1;
          up[i] = 0;
        }
        else if ((pull[(i + nx | 0)] === 0)) {
          pull[(i + nx | 0)] = tag;
          list[tail] = (i + nx | 0);
          tail++;
        }
      }
      if ((right[(i - 1 | 0)] > 0)) {
        if ((cls[(i - 1 | 0)] === 0)) {
          f[(q + 1 | 0)] = 1;
          right[(i - 1 | 0)] = 0;
        }
        else if ((pull[(i - 1 | 0)] === 0)) {
          pull[(i - 1 | 0)] = tag;
          list[tail] = (i - 1 | 0);
          tail++;
        }
      }
      if ((up[(i - nx | 0)] > 0)) {
        if ((cls[(i - nx | 0)] === 0)) {
          f[(q + 1 | 0)] = 1;
          up[(i - nx | 0)] = 0;
        }
        else if ((pull[(i - nx | 0)] === 0)) {
          pull[(i - nx | 0)] = tag;
          list[tail] = (i - nx | 0);
          tail++;
        }
      }
    }
    m[9] = head;
    m[19] = tail;
    m[18] = room;
    return used;
  },
  StepDoors(t, m, f, right, up, fix, pull) {
    let end = HBStore.At(t[0]);
    let o = m[7];
    while (((o < end) && !((((t[(o + 1 | 0)] === 3) && (t[(o + 2 | 0)] === m[5])) && (t[(o + 8 | 0)] !== 3))))) o = (o + 12 | 0);
    if ((o >= end)) {
      HBFlow.Next(m, 5);
      m[7] = 8;
      return 10;
    }
    m[7] = (o + 12 | 0);
    let w = HBStore.Find(t, t[(o + 3 | 0)]);
    let len = HBStore.WallLength(t, w), x = t[(w + 3 | 0)], y = t[(w + 4 | 0)];
    let ux = (((t[(w + 5 | 0)] - x)) / len), uy = (((t[(w + 6 | 0)] - y)) / len);
    let a = t[(o + 4 | 0)], b = (a + t[(o + 5 | 0)]), mid = (((a + b)) * 0.5), off = ((t[(w + 8 | 0)] * 0.5) + m[4]);
    let mx = (x + (ux * mid)), my = (y + (uy * mid));
    let cl = HBFlow.CellAt(m, (mx - (uy * off)), (my + (ux * off))), cr = HBFlow.CellAt(m, (mx + (uy * off)), (my - (ux * off)));
    let rl = HBFlow.RoomOf(pull, cl), rr = HBFlow.RoomOf(pull, cr);
    let entry = (t[(o + 8 | 0)] === 1);
    let inL = ((rl > 0) && (f[(Math.imul(rl, 7) + 1 | 0)] === 0)), inR = ((rr > 0) && (f[(Math.imul(rr, 7) + 1 | 0)] === 0));
    if ((entry && (inL !== inR))) {
      fix[(inL ? cl : cr)] = 1;
      m[10] = (m[10] + 1 | 0);
      return 30;
    }
    if ((entry && ((rl > 0) !== (rr > 0)))) {
      fix[((rl > 0) ? cl : cr)] = 1;
      m[10] = (m[10] + 1 | 0);
      return 30;
    }
    if (((inL && inR) || ((((rl > 0) && (rr > 0)) && !inL) && !inR))) return (HBFlow.Cut(m, right, up, (x + (ux * a)), (y + (uy * a)), (x + (ux * b)), (y + (uy * b)), 0.5) + 30 | 0);
    return 30;
  },
  StepThings(t, m, cls, fix) {
    let end = HBStore.At(t[0]);
    let o = m[7], nx = m[0], size = m[4];
    while ((((o < end) && (t[(o + 1 | 0)] !== 6)) && (t[(o + 1 | 0)] !== 5))) o = (o + 12 | 0);
    if ((o >= end)) {
      HBFlow.Next(m, 6);
      return 10;
    }
    m[7] = (o + 12 | 0);
    let here = (t[(o + 2 | 0)] === m[5]);
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)], halfW, halfD, mark = (-1), c, s;
    if ((t[(o + 1 | 0)] === 5)) {
      c = HBStore.Cos(t[(o + 5 | 0)]);
      s = HBStore.Sin(t[(o + 5 | 0)]);
      let run = t[(o + 7 | 0)];
      if (!here) {
        let above = HBGeom.LevelAbove(t, t[(o + 2 | 0)]);
        if (((above < 0) || (t[above] !== m[5]))) return 10;
        for (let k = 1; (k <= 4); k++) {
          let top = HBFlow.CellAt(m, (x + (c * ((run + Math.imul(size, k))))), (y + (s * ((run + Math.imul(size, k))))));
          if (((top < 0) || (cls[top] === 0))) continue;
          fix[top] = 1;
          m[10] = (m[10] + 1 | 0);
          break;
        }
        return 20;
      }
      m[20] = HBFlow.CellAt(m, (x - (c * size)), (y - (s * size)));
      halfW = (t[(o + 6 | 0)] * 0.5);
      halfD = (run * 0.5);
      x = (x + (c * halfD));
      y = (y + (s * halfD));
    }
    else {
      if ((!here || (t[(o + 9 | 0)] < 100))) return 5;
      c = HBStore.Cos(t[(o + 5 | 0)]);
      s = HBStore.Sin(t[(o + 5 | 0)]);
      halfW = (t[(o + 7 | 0)] * 0.5);
      halfD = (t[(o + 8 | 0)] * 0.5);
      if ((t[(o + 9 | 0)] >= 1200)) mark = (-2);
    }
    let reach = (halfW + halfD);
    let ax = HBFlow.Clamp((Math.trunc(Math.floor(((((x - reach) - m[2])) / size))) | 0), 0, (nx - 1 | 0)), bx = HBFlow.Clamp((Math.trunc(Math.floor(((((x + reach) - m[2])) / size))) | 0), 0, (nx - 1 | 0));
    let ay = HBFlow.Clamp((Math.trunc(Math.floor(((((y - reach) - m[3])) / size))) | 0), 0, (m[1] - 1 | 0)), by = HBFlow.Clamp((Math.trunc(Math.floor(((((y + reach) - m[3])) / size))) | 0), 0, (m[1] - 1 | 0));
    for (let iy = ay; (iy <= by); iy++) for (let ix = ax; (ix <= bx); ix++) {
      let px = ((m[2] + (((ix + 0.5)) * size)) - x), py = ((m[3] + (((iy + 0.5)) * size)) - y);
      let a = ((px * c) + (py * s)), b = ((py * c) - (px * s));
      if (((((a < (-halfD)) || (a > halfD)) || (b < (-halfW))) || (b > halfW))) continue;
      let i = (Math.imul(iy, nx) + ix | 0);
      if ((((cls[i] !== 0) && (fix[i] <= 0)) && (mark < fix[i]))) fix[i] = mark;
    }
    return (Math.imul((((bx - ax | 0) + 1 | 0)), (((by - ay | 0) + 1 | 0))) + 10 | 0);
  },
  StepClear(m, f, cls, right, up, fix, pull, phi, speed, list, budget) {
    let nx = m[0], n = Math.imul(nx, m[1]), c = m[7], stop = Math.min(n, (c + budget | 0)), used = (stop - c | 0);
    if ((m[15] === 0)) {
      for (; (c < stop); c++) {
        if (((cls[c] === 0) || (fix[c] < 0))) continue;
        let l = ((right[(c - 1 | 0)] > 0) ? speed[(c - 1 | 0)] : 0), d = ((up[(c - nx | 0)] > 0) ? speed[(c - nx | 0)] : 0);
        speed[c] = (Math.min(l, d) + 1);
      }
      m[7] = c;
      if ((c >= n)) {
        m[7] = 0;
        m[15] = 1;
      }
      return (used + 1 | 0);
    }
    for (; (c < stop); c++) {
      let i = ((n - 1 | 0) - c | 0);
      if (((cls[i] === 0) || (fix[i] < 0))) continue;
      let r = ((right[i] > 0) ? speed[(i + 1 | 0)] : 0), u = ((up[i] > 0) ? speed[(i + nx | 0)] : 0);
      let v = Math.min(speed[i], (Math.min(r, u) + 1));
      speed[i] = v;
      let q = Math.imul(HBFlow.RoomOf(pull, i), 7);
      let area = f[q], dx = ((i % nx | 0) - (f[(q + 2 | 0)] / area)), dy = ((i / nx | 0) - (f[(q + 3 | 0)] / area));
      let score = ((100 + v) - (0.3 * Math.sqrt(((dx * dx) + (dy * dy)))));
      if ((score > f[(q + 5 | 0)])) {
        f[(q + 5 | 0)] = score;
        f[(q + 4 | 0)] = (i + 1 | 0);
        f[(q + 6 | 0)] = v;
      }
      if ((fix[i] > 0)) {
        phi[i] = 0;
        cls[i] = 9;
        list[m[19]] = i;
        m[19] = (m[19] + 1 | 0);
      }
    }
    m[7] = c;
    if ((c >= n)) HBFlow.Next(m, 7);
    return (Math.imul(used, 2) + 1 | 0);
  },
  StepSpread(m, cls, right, up, fix, pull, phi, speed, list, budget) {
    let nx = m[0], head = m[9], tail = m[19], size = m[4], used = 0;
    while (((head !== tail) && (used < budget))) {
      let i = list[head];
      head++;
      if ((head === 4096)) head = 0;
      used = (used + 4 | 0);
      m[21] = (m[21] + 1 | 0);
      cls[i] = 1;
      let p = phi[i], low = fix[i];
      let r = right[i], u = up[i], l = right[(i - 1 | 0)], d = up[(i - nx | 0)];
      for (let k = 0; (k < 8); k++) {
        let j;
        let far = size;
        if ((k === 0)) {
          if ((r === 0)) continue;
          j = (i + 1 | 0);
        }
        else if ((k === 1)) {
          if ((u === 0)) continue;
          j = (i + nx | 0);
        }
        else if ((k === 2)) {
          if ((l === 0)) continue;
          j = (i - 1 | 0);
        }
        else if ((k === 3)) {
          if ((d === 0)) continue;
          j = (i - nx | 0);
        }
        else {
          far = (size * 1.4142);
          if ((k === 4)) {
            if (((((r === 0) || (u === 0)) || (up[(i + 1 | 0)] === 0)) || (right[(i + nx | 0)] === 0))) continue;
            j = ((i + nx | 0) + 1 | 0);
          }
          else if ((k === 5)) {
            if (((((l === 0) || (u === 0)) || (up[(i - 1 | 0)] === 0)) || (right[((i + nx | 0) - 1 | 0)] === 0))) continue;
            j = ((i + nx | 0) - 1 | 0);
          }
          else if ((k === 6)) {
            if (((((l === 0) || (d === 0)) || (up[((i - nx | 0) - 1 | 0)] === 0)) || (right[((i - nx | 0) - 1 | 0)] === 0))) continue;
            j = ((i - nx | 0) - 1 | 0);
          }
          else {
            if (((((r === 0) || (d === 0)) || (up[((i - nx | 0) + 1 | 0)] === 0)) || (right[(i - nx | 0)] === 0))) continue;
            j = ((i - nx | 0) + 1 | 0);
          }
        }
        let under = fix[j], wide = speed[j];
        if ((under < (-1))) continue;
        let v = (p + (far * (((wide < 1.5) ? 1.8 : ((wide < 2.5) ? 1.2 : 1)))));
        if (((under < 0) && (low >= 0))) v = (v + 1000000);
        let old = phi[j];
        if (((old >= 0) && (v >= (old - 0.5)))) continue;
        phi[j] = v;
        pull[j] = ((((Math.trunc(((pull[j] / 8192))) | 0) * 8192) + i) + 1);
        if ((cls[j] === 9)) continue;
        cls[j] = 9;
        list[tail] = j;
        tail++;
        if ((tail === 4096)) tail = 0;
      }
    }
    m[9] = head;
    m[19] = tail;
    if ((head === tail)) HBFlow.Next(m, 8);
    return (used + 1 | 0);
  },
  StepCollect(m, f, cls, fix, pull, phi, speed, list, budget) {
    let n = Math.imul(m[0], m[1]), c = m[7], stop = Math.min(n, (c + budget | 0)), used = (stop - c | 0), live = m[8];
    let first = (m[15] === 0);
    for (; (c < stop); c++) {
      if ((cls[c] === 0)) continue;
      if (first) {
        if ((fix[c] > 0)) {
          list[live] = c;
          live++;
        }
        continue;
      }
      let p = phi[c];
      if ((p < 0)) {
        speed[c] = 0;
        if (((fix[c] < (-1)) || (f[(Math.imul(HBFlow.RoomOf(pull, c), 7) + 1 | 0)] > 0))) cls[c] = 0;
        else m[12] = (m[12] + 1 | 0);
        continue;
      }
      if ((fix[c] <= 0)) {
        list[live] = c;
        live++;
      }
      if (((p >= 1000000) && (fix[c] === 0))) {
        cls[c] = 2;
        speed[c] = 0.05;
        m[13] = (m[13] + 1 | 0);
      }
      else {
        cls[c] = 3;
        speed[c] = 0.5;
      }
    }
    m[8] = live;
    m[7] = c;
    if ((c >= n)) {
      m[7] = 0;
      if (first) m[15] = 1;
      else {
        m[11] = live;
        HBFlow.Next(m, 9);
      }
    }
    return (used + 1 | 0);
  },
  StepPool(m, f, cls, pull, phi, speed, list, budget) {
    let nx = m[0], c = m[7], live = m[8], stop = Math.min(live, (c + budget | 0)), used = (stop - c | 0);
    for (; (c < stop); c++) {
      let i = list[c], q = Math.imul(HBFlow.RoomOf(pull, i), 7), mid = ((Math.trunc(f[(q + 4 | 0)]) | 0) - 1 | 0);
      if ((((cls[i] !== 3) || (mid < 0)) || (phi[mid] >= 1000000))) continue;
      let dx = ((i % nx | 0) - (mid % nx | 0) | 0), dy = ((i / nx | 0) - (mid / nx | 0) | 0);
      speed[i] = Math.max(0.2, (0.9 - (1.1 * Math.sqrt(((((dx * dx) + (dy * dy))) / f[q])))));
    }
    m[7] = c;
    if ((c >= live)) {
      HBFlow.Next(m, 10);
      m[7] = 1;
    }
    return (Math.imul(used, 2) + 1 | 0);
  },
  Fed(m, f, phi, room) {
    let q = Math.imul(room, 7), c = ((Math.trunc(f[(q + 4 | 0)]) | 0) - 1 | 0);
    return ((((c >= 0) && (((f[q] * m[4]) * m[4]) >= 1000000)) && (phi[c] >= 0)) && (phi[c] < 1000000));
  },
  StepWays(m, f, cls, right, up, pull, phi, speed) {
    let nx = m[0], room = m[7], c = (-1), used = 5;
    m[7] = (room + 1 | 0);
    if ((room > (m[18] + 1 | 0))) {
      m[6] = 11;
      m[17] = 1;
      return 1;
    }
    if ((room > m[18])) c = HBFlow.StairFoot(m, phi);
    else if (HBFlow.Fed(m, f, phi, room)) c = ((Math.trunc(f[(Math.imul(room, 7) + 4 | 0)]) | 0) - 1 | 0);
    while ((c >= 0)) {
      used = (used + 4 | 0);
      HBFlow.Paint(cls, speed, c, 4, 1.4);
      if ((right[c] === 1)) HBFlow.Paint(cls, speed, (c + 1 | 0), 4, 1.1);
      if ((up[c] === 1)) HBFlow.Paint(cls, speed, (c + nx | 0), 4, 1.1);
      if ((right[(c - 1 | 0)] === 1)) HBFlow.Paint(cls, speed, (c - 1 | 0), 4, 1.1);
      if ((up[(c - nx | 0)] === 1)) HBFlow.Paint(cls, speed, (c - nx | 0), 4, 1.1);
      c = HBFlow.ParentOf(pull, c);
    }
    return used;
  },
  StairFoot(m, phi) {
    let c = m[20];
    return ((((c >= 0) && (phi[c] >= 0)) && (phi[c] < 1000000)) ? c : (-1));
  },
  Paint(cls, speed, i, k, v) {
    if ((cls[i] < 3)) return;
    if ((cls[i] < k)) cls[i] = k;
    if ((speed[i] < v)) speed[i] = v;
  },
  Rush(m, cls, right, up, speed, x0, y0, x1, y1) {
    let dx = (x1 - x0), dy = (y1 - y0), len = Math.sqrt(((dx * dx) + (dy * dy))), step = (m[4] * 0.5);
    let nx = m[0], last = (-1);
    for (let at = step; (at < len); at = (at + step)) {
      let c = HBFlow.CellAt(m, (x0 + ((dx * at) / len)), (y0 + ((dy * at) / len)));
      if ((((c < 0) || (c === last)) || (cls[c] < 3))) continue;
      last = c;
      if ((cls[c] < 5)) m[14] = (m[14] + 1 | 0);
      HBFlow.Paint(cls, speed, c, 5, 5);
      if ((right[c] === 1)) HBFlow.Paint(cls, speed, (c + 1 | 0), 5, 3.2);
      if ((up[c] === 1)) HBFlow.Paint(cls, speed, (c + nx | 0), 5, 3.2);
      if ((right[(c - 1 | 0)] === 1)) HBFlow.Paint(cls, speed, (c - 1 | 0), 5, 3.2);
      if ((up[(c - nx | 0)] === 1)) HBFlow.Paint(cls, speed, (c - nx | 0), 5, 3.2);
    }
  },
  Route(m, f, pull, phi, room, path) {
    let max = (path.length / 2 | 0), n = 0, turn = ((room === 0) ? 0 : 30);
    let c = ((room === 0) ? HBFlow.StairFoot(m, phi) : (HBFlow.Fed(m, f, phi, room) ? ((Math.trunc(f[(Math.imul(room, 7) + 4 | 0)]) | 0) - 1 | 0) : (-1)));
    if ((c < 0)) return 0;
    for (let i = c; (i >= 0); i = HBFlow.ParentOf(pull, i)) n++;
    if (((n + turn | 0) > max)) return 0;
    let at = n;
    for (let i = c; (i >= 0); i = HBFlow.ParentOf(pull, i)) {
      at--;
      path[Math.imul(at, 2)] = HBGrid.Round(HBFlow.CentreX(m, i));
      path[(Math.imul(at, 2) + 1 | 0)] = HBGrid.Round(HBFlow.CentreY(m, i));
    }
    HBFlow.Smooth(path, n);
    if ((turn === 0)) return n;
    let r = Math.min(900, (((f[(Math.imul(room, 7) + 6 | 0)] - 0.8)) * m[4])), cx = HBFlow.CentreX(m, c), cy = HBFlow.CentreY(m, c);
    while (((n > 1) && (((((path[(Math.imul(n, 2) - 2 | 0)] - cx)) * ((path[(Math.imul(n, 2) - 2 | 0)] - cx))) + (((path[(Math.imul(n, 2) - 1 | 0)] - cy)) * ((path[(Math.imul(n, 2) - 1 | 0)] - cy)))) < (r * r)))) n--;
    let best = (-9), inX = ((n > 1) ? (path[(Math.imul(n, 2) - 2 | 0)] - path[(Math.imul(n, 2) - 4 | 0)] | 0) : 0), inY = ((n > 1) ? (path[(Math.imul(n, 2) - 1 | 0)] - path[(Math.imul(n, 2) - 3 | 0)] | 0) : 0);
    let angle = 0;
    for (let a = 0; (a < 360); a = (a + 15 | 0)) {
      let dot = ((((path[(Math.imul(n, 2) - 2 | 0)] - cx)) * HBStore.Cos(a)) + (((path[(Math.imul(n, 2) - 1 | 0)] - cy)) * HBStore.Sin(a)));
      if (((a === 0) || (dot > best))) {
        best = dot;
        angle = a;
      }
    }
    let step = ((((((path[(Math.imul(n, 2) - 2 | 0)] - cx)) * inY) - (((path[(Math.imul(n, 2) - 1 | 0)] - cy)) * inX)) >= 0) ? 15 : (-15));
    for (let k = 1; (k <= turn); k++) {
      let q = (r * ((1 - (k * 0.02))));
      path[Math.imul(n, 2)] = HBGrid.Round((cx + (q * HBStore.Cos((angle + Math.imul(k, step) | 0)))));
      path[(Math.imul(n, 2) + 1 | 0)] = HBGrid.Round((cy + (q * HBStore.Sin((angle + Math.imul(k, step) | 0)))));
      n++;
    }
    HBFlow.Smooth(path, n);
    return n;
  },
  Smooth(path, n) {
    for (let pass = 0; (pass < 4); pass++) {
      let px = path[0], py = path[1];
      for (let i = 1; (i < (n - 1 | 0)); i++) {
        let x = path[Math.imul(i, 2)], y = path[(Math.imul(i, 2) + 1 | 0)];
        path[Math.imul(i, 2)] = HBGrid.Round(((((px + (2 * x)) + path[(Math.imul(i, 2) + 2 | 0)])) * 0.25));
        path[(Math.imul(i, 2) + 1 | 0)] = HBGrid.Round(((((py + (2 * y)) + path[(Math.imul(i, 2) + 3 | 0)])) * 0.25));
        px = x;
        py = y;
      }
    }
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

export const HBFurniture = {
  BAR: 0,
  OVAL: 2,
  SOFT: 3,
  BALL: 4,
  TAPER: 5,
  WOOD: 19,
  WALNUT: 20,
  WHITE: 21,
  BLACK: 23,
  CHROME: 24,
  FABRIC: 25,
  CUSHION: 26,
  LINEN: 27,
  BLANKET: 28,
  WATER: 30,
  GLOW: 34,
  LEAF: 35,
  LEAF2: 47,
  POT: 36,
  HOT: 37,
  RUG: 39,
  CREAM: 40,
  BRASS: 41,
  SHADOW: 44,
  BOOK: 46,
  Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1) {
    return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1);
  },
  Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick) {
    return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick);
  },
  Parts(type, w, d, h, b) {
    switch (type) {
      case 0:
        return HBFurniture.Bed(b, w, d, h);
      case 1:
        return HBFurniture.Desk(b, w, d, h);
      case 3:
        return HBFurniture.Sofa(b, w, d, h, ((w < 1500) ? 2 : HBGrid.Round((((w - 340 | 0)) / 640))));
      case 4:
        return HBFurniture.Table(b, w, d, h);
      case 11:
        return HBFurniture.Wardrobe(b, w, d, h);
      case 16:
        return HBFurniture.Nightstand(b, w, d, h);
      case 17:
        return HBFurniture.Bookshelf(b, w, d, h);
      case 18:
        return HBFurniture.Sofa(b, w, d, h, 1);
      case 19:
        return HBFurniture.ChairAt(b, 0, 0, 0, 1, h);
      case 20:
        return HBFurniture.CoffeeTable(b, w, d, h);
      case 21:
        return HBFurniture.Television(b, w, d, h);
      case 22:
        return HBFurniture.FloorLamp(b, w, d, h);
      case 23:
        return HBFurniture.Plant(b, w, d, h);
      case 24:
        return HBFurniture.Rug(b, w, d, h);
      default:
        return HBFixtures.Parts(type, w, d, h, b);
    }
  },
  Legs(b, n, mat, x0, y0, x1, y1, z, thick) {
    n = HBFurniture.Rod(b, n, mat, x0, y0, 0, x0, y0, z, thick);
    n = HBFurniture.Rod(b, n, mat, x0, y1, 0, x0, y1, z, thick);
    n = HBFurniture.Rod(b, n, mat, x1, y0, 0, x1, y0, z, thick);
    return HBFurniture.Rod(b, n, mat, x1, y1, 0, x1, y1, z, thick);
  },
  ChairAt(b, n, x, y, dir, height) {
    let H = 210;
    let seat = (height / 2 | 0), back = (x - Math.imul(dir, 210) | 0);
    n = HBFurniture.Legs(b, n, 20, ((x - 210 | 0) + 25 | 0), ((y - 210 | 0) + 25 | 0), ((x + 210 | 0) - 25 | 0), ((y + 210 | 0) - 25 | 0), (seat - 40 | 0), 40);
    n = HBFurniture.Box(b, n, 3, 26, (x - 210 | 0), (y - 210 | 0), (seat - 45 | 0), (x + 210 | 0), (y + 210 | 0), (seat + 15 | 0));
    n = HBFurniture.Rod(b, n, 20, (back + Math.imul(dir, 20) | 0), ((y - 210 | 0) + 30 | 0), seat, back, ((y - 210 | 0) + 30 | 0), (height - 40 | 0), 36);
    n = HBFurniture.Rod(b, n, 20, (back + Math.imul(dir, 20) | 0), ((y + 210 | 0) - 30 | 0), seat, back, ((y + 210 | 0) - 30 | 0), (height - 40 | 0), 36);
    return HBFurniture.Box(b, n, 3, 20, (back - 18 | 0), (y - 210 | 0), (height - 260 | 0), (back + 18 | 0), (y + 210 | 0), height);
  },
  Fronts(b, n, mat, x, y0, y1, z0, z1, count, middle) {
    for (let i = 0; (i < count); i++) {
      let a = ((y0 + (Math.imul(((y1 - y0 | 0)), i) / count | 0) | 0) + 6 | 0), e = ((y0 + (Math.imul(((y1 - y0 | 0)), ((i + 1 | 0))) / count | 0) | 0) - 6 | 0);
      n = HBFurniture.Box(b, n, 0, mat, (x - 5 | 0), a, z0, (x + 14 | 0), e, z1);
      let at = (((i % 2 | 0) === 0) ? (e - 45 | 0) : (a + 45 | 0)), mid = (middle ? (((z0 + z1 | 0)) / 2 | 0) : (z1 - 150 | 0));
      n = HBFurniture.Rod(b, n, 24, (x + 32 | 0), at, (mid - 90 | 0), (x + 32 | 0), at, (mid + 90 | 0), 18);
    }
    return n;
  },
  TableLamp(b, n, x, y, z, top) {
    let h = (top - z | 0);
    n = HBFurniture.Box(b, n, 4, 25, (x - 65 | 0), (y - 65 | 0), z, (x + 65 | 0), (y + 65 | 0), (z + (Math.imul(h, 45) / 100 | 0) | 0));
    n = HBFurniture.Rod(b, n, 41, x, y, (z + (Math.imul(h, 40) / 100 | 0) | 0), x, y, (z + (Math.imul(h, 65) / 100 | 0) | 0), 24);
    return HBFurniture.Box(b, n, 5, 34, (x - 130 | 0), (y - 130 | 0), (z + (Math.imul(h, 55) / 100 | 0) | 0), (x + 130 | 0), (y + 130 | 0), top);
  },
  Bed(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFurniture.Box(b, n, 3, 20, (-D | 0), (-W | 0), 60, ((-D | 0) + 70 | 0), W, (Math.imul(h, 17) / 10 | 0));
    n = HBFurniture.Box(b, n, 0, 20, ((-D | 0) + 60 | 0), (-W | 0), 120, D, W, (Math.imul(h, 5) / 10 | 0));
    n = HBFurniture.Legs(b, n, 20, ((-D | 0) + 60 | 0), ((-W | 0) + 50 | 0), (D - 60 | 0), (W - 50 | 0), 130, 60);
    n = HBFurniture.Box(b, n, 3, 27, ((-D | 0) + 65 | 0), ((-W | 0) + 20 | 0), (Math.imul(h, 45) / 100 | 0), (D - 20 | 0), (W - 20 | 0), (Math.imul(h, 85) / 100 | 0));
    n = HBFurniture.Box(b, n, 3, 28, ((-D | 0) + (Math.imul(d, 36) / 100 | 0) | 0), ((-W | 0) + 2 | 0), (Math.imul(h, 42) / 100 | 0), (D - 8 | 0), (W - 2 | 0), (Math.imul(h, 91) / 100 | 0));
    n = HBFurniture.Box(b, n, 3, 27, ((-D | 0) + (Math.imul(d, 31) / 100 | 0) | 0), ((-W | 0) + 1 | 0), (Math.imul(h, 60) / 100 | 0), ((-D | 0) + (Math.imul(d, 42) / 100 | 0) | 0), (W - 1 | 0), (Math.imul(h, 94) / 100 | 0));
    n = HBFurniture.Box(b, n, 3, 26, (D - (Math.imul(d, 26) / 100 | 0) | 0), (-W | 0), (Math.imul(h, 44) / 100 | 0), (D - (Math.imul(d, 12) / 100 | 0) | 0), W, (Math.imul(h, 93) / 100 | 0));
    let pillows = ((w < 1250) ? 1 : 2);
    for (let i = 0; (i < pillows); i++) {
      let a = (((-W | 0) + (Math.imul(w, i) / pillows | 0) | 0) + 50 | 0), e = (((-W | 0) + (Math.imul(w, ((i + 1 | 0))) / pillows | 0) | 0) - 50 | 0);
      n = HBFurniture.Box(b, n, 3, 21, ((-D | 0) + 85 | 0), a, (Math.imul(h, 80) / 100 | 0), (((-D | 0) + 85 | 0) + (Math.imul(d, 19) / 100 | 0) | 0), e, (Math.imul(h, 108) / 100 | 0));
    }
    return n;
  },
  Nightstand(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, top = (Math.imul(h, 56) / 100 | 0);
    n = HBFurniture.Box(b, n, 0, 20, (-D | 0), (-W | 0), 80, (D - 14 | 0), W, top);
    n = HBFurniture.Legs(b, n, 20, ((-D | 0) + 40 | 0), ((-W | 0) + 40 | 0), (D - 50 | 0), (W - 40 | 0), 90, 36);
    for (let i = 0; (i < 2); i++) {
      let z0 = (95 + (Math.imul(((top - 110 | 0)), i) / 2 | 0) | 0), z1 = (85 + (Math.imul(((top - 110 | 0)), ((i + 1 | 0))) / 2 | 0) | 0), z = (((z0 + z1 | 0)) / 2 | 0);
      n = HBFurniture.Box(b, n, 0, 19, (D - 16 | 0), ((-W | 0) + 15 | 0), z0, D, (W - 15 | 0), z1);
      n = HBFurniture.Box(b, n, 4, 41, (D - 4 | 0), (-17), (z - 17 | 0), (D + 30 | 0), 17, (z + 17 | 0));
    }
    return HBFurniture.TableLamp(b, n, (-20), 0, top, h);
  },
  Wardrobe(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, count = HBGrid.Round((w / 500));
    if ((count < 2)) count = 2;
    n = HBFurniture.Box(b, n, 0, 44, (-D | 0), ((-W | 0) + 20 | 0), 0, (D - 60 | 0), (W - 20 | 0), 90);
    n = HBFurniture.Box(b, n, 0, 20, (-D | 0), (-W | 0), 80, (D - 24 | 0), W, (h - 50 | 0));
    n = HBFurniture.Box(b, n, 0, 20, (-D | 0), (-W | 0), (h - 60 | 0), (D + 15 | 0), W, h);
    n = HBFurniture.Fronts(b, n, 19, (D - 20 | 0), ((-W | 0) + 10 | 0), (W - 10 | 0), 100, (h - 75 | 0), count, true);
    for (let i = 0; (i < count); i++) {
      let a = (((-W | 0) + (Math.imul(w, i) / count | 0) | 0) + 85 | 0), e = (((-W | 0) + (Math.imul(w, ((i + 1 | 0))) / count | 0) | 0) - 85 | 0);
      n = HBFurniture.Box(b, n, 0, 20, (D - 10 | 0), a, (Math.imul(h, 56) / 100 | 0), (D - 2 | 0), e, (h - 170 | 0));
      n = HBFurniture.Box(b, n, 0, 20, (D - 10 | 0), a, 190, (D - 2 | 0), e, (Math.imul(h, 36) / 100 | 0));
    }
    return n;
  },
  Desk(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFurniture.Box(b, n, 0, 19, (-D | 0), (-W | 0), (h - 36 | 0), D, W, h);
    n = HBFurniture.Box(b, n, 0, 20, (D - 50 | 0), ((-W | 0) + 40 | 0), (Math.imul(h, 25) / 100 | 0), (D - 30 | 0), (W - 40 | 0), (h - 36 | 0));
    n = HBFurniture.Box(b, n, 0, 20, ((-D | 0) + 40 | 0), (W - 420 | 0), 60, (D - 50 | 0), (W - 30 | 0), (h - 36 | 0));
    for (let i = 0; (i < 3); i++) {
      let z = (80 + (Math.imul(((h - 130 | 0)), i) / 3 | 0) | 0), u = ((80 + (Math.imul(((h - 130 | 0)), ((i + 1 | 0))) / 3 | 0) | 0) - 12 | 0);
      n = HBFurniture.Box(b, n, 0, 19, ((-D | 0) + 26 | 0), (W - 410 | 0), z, ((-D | 0) + 40 | 0), (W - 40 | 0), u);
      n = HBFurniture.Rod(b, n, 24, ((-D | 0) + 14 | 0), (W - 290 | 0), (((z + u | 0)) / 2 | 0), ((-D | 0) + 14 | 0), (W - 160 | 0), (((z + u | 0)) / 2 | 0), 16);
    }
    n = HBFurniture.Rod(b, n, 23, ((-D | 0) + 50 | 0), ((-W | 0) + 50 | 0), 0, ((-D | 0) + 50 | 0), ((-W | 0) + 50 | 0), (h - 36 | 0), 44);
    n = HBFurniture.Rod(b, n, 23, (D - 50 | 0), ((-W | 0) + 50 | 0), 0, (D - 50 | 0), ((-W | 0) + 50 | 0), (h - 36 | 0), 44);
    n = HBFurniture.Box(b, n, 2, 23, ((D / 3 | 0) - 90 | 0), (-120), h, ((D / 3 | 0) + 90 | 0), 120, (h + 12 | 0));
    n = HBFurniture.Box(b, n, 0, 23, (D / 3 | 0), (-25), h, ((D / 3 | 0) + 24 | 0), 25, (h + 200 | 0));
    n = HBFurniture.Box(b, n, 0, 23, ((D / 3 | 0) - 15 | 0), (-300), (h + 110 | 0), ((D / 3 | 0) + 12 | 0), 300, (h + 460 | 0));
    n = HBFurniture.Box(b, n, 0, 30, ((D / 3 | 0) - 19 | 0), (-284), (h + 126 | 0), ((D / 3 | 0) - 13 | 0), 284, (h + 444 | 0));
    n = HBFurniture.Box(b, n, 0, 44, (((-D | 0) / 2 | 0) - 70 | 0), (-210), h, (((-D | 0) / 2 | 0) + 60 | 0), 210, (h + 18 | 0));
    n = HBFurniture.TableLamp(b, n, (D / 4 | 0), (W - 160 | 0), h, (h + 380 | 0));
    let c = ((-D | 0) - 190 | 0);
    n = HBFurniture.Rod(b, n, 23, (c - 230 | 0), 0, 45, (c + 230 | 0), 0, 45, 44);
    n = HBFurniture.Rod(b, n, 23, c, (-230), 45, c, 230, 45, 44);
    n = HBFurniture.Rod(b, n, 24, c, 0, 45, c, 0, 430, 50);
    n = HBFurniture.Box(b, n, 3, 25, (c - 230 | 0), (-235), 420, (c + 230 | 0), 235, 500);
    n = HBFurniture.Rod(b, n, 23, (c - 240 | 0), 0, 440, (c - 265 | 0), 0, 700, 44);
    return HBFurniture.Box(b, n, 3, 25, (c - 290 | 0), (-220), 580, (c - 225 | 0), 220, 1050);
  },
  Bookshelf(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, shelves = HBGrid.Round((h / 370));
    if ((shelves < 2)) shelves = 2;
    n = HBFurniture.Box(b, n, 0, 20, (-D | 0), (-W | 0), 0, ((-D | 0) + 18 | 0), W, h);
    n = HBFurniture.Box(b, n, 0, 19, (-D | 0), (-W | 0), 0, D, ((-W | 0) + 28 | 0), h);
    n = HBFurniture.Box(b, n, 0, 19, (-D | 0), (W - 28 | 0), 0, D, W, h);
    for (let i = 0; (i <= shelves); i++) {
      let z = ((i === shelves) ? (h - 28 | 0) : (60 + (Math.imul(((h - 60 | 0)), i) / shelves | 0) | 0));
      n = HBFurniture.Box(b, n, 0, 19, (-D | 0), ((-W | 0) + 20 | 0), z, (D - 4 | 0), (W - 20 | 0), (z + 28 | 0));
      if ((i === shelves)) break;
      let y = ((-W | 0) + 40 | 0), tall = ((((h - 60 | 0)) / shelves | 0) - 45 | 0), k = 0;
      while (((y < (W - 150 | 0)) && (k < 6))) {
        let run = (60 + (((Math.imul(i, 53) + Math.imul(k, 37) | 0)) % 90 | 0) | 0), c = (((Math.imul(i, 2) + k | 0)) % 5 | 0);
        let mat = ((c === 0) ? 46 : ((c === 1) ? 25 : ((c === 2) ? 26 : ((c === 3) ? 27 : 28))));
        n = HBFurniture.Box(b, n, 0, mat, ((-D | 0) + 20 | 0), y, (z + 28 | 0), ((D - 50 | 0) - (((Math.imul(k, 23) + Math.imul(i, 11) | 0)) % 40 | 0) | 0), (y + run | 0), ((z + 28 | 0) + (Math.imul(tall, ((72 + (((Math.imul(i, 7) + Math.imul(k, 11) | 0)) % 24 | 0) | 0))) / 100 | 0) | 0));
        y = (y + (run + 6 | 0) | 0);
        k++;
      }
      if ((((i % 2 | 0) === 1) && (y < (W - 160 | 0)))) n = HBFurniture.Box(b, n, 4, 36, (-60), (W - 170 | 0), (z + 28 | 0), 70, (W - 40 | 0), (z + 160 | 0));
    }
    return n;
  },
  Sofa(b, w, d, h, seats) {
    let W = (w / 2 | 0), D = (d / 2 | 0), arm = 170, seat = (Math.imul(h, 54) / 100 | 0), n = 0;
    n = HBFurniture.Legs(b, n, 20, ((-D | 0) + 70 | 0), ((-W | 0) + 70 | 0), (D - 70 | 0), (W - 70 | 0), 110, 50);
    n = HBFurniture.Box(b, n, 0, 25, ((-D | 0) + 20 | 0), ((-W | 0) + 20 | 0), 100, (D - 40 | 0), (W - 20 | 0), (seat - 130 | 0));
    n = HBFurniture.Box(b, n, 3, 25, (-D | 0), ((-W | 0) + 40 | 0), 100, ((-D | 0) + 230 | 0), (W - 40 | 0), h);
    n = HBFurniture.Box(b, n, 3, 25, ((-D | 0) + 10 | 0), (-W | 0), 90, (D - 20 | 0), ((-W | 0) + arm | 0), (Math.imul(h, 76) / 100 | 0));
    n = HBFurniture.Box(b, n, 3, 25, ((-D | 0) + 10 | 0), (W - arm | 0), 90, (D - 20 | 0), W, (Math.imul(h, 76) / 100 | 0));
    let span = (w - Math.imul(2, arm) | 0);
    for (let i = 0; (i < seats); i++) {
      let a = ((((-W | 0) + arm | 0) + (Math.imul(span, i) / seats | 0) | 0) + 5 | 0), e = ((((-W | 0) + arm | 0) + (Math.imul(span, ((i + 1 | 0))) / seats | 0) | 0) - 5 | 0);
      n = HBFurniture.Box(b, n, 3, 25, ((-D | 0) + 200 | 0), a, (seat - 150 | 0), D, e, seat);
      n = HBFurniture.Box(b, n, 3, 25, ((-D | 0) + 180 | 0), a, (seat - 10 | 0), ((-D | 0) + 350 | 0), e, (Math.imul(h, 108) / 100 | 0));
    }
    n = HBFurniture.Box(b, n, 3, 26, ((-D | 0) + 330 | 0), (((-W | 0) + arm | 0) + 20 | 0), seat, ((-D | 0) + 450 | 0), (((-W | 0) + arm | 0) + (((seats === 1) ? (span - 20 | 0) : 400)) | 0), (seat + 330 | 0));
    if ((seats > 1)) n = HBFurniture.Box(b, n, 3, 27, ((-D | 0) + 330 | 0), ((W - arm | 0) - 400 | 0), seat, ((-D | 0) + 450 | 0), ((W - arm | 0) - 20 | 0), (seat + 330 | 0));
    return n;
  },
  Table(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFurniture.Box(b, n, 0, 19, (-D | 0), (-W | 0), (h - 40 | 0), D, W, h);
    n = HBFurniture.Box(b, n, 0, 20, ((-D | 0) + 70 | 0), ((-W | 0) + 70 | 0), (h - 120 | 0), (D - 70 | 0), (W - 70 | 0), (h - 39 | 0));
    n = HBFurniture.Legs(b, n, 20, ((-D | 0) + 80 | 0), ((-W | 0) + 80 | 0), (D - 80 | 0), (W - 80 | 0), (h - 45 | 0), 75);
    n = HBFurniture.Box(b, n, 0, 40, ((-D | 0) + (d / 3 | 0) | 0), (-W | 0), h, (D - (d / 3 | 0) | 0), W, (h + 4 | 0));
    n = HBFurniture.Box(b, n, 2, 25, (-130), (-130), h, 130, 130, (h + 60 | 0));
    n = HBFurniture.Box(b, n, 4, 37, (-70), (-90), (h + 30 | 0), 30, 10, (h + 130 | 0));
    n = HBFurniture.Box(b, n, 4, 26, (-30), (-10), (h + 30 | 0), 70, 90, (h + 130 | 0));
    n = HBFurniture.Box(b, n, 4, 47, (-90), 0, (h + 30 | 0), 0, 90, (h + 120 | 0));
    if (((d < 700) || (h < 600))) return n;
    let chairs = (((w - 100 | 0)) / 560 | 0);
    if ((chairs > 5)) chairs = 5;
    for (let i = 0; (i < chairs); i++) {
      let y = ((-W | 0) + (Math.imul(w, ((Math.imul(i, 2) + 1 | 0))) / (Math.imul(chairs, 2)) | 0) | 0);
      n = HBFurniture.ChairAt(b, n, ((-D | 0) - 60 | 0), y, 1, 900);
      n = HBFurniture.ChairAt(b, n, (D + 60 | 0), y, (-1), 900);
    }
    return n;
  },
  CoffeeTable(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFurniture.Box(b, n, 0, 20, (-D | 0), (-W | 0), (h - 40 | 0), D, W, h);
    n = HBFurniture.Box(b, n, 0, 19, ((-D | 0) + 50 | 0), ((-W | 0) + 50 | 0), ((h / 3 | 0) - 12 | 0), (D - 50 | 0), (W - 50 | 0), ((h / 3 | 0) + 12 | 0));
    n = HBFurniture.Legs(b, n, 23, ((-D | 0) + 45 | 0), ((-W | 0) + 50 | 0), (D - 45 | 0), (W - 50 | 0), (h - 40 | 0), 36);
    n = HBFurniture.Box(b, n, 0, 46, (-90), (((-W | 0) / 2 | 0) - 110 | 0), h, 80, (((-W | 0) / 2 | 0) + 110 | 0), (h + 30 | 0));
    n = HBFurniture.Box(b, n, 0, 40, (-80), (((-W | 0) / 2 | 0) - 100 | 0), (h + 30 | 0), 70, (((-W | 0) / 2 | 0) + 90 | 0), (h + 55 | 0));
    n = HBFurniture.Box(b, n, 5, 25, (-55), ((W / 2 | 0) - 55 | 0), h, 55, ((W / 2 | 0) + 55 | 0), (h + 130 | 0));
    return HBFurniture.Box(b, n, 4, 35, (-100), ((W / 2 | 0) - 100 | 0), (h + 100 | 0), 100, ((W / 2 | 0) + 100 | 0), (h + 270 | 0));
  },
  Television(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, low = ((480 < (h / 2 | 0)) ? 480 : (h / 2 | 0));
    n = HBFurniture.Legs(b, n, 23, ((-D | 0) + 50 | 0), ((-W | 0) + 60 | 0), (D - 60 | 0), (W - 60 | 0), 110, 36);
    n = HBFurniture.Box(b, n, 0, 20, (-D | 0), (-W | 0), 100, (D - 18 | 0), W, low);
    n = HBFurniture.Fronts(b, n, 19, (D - 18 | 0), ((-W | 0) + 10 | 0), (W - 10 | 0), 115, (low - 30 | 0), 3, true);
    let half = (Math.imul(W, 88) / 100 | 0);
    n = HBFurniture.Box(b, n, 0, 23, (-70), ((-half | 0) / 2 | 0), low, 70, (half / 2 | 0), (low + 16 | 0));
    n = HBFurniture.Box(b, n, 0, 23, (-20), (-50), low, 5, 50, (low + 90 | 0));
    n = HBFurniture.Box(b, n, 0, 23, (-25), (-half | 0), (low + 60 | 0), 15, half, h);
    let z0 = (low + 80 | 0), z1 = (h - 20 | 0), side = (half - 20 | 0);
    n = HBFurniture.Box(b, n, 0, 30, 10, (-side | 0), z0, 19, side, z1);
    n = HBFurniture.Box(b, n, 0, 47, 10, (-side | 0), z0, 22, side, (z0 + (Math.imul(((z1 - z0 | 0)), 30) / 100 | 0) | 0));
    return HBFurniture.Rod(b, n, 34, 10, (side / 2 | 0), (z0 + (Math.imul(((z1 - z0 | 0)), 68) / 100 | 0) | 0), 22, (side / 2 | 0), (z0 + (Math.imul(((z1 - z0 | 0)), 68) / 100 | 0) | 0), (Math.imul(((z1 - z0 | 0)), 26) / 100 | 0));
  },
  FloorLamp(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFurniture.Box(b, n, 2, 23, (Math.imul((-D | 0), 7) / 10 | 0), (Math.imul((-W | 0), 7) / 10 | 0), 0, (Math.imul(D, 7) / 10 | 0), (Math.imul(W, 7) / 10 | 0), 28);
    n = HBFurniture.Rod(b, n, 41, 0, 0, 20, 0, 0, (h - 250 | 0), 30);
    return HBFurniture.Box(b, n, 5, 34, (-D | 0), (-W | 0), (h - 330 | 0), D, W, h);
  },
  Plant(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0, pot = (Math.imul(h, 26) / 100 | 0), r = (Math.imul(W, 65) / 100 | 0);
    n = HBFurniture.Box(b, n, 2, 36, (Math.imul((-r | 0), 8) / 10 | 0), (Math.imul((-r | 0), 8) / 10 | 0), 0, (Math.imul(r, 8) / 10 | 0), (Math.imul(r, 8) / 10 | 0), (Math.imul(pot, 8) / 10 | 0));
    n = HBFurniture.Box(b, n, 2, 36, (-r | 0), (-r | 0), (Math.imul(pot, 75) / 100 | 0), r, r, pot);
    n = HBFurniture.Box(b, n, 2, 20, ((-r | 0) + 20 | 0), ((-r | 0) + 20 | 0), (pot - 10 | 0), (r - 20 | 0), (r - 20 | 0), (pot + 6 | 0));
    n = HBFurniture.Rod(b, n, 20, 0, 0, pot, 10, 15, (Math.imul(h, 60) / 100 | 0), 34);
    n = HBFurniture.Rod(b, n, 20, 0, 0, (Math.imul(h, 38) / 100 | 0), ((-D | 0) / 2 | 0), (W / 2 | 0), (Math.imul(h, 60) / 100 | 0), 22);
    n = HBFurniture.Box(b, n, 4, 35, (Math.imul((-D | 0), 7) / 10 | 0), (Math.imul((-W | 0), 8) / 10 | 0), (Math.imul(h, 60) / 100 | 0), (Math.imul(D, 9) / 10 | 0), (Math.imul(W, 6) / 10 | 0), h);
    n = HBFurniture.Box(b, n, 4, 47, (-D | 0), ((-W | 0) / 5 | 0), (Math.imul(h, 50) / 100 | 0), (D / 3 | 0), W, (Math.imul(h, 80) / 100 | 0));
    n = HBFurniture.Box(b, n, 4, 47, ((-D | 0) / 5 | 0), (-W | 0), (Math.imul(h, 46) / 100 | 0), D, (W / 8 | 0), (Math.imul(h, 74) / 100 | 0));
    return HBFurniture.Box(b, n, 4, 35, (Math.imul((-D | 0), 8) / 10 | 0), (Math.imul((-W | 0), 8) / 10 | 0), (Math.imul(h, 40) / 100 | 0), (D / 6 | 0), 0, (Math.imul(h, 64) / 100 | 0));
  },
  Rug(b, w, d, h) {
    let W = (w / 2 | 0), D = (d / 2 | 0), n = 0;
    n = HBFurniture.Box(b, n, 0, 39, (-D | 0), (-W | 0), 0, D, W, h);
    n = HBFurniture.Box(b, n, 0, 40, ((-D | 0) + 110 | 0), ((-W | 0) + 110 | 0), 0, (D - 110 | 0), (W - 110 | 0), (h + 3 | 0));
    n = HBFurniture.Box(b, n, 0, 39, ((-D | 0) + 160 | 0), ((-W | 0) + 160 | 0), 0, (D - 160 | 0), (W - 160 | 0), (h + 6 | 0));
    return HBFurniture.Box(b, n, 2, 40, ((-D | 0) / 2 | 0), ((-W | 0) / 2 | 0), 0, (D / 2 | 0), (W / 2 | 0), (h + 9 | 0));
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

export const HBMenu = {
  T_BUILD: 0,
  T_DOOR: 1,
  T_WINDOW: 2,
  T_FURNITURE: 3,
  T_STAIRS: 4,
  T_DELETE: 5,
  T_HOUSE: 6,
  TOOLS: 7,
  B_ROOM: 0,
  B_SLANTED: 1,
  B_FLOOR: 2,
  B_HOLE: 3,
  H_FLOW: 0,
  H_SERVICES: 1,
  H_INSIDE: 2,
  H_STUDS: 3,
  H_COPYUP: 4,
  H_SAVE: 5,
  H_LOAD: 6,
  H_EXAMPLE: 7,
  H_WHO: 8,
  H_REMOVE: 9,
  H_EMPTY: 10,
  H_BEAM: 11,
  LISTS: 7,
  PIECES: 25,
  SETS: 7,
  SLOTS: 3,
  CMD_NONE: 0,
  CMD_TOOL: 1,
  CMD_KIND: 2,
  CMD_SLOT: 3,
  CMD_UNDO: 4,
  CMD_REDO: 5,
  CMD_FLOOR: 6,
  CMD_ABOVE: 7,
  CMD_AWAY: 8,
  CMD_ALLOW: 9,
  CMD_REFUSE: 10,
  CMD_KINDSTEP: 11,
  CMD_SAME: 12,
  CMD_TURN: 13,
  CMD_ROW: 14,
  CMD_EMPTY: 15,
  TAP_DOOR: 0,
  TAP_WINDOW: 1,
  TAP_TURN: 2,
  TAP_SAME: 3,
  TAP_DELETE: 4,
  TAPS: 5,
  TapName(tile) {
    switch (tile) {
      case 0:
        return "Door";
      case 1:
        return "Window";
      case 2:
        return "Turn";
      case 3:
        return "Same again";
      default:
        return "Delete";
    }
  },
  Kinds(tool) {
    switch (tool) {
      case 0:
        return 4;
      case 1:
        return 2;
      case 2:
        return 2;
      case 3:
        return 39;
      case 6:
        return 11;
      default:
        return 1;
    }
  },
  ToolName(tool) {
    switch (tool) {
      case 0:
        return "Build";
      case 1:
        return "Door";
      case 2:
        return "Window";
      case 3:
        return "Furniture";
      case 4:
        return "Stairs";
      case 5:
        return "Delete";
      default:
        return "House";
    }
  },
  PieceOf(kind) {
    switch (kind) {
      case 7:
        return 0;
      case 8:
        return 16;
      case 9:
        return 11;
      case 10:
        return 8;
      case 11:
        return 7;
      case 12:
        return 9;
      case 13:
        return 10;
      case 14:
        return 2;
      case 15:
        return 6;
      case 16:
        return 15;
      case 17:
        return 5;
      case 18:
        return 3;
      case 19:
        return 18;
      case 20:
        return 20;
      case 21:
        return 21;
      case 22:
        return 22;
      case 23:
        return 23;
      case 24:
        return 24;
      case 25:
        return 4;
      case 26:
        return 19;
      case 27:
        return 1;
      case 28:
        return 17;
      case 29:
        return 13;
      case 30:
        return 14;
      case 31:
        return 12;
      default:
        return (-1);
    }
  },
  ListOf(kind) {
    return (((kind >= 0) && (kind < 7)) ? kind : (-1));
  },
  SetOf(kind) {
    return (((kind >= 32) && (kind < 39)) ? ((kind - 7 | 0) - 25 | 0) : (-1));
  },
  RowOf(kind) {
    return ((kind < 7) ? 0 : ((kind < 32) ? 1 : 2));
  },
  RowFirst(row) {
    return ((row === 0) ? 0 : ((row === 1) ? 7 : 32));
  },
  RowLength(row) {
    return ((row === 0) ? 7 : ((row === 1) ? 25 : 7));
  },
  FirstPiece(room) {
    switch (room) {
      case 0:
        return 7;
      case 1:
        return 10;
      case 2:
        return 14;
      case 3:
        return 18;
      case 4:
        return 25;
      case 5:
        return 27;
      case 6:
        return 29;
      default:
        return 32;
    }
  },
  KindIn(row, room) {
    return ((row === 1) ? HBMenu.FirstPiece(room) : (HBMenu.RowFirst(row) + room | 0));
  },
  RoomOf(kind) {
    if ((kind < 7)) return kind;
    if ((kind >= 32)) return ((kind - 7 | 0) - 25 | 0);
    let room = 0;
    while ((kind >= HBMenu.FirstPiece((room + 1 | 0)))) room++;
    return room;
  },
  RoomName(room) {
    switch (room) {
      case 0:
        return "Bedroom";
      case 1:
        return "Bathroom";
      case 2:
        return "Kitchen";
      case 3:
        return "Living";
      case 4:
        return "Dining";
      case 5:
        return "Study";
      default:
        return "Utility";
    }
  },
  PieceName(type) {
    switch (type) {
      case 0:
        return "Bed";
      case 1:
        return "Desk";
      case 2:
        return "Stove";
      case 3:
        return "Sofa";
      case 4:
        return "Table";
      case 5:
        return "Counter";
      case 6:
        return "Fridge";
      case 7:
        return "Sink";
      case 8:
        return "Toilet";
      case 9:
        return "Shower";
      case 10:
        return "Bath";
      case 11:
        return "Wardrobe";
      case 12:
        return "Water heater";
      case 13:
        return "Washer";
      case 14:
        return "Dryer";
      case 15:
        return "Dishwasher";
      case 16:
        return "Nightstand";
      case 17:
        return "Bookshelf";
      case 18:
        return "Armchair";
      case 19:
        return "Chair";
      case 20:
        return "Coffee table";
      case 21:
        return "TV";
      case 22:
        return "Lamp";
      case 23:
        return "Plant";
      case 24:
        return "Rug";
      default:
        return "Furniture";
    }
  },
  KindName(tool, kind) {
    if ((tool === 0)) return ((kind === 0) ? "Room or wall" : ((kind === 1) ? "Slanted wall" : ((kind === 2) ? "Floor only" : "Hole in floor")));
    if ((tool === 1)) return ((kind === 0) ? "Door" : "Open doorway");
    if ((tool === 2)) return ((kind === 0) ? "Window" : "High window");
    if ((tool === 3)) return ((HBMenu.ListOf(kind) >= 0) ? HBMenu.RoomName(kind) : ((HBMenu.SetOf(kind) >= 0) ? (HBMenu.RoomName(HBMenu.SetOf(kind)) + " set") : HBMenu.PieceName(HBMenu.PieceOf(kind))));
    if ((tool === 6)) {
      switch (kind) {
        case 4:
          return "Copy floor up";
        case 1:
          return "Wiring and pipes";
        case 0:
          return "Chi flow";
        case 2:
          return "See inside walls";
        case 3:
          return "Studs";
        case 5:
          return "Save";
        case 6:
          return "Load";
        case 7:
          return "Example house";
        case 10:
          return "Empty plot";
        case 8:
          return "Who builds";
        case 9:
          return "Remove this floor";
        default:
          return "Beam angle";
      }
    }
    return HBMenu.ToolName(tool);
  },
};

export const HBPack = {
  VERSION: 2,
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
  AUTO: 64,
  MayBeAuto(kind) {
    return (((kind === 7) || (kind === 8)) || (kind === 6));
  },
  WriteRecord(b, pos, t, o, prevId) {
    let kind = t[(o + 1 | 0)];
    b[pos] = (((((t[(o + 11 | 0)] === 1) && HBPack.MayBeAuto(kind)) ? (kind + 64 | 0) : kind)) & 255);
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
    let auto = ((kind >= 64) ? 1 : 0);
    kind = (kind - Math.imul(auto, 64) | 0);
    if (((auto === 1) && !HBPack.MayBeAuto(kind))) return (-1);
    let n = HBSchema.FieldCount(kind);
    if ((n === 0)) return (-1);
    for (let f = 3; (f < 12); f++) t[(o + f | 0)] = 0;
    t[(o + 1 | 0)] = kind;
    t[(o + 11 | 0)] = auto;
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
    b[2] = 2;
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
    if (((b[2] < 1) || (b[2] > 2))) return 2;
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

export const HBPlace = {
  MARGIN: 115,
  WALL_GAP: 15,
  DOOR_ZONE: 700,
  DESK_CHAIR: 900,
  FLUSH: 200,
  NO: 1000000000,
  IsDoor(type) {
    return (((type === 0) || (type === 1)) || (type === 2));
  },
  OpeningLimit(type, max) {
    if ((type === 3)) return ((max === 0) ? 500 : 3000);
    if ((type === 4)) return ((max === 0) ? 700 : 3000);
    return ((max === 0) ? 700 : 1000);
  },
  DoorFor(t, w, not) {
    if ((t[(w + 9 | 0)] === 0)) return 0;
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if ((((t[(o + 1 | 0)] === 3) && (t[(o + 8 | 0)] === 1)) && (t[o] !== not))) return 2;
    return 1;
  },
  IntoAir(t, w, type) {
    return (((type !== 3) && (t[(w + 9 | 0)] === 1)) && (HBGeom.LevelBelow(t, t[(w + 2 | 0)]) >= 0));
  },
  Taken(t, w, self, from, to) {
    let n = 0, end = HBStore.At(t[0]);
    let len = HBStore.WallLength(t, w), x0 = t[(w + 3 | 0)], y0 = t[(w + 4 | 0)];
    let ux = (((t[(w + 5 | 0)] - x0)) / len), uy = (((t[(w + 6 | 0)] - y0)) / len);
    for (let o = 8; ((o < end) && (n < from.length)); o = (o + 12 | 0)) {
      if (((t[(o + 2 | 0)] !== t[(w + 2 | 0)]) || (o === w))) continue;
      if ((t[(o + 1 | 0)] === 3)) {
        if (((t[(o + 3 | 0)] !== t[w]) || (t[o] === self))) continue;
        from[n] = (t[(o + 4 | 0)] - 76 | 0);
        to[n] = ((t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0) + 76 | 0);
        n++;
      }
      else if ((t[(o + 1 | 0)] === 2)) {
        let ax = (t[(o + 3 | 0)] - x0), ay = (t[(o + 4 | 0)] - y0), bx = (t[(o + 5 | 0)] - x0), by = (t[(o + 6 | 0)] - y0);
        let fa = ((ux * ay) - (uy * ax)), fb = ((ux * by) - (uy * bx)), near = ((t[(w + 8 | 0)] * 0.5) + 5), s = (-1);
        if ((Math.abs((fa - fb)) < 1)) continue;
        if ((Math.abs(fa) <= near)) s = ((ax * ux) + (ay * uy));
        else if ((Math.abs(fb) <= near)) s = ((bx * ux) + (by * uy));
        else if ((((fa > 0)) !== ((fb > 0)))) {
          let k = (fa / ((fa - fb)));
          s = ((((ax + (((bx - ax)) * k))) * ux) + (((ay + (((by - ay)) * k))) * uy));
        }
        if (((s < 60) || (s > (len - 60)))) continue;
        from[n] = ((s - (t[(o + 8 | 0)] * 0.5)) - 40);
        to[n] = ((s + (t[(o + 8 | 0)] * 0.5)) + 40);
        n++;
      }
    }
    return n;
  },
  Fit(t, w, self, centre, width, reach) {
    let from = new Float64Array(96), to = new Float64Array(96);
    let n = HBPlace.Taken(t, w, self, from, to), lo = 115, hi = (((Math.trunc(Math.floor(HBStore.WallLength(t, w))) | 0) - 115 | 0) - width | 0);
    if ((hi < lo)) return (-1);
    let want = (centre - (width * 0.5)), best = (reach + 0.5);
    let at = (-1);
    for (let i = (-3); (i < Math.imul(n, 2)); i++) {
      let c = ((i === (-3)) ? Math.imul(HBGrid.Round((want / 50)), 50) : ((i === (-2)) ? lo : ((i === (-1)) ? hi : (((i % 2 | 0) === 0) ? ((Math.trunc(Math.floor(from[(i / 2 | 0)])) | 0) - width | 0) : (Math.trunc(Math.ceil(to[(i / 2 | 0)])) | 0)))));
      let d = Math.abs((c - want));
      if ((((c < lo) || (c > hi)) || (d >= best))) continue;
      let free = true;
      for (let j = 0; ((j < n) && free); j++) free = ((c >= to[j]) || ((c + width | 0) <= from[j]));
      if (!free) continue;
      best = d;
      at = c;
      if ((i === (-3))) return at;
    }
    return at;
  },
  Clear(t, w, self, at, lim) {
    let from = new Float64Array(96), to = new Float64Array(96);
    let n = HBPlace.Taken(t, w, self, from, to);
    lim[0] = 115;
    lim[1] = (Math.floor(HBStore.WallLength(t, w)) - 115);
    for (let i = 0; (i < n); i++) {
      if ((to[i] <= at)) lim[0] = Math.max(lim[0], Math.ceil(to[i]));
      else if ((from[i] >= at)) lim[1] = Math.min(lim[1], Math.floor(from[i]));
      else return false;
    }
    return (lim[1] > lim[0]);
  },
  Depth(t, w, s, side) {
    let len = HBStore.WallLength(t, w), ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    let x = (t[(w + 3 | 0)] + (ux * s)), y = (t[(w + 4 | 0)] + (uy * s)), nx = ((-uy) * side), ny = (ux * side), best = 100000;
    let end = HBStore.At(t[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((q === w) || (t[(q + 1 | 0)] !== 2)) || (t[(q + 2 | 0)] !== t[(w + 2 | 0)]))) continue;
      let ax = (t[(q + 3 | 0)] - x), ay = (t[(q + 4 | 0)] - y), bx = (t[(q + 5 | 0)] - x), by = (t[(q + 6 | 0)] - y);
      let a = ((nx * ay) - (ny * ax)), b = ((nx * by) - (ny * bx));
      if ((((a > 0)) === ((b > 0)))) continue;
      let k = (a / ((a - b))), d = ((((ax + (((bx - ax)) * k))) * nx) + (((ay + (((by - ay)) * k))) * ny));
      if (((d > 100) && (d < best))) best = d;
    }
    return best;
  },
  Swing(t, w, self, offset, width) {
    let mid = (offset + (width * 0.5)), left = HBPlace.Depth(t, w, mid, 1), right = HBPlace.Depth(t, w, mid, (-1));
    let turn = (right > left);
    if (((left > 99999) || (right > 99999))) turn = (right < 99999);
    else {
      let a = (HBPlace.Ways(t, w, self, mid, 1) - HBPlace.Ways(t, w, self, mid, (-1)) | 0);
      if ((a === 0)) a = (((HBPlace.ByStairs(t, w, mid, 1) ? 1 : 0)) - ((HBPlace.ByStairs(t, w, mid, (-1)) ? 1 : 0)) | 0);
      if ((a !== 0)) turn = (a > 0);
    }
    return (((((mid * 2) > HBStore.WallLength(t, w)) ? 1 : 0)) + ((turn ? 2 : 0)) | 0);
  },
  Before(t, w, s, side, dist, p) {
    let len = HBStore.WallLength(t, w), ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    let off = ((((t[(w + 8 | 0)] * 0.5) + dist)) * side);
    p[0] = ((t[(w + 3 | 0)] + (ux * s)) - (uy * off));
    p[1] = ((t[(w + 4 | 0)] + (uy * s)) + (ux * off));
  },
  Ways(t, w, self, s, side) {
    let p = new Float64Array(2), b = new Float64Array(6);
    let rect = new Int32Array(8);
    HBPlace.Before(t, w, s, side, 300, p);
    if ((HBRoom.RoomAt(t, t[(w + 2 | 0)], p[0], p[1], rect) === 0)) return 0;
    let n = 0, end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if (((((t[(o + 1 | 0)] !== 3) || (t[(o + 2 | 0)] !== t[(w + 2 | 0)])) || (t[o] === self)) || (t[(o + 8 | 0)] === 3))) continue;
      HBPlace.Footprint(t, o, 0, b);
      if (((((b[0] > (rect[0] - 250 | 0)) && (b[0] < (rect[2] + 250 | 0))) && (b[1] > (rect[1] - 250 | 0))) && (b[1] < (rect[3] + 250 | 0)))) n++;
    }
    return n;
  },
  ByStairs(t, w, s, side) {
    let p = new Float64Array(2), b = new Float64Array(6);
    HBPlace.Before(t, w, s, side, 450, p);
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      let kind = t[(o + 1 | 0)];
      if ((((t[(o + 2 | 0)] !== t[(w + 2 | 0)]) || (((kind !== 5) && (kind !== 4)))) || !HBPlace.Footprint(t, o, 0, b))) continue;
      let u = (Math.abs(((((p[0] - b[0])) * b[2]) + (((p[1] - b[1])) * b[3]))) - b[4]), v = (Math.abs(((((p[1] - b[1])) * b[2]) - (((p[0] - b[0])) * b[3]))) - b[5]);
      if (((u < 900) && (v < 900))) return true;
    }
    return false;
  },
  PutOpening(t, ops, id, w, at, width, height, sill, type, hinge) {
    ops[0] = 0;
    let high = t[(w + 7 | 0)];
    if ((sill > (high - 400 | 0))) sill = (high - 400 | 0);
    if (((sill + height | 0) > high)) height = (high - sill | 0);
    let r = ((id > 0) ? HBEdit.AddCopy(ops, t, id) : HBEdit.Add(ops, 1, 0, 3, t[(w + 2 | 0)]));
    if ((r < 0)) return 13;
    ops[(r + 3 | 0)] = t[w];
    ops[(r + 4 | 0)] = at;
    ops[(r + 5 | 0)] = width;
    ops[(r + 6 | 0)] = height;
    ops[(r + 7 | 0)] = sill;
    ops[(r + 8 | 0)] = type;
    ops[(r + 9 | 0)] = (HBPlace.IsDoor(type) ? hinge : 0);
    return HBPlace.Settle(t, ops);
  },
  Settle(t, ops) {
    if (((ops[0] === 1) && (ops[2] > 0))) {
      let o = HBStore.Find(t, ops[2]);
      if (((o >= 0) && HBStore.Same(t, o, ops, 2))) {
        ops[0] = 0;
        return 19;
      }
    }
    let w = new Int32Array(t.length), tmp = HBEdit.NewBatch(ops[0]), undo = HBEdit.NewBatch(ops[0]);
    let code = HBEdit.Try(t, ops, w, tmp, undo);
    for (let i = 0; ((i < ops[0]) && (code === 0)); i++) if ((ops[HBEdit.OpAt(i)] === 1)) code = HBRoom.OverHole(t, w, tmp[(HBEdit.OpAt(i) + 1 | 0)]);
    if ((code !== 0)) ops[0] = 0;
    return code;
  },
  Opening(t, ops, level, x, y, type) {
    return HBPlace.OpeningSized(t, ops, level, x, y, type, 0, 0, (-1));
  },
  OpeningSized(t, ops, level, x, y, type, width, height, sill) {
    ops[0] = 0;
    let s = new Float64Array(1);
    let w = HBTools.NearestWall(t, level, x, y, 700, s);
    if ((w < 0)) return 25;
    if ((type < 0)) type = HBPlace.DoorFor(t, w, 0);
    if (HBPlace.IntoAir(t, w, type)) return 30;
    if ((width === 0)) width = HBTools.OpeningSize(type, 0);
    if ((height === 0)) height = HBTools.OpeningSize(type, 1);
    if ((sill < 0)) sill = HBTools.OpeningSize(type, 2);
    let at = HBPlace.Fit(t, w, 0, s[0], width, 600), least = HBPlace.OpeningLimit(type, 0);
    while (((at < 0) && (width > least))) {
      width = Math.max(least, (width - 100 | 0));
      at = HBPlace.Fit(t, w, 0, s[0], width, 600);
    }
    if ((at < 0)) return 7;
    return HBPlace.PutOpening(t, ops, 0, w, at, width, height, sill, type, HBPlace.Swing(t, w, 0, at, width));
  },
  OpeningSpan(t, ops, wall, a, b, z0, z1, type) {
    ops[0] = 0;
    let w = HBStore.Find(t, wall);
    if (((w < 0) || (t[(w + 1 | 0)] !== 2))) return 13;
    let free = (type < 0);
    let width = Math.imul(HBGrid.Round((Math.abs((b - a)) / 100)), 100);
    if (free) type = ((width > HBPlace.OpeningLimit(0, 1)) ? 4 : HBPlace.DoorFor(t, w, 0));
    if (HBPlace.IntoAir(t, w, type)) return 30;
    width = Math.max(HBPlace.OpeningLimit(type, 0), Math.min(HBPlace.OpeningLimit(type, 1), width));
    let lim = new Float64Array(2);
    let len = HBStore.WallLength(t, w);
    let start = Math.max(116, Math.min(((len - 115) - 1), a));
    if (!HBPlace.Clear(t, w, 0, start, lim)) return 8;
    let room = (Math.trunc(((lim[1] - lim[0]))) | 0);
    if ((room < HBPlace.OpeningLimit(type, 0))) return 7;
    width = Math.min(width, room);
    if (((free && (type === 4)) && (width <= HBPlace.OpeningLimit(0, 1)))) type = HBPlace.DoorFor(t, w, 0);
    let at = Math.imul(HBGrid.Round(((((b >= a) ? a : (a - width))) / 50)), 50);
    at = Math.max((Math.trunc(lim[0]) | 0), Math.min(((Math.trunc(lim[1]) | 0) - width | 0), at));
    let sill = HBTools.OpeningSize(type, 2), height = HBTools.OpeningSize(type, 1);
    if (((z0 !== z1) && (type === 3))) {
      sill = Math.max(0, Math.imul(HBGrid.Round((Math.min(z0, z1) / 50)), 50));
      height = Math.max(400, Math.imul(HBGrid.Round((Math.abs((z1 - z0 | 0)) / 50)), 50));
    }
    return HBPlace.PutOpening(t, ops, 0, w, at, width, height, sill, type, HBPlace.Swing(t, w, 0, at, width));
  },
  OpeningMove(t, ops, id, x, y) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 3))) return 13;
    let s = new Float64Array(1), other = new Float64Array(1);
    let home = HBStore.Find(t, t[(o + 3 | 0)]), w = home;
    let own = HBRules.WallDistance(t, home, x, y, s);
    let q = HBTools.NearestWall(t, t[(o + 2 | 0)], x, y, 1500, other);
    if ((((q >= 0) && (q !== home)) && (HBRules.WallDistance(t, q, x, y, other) < (own - 150)))) {
      w = q;
      s[0] = other[0];
    }
    else if ((own > 1500)) return 25;
    let type = t[(o + 8 | 0)], width = t[(o + 5 | 0)];
    if ((((w !== home) && HBPlace.IsDoor(type)) && (t[(w + 9 | 0)] !== t[(home + 9 | 0)]))) type = HBPlace.DoorFor(t, w, id);
    if (((w !== home) && HBPlace.IntoAir(t, w, type))) return 30;
    let at = HBPlace.Fit(t, w, id, s[0], width, 1500);
    if ((at < 0)) return 7;
    return HBPlace.PutOpening(t, ops, id, w, at, width, t[(o + 6 | 0)], t[(o + 7 | 0)], type, ((w === home) ? t[(o + 9 | 0)] : HBPlace.Swing(t, w, id, at, width)));
  },
  OpeningResize(t, ops, id, e, along) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 3))) return 13;
    let w = HBStore.Find(t, t[(o + 3 | 0)]), type = t[(o + 8 | 0)], a = t[(o + 4 | 0)], b = (a + t[(o + 5 | 0)] | 0);
    let lim = new Float64Array(2);
    if (!HBPlace.Clear(t, w, id, (((a + b | 0)) * 0.5), lim)) return 8;
    let width = Math.imul(HBGrid.Round(((((e === 0) ? (b - along) : (along - a))) / 100)), 100);
    if (((HBPlace.IsDoor(type) && (width > HBPlace.OpeningLimit(type, 1))) && !HBPlace.IntoAir(t, w, 4))) type = 4;
    width = Math.max(HBPlace.OpeningLimit(type, 0), Math.min(HBPlace.OpeningLimit(type, 1), width));
    width = Math.min(width, ((e === 0) ? (b - (Math.trunc(lim[0]) | 0) | 0) : ((Math.trunc(lim[1]) | 0) - a | 0)));
    if ((width < 300)) return 7;
    return HBPlace.PutOpening(t, ops, id, w, ((e === 0) ? (b - width | 0) : a), width, t[(o + 6 | 0)], t[(o + 7 | 0)], type, t[(o + 9 | 0)]);
  },
  OpeningGrip(t, id, x, y) {
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 3))) return (-1);
    let s = new Float64Array(1);
    HBRules.WallDistance(t, HBStore.Find(t, t[(o + 3 | 0)]), x, y, s);
    let near = Math.min(200, (t[(o + 5 | 0)] * 0.3));
    if ((s[0] < (t[(o + 4 | 0)] + near))) return 0;
    if ((s[0] > ((t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0) - near))) return 1;
    return (-1);
  },
  OpeningShape(t, ops, id, width, sill, height) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 3))) return 13;
    let w = HBStore.Find(t, t[(o + 3 | 0)]), at = t[(o + 4 | 0)];
    if ((width > 0)) at = HBPlace.Fit(t, w, id, (at + (t[(o + 5 | 0)] * 0.5)), width, 600);
    if ((at < 0)) return 7;
    return HBPlace.PutOpening(t, ops, id, w, at, ((width > 0) ? width : t[(o + 5 | 0)]), ((height > 0) ? height : t[(o + 6 | 0)]), ((sill >= 0) ? sill : t[(o + 7 | 0)]), t[(o + 8 | 0)], t[(o + 9 | 0)]);
  },
  Hinge(t, ops, id) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if ((o < 0)) return 13;
    if (((t[(o + 1 | 0)] !== 3) || !HBPlace.IsDoor(t[(o + 8 | 0)]))) return 19;
    let r = HBEdit.AddCopy(ops, t, id);
    ops[(r + 9 | 0)] = (((ops[(r + 9 | 0)] + 1 | 0)) % 4 | 0);
    return 0;
  },
  Obstacles(t, level, self, high, cx, cy, ux, uy, hu, hn, from, to, hard) {
    let n = 0, end = HBStore.At(t[0]);
    let b = new Float64Array(6);
    for (let o = 8; ((o < end) && (n < from.length)); o = (o + 12 | 0)) {
      if (((t[(o + 2 | 0)] !== level) || (t[o] === self))) continue;
      let kind = t[(o + 1 | 0)];
      if ((kind === 2)) {
        let ax = (t[(o + 3 | 0)] - cx), ay = (t[(o + 4 | 0)] - cy), dx = (t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0), dy = (t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0);
        let half = (t[(o + 8 | 0)] * 0.5), band = ((hn + half) - 5);
        let qa = ((ux * ay) - (uy * ax)), dq = ((ux * dy) - (uy * dx)), k0 = 0, k1 = 1;
        if ((Math.abs(dq) < 0.001)) {
          if ((Math.abs(qa) >= band)) continue;
        }
        else {
          let p = ((((-band) - qa)) / dq), q = (((band - qa)) / dq);
          k0 = Math.max(0, Math.min(p, q));
          k1 = Math.min(1, Math.max(p, q));
          if ((k0 >= k1)) continue;
        }
        let sa = ((((ax + (dx * k0))) * ux) + (((ay + (dy * k0))) * uy)), sb = ((((ax + (dx * k1))) * ux) + (((ay + (dy * k1))) * uy));
        from[n] = (((Math.min(sa, sb) - half) - 15) - hu);
        to[n] = (((Math.max(sa, sb) + half) + 15) + hu);
        hard[n] = 1;
        n++;
        continue;
      }
      if (!HBPlace.Footprint(t, o, high, b)) continue;
      let mx = (b[0] - cx), my = (b[1] - cy), along = Math.abs(((b[2] * ux) + (b[3] * uy))), across = Math.abs(((b[3] * ux) - (b[2] * uy)));
      if ((Math.abs(((ux * my) - (uy * mx))) >= (((hn + (across * b[4])) + (along * b[5])) - 5))) continue;
      let s = ((mx * ux) + (my * uy)), e = (((along * b[4]) + (across * b[5])) + hu);
      from[n] = (s - e);
      to[n] = (s + e);
      hard[n] = (((kind === 6) && (t[(o + 6 | 0)] === 8)) ? (-1) : 0);
      n++;
    }
    return n;
  },
  Footprint(t, o, high, b) {
    let kind = t[(o + 1 | 0)];
    if ((kind === 6)) {
      if ((t[(o + 6 | 0)] === 24)) return false;
      b[0] = t[(o + 3 | 0)];
      b[1] = t[(o + 4 | 0)];
      b[2] = HBStore.Cos(t[(o + 5 | 0)]);
      b[3] = HBStore.Sin(t[(o + 5 | 0)]);
      b[4] = (t[(o + 8 | 0)] * 0.5);
      b[5] = (t[(o + 7 | 0)] * 0.5);
      return true;
    }
    if ((kind === 5)) {
      let half = (t[(o + 7 | 0)] * 0.5);
      b[2] = HBStore.Cos(t[(o + 5 | 0)]);
      b[3] = HBStore.Sin(t[(o + 5 | 0)]);
      b[0] = (t[(o + 3 | 0)] + (half * b[2]));
      b[1] = (t[(o + 4 | 0)] + (half * b[3]));
      b[4] = half;
      b[5] = (t[(o + 6 | 0)] * 0.5);
      return true;
    }
    if (((kind === 4) && (t[(o + 7 | 0)] === 1))) {
      b[0] = (((t[(o + 3 | 0)] + t[(o + 5 | 0)] | 0)) * 0.5);
      b[1] = (((t[(o + 4 | 0)] + t[(o + 6 | 0)] | 0)) * 0.5);
      b[2] = 1;
      b[3] = 0;
      b[4] = (((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0)) * 0.5);
      b[5] = (((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0)) * 0.5);
      return true;
    }
    if ((kind !== 3)) return false;
    let window = (t[(o + 8 | 0)] === 3);
    if ((window && (((high <= 1200) || (high <= t[(o + 7 | 0)]))))) return false;
    let w = HBStore.Find(t, t[(o + 3 | 0)]);
    let len = HBStore.WallLength(t, w), mid = (t[(o + 4 | 0)] + (t[(o + 5 | 0)] * 0.5));
    b[2] = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len);
    b[3] = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    b[0] = (t[(w + 3 | 0)] + (b[2] * mid));
    b[1] = (t[(w + 4 | 0)] + (b[3] * mid));
    b[4] = (t[(o + 5 | 0)] * 0.5);
    b[5] = ((t[(w + 8 | 0)] * 0.5) + ((window ? 200 : 700)));
    return true;
  },
  Slide(t, level, self, high, cx, cy, ux, uy, hu, hn, reach, flush) {
    let from = new Float64Array(96), to = new Float64Array(96);
    let hard = new Int32Array(96);
    let n = HBPlace.Obstacles(t, level, self, high, cx, cy, ux, uy, hu, hn, from, to, hard);
    let lo = (-reach), hi = reach;
    for (let i = 0; (i < n); i++) {
      if ((hard[i] !== 1)) continue;
      if (((from[i] + to[i]) < 0)) {
        if ((to[i] > lo)) lo = to[i];
      }
      else if ((from[i] < hi)) hi = from[i];
    }
    let best = 1000000000, near = 1000000000;
    for (let i = (-1); (i < Math.imul(n, 2)); i++) {
      let c = ((i < 0) ? 0 : (((i % 2 | 0) === 0) ? from[(i / 2 | 0)] : to[(i / 2 | 0)]));
      if ((((c < (lo - 0.5)) || (c > (hi + 0.5))) || (((Math.abs(c) >= Math.abs(best)) && (Math.abs(c) >= Math.abs(near)))))) continue;
      let free = true;
      for (let j = 0; ((j < n) && free); j++) free = ((c >= (to[j] - 1)) || (c <= (from[j] + 1)));
      if (!free) continue;
      if ((Math.abs(c) < Math.abs(best))) best = c;
      if (((((i >= 0) && (hard[(i / 2 | 0)] >= 0)) && (Math.abs(c) <= 200)) && (Math.abs(c) < Math.abs(near)))) near = c;
    }
    return ((flush && (near < 1000000000)) ? near : best);
  },
  Blocked(t, level, self, type, x, y, rot, w, d, high) {
    let from = new Float64Array(96), to = new Float64Array(96);
    let hard = new Int32Array(96);
    let c = HBStore.Cos(rot), s = HBStore.Sin(rot);
    let n = HBPlace.Obstacles(t, level, self, high, x, y, (-s), c, (w * 0.5), (d * 0.5), from, to, hard);
    for (let i = 0; (i < n); i++) {
      if (((type === 24) && (hard[i] !== 1))) continue;
      let slack = ((hard[i] === 1) ? 20 : 5);
      if ((((from[i] + slack) < 0) && ((to[i] - slack) > 0))) return true;
    }
    return false;
  },
  SizeLimit(type, which, max) {
    let usual = HBSchema.FurnitureSize(type, which);
    if ((type === 24)) return ((max === 0) ? 600 : 5000);
    if ((type === 5)) return ((which === 0) ? (((max === 0) ? 300 : 4500)) : ((max === 0) ? 300 : 1200));
    if ((type === 11)) return ((which === 0) ? (((max === 0) ? 600 : 4500)) : ((max === 0) ? 400 : 800));
    if ((type === 4)) return ((which === 0) ? (((max === 0) ? 600 : 3500)) : ((max === 0) ? 500 : 1400));
    if ((type === 17)) return ((which === 0) ? (((max === 0) ? 400 : 4500)) : ((max === 0) ? 200 : 600));
    if ((type === 3)) return ((which === 0) ? (((max === 0) ? 1300 : 3500)) : ((max === 0) ? 750 : 1200));
    if ((type === 0)) return ((which === 0) ? (((max === 0) ? 800 : 2200)) : ((max === 0) ? 1900 : 2300));
    return ((max === 0) ? (Math.imul(usual, 6) / 10 | 0) : (Math.imul(usual, 16) / 10 | 0));
  },
  Stretches(type) {
    return ((((type === 5) || (type === 11)) || (type === 4)) || (type === 17));
  },
  InRows(type) {
    return (((((((((HBPlace.Stretches(type) || (type === 2)) || (type === 6)) || (type === 7)) || (type === 15)) || (type === 13)) || (type === 14)) || (type === 16)) || (type === 10)) || (type === 9));
  },
  StandsFree(type) {
    return ((((type === 4) || (type === 20)) || (type === 19)) || (type === 24));
  },
  Limited(v, type, which) {
    if ((v <= 0)) return HBSchema.FurnitureSize(type, which);
    return Math.max(HBPlace.SizeLimit(type, which, 0), Math.min(HBPlace.SizeLimit(type, which, 1), v));
  },
  Towards(nx, ny) {
    let at = 0;
    let best = (-2);
    for (let a = 0; (a < 360); a = (a + 15 | 0)) {
      let k = ((HBStore.Cos(a) * nx) + (HBStore.Sin(a) * ny));
      if ((k > (best + 1E-06))) {
        best = k;
        at = a;
      }
    }
    return at;
  },
  Spot(t, level, self, type, w, d, high, p) {
    let x = p[0], y = p[1];
    let rot = (Math.trunc(p[2]) | 0);
    let auto = (rot < 0);
    let s = new Float64Array(1);
    let q = HBTools.NearestWall(t, level, x, y, 1300, s);
    if (auto) rot = ((rot <= (-100)) ? Math.imul((((((-rot | 0) - 100 | 0)) % 360 | 0) / 15 | 0), 15) : 0);
    if ((q >= 0)) {
      let len = HBStore.WallLength(t, q), ux = (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) / len), uy = (((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) / len);
      let nx = (-uy), ny = ux, side = ((((x - t[(q + 3 | 0)])) * nx) + (((y - t[(q + 4 | 0)])) * ny));
      if ((side < 0)) {
        nx = (-nx);
        ny = (-ny);
        side = (-side);
      }
      let back = ((!HBPlace.StandsFree(type) && (s[0] >= 0)) && (s[0] <= len));
      if (auto) rot = HBPlace.Towards(nx, ny);
      let fx = HBStore.Cos(rot), fy = HBStore.Sin(rot), front = Math.abs(((fx * nx) + (fy * ny))), slant = Math.abs(((fx * ny) - (fy * nx)));
      let hn = ((((front * d) + (slant * w))) * 0.5), hu = ((((front * w) + (slant * d))) * 0.5), face = ((t[(q + 8 | 0)] * 0.5) + 15);
      if (!auto) back = (back && (((side - face) - hn) < 250));
      if (back) {
        let chair = ((auto && (type === 1)) ? 900 : 0), off = (face + hn), at = Math.imul(HBGrid.Round((s[0] / 50)), 50);
        let cx = ((t[(q + 3 | 0)] + (ux * at)) + (nx * off)), cy = ((t[(q + 4 | 0)] + (uy * at)) + (ny * off));
        let go = HBPlace.Slide(t, level, self, high, (cx + (nx * chair)), (cy + (ny * chair)), ux, uy, hu, hn, 600, HBPlace.InRows(type));
        if (((go >= 1000000000) && (chair > 0))) {
          chair = 0;
          go = HBPlace.Slide(t, level, self, high, cx, cy, ux, uy, hu, hn, 600, HBPlace.InRows(type));
        }
        if ((go >= 1000000000)) return 23;
        p[0] = HBGrid.Round(((cx + (nx * chair)) + (ux * go)));
        p[1] = HBGrid.Round(((cy + (ny * chair)) + (uy * go)));
        p[2] = rot;
        return 0;
      }
    }
    x = Math.imul(HBGrid.Round((x / 50)), 50);
    y = Math.imul(HBGrid.Round((y / 50)), 50);
    p[2] = rot;
    if ((type !== 24)) {
      let fx = HBStore.Cos(rot), fy = HBStore.Sin(rot);
      let a = HBPlace.Slide(t, level, self, high, x, y, (-fy), fx, (w * 0.5), (d * 0.5), 600, false);
      if ((a !== 0)) {
        let b = HBPlace.Slide(t, level, self, high, x, y, fx, fy, (d * 0.5), (w * 0.5), 600, false);
        if (((a >= 1000000000) && (b >= 1000000000))) return 23;
        if ((Math.abs(a) <= Math.abs(b))) {
          x = (x - (fy * a));
          y = (y + (fx * a));
        }
        else {
          x = (x + (fx * b));
          y = (y + (fy * b));
        }
      }
    }
    p[0] = HBGrid.Round(x);
    p[1] = HBGrid.Round(y);
    return 0;
  },
  PutFurniture(t, ops, level, id, type, p, w, d, high) {
    ops[0] = 0;
    let r = ((id > 0) ? HBEdit.AddCopy(ops, t, id) : HBEdit.Add(ops, 1, 0, 6, level));
    if ((r < 0)) return 13;
    ops[(r + 3 | 0)] = HBGrid.Round(p[0]);
    ops[(r + 4 | 0)] = HBGrid.Round(p[1]);
    ops[(r + 5 | 0)] = (Math.trunc(p[2]) | 0);
    ops[(r + 6 | 0)] = type;
    ops[(r + 7 | 0)] = w;
    ops[(r + 8 | 0)] = d;
    ops[(r + 9 | 0)] = high;
    ops[(r + 11 | 0)] = 0;
    return HBPlace.Settle(t, ops);
  },
  Furniture(t, ops, level, type, x, y, rot, w, d) {
    ops[0] = 0;
    if ((HBStore.Find(t, level) < 0)) return 2;
    if (((type < 0) || (type >= 25))) return 9;
    w = HBPlace.Limited(w, type, 0);
    d = HBPlace.Limited(d, type, 1);
    let p = new Float64Array(3);
    p[0] = x;
    p[1] = y;
    p[2] = rot;
    let high = HBSchema.FurnitureSize(type, 2), code = HBPlace.Spot(t, level, 0, type, w, d, high, p);
    return ((code !== 0) ? code : HBPlace.PutFurniture(t, ops, level, 0, type, p, w, d, high));
  },
  Facing(ops) {
    if ((ops[0] < 1)) return 0;
    return ops[(2 + (((ops[3] === 5) ? 5 : 5)) | 0)];
  },
  FurnitureMove(t, ops, id, x, y, rot) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 6))) return 13;
    let p = new Float64Array(3);
    p[0] = x;
    p[1] = y;
    p[2] = ((rot === (-2)) ? t[(o + 5 | 0)] : rot);
    let type = t[(o + 6 | 0)], w = t[(o + 7 | 0)], d = t[(o + 8 | 0)], high = t[(o + 9 | 0)];
    let code = HBPlace.Spot(t, t[(o + 2 | 0)], id, type, w, d, high, p);
    return ((code !== 0) ? code : HBPlace.PutFurniture(t, ops, 0, id, type, p, w, d, high));
  },
  FurnitureTurn(t, ops, id, by) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 6))) return 13;
    return HBPlace.FurnitureMove(t, ops, id, t[(o + 3 | 0)], t[(o + 4 | 0)], Math.imul((((((((t[(o + 5 | 0)] + by | 0)) % 360 | 0) + 360 | 0)) % 360 | 0) / 15 | 0), 15));
  },
  FurnitureSize(t, ops, id, w, d, high) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 6))) return 13;
    let type = t[(o + 6 | 0)], rot = t[(o + 5 | 0)];
    w = ((w > 0) ? HBPlace.Limited(w, type, 0) : t[(o + 7 | 0)]);
    d = ((d > 0) ? HBPlace.Limited(d, type, 1) : t[(o + 8 | 0)]);
    if ((high <= 0)) high = t[(o + 9 | 0)];
    let fx = HBStore.Cos(rot), fy = HBStore.Sin(rot), k = (((d - t[(o + 8 | 0)] | 0)) * 0.5);
    let p = new Float64Array(3);
    p[0] = (t[(o + 3 | 0)] + (fx * k));
    p[1] = (t[(o + 4 | 0)] + (fy * k));
    p[2] = rot;
    if ((type !== 24)) {
      let go = HBPlace.Slide(t, t[(o + 2 | 0)], id, high, p[0], p[1], (-fy), fx, (w * 0.5), (d * 0.5), 600, false);
      if ((go >= 1000000000)) return 23;
      p[0] = (p[0] - (fy * go));
      p[1] = (p[1] + (fx * go));
    }
    return HBPlace.PutFurniture(t, ops, 0, id, type, p, w, d, high);
  },
  FurnitureStretch(t, ops, id, side, x, y) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 6))) return 13;
    let type = t[(o + 6 | 0)], rot = t[(o + 5 | 0)], was = t[(o + 7 | 0)], d = t[(o + 8 | 0)], high = t[(o + 9 | 0)];
    let sign = ((side === 0) ? 1 : (-1)), ux = ((-HBStore.Sin(rot)) * sign), uy = (HBStore.Cos(rot) * sign);
    let fixX = (t[(o + 3 | 0)] - ((ux * was) * 0.5)), fixY = (t[(o + 4 | 0)] - ((uy * was) * 0.5));
    let w = HBPlace.Limited(Math.max(1, Math.imul(HBGrid.Round(((((((x - fixX)) * ux) + (((y - fixY)) * uy))) / 50)), 50)), type, 0);
    w = Math.min(w, ((Math.trunc(HBPlace.Free(t, t[(o + 2 | 0)], id, high, (fixX + (ux * 50)), (fixY + (uy * 50)), ux, uy, 50, (d * 0.5), 6000)) | 0) + 100 | 0));
    if ((w < HBPlace.SizeLimit(type, 0, 0))) return 23;
    let p = new Float64Array(3);
    p[0] = (fixX + ((ux * w) * 0.5));
    p[1] = (fixY + ((uy * w) * 0.5));
    p[2] = rot;
    return HBPlace.PutFurniture(t, ops, 0, id, type, p, w, d, high);
  },
  FurnitureGrip(t, id, x, y, reach) {
    let o = HBStore.Find(t, id);
    if ((((o < 0) || (t[(o + 1 | 0)] !== 6)) || !HBPlace.Stretches(t[(o + 6 | 0)]))) return (-1);
    let a = ((((y - t[(o + 4 | 0)])) * HBStore.Cos(t[(o + 5 | 0)])) - (((x - t[(o + 3 | 0)])) * HBStore.Sin(t[(o + 5 | 0)]))), half = (t[(o + 7 | 0)] * 0.5);
    let near = (half - Math.min(reach, (half * 0.6)));
    return ((a > near) ? 0 : ((a < (-near)) ? 1 : (-1)));
  },
  Free(t, level, self, high, cx, cy, ux, uy, hu, hn, reach) {
    let from = new Float64Array(96), to = new Float64Array(96);
    let hard = new Int32Array(96);
    let n = HBPlace.Obstacles(t, level, self, high, cx, cy, ux, uy, hu, hn, from, to, hard);
    for (let i = 0; (i < n); i++) if ((((to[i] > 1) && (from[i] > (-20))) && (from[i] < reach))) reach = from[i];
    return Math.max(0, reach);
  },
  FurnitureSpan(t, ops, level, type, x0, y0, x1, y1, deg) {
    ops[0] = 0;
    if ((HBStore.Find(t, level) < 0)) return 2;
    let s = new Float64Array(1);
    let q = HBTools.NearestWall(t, level, x0, y0, 1300, s);
    let ux = (-HBStore.Sin(deg)), uy = HBStore.Cos(deg);
    if ((q >= 0)) {
      let len = HBStore.WallLength(t, q);
      ux = (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) / len);
      uy = (((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) / len);
    }
    let way = ((((x1 - x0)) * ux) + (((y1 - y0)) * uy));
    if ((way < 0)) {
      ux = (-ux);
      uy = (-uy);
      way = (-way);
    }
    if ((way < 300)) return HBPlace.Furniture(t, ops, level, type, x0, y0, (-((100 + deg | 0)) | 0), 0, 0);
    let d = HBSchema.FurnitureSize(type, 1), high = HBSchema.FurnitureSize(type, 2), w = HBPlace.Limited(Math.imul(HBGrid.Round((way / 50)), 50), type, 0);
    let p = new Float64Array(3);
    let slim = HBPlace.SizeLimit(type, 0, 0);
    p[0] = (x0 + ((ux * slim) * 0.5));
    p[1] = (y0 + ((uy * slim) * 0.5));
    p[2] = (-((100 + deg | 0)) | 0);
    let code = HBPlace.Spot(t, level, 0, type, slim, d, high, p);
    if ((code !== 0)) return code;
    let vx = (-HBStore.Sin((Math.trunc(p[2]) | 0))), vy = HBStore.Cos((Math.trunc(p[2]) | 0)), same = ((vx * ux) + (vy * uy));
    if (((same < 0.7) && (same > (-0.7)))) return HBPlace.Furniture(t, ops, level, type, x0, y0, (-((100 + deg | 0)) | 0), 0, 0);
    if ((same < 0)) {
      vx = (-vx);
      vy = (-vy);
    }
    if ((type !== 24)) {
      let room = ((Math.trunc(HBPlace.Free(t, level, 0, high, p[0], p[1], vx, vy, (slim * 0.5), (d * 0.5), 6000)) | 0) + slim | 0);
      if (((w > room) || ((((q >= 0) && ((room - w | 0) <= 200)) && (room <= HBPlace.SizeLimit(type, 0, 1)))))) w = room;
    }
    p[0] = (p[0] + ((vx * ((w - slim | 0))) * 0.5));
    p[1] = (p[1] + ((vy * ((w - slim | 0))) * 0.5));
    if (HBPlace.Blocked(t, level, 0, type, p[0], p[1], (Math.trunc(p[2]) | 0), w, d, high)) {
      code = HBPlace.Spot(t, level, 0, type, w, d, high, p);
      if ((code !== 0)) return code;
    }
    return HBPlace.PutFurniture(t, ops, level, 0, type, p, w, d, high);
  },
  Stair(t, ops, level, x, y, dir) {
    ops[0] = 0;
    if ((HBStore.Find(t, level) < 0)) return 2;
    return HBPlace.StairOn(t, ops, level, 0, x, y, dir);
  },
  StairMove(t, ops, id, x, y, dir) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 5))) return 13;
    return HBPlace.StairOn(t, ops, t[(o + 2 | 0)], id, x, y, ((dir < 0) ? t[(o + 5 | 0)] : dir));
  },
  StairOn(t, ops, level, id, x, y, dir) {
    let one = HBEdit.NewBatch(2), without = HBRoom.Copy(t);
    let hole = 0;
    if ((id > 0)) {
      hole = HBRoom.HoleOf(t, HBStore.Find(t, id));
      HBStore.Delete(without, id);
      if ((hole > 0)) HBStore.Delete(without, hole);
    }
    HBTools.AddStair(without, one, level, 0, 0, 0);
    let run = one[9], wide = one[8];
    let best = 1000000000, bx = 0, by = 0;
    let s = new Float64Array(1);
    let q = HBTools.NearestWall(without, level, x, y, 1300, s), found = (-1);
    for (let k = 0; (k < 2); k++) {
      if (((dir >= 0) && (k > 0))) break;
      let a = dir;
      let px = Math.imul(HBGrid.Round((x / 50)), 50), py = Math.imul(HBGrid.Round((y / 50)), 50), ux = 0, uy = ((k === 0) ? 1 : (-1));
      if ((q >= 0)) {
        let len = HBStore.WallLength(without, q);
        ux = (((without[(q + 5 | 0)] - without[(q + 3 | 0)] | 0)) / len);
        uy = (((without[(q + 6 | 0)] - without[(q + 4 | 0)] | 0)) / len);
        if ((k === 1)) {
          ux = (-ux);
          uy = (-uy);
        }
      }
      if ((dir < 0)) a = HBPlace.Towards(ux, uy);
      let cx = HBStore.Cos(a), cy = HBStore.Sin(a);
      if (((q >= 0) && (Math.abs(((ux * cx) + (uy * cy))) > 0.99))) {
        let nx = (-uy), ny = ux, side = ((((x - without[(q + 3 | 0)])) * nx) + (((y - without[(q + 4 | 0)])) * ny)), off = (((without[(q + 8 | 0)] * 0.5) + 15) + (wide * 0.5));
        if (((dir < 0) || (Math.abs(side) < (off + 250)))) {
          let need = ((((side < 0) ? (-off) : off)) - side);
          px = (x + (nx * need));
          py = (y + (ny * need));
        }
      }
      let foot = 550;
      let go = HBPlace.Slide(without, level, 0, 1000, (px + ((cx * ((run - foot | 0))) * 0.5)), (py + ((cy * ((run - foot | 0))) * 0.5)), cx, cy, (((run + foot | 0)) * 0.5), (wide * 0.5), 600, false);
      if (((go >= 1000000000) || (Math.abs(go) >= best))) continue;
      best = Math.abs(go);
      found = a;
      bx = (px + (cx * go));
      by = (py + (cy * go));
    }
    if ((found < 0)) return 31;
    HBTools.AddStair(without, ops, level, HBGrid.Round(bx), HBGrid.Round(by), found);
    if ((id > 0)) {
      ops[2] = id;
      if ((hole > 0)) {
        if ((ops[0] > 1)) ops[(HBEdit.OpAt(1) + 1 | 0)] = hole;
        else HBEdit.Add(ops, 2, hole, 0, 0);
      }
    }
    return HBPlace.Settle(t, ops);
  },
  DeviceMove(t, ops, id, x, y, z) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if ((((o < 0) || (t[(o + 1 | 0)] !== 7)) || (t[(o + 9 | 0)] === 0))) return 13;
    let level = t[(o + 2 | 0)], high = t[(HBStore.Find(t, level) + 4 | 0)], r = 0;
    if ((t[(o + 9 | 0)] === 3)) {
      r = HBEdit.AddCopy(ops, t, id);
      ops[(r + 3 | 0)] = Math.imul(HBGrid.Round((x / 50)), 50);
      ops[(r + 4 | 0)] = Math.imul(HBGrid.Round((y / 50)), 50);
      ops[(r + 6 | 0)] = ops[(r + 3 | 0)];
      ops[(r + 7 | 0)] = ops[(r + 4 | 0)];
    }
    else {
      let s = new Float64Array(1);
      let q = HBTools.NearestWall(t, level, x, y, 700, s);
      if ((q < 0)) return 25;
      let len = HBStore.WallLength(t, q), ux = (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) / len), uy = (((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) / len);
      let at = Math.max(50, Math.min((len - 50), Math.imul(HBGrid.Round((s[0] / 50)), 50))), half = (t[(q + 8 | 0)] * 0.5);
      if ((((((y - t[(q + 4 | 0)])) * ux) - (((x - t[(q + 3 | 0)])) * uy)) < 0)) half = (-half);
      r = HBEdit.AddCopy(ops, t, id);
      let cx = (t[(q + 3 | 0)] + (ux * at)), cy = (t[(q + 4 | 0)] + (uy * at));
      ops[(r + 3 | 0)] = HBGrid.Round((cx - (uy * half)));
      ops[(r + 4 | 0)] = HBGrid.Round((cy + (ux * half)));
      ops[(r + 6 | 0)] = HBGrid.Round(cx);
      ops[(r + 7 | 0)] = HBGrid.Round(cy);
      let up = Math.max(150, Math.min((high - 150 | 0), Math.imul(HBGrid.Round((z / 50)), 50)));
      ops[(r + 5 | 0)] = up;
      ops[(r + 8 | 0)] = up;
    }
    ops[(r + 11 | 0)] = 0;
    return HBPlace.Settle(t, ops);
  },
  Pick(t, level, x, y, z, reach, mask, list) {
    let rank = new Float64Array(list.length), s = new Float64Array(1), b = new Float64Array(6);
    let n = 0, end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      let kind = t[(o + 1 | 0)];
      if (((t[(o + 2 | 0)] !== level) || (((mask !== 0) && (((mask & ((1 << kind)))) === 0))))) continue;
      let r = (-1);
      if ((kind === 3)) {
        let w = HBStore.Find(t, t[(o + 3 | 0)]);
        let d = HBRules.WallDistance(t, w, x, y, s);
        if ((((((d <= ((t[(w + 8 | 0)] * 0.5) + reach)) && (s[0] >= (t[(o + 4 | 0)] - 30 | 0))) && (s[0] <= ((t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0) + 30 | 0))) && (z >= (t[(o + 7 | 0)] - 50 | 0))) && (z <= ((t[(o + 7 | 0)] + t[(o + 6 | 0)] | 0) + 50 | 0)))) r = d;
      }
      else if (((kind === 7) || (kind === 8))) {
        let dx = (t[(o + 6 | 0)] - t[(o + 3 | 0)] | 0), dy = (t[(o + 7 | 0)] - t[(o + 4 | 0)] | 0), dz = (t[(o + 8 | 0)] - t[(o + 5 | 0)] | 0), len = (((dx * dx) + (dy * dy)) + (dz * dz)), k = 0;
        let device = ((kind === 7) && (t[(o + 9 | 0)] !== 0));
        let px = (x - t[(o + 3 | 0)]), py = (y - t[(o + 4 | 0)]), pz = (z - t[(o + 5 | 0)]);
        if (((len > 0) && !device)) k = Math.max(0, Math.min(1, (((((px * dx) + (py * dy)) + (pz * dz))) / len)));
        px = (px - (dx * k));
        py = (py - (dy * k));
        pz = (pz - (dz * k));
        let d = Math.sqrt((((px * px) + (py * py)) + (pz * pz))), size = (!device ? 20 : ((t[(o + 9 | 0)] === 4) ? 350 : ((t[(o + 9 | 0)] === 3) ? 150 : 80)));
        if ((d <= (size + Math.min(reach, 60)))) r = (((device ? 100000000 : 500000000)) + d);
      }
      else if (((kind === 6) || (kind === 5))) {
        let rug = ((kind === 6) && (t[(o + 6 | 0)] === 24));
        if (rug) {
          b[0] = t[(o + 3 | 0)];
          b[1] = t[(o + 4 | 0)];
          b[2] = HBStore.Cos(t[(o + 5 | 0)]);
          b[3] = HBStore.Sin(t[(o + 5 | 0)]);
          b[4] = (t[(o + 8 | 0)] * 0.5);
          b[5] = (t[(o + 7 | 0)] * 0.5);
        }
        else HBPlace.Footprint(t, o, 0, b);
        let u = ((((x - b[0])) * b[2]) + (((y - b[1])) * b[3])), v = ((((y - b[1])) * b[2]) - (((x - b[0])) * b[3]));
        let top = ((kind === 6) ? (t[(o + 9 | 0)] + 50 | 0) : 4000);
        if ((((Math.abs(u) <= (b[4] + 20)) && (Math.abs(v) <= (b[5] + 20))) && (z <= top))) r = (((rug ? 650000000 : ((kind === 5) ? 400000000 : 200000000))) + (b[4] * b[5]));
      }
      else if ((kind === 2)) {
        let d = HBRules.WallDistance(t, o, x, y, s);
        if (((d <= ((t[(o + 8 | 0)] * 0.5) + Math.min(reach, 60))) && (z <= (t[(o + 7 | 0)] + 50 | 0)))) r = (300000000 + d);
      }
      else if (((((((kind === 4) && (y >= t[(o + 4 | 0)])) && (y <= t[(o + 6 | 0)])) && (z < 100)) && (x >= HBGeom.FloorEdge(t, o, 0, y))) && (x <= HBGeom.FloorEdge(t, o, 1, y)))) r = ((t[(o + 7 | 0)] === 1) ? 600000000 : 700000000);
      if ((r < 0)) continue;
      let i = ((n < list.length) ? n : (list.length - 1 | 0));
      if (((n >= list.length) && (rank[i] <= r))) continue;
      while (((i > 0) && (rank[(i - 1 | 0)] > r))) {
        rank[i] = rank[(i - 1 | 0)];
        list[i] = list[(i - 1 | 0)];
        i--;
      }
      rank[i] = r;
      list[i] = t[o];
      if ((n < list.length)) n++;
    }
    return n;
  },
};

export const HBProps = {
  OVAL: 2,
  SOFT: 3,
  BALL: 4,
  TAPER: 5,
  SHAPES: 6,
  P_WOOD: 19,
  P_WALNUT: 20,
  P_WHITE: 21,
  P_STEEL: 22,
  P_BLACK: 23,
  P_CHROME: 24,
  P_FABRIC: 25,
  P_CUSHION: 26,
  P_LINEN: 27,
  P_BLANKET: 28,
  P_CERAMIC: 29,
  P_WATER: 30,
  P_STONE: 31,
  P_CABINET: 32,
  P_SCREEN: 33,
  P_GLOW: 34,
  P_LEAF: 35,
  P_POT: 36,
  P_HOT: 37,
  P_COLD: 38,
  P_RUG: 39,
  P_RUG2: 40,
  P_BRASS: 41,
  P_TANK: 42,
  P_TRIM: 43,
  P_SHADOW: 44,
  P_SWING: 45,
  P_BOOK: 46,
  P_LEAF2: 47,
  P_PANEL: 48,
  MATERIALS: 49,
  S_KIND: 0,
  S_TYPE: 1,
  S_W: 2,
  S_D: 3,
  S_H: 4,
  S_EXTRA: 5,
  SHAPE: 6,
  MAX_PARTS: 160,
  Colour(mat) {
    switch (mat) {
      case 0:
        return 16052454;
      case 1:
        return 13226962;
      case 2:
        return 12884588;
      case 3:
        return 15723232;
      case 4:
        return 11131114;
      case 5:
        return 16250092;
      case 6:
        return 11680302;
      case 7:
        return 9085096;
      case 8:
        return 15905293;
      case 9:
        return 16777215;
      case 10:
        return 16773808;
      case 11:
        return 8226960;
      case 12:
        return 2849750;
      case 13:
        return 14041131;
      case 14:
        return 4610126;
      case 15:
        return 13223638;
      case 16:
        return 14926991;
      case 17:
        return 13603399;
      case 18:
        return 14069878;
      case 19:
        return 12159830;
      case 20:
        return 8016438;
      case 21:
        return 16185335;
      case 22:
        return 11844802;
      case 23:
        return 2369580;
      case 24:
        return 14476520;
      case 25:
        return 4161414;
      case 26:
        return 14721610;
      case 27:
        return 16513006;
      case 28:
        return 6127528;
      case 29:
        return 16777215;
      case 30:
        return 7324638;
      case 31:
        return 5988455;
      case 32:
        return 8364178;
      case 33:
        return 1780282;
      case 34:
        return 16770726;
      case 35:
        return 5151307;
      case 36:
        return 12871999;
      case 37:
        return 14693419;
      case 38:
        return 2849760;
      case 39:
        return 11028543;
      case 40:
        return 15325624;
      case 41:
        return 13673028;
      case 42:
        return 15000282;
      case 43:
        return 16777215;
      case 44:
        return 3949128;
      case 45:
        return 15976783;
      case 46:
        return 9321286;
      case 47:
        return 7190106;
      case 48:
        return 14538438;
      default:
        return 16711935;
    }
  },
  Glows(mat) {
    return ((((((((mat === 34) || (mat === 37)) || (mat === 38)) || (mat === 45)) || (mat === 10)) || (mat === 8)) || (mat === 12)) || (mat === 13));
  },
  HasServices(type) {
    return ((((((((((type === 2) || (type === 6)) || (type === 7)) || (type === 8)) || (type === 9)) || (type === 10)) || (type === 12)) || (type === 13)) || (type === 14)) || (type === 15));
  },
  Shape(t, o, s) {
    let kind = t[(o + 1 | 0)];
    s[0] = kind;
    s[1] = 0;
    s[5] = 0;
    if ((kind === 6)) {
      s[1] = t[(o + 6 | 0)];
      s[2] = t[(o + 7 | 0)];
      s[3] = t[(o + 8 | 0)];
      s[4] = t[(o + 9 | 0)];
      return true;
    }
    if ((kind === 3)) {
      let w = HBStore.Find(t, t[(o + 3 | 0)]);
      if ((w < 0)) return false;
      s[1] = t[(o + 8 | 0)];
      s[2] = t[(o + 5 | 0)];
      s[3] = t[(w + 8 | 0)];
      s[4] = t[(o + 6 | 0)];
      if ((s[1] < 3)) s[5] = HBProps.Swing(t, o, w);
      return true;
    }
    if ((kind === 5)) {
      s[2] = t[(o + 6 | 0)];
      s[3] = t[(o + 7 | 0)];
      s[4] = HBGeom.StairRise(t, o);
      s[5] = t[(o + 8 | 0)];
      return true;
    }
    if (((kind === 7) && (t[(o + 9 | 0)] !== 0))) {
      let type = t[(o + 9 | 0)];
      s[1] = type;
      s[2] = ((type === 4) ? 400 : ((type === 3) ? 380 : 90));
      s[3] = ((type === 4) ? 60 : ((type === 3) ? 380 : 20));
      s[4] = ((type === 4) ? 700 : ((type === 3) ? 110 : 130));
      return true;
    }
    return false;
  },
  Swing(t, o, w) {
    let e = (t[(o + 9 | 0)] & 3);
    if (((t[(w + 9 | 0)] !== 1) || (e > 1))) return e;
    return ((HBProps.Outside(t, w) < 0) ? (e + 2 | 0) : e);
  },
  Outside(t, w) {
    let len = HBStore.WallLength(t, w);
    if ((len < 1)) return 0;
    let ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
    let mx = (((t[(w + 3 | 0)] + t[(w + 5 | 0)] | 0)) * 0.5), my = (((t[(w + 4 | 0)] + t[(w + 6 | 0)] | 0)) * 0.5), off = ((t[(w + 8 | 0)] * 0.5) + 300);
    let right = HBProps.Indoors(t, t[(w + 2 | 0)], (mx + (uy * off)), (my - (ux * off))), left = HBProps.Indoors(t, t[(w + 2 | 0)], (mx - (uy * off)), (my + (ux * off)));
    if ((right === left)) return 0;
    return (right ? (-1) : 1);
  },
  Indoors(t, level, x, y) {
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if (((t[(o + 1 | 0)] !== 4) || (t[(o + 2 | 0)] !== level))) continue;
      if (((((y >= t[(o + 4 | 0)]) && (y <= t[(o + 6 | 0)])) && (x >= HBGeom.FloorEdge(t, o, 0, y))) && (x <= HBGeom.FloorEdge(t, o, 1, y)))) return true;
    }
    return false;
  },
  Pose(t, o, p) {
    let kind = t[(o + 1 | 0)], z = HBGeom.Elevation(t, t[(o + 2 | 0)]);
    p[0] = t[(o + 3 | 0)];
    p[1] = t[(o + 4 | 0)];
    p[2] = z;
    p[3] = 1;
    p[4] = 0;
    if ((kind === 6)) {
      p[3] = HBStore.Cos(t[(o + 5 | 0)]);
      p[4] = HBStore.Sin(t[(o + 5 | 0)]);
    }
    else if ((kind === 5)) {
      p[3] = HBStore.Cos(t[(o + 5 | 0)]);
      p[4] = HBStore.Sin(t[(o + 5 | 0)]);
      p[0] = (p[0] + ((p[3] * t[(o + 7 | 0)]) * 0.5));
      p[1] = (p[1] + ((p[4] * t[(o + 7 | 0)]) * 0.5));
    }
    else if ((kind === 3)) {
      let w = HBStore.Find(t, t[(o + 3 | 0)]);
      if ((w < 0)) return;
      let len = HBStore.WallLength(t, w), at = (t[(o + 4 | 0)] + (t[(o + 5 | 0)] * 0.5));
      let ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
      p[0] = (t[(w + 3 | 0)] + (ux * at));
      p[1] = (t[(w + 4 | 0)] + (uy * at));
      p[2] = (z + t[(o + 7 | 0)] | 0);
      p[3] = uy;
      p[4] = (-ux);
    }
    else if ((kind === 7)) {
      let type = t[(o + 9 | 0)];
      let half = ((type === 4) ? 30 : 10);
      p[2] = ((z + t[(o + 5 | 0)] | 0) - (((type === 4) ? 350 : ((type === 3) ? 80 : 65))) | 0);
      if ((type === 3)) return;
      let dx = (p[0] - t[(o + 6 | 0)]), dy = (p[1] - t[(o + 7 | 0)]), d = Math.sqrt(((dx * dx) + (dy * dy)));
      if ((d < 1)) {
        HBProps.OnWall(t, t[(o + 2 | 0)], p, half);
        return;
      }
      p[3] = (dx / d);
      p[4] = (dy / d);
      p[0] = (p[0] + (p[3] * half));
      p[1] = (p[1] + (p[4] * half));
    }
  },
  OnWall(t, level, p, half) {
    let end = HBStore.At(t[0]), best = (-1);
    let s = new Float64Array(1);
    let reach = 400, along = 0;
    for (let w = 8; (w < end); w = (w + 12 | 0)) {
      if (((t[(w + 1 | 0)] !== 2) || (t[(w + 2 | 0)] !== level))) continue;
      let d = HBRules.WallDistance(t, w, p[0], p[1], s);
      if ((d < reach)) {
        reach = d;
        best = w;
        along = s[0];
      }
    }
    if ((best < 0)) return;
    let len = HBStore.WallLength(t, best);
    let ux = (((t[(best + 5 | 0)] - t[(best + 3 | 0)] | 0)) / len), uy = (((t[(best + 6 | 0)] - t[(best + 4 | 0)] | 0)) / len);
    let side = ((((p[0] - t[(best + 3 | 0)])) * uy) - (((p[1] - t[(best + 4 | 0)])) * ux));
    let right = ((side > 0.5) || (((side > (-0.5)) && (HBProps.Outside(t, best) <= 0))));
    let k = (right ? 1 : (-1)), off = ((t[(best + 8 | 0)] * 0.5) + half);
    p[3] = (uy * k);
    p[4] = ((-ux) * k);
    p[0] = ((t[(best + 3 | 0)] + (ux * along)) + (p[3] * off));
    p[1] = ((t[(best + 4 | 0)] + (uy * along)) + (p[4] * off));
  },
  RecordParts(t, o, b, n) {
    let s = new Int32Array(6);
    if (!HBProps.Shape(t, o, s)) return HBProps.WithoutOpenings(b, n, HBGeom.RecordBoxes(t, o, b, n));
    let p = new Float64Array(5);
    HBProps.Pose(t, o, p);
    let q = new Int32Array(1760);
    let count = HBProps.Parts(s, q), z = HBGrid.Round(p[2]);
    for (let i = 0; (i < count); i++) {
      let a = Math.imul(i, 11), d = Math.imul(n, 11);
      if (((d + 11 | 0) > b.length)) return n;
      b[(d + 0 | 0)] = q[(a + 0 | 0)];
      b[(d + 1 | 0)] = s[0];
      b[(d + 2 | 0)] = t[o];
      b[(d + 3 | 0)] = HBGrid.Round(((p[0] + (q[(a + 3 | 0)] * p[3])) - (q[(a + 4 | 0)] * p[4])));
      b[(d + 4 | 0)] = HBGrid.Round(((p[1] + (q[(a + 3 | 0)] * p[4])) + (q[(a + 4 | 0)] * p[3])));
      b[(d + 5 | 0)] = (z + q[(a + 5 | 0)] | 0);
      b[(d + 6 | 0)] = HBGrid.Round(((p[0] + (q[(a + 6 | 0)] * p[3])) - (q[(a + 7 | 0)] * p[4])));
      b[(d + 7 | 0)] = HBGrid.Round(((p[1] + (q[(a + 6 | 0)] * p[4])) + (q[(a + 7 | 0)] * p[3])));
      b[(d + 8 | 0)] = (z + q[(a + 8 | 0)] | 0);
      b[(d + 9 | 0)] = q[(a + 9 | 0)];
      b[(d + 10 | 0)] = q[(a + 10 | 0)];
      n++;
    }
    return n;
  },
  WithoutOpenings(b, from, n) {
    let m = from;
    for (let i = from; (i < n); i++) {
      if ((b[(Math.imul(i, 11) + 1 | 0)] === 3)) continue;
      if ((i !== m)) copy(b, Math.imul(i, 11), b, Math.imul(m, 11), 11);
      m++;
    }
    return m;
  },
  Envelope(t, o, b, n) {
    let kind = t[(o + 1 | 0)], p = Math.imul(n, 11), z = HBGeom.Elevation(t, t[(o + 2 | 0)]);
    if (((kind === 1) || ((p + 11 | 0) > b.length))) return n;
    let s = new Int32Array(6);
    if (HBProps.Shape(t, o, s)) {
      let q = new Float64Array(5);
      HBProps.Pose(t, o, q);
      let half = (s[3] * 0.5);
      n = HBProps.Slab(b, n, 0, (q[0] - (q[3] * half)), (q[1] - (q[4] * half)), HBGrid.Round(q[2]), (q[0] + (q[3] * half)), (q[1] + (q[4] * half)), (HBGrid.Round(q[2]) + s[4] | 0), s[2]);
    }
    else if ((kind === 2)) n = HBProps.Slab(b, n, 0, t[(o + 3 | 0)], t[(o + 4 | 0)], z, t[(o + 5 | 0)], t[(o + 6 | 0)], (z + t[(o + 7 | 0)] | 0), t[(o + 8 | 0)]);
    else if ((kind === 4)) n = HBProps.Box(b, n, 0, 0, t[(o + 3 | 0)], t[(o + 4 | 0)], (z - 20 | 0), t[(o + 5 | 0)], t[(o + 6 | 0)], (z + 10 | 0));
    else n = HBGeom.RecordBoxes(t, o, b, n);
    if ((Math.imul(n, 11) > p)) {
      b[(p + 1 | 0)] = kind;
      b[(p + 2 | 0)] = t[o];
    }
    return n;
  },
  Parts(s, b) {
    let kind = s[0];
    if ((kind === 3)) return ((s[1] === 3) ? HBProps.Window(s, b) : HBProps.Door(s, b));
    if ((kind === 5)) return HBProps.Stair(s, b);
    if ((kind === 7)) return HBProps.Device(s, b);
    return HBFurniture.Parts(s[1], s[2], s[3], s[4], b);
  },
  Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1) {
    let p = Math.imul(n, 11);
    if ((((((p + 11 | 0) > b.length) || (x1 <= x0)) || (y1 <= y0)) || (z1 <= z0))) return n;
    b[p] = shape;
    b[(p + 1 | 0)] = 0;
    b[(p + 2 | 0)] = 0;
    b[(p + 3 | 0)] = x0;
    b[(p + 4 | 0)] = HBGrid.Round((((y0 + y1 | 0)) * 0.5));
    b[(p + 5 | 0)] = z0;
    b[(p + 6 | 0)] = x1;
    b[(p + 7 | 0)] = b[(p + 4 | 0)];
    b[(p + 8 | 0)] = z1;
    b[(p + 9 | 0)] = (y1 - y0 | 0);
    b[(p + 10 | 0)] = mat;
    return (n + 1 | 0);
  },
  Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick) {
    let p = Math.imul(n, 11);
    if (((p + 11 | 0) > b.length)) return n;
    b[p] = 1;
    b[(p + 1 | 0)] = 0;
    b[(p + 2 | 0)] = 0;
    b[(p + 3 | 0)] = x0;
    b[(p + 4 | 0)] = y0;
    b[(p + 5 | 0)] = z0;
    b[(p + 6 | 0)] = x1;
    b[(p + 7 | 0)] = y1;
    b[(p + 8 | 0)] = z1;
    b[(p + 9 | 0)] = thick;
    b[(p + 10 | 0)] = mat;
    return (n + 1 | 0);
  },
  Slab(b, n, mat, x0, y0, z0, x1, y1, z1, width) {
    let p = Math.imul(n, 11);
    if (((p + 11 | 0) > b.length)) return n;
    b[p] = 0;
    b[(p + 1 | 0)] = 0;
    b[(p + 2 | 0)] = 0;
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
  Device(s, b) {
    let W = (s[2] / 2 | 0), D = (s[3] / 2 | 0), h = s[4], type = s[1], n = 0;
    if ((type === 1)) {
      n = HBProps.Box(b, n, 0, 21, (-D | 0), (-W | 0), 0, (D - 6 | 0), W, h);
      for (let i = 0; (i < 2); i++) {
        let z = (Math.imul(h, (((i === 0) ? 27 : 73))) / 100 | 0);
        n = HBProps.Box(b, n, 0, 48, (D - 10 | 0), (-28), (z - 25 | 0), (D - 2 | 0), 28, (z + 25 | 0));
        n = HBProps.Box(b, n, 0, 23, (D - 8 | 0), (-17), (z - 6 | 0), D, (-8), (z + 17 | 0));
        n = HBProps.Box(b, n, 0, 23, (D - 8 | 0), 8, (z - 6 | 0), D, 17, (z + 17 | 0));
        n = HBProps.Box(b, n, 0, 23, (D - 8 | 0), (-6), (z - 19 | 0), D, 6, (z - 9 | 0));
      }
      return n;
    }
    if ((type === 2)) {
      n = HBProps.Box(b, n, 0, 21, (-D | 0), (-W | 0), 0, (D - 6 | 0), W, h);
      n = HBProps.Box(b, n, 0, 44, (D - 10 | 0), (-23), (Math.imul(h, 24) / 100 | 0), (D - 4 | 0), 23, (Math.imul(h, 76) / 100 | 0));
      n = HBProps.Box(b, n, 0, 21, (D - 10 | 0), (-18), (Math.imul(h, 27) / 100 | 0), (D + 2 | 0), 18, (Math.imul(h, 50) / 100 | 0));
      return HBProps.Box(b, n, 0, 48, (D - 10 | 0), (-18), (Math.imul(h, 50) / 100 | 0), (D + 10 | 0), 18, (Math.imul(h, 73) / 100 | 0));
    }
    if ((type === 3)) {
      n = HBProps.Box(b, n, 2, 41, (-D | 0), (-W | 0), (h - 40 | 0), D, W, (h - 10 | 0));
      n = HBProps.Box(b, n, 2, 21, (-60), (-60), (h - 15 | 0), 60, 60, (h + 40 | 0));
      return HBProps.Box(b, n, 4, 34, ((-D | 0) + 25 | 0), ((-W | 0) + 25 | 0), 0, (D - 25 | 0), (W - 25 | 0), (Math.imul(h, 130) / 100 | 0));
    }
    n = HBProps.Box(b, n, 0, 11, (-D | 0), (-W | 0), 0, (D - 12 | 0), W, h);
    n = HBProps.Box(b, n, 0, 22, (D - 14 | 0), ((-W | 0) + 25 | 0), 25, D, (W - 25 | 0), (h - 25 | 0));
    n = HBProps.Box(b, n, 0, 44, (D - 4 | 0), ((-W | 0) + 95 | 0), (Math.imul(h, 26) / 100 | 0), (D + 4 | 0), (W - 95 | 0), (Math.imul(h, 78) / 100 | 0));
    for (let i = 0; (i < 6); i++) {
      let z = ((Math.imul(h, 29) / 100 | 0) + (Math.imul(((Math.imul(h, 47) / 100 | 0)), i) / 6 | 0) | 0);
      n = HBProps.Box(b, n, 0, ((i === 5) ? 37 : 21), D, (-78), z, (D + 12 | 0), (-8), (z + (Math.imul(h, 5) / 100 | 0) | 0));
      n = HBProps.Box(b, n, 0, 21, D, 8, z, (D + 12 | 0), 78, (z + (Math.imul(h, 5) / 100 | 0) | 0));
    }
    n = HBProps.Box(b, n, 0, 45, (D - 4 | 0), ((-W | 0) + 95 | 0), (Math.imul(h, 83) / 100 | 0), (D + 4 | 0), (W - 95 | 0), (Math.imul(h, 91) / 100 | 0));
    n = HBProps.Box(b, n, 0, 23, (D - 4 | 0), (-12), (Math.imul(h, 84) / 100 | 0), (D + 6 | 0), 12, (Math.imul(h, 90) / 100 | 0));
    return HBProps.Rod(b, n, 23, (D + 10 | 0), (W - 55 | 0), (Math.imul(h, 44) / 100 | 0), (D + 10 | 0), (W - 55 | 0), (Math.imul(h, 56) / 100 | 0), 22);
  },
  Door(s, b) {
    let CASE = 60, LAP = 14, LEAF = 42;
    let type = s[1], W = (s[2] / 2 | 0), T = (s[3] / 2 | 0), h = s[4], n = 0;
    n = HBProps.Box(b, n, 0, 43, ((-T | 0) - 14 | 0), ((-W | 0) - 60 | 0), 0, (T + 14 | 0), ((-W | 0) + 22 | 0), (h + 60 | 0));
    n = HBProps.Box(b, n, 0, 43, ((-T | 0) - 14 | 0), (W - 22 | 0), 0, (T + 14 | 0), (W + 60 | 0), (h + 60 | 0));
    n = HBProps.Box(b, n, 0, 43, (((-T | 0) - 14 | 0) + 1 | 0), (-W | 0), (h - 22 | 0), ((T + 14 | 0) - 1 | 0), W, (h + 60 | 0));
    if ((type === 4)) return n;
    if ((type !== 0)) n = HBProps.Box(b, n, 0, 44, ((-T | 0) - 14 | 0), ((-W | 0) + 22 | 0), 0, (T + 14 | 0), (W - 22 | 0), 12);
    let along = ((((s[5] & 1)) === 0) ? 1 : (-1)), side = ((((s[5] & 2)) === 0) ? (-1) : 1);
    let hx = Math.imul(side, (((T + 14 | 0) - 20 | 0))), hy = Math.imul((-along | 0), ((W - 28 | 0))), len = (s[2] - 60 | 0);
    let dx = (side * 0.984807753012208), dy = (along * 0.17364817766693);
    let mat = ((type === 0) ? 5 : 6), relief = ((type === 0) ? 48 : 46), top = (h - 28 | 0);
    if ((type === 2)) {
      n = HBProps.Slab(b, n, mat, hx, hy, 14, (hx + (dx * len)), (hy + (dy * len)), (Math.imul(h, 42) / 100 | 0), 42);
      n = HBProps.Slab(b, n, mat, hx, hy, (top - 120 | 0), (hx + (dx * len)), (hy + (dy * len)), top, 42);
      n = HBProps.Slab(b, n, mat, hx, hy, (Math.imul(h, 42) / 100 | 0), (hx + (dx * 110)), (hy + (dy * 110)), (top - 120 | 0), 42);
      n = HBProps.Slab(b, n, mat, (hx + (dx * ((len - 110)))), (hy + (dy * ((len - 110)))), (Math.imul(h, 42) / 100 | 0), (hx + (dx * len)), (hy + (dy * len)), (top - 120 | 0), 42);
      n = HBProps.Slab(b, n, 4, (hx + (dx * 105)), (hy + (dy * 105)), (Math.imul(h, 41) / 100 | 0), (hx + (dx * ((len - 105)))), (hy + (dy * ((len - 105)))), (top - 115 | 0), 12);
      n = HBProps.Slab(b, n, relief, (hx + (dx * 120)), (hy + (dy * 120)), 150, (hx + (dx * ((len - 120)))), (hy + (dy * ((len - 120)))), (Math.imul(h, 36) / 100 | 0), 56);
    }
    else {
      n = HBProps.Slab(b, n, mat, hx, hy, 14, (hx + (dx * len)), (hy + (dy * len)), top, 42);
      n = HBProps.Slab(b, n, relief, (hx + (dx * 120)), (hy + (dy * 120)), 150, (hx + (dx * ((len - 120)))), (hy + (dy * ((len - 120)))), (Math.imul(h, 41) / 100 | 0), 56);
      n = HBProps.Slab(b, n, relief, (hx + (dx * 120)), (hy + (dy * 120)), (Math.imul(h, 54) / 100 | 0), (hx + (dx * ((len - 120)))), (hy + (dy * ((len - 120)))), ((type === 1) ? (Math.imul(h, 72) / 100 | 0) : (top - 150 | 0)), 56);
      if ((type === 1)) n = HBProps.Slab(b, n, 30, (hx + (dx * 120)), (hy + (dy * 120)), (Math.imul(h, 76) / 100 | 0), (hx + (dx * ((len - 120)))), (hy + (dy * ((len - 120)))), (top - 130 | 0), 52);
    }
    let kx = (hx + (dx * ((len - 60)))), ky = (hy + (dy * ((len - 60)))), qx = ((-dy) * 60), qy = (dx * 60);
    let hz = ((1000 < (h - 200 | 0)) ? 1000 : (h / 2 | 0));
    n = HBProps.Rod(b, n, 41, HBGrid.Round((kx - qx)), HBGrid.Round((ky - qy)), hz, HBGrid.Round((kx + qx)), HBGrid.Round((ky + qy)), hz, 34);
    n = HBProps.Rod(b, n, 41, HBGrid.Round((kx - qx)), HBGrid.Round((ky - qy)), hz, HBGrid.Round(((kx - qx) - (dx * 120))), HBGrid.Round(((ky - qy) - (dy * 120))), hz, 26);
    n = HBProps.Rod(b, n, 41, HBGrid.Round((kx + qx)), HBGrid.Round((ky + qy)), hz, HBGrid.Round(((kx + qx) - (dx * 120))), HBGrid.Round(((ky + qy) - (dy * 120))), hz, 26);
    let ax = hx, ay = (hy + (along * len));
    for (let i = 1; (i <= 5); i++) {
      let ex = (hx + ((side * HBStore.Sin(Math.imul(i, 15))) * len)), ey = (hy + ((along * HBStore.Cos(Math.imul(i, 15))) * len));
      n = HBProps.Slab(b, n, 45, ax, ay, 0, ex, ey, 6, 22);
      ax = ex;
      ay = ey;
    }
    return n;
  },
  Window(s, b) {
    let CASE = 60, LAP = 14, SASH = 50;
    let W = (s[2] / 2 | 0), T = (s[3] / 2 | 0), h = s[4], n = 0;
    n = HBProps.Box(b, n, 0, 43, ((-T | 0) - 14 | 0), ((-W | 0) - 60 | 0), 0, (T + 14 | 0), ((-W | 0) + 18 | 0), (h + 60 | 0));
    n = HBProps.Box(b, n, 0, 43, ((-T | 0) - 14 | 0), (W - 18 | 0), 0, (T + 14 | 0), (W + 60 | 0), (h + 60 | 0));
    n = HBProps.Box(b, n, 0, 43, (((-T | 0) - 14 | 0) + 1 | 0), (-W | 0), (h - 18 | 0), ((T + 14 | 0) - 1 | 0), W, (h + 60 | 0));
    n = HBProps.Box(b, n, 0, 43, (((-T | 0) - 14 | 0) - 45 | 0), (((-W | 0) - 60 | 0) - 30 | 0), (-40), ((T + 14 | 0) + 45 | 0), ((W + 60 | 0) + 30 | 0), 12);
    n = HBProps.Box(b, n, 0, 48, (-28), ((-W | 0) + 18 | 0), 10, 28, (((-W | 0) + 18 | 0) + 50 | 0), (h - 18 | 0));
    n = HBProps.Box(b, n, 0, 48, (-28), ((W - 18 | 0) - 50 | 0), 10, 28, (W - 18 | 0), (h - 18 | 0));
    n = HBProps.Box(b, n, 0, 48, (-27), ((-W | 0) + 18 | 0), 10, 27, (W - 18 | 0), 60);
    n = HBProps.Box(b, n, 0, 48, (-27), ((-W | 0) + 18 | 0), ((h - 18 | 0) - 50 | 0), 27, (W - 18 | 0), (h - 18 | 0));
    let across = HBGrid.Round((s[2] / 600));
    for (let i = 1; (i < across); i++) {
      let y = ((-W | 0) + (Math.imul(s[2], i) / across | 0) | 0);
      n = HBProps.Box(b, n, 0, 48, (-25), (y - 18 | 0), 15, 25, (y + 18 | 0), (h - 25 | 0));
    }
    if ((h > 850)) n = HBProps.Box(b, n, 0, 48, (-24), ((-W | 0) + 20 | 0), ((h / 2 | 0) - 16 | 0), 24, (W - 20 | 0), ((h / 2 | 0) + 16 | 0));
    return HBProps.Box(b, n, 0, 4, (-8), ((-W | 0) + 20 | 0), 15, 8, (W - 20 | 0), (h - 20 | 0));
  },
  Stair(s, b) {
    let W = (s[2] / 2 | 0), run = s[3], rise = s[4], steps = s[5], n = 0;
    let treads = (steps - 1 | 0);
    if ((treads < 1)) return 0;
    for (let i = 0; (i < treads); i++) {
      let x0 = (((-run | 0) / 2 | 0) + (Math.imul(run, i) / treads | 0) | 0), x1 = (((-run | 0) / 2 | 0) + (Math.imul(run, ((i + 1 | 0))) / treads | 0) | 0), top = (Math.imul(rise, ((i + 1 | 0))) / steps | 0), mid = (((x0 + x1 | 0)) / 2 | 0);
      n = HBProps.Box(b, n, 0, 3, x0, ((-W | 0) + 12 | 0), (((top - 240 | 0) < 0) ? 0 : (top - 240 | 0)), x1, (W - 12 | 0), (top - 32 | 0));
      n = HBProps.Box(b, n, 0, 20, (x0 - 28 | 0), (-W | 0), (top - 34 | 0), x1, W, top);
      n = HBProps.Rod(b, n, 43, mid, ((-W | 0) + 45 | 0), (top - 5 | 0), mid, ((-W | 0) + 45 | 0), (top + 860 | 0), 28);
      n = HBProps.Rod(b, n, 43, mid, (W - 45 | 0), (top - 5 | 0), mid, (W - 45 | 0), (top + 860 | 0), 28);
    }
    let first = (rise / steps | 0), last = (Math.imul(rise, treads) / steps | 0), a = (((-run | 0) / 2 | 0) + ((run / treads | 0) / 2 | 0) | 0), e = ((run / 2 | 0) - ((run / treads | 0) / 2 | 0) | 0);
    for (let k = (-1); (k <= 1); k = (k + 2 | 0)) {
      let y = Math.imul(k, ((W - 45 | 0)));
      n = HBProps.Rod(b, n, 20, (a - 40 | 0), y, (first + 845 | 0), (e + 40 | 0), y, (last + 885 | 0), 58);
      n = HBProps.Box(b, n, 0, 20, (a - 45 | 0), (y - 42 | 0), 0, (a + 40 | 0), (y + 42 | 0), (first + 960 | 0));
      n = HBProps.Box(b, n, 4, 20, (a - 55 | 0), (y - 52 | 0), (first + 940 | 0), (a + 50 | 0), (y + 52 | 0), (first + 1050 | 0));
      n = HBProps.Box(b, n, 0, 20, (e - 40 | 0), (y - 42 | 0), (last - 100 | 0), (e + 45 | 0), (y + 42 | 0), (last + 1000 | 0));
    }
    return n;
  },
};

export const HBRoom = {
  INNER: 115,
  OUTER: 170,
  ALONG: 40,
  SHORT: 100,
  LEAST_ROOM: 600,
  PULL: 150,
  Copy(t) {
    let w = new Int32Array(t.length);
    copy(t, 0, w, 0, t.length);
    return w;
  },
  NewLog() {
    return new Int32Array(402);
  },
  Mark(log, id) {
    let n = log[0];
    for (let i = n; (i > 0); i--) if ((log[i] === id)) return;
    if (((n > 400) || (n < 0))) return;
    log[0] = (n + 1 | 0);
    log[(n + 1 | 0)] = id;
  },
  New(w, log, kind, level) {
    let n = w[0];
    if ((n >= HBStore.Capacity(w))) log[0] = (-1);
    if ((log[0] < 0)) return (-1);
    let o = HBStore.At(n), id = w[1];
    w[0] = (n + 1 | 0);
    w[1] = (id + 1 | 0);
    for (let i = 0; (i < 12); i++) w[(o + i | 0)] = 0;
    w[o] = id;
    w[(o + 1 | 0)] = kind;
    w[(o + 2 | 0)] = level;
    if ((log[0] <= 400)) {
      log[0] = (log[0] + 1 | 0);
      log[log[0]] = id;
    }
    return o;
  },
  Remove(w, log, id) {
    HBRoom.Mark(log, id);
    HBStore.Delete(w, id);
  },
  Finish(t, w, log, ops) {
    ops[0] = 0;
    if ((log[0] < 0)) return 12;
    if ((log[0] > 400)) return 24;
    let next = t[1], n = log[0], code = 0;
    for (let i = 1; (i <= n); i++) {
      let id = log[i];
      if (((id >= next) || (HBStore.Find(w, id) >= 0))) continue;
      if ((HBEdit.Add(ops, 2, id, 0, 0) < 0)) {
        ops[0] = 0;
        return 24;
      }
    }
    for (let i = 1; ((i <= n) && (code === 0)); i++) {
      let id = log[i], o = HBStore.Find(w, id);
      if ((o < 0)) continue;
      if ((id < next)) {
        let was = HBStore.Find(t, id);
        if (((was >= 0) && HBStore.Same(t, was, w, o))) continue;
      }
      let r = HBEdit.Add(ops, 1, 0, 0, 0);
      if ((r < 0)) {
        ops[0] = 0;
        return 24;
      }
      copy(w, o, ops, r, 12);
      if ((id >= next)) ops[r] = (-id | 0);
      if ((ops[(r + 2 | 0)] >= next)) ops[(r + 2 | 0)] = (-ops[(r + 2 | 0)] | 0);
      if (((ops[(r + 1 | 0)] === 3) && (ops[(r + 3 | 0)] >= next))) ops[(r + 3 | 0)] = (-ops[(r + 3 | 0)] | 0);
      code = HBRules.CheckRecord(w, o);
    }
    if (((code === 0) && (ops[0] === 0))) return 19;
    for (let i = 1; ((i <= n) && (code === 0)); i++) code = HBRoom.OverHole(t, w, log[i]);
    if (((code === 0) && HBEdit.TooBig(t, ops))) code = 24;
    if ((code !== 0)) ops[0] = 0;
    return code;
  },
  OverHole(t, w, id) {
    let o = HBStore.Find(w, id);
    if ((o < 0)) return 0;
    let kind = w[(o + 1 | 0)], end = HBStore.At(w[0]);
    let hole = ((kind === 4) && (w[(o + 7 | 0)] === 1));
    if (((!hole && (kind !== 2)) && (kind !== 6))) return 0;
    for (let p = 8; (p < end); p = (p + 12 | 0)) {
      if ((w[(p + 2 | 0)] !== w[(o + 2 | 0)])) continue;
      let other = w[(p + 1 | 0)];
      if ((hole ? ((other !== 2) && (other !== 6)) : ((other !== 4) || (w[(p + 7 | 0)] !== 1)))) continue;
      let h = (hole ? o : p), thing = (hole ? p : o);
      if (!HBRoom.StandsOver(w, thing, h)) continue;
      let h0 = HBStore.Find(t, w[h]), thing0 = HBStore.Find(t, w[thing]);
      if ((((h0 >= 0) && (thing0 >= 0)) && HBRoom.StandsOver(t, thing0, h0))) continue;
      return (hole ? 33 : 32);
    }
    return 0;
  },
  StandsOver(t, o, h) {
    let x0 = (t[(h + 3 | 0)] + 20 | 0), y0 = (t[(h + 4 | 0)] + 20 | 0), x1 = (t[(h + 5 | 0)] - 20 | 0), y1 = (t[(h + 6 | 0)] - 20 | 0);
    if ((t[(o + 1 | 0)] === 2)) return HBRoom.Clip(t, o, x0, y0, x1, y1, new Float64Array(4));
    let c = Math.abs(HBStore.Cos(t[(o + 5 | 0)])), s = Math.abs(HBStore.Sin(t[(o + 5 | 0)]));
    let hx = ((((c * t[(o + 8 | 0)]) + (s * t[(o + 7 | 0)]))) * 0.5), hy = ((((s * t[(o + 8 | 0)]) + (c * t[(o + 7 | 0)]))) * 0.5);
    return (((((t[(o + 3 | 0)] + hx) > x0) && ((t[(o + 3 | 0)] - hx) < x1)) && ((t[(o + 4 | 0)] + hy) > y0)) && ((t[(o + 4 | 0)] - hy) < y1));
  },
  FloorAt(t, level, x, y) {
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if ((((t[(o + 1 | 0)] !== 4) || (t[(o + 2 | 0)] !== level)) || (t[(o + 7 | 0)] !== 0))) continue;
      if (((y < t[(o + 4 | 0)]) || (y > t[(o + 6 | 0)]))) continue;
      if (((x >= HBGeom.FloorEdge(t, o, 0, y)) && (x <= HBGeom.FloorEdge(t, o, 1, y)))) return true;
    }
    return false;
  },
  Sides(t, o, s) {
    let len = HBStore.WallLength(t, o);
    let ux = (((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0)) / len), uy = (((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0)) / len);
    let x = (t[(o + 3 | 0)] + (ux * s)), y = (t[(o + 4 | 0)] + (uy * s));
    let level = t[(o + 2 | 0)], end = HBStore.At(t[0]), n = 0;
    for (let side = (-1); (side < 2); side = (side + 2 | 0)) {
      if (!HBRoom.FloorAt(t, level, (x - ((uy * 200) * side)), (y + ((ux * 200) * side)))) continue;
      let wall = false;
      for (let q = 8; ((q < end) && !wall); q = (q + 12 | 0)) if ((((q !== o) && (t[(q + 1 | 0)] === 2)) && (t[(q + 2 | 0)] === level))) wall = (HBRoom.CrossAt(t, q, x, y, ((-uy) * side), (ux * side), 0) > 150);
      if (wall) n++;
    }
    return n;
  },
  SetRole(w, log, o, role) {
    let was = w[(o + 9 | 0)];
    if ((was === role)) return;
    HBRoom.Mark(log, w[o]);
    w[(o + 9 | 0)] = role;
    if ((w[(o + 8 | 0)] === (((was === 0) ? 115 : 170)))) w[(o + 8 | 0)] = ((role === 0) ? 115 : 170);
    if ((role !== 0)) return;
    let id = w[o], end = HBStore.At(w[0]);
    for (let p = 8; (p < end); p = (p + 12 | 0)) if ((((w[(p + 1 | 0)] === 3) && (w[(p + 3 | 0)] === id)) && (((w[(p + 8 | 0)] === 1) || (w[(p + 8 | 0)] === 2))))) {
      HBRoom.Mark(log, w[p]);
      w[(p + 8 | 0)] = 0;
    }
  },
  RoleOf(w, o) {
    return ((HBRoom.Sides(w, o, (HBStore.WallLength(w, o) * 0.5)) === 2) ? 0 : 1);
  },
  Split(w, log, id, s) {
    let o = HBStore.Find(w, id);
    let len = HBStore.WallLength(w, o);
    if (((s < 100) || ((len - s) < 100))) return 0;
    let list = new Int32Array(32);
    let n = HBGeom.WallOpenings(w, id, list), at = HBGrid.Round(s);
    for (let i = 0; (i < n); i++) if (((w[(list[i] + 4 | 0)] < at) && ((w[(list[i] + 4 | 0)] + w[(list[i] + 5 | 0)] | 0) > at))) return 0;
    let x = HBGrid.Round((w[(o + 3 | 0)] + ((((w[(o + 5 | 0)] - w[(o + 3 | 0)] | 0)) * s) / len)));
    let y = HBGrid.Round((w[(o + 4 | 0)] + ((((w[(o + 6 | 0)] - w[(o + 4 | 0)] | 0)) * s) / len)));
    HBRoom.Mark(log, id);
    let q = HBRoom.New(w, log, 2, w[(o + 2 | 0)]);
    if ((q < 0)) return 0;
    copy(w, (o + 3 | 0), w, (q + 3 | 0), 9);
    w[(q + 3 | 0)] = x;
    w[(q + 4 | 0)] = y;
    w[(o + 5 | 0)] = x;
    w[(o + 6 | 0)] = y;
    for (let i = 0; (i < n); i++) {
      let p = list[i];
      if ((w[(p + 4 | 0)] < at)) continue;
      HBRoom.Mark(log, w[p]);
      w[(p + 3 | 0)] = w[q];
      w[(p + 4 | 0)] = (w[(p + 4 | 0)] - at | 0);
    }
    return w[q];
  },
  CrossAt(w, q, x0, y0, ux, uy, margin) {
    let ax = (w[(q + 3 | 0)] - x0), ay = (w[(q + 4 | 0)] - y0), bx = (w[(q + 5 | 0)] - x0), by = (w[(q + 6 | 0)] - y0);
    let a = ((ux * ay) - (uy * ax)), b = ((ux * by) - (uy * bx));
    if ((((a > 0)) === ((b > 0)))) return (-1);
    let k = (a / ((a - b)));
    if ((margin > 0)) {
      let len = HBStore.WallLength(w, q);
      if ((((k * len) < margin) || ((((1 - k)) * len) < margin))) return (-1);
    }
    return ((((ax + (((bx - ax)) * k))) * ux) + (((ay + (((by - ay)) * k))) * uy));
  },
  AddSegment(w, log, level, x0, y0, x1, y1, height, thick, role) {
    let dx = (x1 - x0 | 0), dy = (y1 - y0 | 0), len = Math.sqrt(((dx * dx) + (dy * dy)));
    if ((len < 100)) return;
    let ux = (dx / len), uy = (dy / len);
    let from = new Float64Array(64), to = new Float64Array(64), cut = new Float64Array(64);
    let who = new Int32Array(64);
    let n = 0, cuts = 0, end = HBStore.At(w[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((w[(q + 1 | 0)] !== 2) || (w[(q + 2 | 0)] !== level))) continue;
      let ax = (w[(q + 3 | 0)] - x0 | 0), ay = (w[(q + 4 | 0)] - y0 | 0), bx = (w[(q + 5 | 0)] - x0 | 0), by = (w[(q + 6 | 0)] - y0 | 0);
      let offA = ((ux * ay) - (uy * ax)), offB = ((ux * by) - (uy * bx));
      if (((((offA > 40) && (offB > 40))) || (((offA < (-40)) && (offB < (-40)))))) continue;
      if (((((offA <= 40) && (offA >= (-40))) && (offB <= 40)) && (offB >= (-40)))) {
        let a = ((ax * ux) + (ay * uy)), b = ((bx * ux) + (by * uy));
        if ((a > b)) {
          let k = a;
          a = b;
          b = k;
        }
        if ((((b < (-5)) || (a > (len + 5))) || (n >= 64))) continue;
        let i = n;
        while (((i > 0) && (from[(i - 1 | 0)] > a))) {
          from[i] = from[(i - 1 | 0)];
          to[i] = to[(i - 1 | 0)];
          who[i] = who[(i - 1 | 0)];
          i--;
        }
        from[i] = a;
        to[i] = b;
        who[i] = q;
        n++;
        continue;
      }
      let s = HBRoom.CrossAt(w, q, x0, y0, ux, uy, 95);
      if ((((s < 100) || (s > (len - 100))) || (cuts >= 64))) continue;
      let c = cuts;
      while (((c > 0) && (cut[(c - 1 | 0)] > s))) {
        cut[c] = cut[(c - 1 | 0)];
        c--;
      }
      cut[c] = s;
      cuts++;
    }
    let at = 0;
    for (let i = 0; (i <= n); i++) {
      let stop = ((i < n) ? from[i] : len);
      if ((stop > len)) stop = len;
      if ((((stop - at) > 2) && ((stop - at) < 100))) {
        if ((i < n)) HBRoom.Stretch(w, log, who[i], (x0 + (ux * stop)), (y0 + (uy * stop)), (x0 + (ux * at)), (y0 + (uy * at)));
        else if ((n > 0)) HBRoom.Stretch(w, log, who[(n - 1 | 0)], (x0 + (ux * at)), (y0 + (uy * at)), (x0 + (ux * stop)), (y0 + (uy * stop)));
      }
      else if (((stop - at) >= 100)) {
        let a = at;
        for (let c = 0; (c <= cuts); c++) {
          let b = ((c < cuts) ? cut[c] : stop);
          if ((((b - a) < 100) || (((c < cuts) && ((stop - b) < 100))))) continue;
          let o = HBRoom.New(w, log, 2, level);
          if ((o < 0)) return;
          w[(o + 3 | 0)] = HBGrid.Round((x0 + (ux * a)));
          w[(o + 4 | 0)] = HBGrid.Round((y0 + (uy * a)));
          w[(o + 5 | 0)] = HBGrid.Round((x0 + (ux * b)));
          w[(o + 6 | 0)] = HBGrid.Round((y0 + (uy * b)));
          w[(o + 7 | 0)] = height;
          w[(o + 8 | 0)] = thick;
          w[(o + 9 | 0)] = role;
          a = b;
        }
      }
      if (((i < n) && (to[i] > at))) at = to[i];
    }
  },
  Stretch(w, log, q, ax, ay, bx, by) {
    let d0 = (Math.abs((w[(q + 3 | 0)] - ax)) + Math.abs((w[(q + 4 | 0)] - ay))), d1 = (Math.abs((w[(q + 5 | 0)] - ax)) + Math.abs((w[(q + 6 | 0)] - ay)));
    let e = ((d0 < d1) ? 3 : 5), id = w[q];
    let was = HBStore.WallLength(w, q);
    HBRoom.Mark(log, id);
    w[(q + e | 0)] = HBGrid.Round(((w[(q + e | 0)] + bx) - ax));
    w[((q + e | 0) + 1 | 0)] = HBGrid.Round(((w[((q + e | 0) + 1 | 0)] + by) - ay));
    if ((e === 5)) return;
    let grown = HBGrid.Round((HBStore.WallLength(w, q) - was)), end = HBStore.At(w[0]);
    for (let p = 8; (p < end); p = (p + 12 | 0)) if (((w[(p + 1 | 0)] === 3) && (w[(p + 3 | 0)] === id))) {
      HBRoom.Mark(log, w[p]);
      w[(p + 4 | 0)] = (w[(p + 4 | 0)] + grown | 0);
    }
  },
  RolesOfNew(w, log, first) {
    let n = log[0];
    for (let i = 1; ((i <= n) && (i < log.length)); i++) {
      if ((log[i] < first)) continue;
      let o = HBStore.Find(w, log[i]);
      if (((o >= 0) && (w[(o + 1 | 0)] === 2))) HBRoom.SetRole(w, log, o, HBRoom.RoleOf(w, o));
    }
  },
  Retune(w, log, level, x0, y0, x1, y1, before, back) {
    let ids = new Int32Array(64);
    let n = 0, end = HBStore.At(w[0]);
    let dx = (x1 - x0 | 0), dy = (y1 - y0 | 0), len = Math.sqrt(((dx * dx) + (dy * dy)));
    let ux = (dx / len), uy = (dy / len);
    for (let q = 8; ((q < end) && (n < 64)); q = (q + 12 | 0)) {
      if ((((w[(q + 1 | 0)] !== 2) || (w[(q + 2 | 0)] !== level)) || (w[q] >= before))) continue;
      if (((HBRoom.Off(w, q, 3, x0, y0, ux, uy) > 40) || (HBRoom.Off(w, q, 5, x0, y0, ux, uy) > 40))) continue;
      ids[n] = w[q];
      n++;
    }
    for (let i = 0; (i < n); i++) {
      let id = ids[i], q = HBStore.Find(w, id);
      let wl = HBStore.WallLength(w, q);
      let vx = (((w[(q + 5 | 0)] - w[(q + 3 | 0)] | 0)) / wl), vy = (((w[(q + 6 | 0)] - w[(q + 4 | 0)] | 0)) / wl);
      let a = ((((x0 - w[(q + 3 | 0)] | 0)) * vx) + (((y0 - w[(q + 4 | 0)] | 0)) * vy)), b = ((((x1 - w[(q + 3 | 0)] | 0)) * vx) + (((y1 - w[(q + 4 | 0)] | 0)) * vy));
      if ((a > b)) {
        let k = a;
        a = b;
        b = k;
      }
      if ((a < 300)) a = 0;
      if ((b > (wl - 300))) b = wl;
      if (((b - a) < 100)) continue;
      let role = ((HBRoom.Sides(w, q, (((a + b)) * 0.5)) === 2) ? 0 : 1);
      if (((role === w[(q + 9 | 0)]) || ((!back && (role === 1))))) continue;
      if (((b < wl) && (HBRoom.Split(w, log, id, b) === 0))) continue;
      if ((a > 0)) {
        id = HBRoom.Split(w, log, id, a);
        if ((id === 0)) continue;
      }
      HBRoom.SetRole(w, log, HBStore.Find(w, id), role);
    }
  },
  Off(w, q, e, x0, y0, ux, uy) {
    return Math.abs(((ux * ((w[((q + e | 0) + 1 | 0)] - y0))) - (uy * ((w[(q + e | 0)] - x0)))));
  },
  Without(r, n, x0, y0, x1, y1) {
    let m = 0;
    let old = new Int32Array(Math.imul(n, 4));
    copy(r, 0, old, 0, Math.imul(n, 4));
    for (let i = 0; (i < n); i++) {
      let a = old[Math.imul(i, 4)], b = old[(Math.imul(i, 4) + 1 | 0)], c = old[(Math.imul(i, 4) + 2 | 0)], d = old[(Math.imul(i, 4) + 3 | 0)];
      if (((((x0 >= c) || (x1 <= a)) || (y0 >= d)) || (y1 <= b))) {
        m = HBRoom.Keep(r, m, a, b, c, d);
        continue;
      }
      m = HBRoom.Keep(r, m, a, b, x0, d);
      m = HBRoom.Keep(r, m, x1, b, c, d);
      m = HBRoom.Keep(r, m, Math.max(a, x0), b, Math.min(c, x1), y0);
      m = HBRoom.Keep(r, m, Math.max(a, x0), y1, Math.min(c, x1), d);
    }
    return m;
  },
  Keep(r, m, x0, y0, x1, y1) {
    if (((((x1 - x0 | 0) < 100) || ((y1 - y0 | 0) < 100)) || ((Math.imul(m, 4) + 4 | 0) > r.length))) return m;
    r[Math.imul(m, 4)] = x0;
    r[(Math.imul(m, 4) + 1 | 0)] = y0;
    r[(Math.imul(m, 4) + 2 | 0)] = x1;
    r[(Math.imul(m, 4) + 3 | 0)] = y1;
    return (m + 1 | 0);
  },
  AddFloor(w, log, level, x0, y0, x1, y1) {
    let r = new Int32Array(256);
    let n = HBRoom.Keep(r, 0, x0, y0, x1, y1), end = HBStore.At(w[0]);
    for (let o = 8; ((o < end) && (n > 0)); o = (o + 12 | 0)) {
      if ((((w[(o + 1 | 0)] !== 4) || (w[(o + 2 | 0)] !== level)) || (w[(o + 7 | 0)] !== 0))) continue;
      let a = (w[(o + 3 | 0)] + Math.max(0, w[(o + 8 | 0)]) | 0), b = (w[(o + 5 | 0)] + Math.min(0, w[(o + 9 | 0)]) | 0);
      if ((a < b)) n = HBRoom.Without(r, n, a, w[(o + 4 | 0)], b, w[(o + 6 | 0)]);
    }
    for (let i = 0; (i < n); i++) {
      let o = HBRoom.New(w, log, 4, level);
      if ((o < 0)) return;
      copy(r, Math.imul(i, 4), w, (o + 3 | 0), 4);
    }
  },
  CutFloor(w, log, id, x0, y0, x1, y1) {
    let o = HBStore.Find(w, id), level = w[(o + 2 | 0)];
    let r = new Int32Array(64);
    let n = HBRoom.Keep(r, 0, w[(o + 3 | 0)], w[(o + 4 | 0)], w[(o + 5 | 0)], w[(o + 6 | 0)]);
    n = HBRoom.Without(r, n, x0, y0, x1, y1);
    if ((n === 0)) {
      HBRoom.Remove(w, log, id);
      return;
    }
    HBRoom.Mark(log, id);
    copy(r, 0, w, (o + 3 | 0), 4);
    for (let i = 1; (i < n); i++) {
      let q = HBRoom.New(w, log, 4, level);
      if ((q < 0)) return;
      copy(r, Math.imul(i, 4), w, (q + 3 | 0), 4);
    }
  },
  HoleOf(w, o) {
    let up = HBGeom.LevelAbove(w, w[(o + 2 | 0)]);
    if ((up < 0)) return 0;
    let run = (w[(o + 7 | 0)] * 0.7);
    let x = (w[(o + 3 | 0)] + (run * HBStore.Cos(w[(o + 5 | 0)]))), y = (w[(o + 4 | 0)] + (run * HBStore.Sin(w[(o + 5 | 0)])));
    let end = HBStore.At(w[0]);
    for (let p = 8; (p < end); p = (p + 12 | 0)) if ((((((((w[(p + 1 | 0)] === 4) && (w[(p + 2 | 0)] === w[up])) && (w[(p + 7 | 0)] === 1)) && (x >= w[(p + 3 | 0)])) && (x <= w[(p + 5 | 0)])) && (y >= w[(p + 4 | 0)])) && (y <= w[(p + 6 | 0)]))) return w[p];
    return 0;
  },
  StairHoles(w, log, level) {
    let below = HBGeom.LevelBelow(w, level), here = HBStore.Find(w, level), end = HBStore.At(w[0]);
    if ((below < 0)) return;
    let hole = new Int32Array(4);
    for (let p = 8; (p < end); p = (p + 12 | 0)) {
      if ((((w[(p + 1 | 0)] !== 5) || (w[(p + 2 | 0)] !== w[below])) || (HBRoom.HoleOf(w, p) > 0))) continue;
      if (!HBTools.StairHole(w, p, (w[(here + 3 | 0)] - w[(below + 3 | 0)] | 0), w[(here + 5 | 0)], hole)) continue;
      if (!HBRoom.FloorAt(w, level, (((hole[0] + hole[2] | 0)) * 0.5), (((hole[1] + hole[3] | 0)) * 0.5))) continue;
      let q = HBRoom.New(w, log, 4, level);
      if ((q < 0)) return;
      copy(hole, 0, w, (q + 3 | 0), 4);
      w[(q + 7 | 0)] = 1;
    }
  },
  OnPlot(x, y) {
    return ((((x >= (-30000)) && (x <= 30000)) && (y >= (-30000))) && (y <= 30000));
  },
  Room(t, ops, level, ax, ay, bx, by) {
    ops[0] = 0;
    let lv = HBStore.Find(t, level);
    if ((lv < 0)) return 2;
    if ((!HBRoom.OnPlot(ax, ay) || !HBRoom.OnPlot(bx, by))) return 3;
    let e = new Int32Array(4);
    e[0] = Math.min(ax, bx);
    e[1] = Math.min(ay, by);
    e[2] = Math.max(ax, bx);
    e[3] = Math.max(ay, by);
    for (let k = 0; (k < 4); k++) e[k] = HBRoom.Pulled(t, level, e, k);
    if ((((e[2] - e[0] | 0) < 600) || ((e[3] - e[1] | 0) < 600))) return 20;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    let first = t[1], high = t[(lv + 4 | 0)];
    HBRoom.AddFloor(w, log, level, e[0], e[1], e[2], e[3]);
    HBRoom.AddSegment(w, log, level, e[0], e[1], e[2], e[1], high, 170, 1);
    HBRoom.AddSegment(w, log, level, e[2], e[1], e[2], e[3], high, 170, 1);
    HBRoom.AddSegment(w, log, level, e[2], e[3], e[0], e[3], high, 170, 1);
    HBRoom.AddSegment(w, log, level, e[0], e[3], e[0], e[1], high, 170, 1);
    HBRoom.RolesOfNew(w, log, first);
    HBRoom.RetuneBox(w, log, level, e, first, false);
    HBRoom.StairHoles(w, log, level);
    return HBRoom.Finish(t, w, log, ops);
  },
  RetuneBox(w, log, level, e, before, back) {
    HBRoom.Retune(w, log, level, e[0], e[1], e[2], e[1], before, back);
    HBRoom.Retune(w, log, level, e[2], e[1], e[2], e[3], before, back);
    HBRoom.Retune(w, log, level, e[2], e[3], e[0], e[3], before, back);
    HBRoom.Retune(w, log, level, e[0], e[3], e[0], e[1], before, back);
  },
  Pulled(t, level, e, k) {
    let axis = (k % 2 | 0), best = 151, at = e[k], end = HBStore.At(t[0]);
    let lo = e[(1 - axis | 0)], hi = e[(3 - axis | 0)];
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level)) || (t[((q + 3 | 0) + axis | 0)] !== t[((q + 5 | 0) + axis | 0)]))) continue;
      let d = Math.abs((t[((q + 3 | 0) + axis | 0)] - e[k] | 0));
      if ((d >= best)) continue;
      let a = t[(((q + 3 | 0) + 1 | 0) - axis | 0)], b = t[(((q + 5 | 0) + 1 | 0) - axis | 0)];
      if (((Math.min(Math.max(a, b), hi) - Math.max(Math.min(a, b), lo) | 0) < 45)) continue;
      best = d;
      at = t[((q + 3 | 0) + axis | 0)];
    }
    return at;
  },
  Wall(t, ops, level, x0, y0, x1, y1, role) {
    ops[0] = 0;
    let lv = HBStore.Find(t, level);
    if ((lv < 0)) return 2;
    if ((!HBRoom.OnPlot(x0, y0) || !HBRoom.OnPlot(x1, y1))) return 3;
    let dx = (x1 - x0 | 0), dy = (y1 - y0 | 0), len = Math.sqrt(((dx * dx) + (dy * dy)));
    if ((len < 100)) return 4;
    let a = new Int32Array(2), b = new Int32Array(2);
    HBRoom.OntoWall(t, level, 0, x0, y0, (dx / len), (dy / len), a);
    HBRoom.OntoWall(t, level, 0, x1, y1, (dx / len), (dy / len), b);
    let ex = (b[0] - a[0] | 0), ey = (b[1] - a[1] | 0);
    if ((((ex * dx) + (ey * dy)) < (100 * len))) return 4;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    let kind = ((role === 0) ? 0 : 1);
    HBRoom.AddSegment(w, log, level, a[0], a[1], b[0], b[1], t[(lv + 4 | 0)], ((kind === 0) ? 115 : 170), kind);
    if ((role < 0)) HBRoom.RolesOfNew(w, log, t[1]);
    return HBRoom.Finish(t, w, log, ops);
  },
  OntoWall(t, level, not, x, y, ux, uy, xy) {
    let best = 1000, move = 0;
    let s = new Float64Array(1);
    let end = HBStore.At(t[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level)) || (t[q] === not))) continue;
      let d = HBRules.WallDistance(t, q, x, y, s);
      if (((d > ((t[(q + 8 | 0)] * 0.5) + 60)) || (d >= best))) continue;
      let len = HBStore.WallLength(t, q);
      let nx = ((-((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) | 0) / len), ny = (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) / len);
      let k = ((ux * nx) + (uy * ny));
      if (((k < 0.4) && (k > (-0.4)))) continue;
      best = d;
      move = ((((((t[(q + 3 | 0)] - x | 0)) * nx) + (((t[(q + 4 | 0)] - y | 0)) * ny))) / k);
    }
    xy[0] = HBGrid.Round((x + (ux * move)));
    xy[1] = HBGrid.Round((y + (uy * move)));
  },
  Floor(t, ops, level, ax, ay, bx, by, type) {
    ops[0] = 0;
    if ((HBStore.Find(t, level) < 0)) return 2;
    if ((!HBRoom.OnPlot(ax, ay) || !HBRoom.OnPlot(bx, by))) return 3;
    let e = new Int32Array(4);
    e[0] = Math.min(ax, bx);
    e[1] = Math.min(ay, by);
    e[2] = Math.max(ax, bx);
    e[3] = Math.max(ay, by);
    if ((((e[2] - e[0] | 0) < 100) || ((e[3] - e[1] | 0) < 100))) return 4;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    if ((type === 1)) {
      if (!HBRoom.FloorAt(t, level, (((e[0] + e[2] | 0)) * 0.5), (((e[1] + e[3] | 0)) * 0.5))) return 29;
      let o = HBRoom.New(w, log, 4, level);
      if ((o >= 0)) {
        copy(e, 0, w, (o + 3 | 0), 4);
        w[(o + 7 | 0)] = 1;
      }
    }
    else {
      HBRoom.AddFloor(w, log, level, e[0], e[1], e[2], e[3]);
      HBRoom.RetuneBox(w, log, level, e, t[1], false);
      HBRoom.StairHoles(w, log, level);
    }
    return HBRoom.Finish(t, w, log, ops);
  },
  MoveWall(t, ops, id, dist) {
    return HBRoom.Shift(t, ops, id, dist, true);
  },
  Shift(t, ops, id, dist, unite) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 2))) return 13;
    if ((dist === 0)) return 19;
    let level = t[(o + 2 | 0)], n = 0, end = HBStore.At(t[0]), all = 0;
    for (let q = 8; (q < end); q = (q + 12 | 0)) if (((t[(q + 1 | 0)] === 2) && (t[(q + 2 | 0)] === level))) all++;
    let at = new Int32Array(all), part = new Int32Array(all);
    let far = new Float64Array(all), s0 = new Float64Array(all), s1 = new Float64Array(all);
    let len = HBStore.WallLength(t, o);
    let x0 = t[(o + 3 | 0)], y0 = t[(o + 4 | 0)], ux = (((t[(o + 5 | 0)] - x0)) / len), uy = (((t[(o + 6 | 0)] - y0)) / len);
    let nx = (-uy), ny = ux;
    let vx = HBGrid.Round((nx * dist)), vy = HBGrid.Round((ny * dist));
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
      at[n] = q;
      let ax = (t[(q + 3 | 0)] - x0), ay = (t[(q + 4 | 0)] - y0), bx = (t[(q + 5 | 0)] - x0), by = (t[(q + 6 | 0)] - y0);
      let fa = ((ax * nx) + (ay * ny)), fb = ((bx * nx) + (by * ny)), sa = ((ax * ux) + (ay * uy)), sb = ((bx * ux) + (by * uy));
      far[n] = (((Math.abs((fa - fb)) <= 40) && (Math.abs((sa - sb)) > 40)) ? (((fa + fb)) * 0.5) : 1000000000);
      s0[n] = Math.min(sa, sb);
      s1[n] = Math.max(sa, sb);
      if ((q === o)) part[n] = 1;
      n++;
    }
    let lo = 0, hi = len;
    let more = true;
    while (more) {
      more = false;
      for (let i = 0; (i < n); i++) if ((((((part[i] === 0) && (far[i] <= 40)) && (far[i] >= (-40))) && (s0[i] <= (hi + 60))) && (s1[i] >= (lo - 60)))) {
        part[i] = 1;
        more = true;
        if ((s0[i] < lo)) lo = s0[i];
        if ((s1[i] > hi)) hi = s1[i];
      }
    }
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    let px = new Float64Array(Math.imul(n, 2)), py = new Float64Array(Math.imul(n, 2)), mx = new Float64Array(Math.imul(n, 2)), my = new Float64Array(Math.imul(n, 2));
    let s = new Float64Array(1);
    let joints = 0;
    for (let i = 0; (i < n); i++) {
      if ((part[i] !== 1)) continue;
      HBRoom.Mark(log, t[at[i]]);
      for (let e = 0; (e < 2); e++) {
        let c = (at[i] + (((e === 0) ? 3 : 5)) | 0);
        let gx = vx, gy = vy, best = 0.2;
        for (let g = 0; (g < n); g++) {
          if (((part[g] === 1) || (far[g] < 100000000))) continue;
          let q = at[g];
          if ((HBRules.WallDistance(t, q, t[c], t[(c + 1 | 0)], s) > ((t[(q + 8 | 0)] * 0.5) + 5))) continue;
          let gl = HBStore.WallLength(t, q), dx = (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) / gl), dy = (((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) / gl);
          let k = ((dx * nx) + (dy * ny));
          if ((Math.abs(k) <= (best + 0.001))) continue;
          best = Math.abs(k);
          gx = ((dx * dist) / k);
          gy = ((dy * dist) / k);
        }
        px[joints] = t[c];
        py[joints] = t[(c + 1 | 0)];
        mx[joints] = gx;
        my[joints] = gy;
        joints++;
        w[c] = HBGrid.Round((t[c] + gx));
        w[(c + 1 | 0)] = HBGrid.Round((t[(c + 1 | 0)] + gy));
      }
    }
    let half = ((t[(o + 8 | 0)] * 0.5) + 5);
    for (let i = 0; (i < n); i++) {
      if (((part[i] === 1) || (far[i] < 100000000))) continue;
      let q = at[i];
      let gl = HBStore.WallLength(t, q), dx = (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) / gl), dy = (((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) / gl);
      let k = ((dx * nx) + (dy * ny));
      for (let e = 0; (e < 2); e++) {
        let c = (q + (((e === 0) ? 3 : 5)) | 0);
        let cs = ((((t[c] - x0)) * ux) + (((t[(c + 1 | 0)] - y0)) * uy)), cf = ((((t[c] - x0)) * nx) + (((t[(c + 1 | 0)] - y0)) * ny));
        if (((((cf > half) || (cf < (-half))) || (cs < (lo - half))) || (cs > (hi + half)))) continue;
        let gx = vx, gy = vy;
        let corner = false;
        for (let j = 0; ((j < joints) && !corner); j++) if (((Math.abs((px[j] - t[c])) + Math.abs((py[j] - t[(c + 1 | 0)]))) <= 60)) {
          gx = mx[j];
          gy = my[j];
          corner = true;
        }
        if ((!corner && (Math.abs(k) > 0.2))) {
          gx = ((dx * dist) / k);
          gy = ((dy * dist) / k);
        }
        HBRoom.Mark(log, t[q]);
        part[i] = 2;
        w[c] = HBGrid.Round((t[c] + gx));
        w[(c + 1 | 0)] = HBGrid.Round((t[(c + 1 | 0)] + gy));
      }
    }
    let onto = 0;
    for (let i = 0; (i < n); i++) {
      if (((part[i] !== 0) || (far[i] > 100000000))) continue;
      if (((Math.min(s1[i], hi) - Math.max(s0[i], lo)) <= 45)) continue;
      let gap = (far[i] - dist), room = ((((t[(at[i] + 8 | 0)] + t[(o + 8 | 0)] | 0)) * 0.5) + 50);
      if (((Math.abs(gap) <= 40) && unite)) {
        onto = t[at[i]];
        continue;
      }
      if (((far[i] * gap) < 0)) return 22;
      if (((Math.abs(gap) < room) && (Math.abs(gap) < Math.abs(far[i])))) return 22;
    }
    for (let i = 0; (i < n); i++) {
      if ((part[i] === 0)) continue;
      let q = at[i];
      let ox = (t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0), oy = (t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0), wx = (w[(q + 5 | 0)] - w[(q + 3 | 0)] | 0), wy = (w[(q + 6 | 0)] - w[(q + 4 | 0)] | 0);
      let now = Math.sqrt(((wx * wx) + (wy * wy)));
      if ((((now < 100) && (onto !== 0)) && (part[i] === 2))) {
        part[i] = 3;
        continue;
      }
      if (((now < 100) || (((ox * wx) + (oy * wy)) < 0))) return 22;
    }
    let code = HBRoom.Joints(t, w, at, part, n);
    if ((code !== 0)) return code;
    for (let i = 0; (i < n); i++) if (((part[i] === 1) || (part[i] === 2))) if (!HBRoom.Refit(t, w, log, at[i], ((part[i] === 1) ? vx : 0), ((part[i] === 1) ? vy : 0))) return 28;
    code = HBRoom.Riders(t, w, log, o, at, part, n, lo, hi, dist, vx, vy);
    if ((code !== 0)) return code;
    if (!HBRoom.FloorEdges(t, w, log, level, x0, y0, ux, uy, lo, hi, dist, vx, vy, (onto !== 0))) return 20;
    if ((onto !== 0)) {
      code = HBRoom.Unite(t, w, log, at, part, n);
      if ((code !== 0)) return code;
      let q = HBStore.Find(w, onto);
      HBRoom.SetRole(w, log, q, HBRoom.RoleOf(w, q));
      if ((HBRoom.LooseEnds(w, level) > HBRoom.LooseEnds(t, level))) return 22;
    }
    return HBRoom.Finish(t, w, log, ops);
  },
  LooseEnds(t, level) {
    let n = 0, end = HBStore.At(t[0]);
    let s = new Float64Array(1);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if (((t[(o + 1 | 0)] !== 2) || (t[(o + 2 | 0)] !== level))) continue;
      for (let e = 3; (e <= 5); e = (e + 2 | 0)) {
        let loose = true;
        for (let q = 8; ((q < end) && loose); q = (q + 12 | 0)) if (((((q !== o) && (t[(q + 1 | 0)] === 2)) && (t[(q + 2 | 0)] === level)) && (HBRules.WallDistance(t, q, t[(o + e | 0)], t[((o + e | 0) + 1 | 0)], s) <= ((t[(q + 8 | 0)] * 0.5) + 8)))) loose = false;
        if (loose) n++;
      }
    }
    return n;
  },
  Joints(t, w, at, part, n) {
    let s = new Float64Array(1);
    for (let i = 0; (i < n); i++) {
      if ((part[i] === 0)) continue;
      let c = at[i];
      let reachC = ((t[(c + 8 | 0)] * 0.5) + 5);
      let cx0 = (Math.min(Math.min(t[(c + 3 | 0)], t[(c + 5 | 0)]), Math.min(w[(c + 3 | 0)], w[(c + 5 | 0)])) - 300 | 0);
      let cx1 = (Math.max(Math.max(t[(c + 3 | 0)], t[(c + 5 | 0)]), Math.max(w[(c + 3 | 0)], w[(c + 5 | 0)])) + 300 | 0);
      let cy0 = (Math.min(Math.min(t[(c + 4 | 0)], t[(c + 6 | 0)]), Math.min(w[(c + 4 | 0)], w[(c + 6 | 0)])) - 300 | 0);
      let cy1 = (Math.max(Math.max(t[(c + 4 | 0)], t[(c + 6 | 0)]), Math.max(w[(c + 4 | 0)], w[(c + 6 | 0)])) + 300 | 0);
      for (let j = 0; (j < n); j++) {
        let g = at[j];
        if (((j === i) || (((part[j] !== 0) && (j < i))))) continue;
        if ((part[j] === 0)) {
          if (((((w[(g + 3 | 0)] < cx0) && (w[(g + 5 | 0)] < cx0))) || (((w[(g + 3 | 0)] > cx1) && (w[(g + 5 | 0)] > cx1))))) continue;
          if (((((w[(g + 4 | 0)] < cy0) && (w[(g + 6 | 0)] < cy0))) || (((w[(g + 4 | 0)] > cy1) && (w[(g + 6 | 0)] > cy1))))) continue;
        }
        let reachG = ((t[(g + 8 | 0)] * 0.5) + 5);
        for (let e = 0; (e < 4); e++) {
          let from = ((e < 2) ? c : g), on = ((e < 2) ? g : c), p = (from + ((((e % 2 | 0) === 0) ? 3 : 5)) | 0);
          let reach = ((e < 2) ? reachG : reachC);
          if ((HBRules.WallDistance(t, on, t[p], t[(p + 1 | 0)], s) > reach)) continue;
          if ((HBStore.WallLength(w, on) < 1)) {
            if (((Math.abs((w[p] - w[(on + 3 | 0)] | 0)) + Math.abs((w[(p + 1 | 0)] - w[(on + 4 | 0)] | 0)) | 0) > (reach + 3))) return 21;
          }
          else if ((HBRules.WallDistance(w, on, w[p], w[(p + 1 | 0)], s) > (reach + 3))) return 21;
        }
        if (((part[i] === 3) || (part[j] === 3))) continue;
        if ((HBRules.Crosses(w, c, g) && !HBRules.Crosses(t, c, g))) return 22;
      }
    }
    return 0;
  },
  Refit(t, w, log, q, sx, sy) {
    let list = new Int32Array(32);
    let n = HBGeom.WallOpenings(t, t[q], list);
    if ((n === 0)) return true;
    let was = HBStore.WallLength(t, q), len = HBStore.WallLength(w, q);
    let ux = (((w[(q + 5 | 0)] - w[(q + 3 | 0)] | 0)) / len), uy = (((w[(q + 6 | 0)] - w[(q + 4 | 0)] | 0)) / len);
    let slip = HBGrid.Round((((((t[(q + 3 | 0)] + sx) - w[(q + 3 | 0)])) * ux) + ((((t[(q + 4 | 0)] + sy) - w[(q + 4 | 0)])) * uy)));
    let pos = new Int32Array(n);
    let last = list[(n - 1 | 0)];
    let least = Math.min(115, t[(list[0] + 4 | 0)]);
    let stop = ((Math.trunc(Math.floor(len)) | 0) - Math.max(0, Math.min(115, (((Math.trunc(Math.floor(was)) | 0) - t[(last + 4 | 0)] | 0) - t[(last + 5 | 0)] | 0))) | 0);
    let free = least;
    for (let i = 0; (i < n); i++) {
      pos[i] = Math.max((t[(list[i] + 4 | 0)] + slip | 0), free);
      free = ((pos[i] + t[(list[i] + 5 | 0)] | 0) + HBRoom.Between(t, list, i, n) | 0);
    }
    free = stop;
    for (let i = (n - 1 | 0); (i >= 0); i--) {
      pos[i] = Math.min(pos[i], (free - t[(list[i] + 5 | 0)] | 0));
      if ((i > 0)) free = (pos[i] - HBRoom.Between(t, list, (i - 1 | 0), n) | 0);
    }
    if ((pos[0] < least)) return false;
    for (let i = 0; (i < n); i++) {
      if ((pos[i] === t[(list[i] + 4 | 0)])) continue;
      HBRoom.Mark(log, t[list[i]]);
      w[(HBStore.Find(w, t[list[i]]) + 4 | 0)] = pos[i];
    }
    return true;
  },
  Between(t, list, i, n) {
    if (((i + 1 | 0) >= n)) return 0;
    return Math.min(76, ((t[(list[(i + 1 | 0)] + 4 | 0)] - t[(list[i] + 4 | 0)] | 0) - t[(list[i] + 5 | 0)] | 0));
  },
  Riders(t, w, log, o, at, part, n, lo, hi, dist, vx, vy) {
    let len = HBStore.WallLength(t, o), x0 = t[(o + 3 | 0)], y0 = t[(o + 4 | 0)];
    let ux = (((t[(o + 5 | 0)] - x0)) / len), uy = (((t[(o + 6 | 0)] - y0)) / len), nx = (-uy), ny = ux;
    let half = (t[(o + 8 | 0)] * 0.5), band = (half + 30), way = Math.abs(dist);
    let s = new Float64Array(1);
    let level = t[(o + 2 | 0)], end = HBStore.At(t[0]);
    for (let p = 8; (p < end); p = (p + 12 | 0)) {
      let kind = t[(p + 1 | 0)];
      if (((kind < 6) || (t[(p + 2 | 0)] !== level))) continue;
      if ((kind === 6)) {
        let q = ((((t[(p + 3 | 0)] - x0)) * nx) + (((t[(p + 4 | 0)] - y0)) * ny)), a = ((((t[(p + 3 | 0)] - x0)) * ux) + (((t[(p + 4 | 0)] - y0)) * uy));
        if ((Math.abs(q) > (7000 + way))) continue;
        let c = HBStore.Cos(t[(p + 5 | 0)]), d = HBStore.Sin(t[(p + 5 | 0)]);
        let front = ((c * nx) + (d * ny)), side = ((c * ny) - (d * nx));
        let gap = ((Math.abs(q) - half) - ((((Math.abs(front) * t[(p + 8 | 0)]) + (Math.abs(side) * t[(p + 7 | 0)]))) * 0.5));
        let wide = (((((Math.abs(front) * t[(p + 7 | 0)]) + (Math.abs(side) * t[(p + 8 | 0)]))) * 0.5) - 10), push = 0;
        if ((((a + wide) < lo) || ((a - wide) > hi))) continue;
        if (((((((a >= lo) && (a <= hi)) && (gap <= 100)) && (gap > (-half))) && ((front * q) > 0)) && (Math.abs(front) > 0.9))) push = dist;
        else if ((((q * dist) > 0) && (gap < way))) push = ((dist > 0) ? (dist - Math.max(0, gap)) : (dist + Math.max(0, gap)));
        if ((push === 0)) continue;
        let ex = (t[(p + 3 | 0)] + (nx * push)), ey = (t[(p + 4 | 0)] + (ny * push));
        if (((push * q) > 0)) for (let i = 0; (i < n); i++) if (((part[i] === 0) && HBRoom.PassesWall(t, at[i], t[(p + 3 | 0)], t[(p + 4 | 0)], ex, ey))) return 23;
        HBRoom.Mark(log, t[p]);
        w[(p + 3 | 0)] = HBGrid.Round(ex);
        w[(p + 4 | 0)] = HBGrid.Round(ey);
        continue;
      }
      for (let e = 0; (e < 2); e++) {
        let c = (p + (((e === 0) ? 3 : 6)) | 0);
        let q = ((((t[c] - x0)) * nx) + (((t[(c + 1 | 0)] - y0)) * ny)), a = ((((t[c] - x0)) * ux) + (((t[(c + 1 | 0)] - y0)) * uy));
        if (((a < (lo - band)) || (a > (hi + band)))) continue;
        let goes = ((q <= band) && (q >= (-band)));
        if (((!goes && ((q * dist) > 0)) && (Math.abs(q) < (way + band)))) for (let i = 0; ((i < n) && !goes); i++) {
          let reach = ((t[(at[i] + 8 | 0)] * 0.5) + 30);
          goes = (((part[i] === 2) && (HBRules.WallDistance(t, at[i], t[c], t[(c + 1 | 0)], s) <= reach)) && (HBRules.WallDistance(w, at[i], t[c], t[(c + 1 | 0)], s) > reach));
        }
        if (!goes) continue;
        HBRoom.Mark(log, t[p]);
        w[c] = (t[c] + vx | 0);
        w[(c + 1 | 0)] = (t[(c + 1 | 0)] + vy | 0);
      }
    }
    return 0;
  },
  PassesWall(t, q, ax, ay, bx, by) {
    let len = Math.sqrt(((((bx - ax)) * ((bx - ax))) + (((by - ay)) * ((by - ay)))));
    if ((len < 1)) return false;
    let s = HBRoom.CrossAt(t, q, ax, ay, (((bx - ax)) / len), (((by - ay)) / len), 0);
    return ((s >= 0) && (s <= len));
  },
  Unite(t, w, log, at, part, n) {
    let list = new Int32Array(32), ids = new Int32Array(n), r = new Int32Array(12);
    for (let i = 0; (i < n); i++) ids[i] = t[at[i]];
    for (let i = 0; (i < n); i++) {
      if (((part[i] !== 1) && (part[i] !== 3))) continue;
      if ((HBGeom.WallOpenings(w, ids[i], list) > 0)) return 28;
      copy(w, HBStore.Find(w, ids[i]), r, 0, 12);
      HBRoom.Remove(w, log, ids[i]);
      if ((part[i] === 1)) HBRoom.AddSegment(w, log, r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9]);
    }
    return 0;
  },
  FloorEdges(t, w, log, level, x0, y0, ux, uy, lo, hi, dist, vx, vy, closing) {
    let upright = (Math.abs(ux) < 0.0001), flat = (Math.abs(uy) < 0.0001);
    let nx = (-uy), ny = ux;
    let end = HBStore.At(t[0]), strips = 0;
    let strip = new Int32Array(64);
    for (let turn = 0; (turn < 2); turn++) for (let p = 8; (p < end); p = (p + 12 | 0)) {
      if ((((t[(p + 1 | 0)] !== 4) || (t[(p + 2 | 0)] !== level)) || (t[(p + 7 | 0)] !== 0))) continue;
      let o = HBStore.Find(w, t[p]);
      for (let k = 0; ((k < 4) && (o >= 0)); k++) {
        let ax = ((k === 2) ? t[(p + 5 | 0)] : t[(p + 3 | 0)]), ay = ((k === 3) ? t[(p + 6 | 0)] : t[(p + 4 | 0)]);
        let bx = ((k === 0) ? t[(p + 3 | 0)] : t[(p + 5 | 0)]), by = ((k === 1) ? t[(p + 4 | 0)] : t[(p + 6 | 0)]);
        if ((k === 0)) bx = (bx + t[(p + 8 | 0)]);
        if ((k === 2)) bx = (bx + t[(p + 9 | 0)]);
        if ((k === 3)) {
          ax = (ax + t[(p + 8 | 0)]);
          bx = (bx + t[(p + 9 | 0)]);
        }
        if (((Math.abs(((((ax - x0)) * nx) + (((ay - y0)) * ny))) > 40) || (Math.abs(((((bx - x0)) * nx) + (((by - y0)) * ny))) > 40))) continue;
        let a = ((((ax - x0)) * ux) + (((ay - y0)) * uy)), b = ((((bx - x0)) * ux) + (((by - y0)) * uy));
        if ((a > b)) {
          let h = a;
          a = b;
          b = h;
        }
        if (((Math.min(b, hi) - Math.max(a, lo)) <= 45)) continue;
        let plain = ((t[(p + 8 | 0)] === 0) && (t[(p + 9 | 0)] === 0));
        let grows = ((k === 0) ? ((nx * dist) < 0) : ((k === 1) ? ((ny * dist) < 0) : ((k === 2) ? ((nx * dist) > 0) : ((ny * dist) > 0))));
        if ((grows !== ((turn === 1)))) continue;
        if ((plain && ((upright || flat)))) {
          let from = Math.max(a, (lo - 200)), to = Math.min(b, (hi + 200));
          let bx0 = (upright ? ax : x0), by0 = (upright ? y0 : ay);
          let cx = (bx0 + (ux * from)), cy = (by0 + (uy * from)), dx = ((bx0 + (ux * to)) + (nx * dist)), dy = ((by0 + (uy * to)) + (ny * dist));
          let qx0 = HBGrid.Round(Math.min(cx, dx)), qx1 = HBGrid.Round(Math.max(cx, dx)), qy0 = HBGrid.Round(Math.min(cy, dy)), qy1 = HBGrid.Round(Math.max(cy, dy));
          if ((((a >= (lo - 200)) && (b <= (hi + 200))) && ((!grows || !HBRoom.AnyFloor(w, level, t[p], qx0, qy0, qx1, qy1))))) {
            w[(o + (((k === 0) ? 3 : ((k === 1) ? 4 : ((k === 2) ? 5 : 6)))) | 0)] = (w[(o + (((k === 0) ? 3 : ((k === 1) ? 4 : ((k === 2) ? 5 : 6)))) | 0)] + (upright ? vx : vy) | 0);
            HBRoom.Mark(log, t[p]);
            continue;
          }
          if (!grows) {
            HBRoom.CutFloor(w, log, t[p], qx0, qy0, qx1, qy1);
            o = HBStore.Find(w, t[p]);
          }
          else if ((strips < 16)) {
            strip[Math.imul(strips, 4)] = qx0;
            strip[(Math.imul(strips, 4) + 1 | 0)] = qy0;
            strip[(Math.imul(strips, 4) + 2 | 0)] = qx1;
            strip[(Math.imul(strips, 4) + 3 | 0)] = qy1;
            strips++;
          }
          continue;
        }
        HBRoom.Mark(log, t[p]);
        if (((k === 0) || (k === 2))) w[(o + (((k === 0) ? 3 : 5)) | 0)] = (w[(o + (((k === 0) ? 3 : 5)) | 0)] + (upright ? vx : HBGrid.Round((dist / nx))) | 0);
        else {
          let tall = (t[(p + 6 | 0)] - t[(p + 4 | 0)] | 0);
          let l = HBGrid.Round((Math.imul(t[(p + 8 | 0)], vy) / tall)), r = HBGrid.Round((Math.imul(t[(p + 9 | 0)], vy) / tall));
          if ((k === 1)) {
            w[(o + 4 | 0)] = (w[(o + 4 | 0)] + vy | 0);
            w[(o + 3 | 0)] = (w[(o + 3 | 0)] + l | 0);
            w[(o + 5 | 0)] = (w[(o + 5 | 0)] + r | 0);
            w[(o + 8 | 0)] = (w[(o + 8 | 0)] - l | 0);
            w[(o + 9 | 0)] = (w[(o + 9 | 0)] - r | 0);
          }
          else {
            w[(o + 6 | 0)] = (w[(o + 6 | 0)] + vy | 0);
            w[(o + 8 | 0)] = (w[(o + 8 | 0)] + l | 0);
            w[(o + 9 | 0)] = (w[(o + 9 | 0)] + r | 0);
          }
        }
      }
      if ((o < 0)) continue;
      if ((((w[(o + 5 | 0)] - w[(o + 3 | 0)] | 0) < 100) || ((w[(o + 6 | 0)] - w[(o + 4 | 0)] | 0) < 100))) {
        if (!closing) return false;
        HBRoom.Remove(w, log, t[p]);
      }
    }
    for (let i = 0; (i < strips); i++) HBRoom.AddFloor(w, log, level, strip[Math.imul(i, 4)], strip[(Math.imul(i, 4) + 1 | 0)], strip[(Math.imul(i, 4) + 2 | 0)], strip[(Math.imul(i, 4) + 3 | 0)]);
    return true;
  },
  AnyFloor(w, level, not, x0, y0, x1, y1) {
    let end = HBStore.At(w[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if (((((((((w[(o + 1 | 0)] === 4) && (w[(o + 2 | 0)] === level)) && (w[(o + 7 | 0)] === 0)) && (w[o] !== not)) && (w[(o + 3 | 0)] < x1)) && (w[(o + 5 | 0)] > x0)) && (w[(o + 4 | 0)] < y1)) && (w[(o + 6 | 0)] > y0))) return true;
    return false;
  },
  MoveWallFar(t, ops, id, dist, step, got) {
    got[0] = 0;
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 2))) return 13;
    if ((dist === 0)) return 19;
    let line = HBRoom.OntoLine(t, o, dist), code = 0;
    if ((line !== 0)) {
      code = HBRoom.Shift(t, ops, id, line, true);
      if ((code === 0)) {
        got[0] = line;
        return code;
      }
    }
    if ((step > 1)) dist = Math.imul(HBGrid.Round((dist / step)), step);
    if ((dist === 0)) {
      ops[0] = 0;
      return 19;
    }
    code = HBRoom.Shift(t, ops, id, dist, false);
    if ((code === 0)) {
      got[0] = dist;
      return code;
    }
    if ((((code === 12) || (code === 24)) || (step < 1))) return code;
    let way = ((dist > 0) ? step : (-step | 0)), good = 0, bad = ((((Math.abs(dist) + step | 0) - 1 | 0)) / step | 0);
    while (((bad - good | 0) > 1)) {
      let mid = (((good + bad | 0)) / 2 | 0);
      if ((HBRoom.Shift(t, ops, id, Math.imul(mid, way), false) === 0)) good = mid;
      else bad = mid;
    }
    if ((good > 0)) HBRoom.Shift(t, ops, id, Math.imul(good, way), false);
    else ops[0] = 0;
    got[0] = Math.imul(good, way);
    return code;
  },
  OntoLine(t, o, dist) {
    let len = HBStore.WallLength(t, o), x0 = t[(o + 3 | 0)], y0 = t[(o + 4 | 0)];
    let ux = (((t[(o + 5 | 0)] - x0)) / len), uy = (((t[(o + 6 | 0)] - y0)) / len), best = 151;
    let end = HBStore.At(t[0]), at = 0;
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((q === o) || (t[(q + 1 | 0)] !== 2)) || (t[(q + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      let a = ((ux * ((t[(q + 4 | 0)] - y0))) - (uy * ((t[(q + 3 | 0)] - x0)))), b = ((ux * ((t[(q + 6 | 0)] - y0))) - (uy * ((t[(q + 5 | 0)] - x0))));
      if (((((Math.abs((a - b)) > 1) || (((a <= 40) && (a >= (-40))))) || ((a * dist) < 0)) || (Math.abs((a - dist)) >= best))) continue;
      best = Math.abs((a - dist));
      at = HBGrid.Round(a);
    }
    return at;
  },
  MoveWallEnd(t, ops, id, e, x, y) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 2))) return 13;
    let len = HBStore.WallLength(t, o);
    let f = (o + (((e === 0) ? 5 : 3)) | 0), c = (o + (((e === 0) ? 3 : 5)) | 0);
    let ux = (((t[c] - t[f] | 0)) / len), uy = (((t[(c + 1 | 0)] - t[(f + 1 | 0)] | 0)) / len);
    let s = ((((x - t[f])) * ux) + (((y - t[(f + 1 | 0)])) * uy));
    if ((s < 100)) return 4;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog(), xy = new Int32Array(2);
    HBRoom.OntoWall(t, t[(o + 2 | 0)], id, HBGrid.Round((t[f] + (ux * s))), HBGrid.Round((t[(f + 1 | 0)] + (uy * s))), ux, uy, xy);
    if ((((((xy[0] - t[f] | 0)) * ux) + (((xy[1] - t[(f + 1 | 0)] | 0)) * uy)) < 100)) return 4;
    HBRoom.Mark(log, id);
    w[c] = xy[0];
    w[(c + 1 | 0)] = xy[1];
    let along = new Float64Array(1);
    let end = HBStore.At(t[0]);
    let reach = ((t[(o + 8 | 0)] * 0.5) + 5);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((q === o) || (t[(q + 1 | 0)] !== 2)) || (t[(q + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      for (let k = 0; (k < 2); k++) {
        let p = (q + (((k === 0) ? 3 : 5)) | 0);
        if (((HBRules.WallDistance(t, o, t[p], t[(p + 1 | 0)], along) <= reach) && (HBRules.WallDistance(w, o, t[p], t[(p + 1 | 0)], along) > (reach + 3)))) return 21;
      }
      if ((HBRules.Crosses(w, o, q) && !HBRules.Crosses(t, o, q))) return 22;
    }
    if (!HBRoom.Refit(t, w, log, o, 0, 0)) return 28;
    if ((HBRoom.Sides(w, o, (HBStore.WallLength(w, o) * 0.5)) === 2)) HBRoom.SetRole(w, log, o, 0);
    return HBRoom.Finish(t, w, log, ops);
  },
  FreeEnd(t, id, x, y, reach) {
    return HBRoom.EndNear(t, id, x, y, reach, true);
  },
  JoinedEnd(t, id, x, y, reach) {
    return HBRoom.EndNear(t, id, x, y, reach, false);
  },
  EndNear(t, id, x, y, reach, open) {
    let o = HBStore.Find(t, id), best = (-1), end = HBStore.At(t[0]);
    if ((o < 0)) return (-1);
    let near = (reach * reach);
    let s = new Float64Array(1);
    for (let e = 0; (e < 2); e++) {
      let px = t[(o + (((e === 0) ? 3 : 5)) | 0)], py = t[(o + (((e === 0) ? 4 : 6)) | 0)];
      let d = ((((px - x)) * ((px - x))) + (((py - y)) * ((py - y))));
      if ((d >= near)) continue;
      let free = true;
      for (let q = 8; ((q < end) && free); q = (q + 12 | 0)) if (((((q !== o) && (t[(q + 1 | 0)] === 2)) && (t[(q + 2 | 0)] === t[(o + 2 | 0)])) && (HBRules.WallDistance(t, q, px, py, s) <= ((t[(q + 8 | 0)] * 0.5) + 5)))) free = false;
      if ((free === open)) {
        near = d;
        best = e;
      }
    }
    return best;
  },
  DropWall(w, log, id) {
    let o = HBStore.Find(w, id), level = w[(o + 2 | 0)];
    let gone = new Int32Array(400);
    let n = 0, end = HBStore.At(w[0]);
    let s = new Float64Array(1);
    let reach = ((w[(o + 8 | 0)] * 0.5) + 30);
    for (let p = 8; ((p < end) && (n < gone.length)); p = (p + 12 | 0)) {
      let kind = w[(p + 1 | 0)];
      if ((kind === 3)) {
        if ((w[(p + 3 | 0)] === id)) {
          gone[n] = w[p];
          n++;
        }
        continue;
      }
      if (((((kind !== 7) && (kind !== 8))) || (w[(p + 2 | 0)] !== level))) continue;
      if (((kind === 7) && (w[(p + 9 | 0)] === 3))) continue;
      if (!HBRoom.InWall(w, o, p, reach, s)) continue;
      let other = false;
      for (let q = 8; ((q < end) && !other); q = (q + 12 | 0)) other = ((((q !== o) && (w[(q + 1 | 0)] === 2)) && (w[(q + 2 | 0)] === level)) && HBRoom.InWall(w, q, p, ((w[(q + 8 | 0)] * 0.5) + 30), s));
      if (!other) {
        gone[n] = w[p];
        n++;
      }
    }
    for (let i = 0; (i < n); i++) HBRoom.Remove(w, log, gone[i]);
    HBRoom.Remove(w, log, id);
  },
  InWall(w, q, p, reach, s) {
    return ((HBRules.WallDistance(w, q, w[(p + 3 | 0)], w[(p + 4 | 0)], s) <= reach) && (HBRules.WallDistance(w, q, w[(p + 6 | 0)], w[(p + 7 | 0)], s) <= reach));
  },
  Drop(w, log, id) {
    let o = HBStore.Find(w, id);
    if ((o < 0)) return 13;
    let kind = w[(o + 1 | 0)], end = HBStore.At(w[0]);
    if ((kind === 2)) HBRoom.DropWall(w, log, id);
    else if ((kind === 4)) {
      let e = new Int32Array(4);
      copy(w, (o + 3 | 0), e, 0, 4);
      let level = w[(o + 2 | 0)], type = w[(o + 7 | 0)];
      HBRoom.Remove(w, log, id);
      if ((type === 0)) HBRoom.RetuneBox(w, log, level, e, w[1], true);
    }
    else if ((kind === 5)) {
      let hole = HBRoom.HoleOf(w, o);
      if ((hole > 0)) HBRoom.Remove(w, log, hole);
      HBRoom.Remove(w, log, id);
    }
    else if ((kind === 1)) {
      let levels = 0;
      for (let p = 8; (p < end); p = (p + 12 | 0)) if ((w[(p + 1 | 0)] === 1)) levels++;
      if ((levels < 2)) return 27;
      for (let p = (end - 12 | 0); (p >= 8); p = (p - 12 | 0)) if ((w[(p + 2 | 0)] === id)) HBRoom.Remove(w, log, w[p]);
      HBRoom.Remove(w, log, id);
    }
    else HBRoom.Remove(w, log, id);
    return 0;
  },
  Delete(t, ops, id) {
    let one = new Int32Array(1);
    one[0] = id;
    return HBRoom.DeleteMany(t, ops, one, 1);
  },
  DeleteMany(t, ops, ids, n) {
    ops[0] = 0;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    for (let i = 0; (i < n); i++) {
      if ((HBStore.Find(t, ids[i]) < 0)) return 13;
      if ((HBStore.Find(w, ids[i]) < 0)) continue;
      let code = HBRoom.Drop(w, log, ids[i]);
      if ((code !== 0)) return code;
    }
    return HBRoom.Finish(t, w, log, ops);
  },
  DeleteSection(t, ops, id, along) {
    ops[0] = 0;
    let o = HBStore.Find(t, id);
    if (((o < 0) || (t[(o + 1 | 0)] !== 2))) return 13;
    let len = HBStore.WallLength(t, o), a = 0, b = len;
    let ux = (((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0)) / len), uy = (((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0)) / len);
    let s = new Float64Array(1);
    let end = HBStore.At(t[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((q === o) || (t[(q + 1 | 0)] !== 2)) || (t[(q + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      let at = HBRoom.CrossAt(t, q, t[(o + 3 | 0)], t[(o + 4 | 0)], ux, uy, 100);
      for (let e = 0; ((e < 2) && (at < 0)); e++) if ((HBRules.WallDistance(t, o, t[(q + (((e === 0) ? 3 : 5)) | 0)], t[(q + (((e === 0) ? 4 : 6)) | 0)], s) <= ((t[(o + 8 | 0)] * 0.5) + 5))) at = s[0];
      if (((at < 100) || (at > (len - 100)))) continue;
      if (((at <= along) && (at > a))) a = at;
      if (((at > along) && (at < b))) b = at;
    }
    if (((b - a) < 100)) return 4;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    let list = new Int32Array(32), cut = new Int32Array(32);
    let n = HBGeom.WallOpenings(t, id, list), k = 0;
    for (let i = 0; (i < n); i++) {
      let p = list[i], from = t[(p + 4 | 0)], to = (from + t[(p + 5 | 0)] | 0);
      if (((from < b) && (to > a))) {
        cut[k] = t[p];
        k++;
      }
    }
    for (let i = 0; (i < k); i++) HBRoom.Remove(w, log, cut[i]);
    let part = id;
    if ((b < len)) HBRoom.Split(w, log, id, b);
    if ((a > 0)) part = HBRoom.Split(w, log, id, a);
    if ((part > 0)) HBRoom.DropWall(w, log, part);
    return HBRoom.Finish(t, w, log, ops);
  },
  CopyUp(t, ops, level, everything) {
    ops[0] = 0;
    let o = HBStore.Find(t, level);
    if (((o < 0) || (t[(o + 1 | 0)] !== 1))) return 2;
    let w = HBRoom.Copy(t), log = HBRoom.NewLog();
    let above = HBGeom.LevelAbove(t, level), end = HBStore.At(t[0]);
    if ((above >= 0)) {
      for (let p = 8; (p < end); p = (p + 12 | 0)) if (((t[(p + 1 | 0)] === 2) && (t[(p + 2 | 0)] === t[above]))) return 26;
    }
    else {
      above = HBRoom.New(w, log, 1, 0);
      if ((above < 0)) return 12;
      w[(above + 3 | 0)] = ((t[(o + 3 | 0)] + t[(o + 4 | 0)] | 0) + 300 | 0);
      w[(above + 4 | 0)] = t[(o + 4 | 0)];
      w[(above + 5 | 0)] = 300;
    }
    let up = w[above], high = w[(above + 4 | 0)];
    let any = false;
    for (let p = 8; (p < end); p = (p + 12 | 0)) {
      if ((t[(p + 2 | 0)] !== level)) continue;
      let kind = t[(p + 1 | 0)];
      if (((kind === 4) && (t[(p + 7 | 0)] === 0))) {
        any = true;
        if (((t[(p + 8 | 0)] === 0) && (t[(p + 9 | 0)] === 0))) HBRoom.AddFloor(w, log, up, t[(p + 3 | 0)], t[(p + 4 | 0)], t[(p + 5 | 0)], t[(p + 6 | 0)]);
        else HBRoom.CopyRecord(t, p, w, log, up);
      }
      else if (((kind === 2) && (((everything > 0) || (t[(p + 9 | 0)] === 1))))) {
        any = true;
        let q = HBRoom.CopyRecord(t, p, w, log, up);
        if ((q < 0)) return 12;
        w[(q + 7 | 0)] = high;
        HBRoom.CopyOpenings(t, w, log, t[p], q, high);
      }
      else if ((((kind === 6) && (everything > 0)) && (((everything > 1) || HBRoom.InBathroom(t, p))))) HBRoom.CopyRecord(t, p, w, log, up);
    }
    if (!any) return 29;
    HBRoom.StairHoles(w, log, up);
    for (let p = (HBStore.At(w[0]) - 12 | 0); (p >= end); p = (p - 12 | 0)) if (((w[(p + 1 | 0)] === 3) && (w[(p + 9 | 0)] < 0))) w[(p + 9 | 0)] = HBPlace.Swing(w, HBStore.Find(w, w[(p + 3 | 0)]), w[p], w[(p + 4 | 0)], w[(p + 5 | 0)]);
    for (let h = (HBStore.At(w[0]) - 12 | 0); (h >= 8); h = (h - 12 | 0)) {
      if ((((w[(h + 1 | 0)] !== 4) || (w[(h + 2 | 0)] !== up)) || (w[(h + 7 | 0)] !== 1))) continue;
      for (let f = (h - 12 | 0); (f >= end); f = (f - 12 | 0)) if (((w[(f + 1 | 0)] === 6) && HBRoom.StandsOver(w, f, h))) {
        HBRoom.Remove(w, log, w[f]);
        h = (h - 12 | 0);
      }
    }
    return HBRoom.Finish(t, w, log, ops);
  },
  CopyRecord(t, p, w, log, level) {
    let q = HBRoom.New(w, log, t[(p + 1 | 0)], level);
    if ((q >= 0)) copy(t, (p + 3 | 0), w, (q + 3 | 0), 8);
    return q;
  },
  CopyOpenings(t, w, log, from, q, high) {
    let list = new Int32Array(32);
    let n = HBGeom.WallOpenings(t, from, list), wall = w[q], level = w[(q + 2 | 0)];
    let outside = (w[(q + 9 | 0)] === 1);
    for (let i = 0; (i < n); i++) {
      let p = list[i], type = t[(p + 8 | 0)];
      let r = HBRoom.CopyRecord(t, p, w, log, level);
      if ((r < 0)) return;
      w[(r + 3 | 0)] = wall;
      if ((outside && (type !== 3))) {
        w[(r + 8 | 0)] = 3;
        w[(r + 9 | 0)] = 0;
        w[(r + 6 | 0)] = HBTools.OpeningSize(3, 1);
        w[(r + 7 | 0)] = HBTools.OpeningSize(3, 2);
      }
      else if ((type === 4)) {
        let wide = HBTools.OpeningSize(0, 0);
        if ((t[(p + 5 | 0)] > wide)) {
          w[(r + 4 | 0)] = (w[(r + 4 | 0)] + (((t[(p + 5 | 0)] - wide | 0)) / 2 | 0) | 0);
          w[(r + 5 | 0)] = wide;
        }
        w[(r + 8 | 0)] = 0;
        w[(r + 6 | 0)] = HBTools.OpeningSize(0, 1);
        w[(r + 9 | 0)] = (-1);
      }
      if (((w[(r + 7 | 0)] + w[(r + 6 | 0)] | 0) > (high - 100 | 0))) w[(r + 6 | 0)] = Math.max(300, ((high - 100 | 0) - w[(r + 7 | 0)] | 0));
    }
  },
  InBathroom(t, p) {
    let type = t[(p + 6 | 0)], level = t[(p + 2 | 0)];
    if ((type === 8)) return true;
    if ((((type !== 7) && (type !== 9)) && (type !== 10))) return false;
    let end = HBStore.At(t[0]);
    let rect = new Int32Array(8);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if ((((t[(q + 1 | 0)] !== 6) || (t[(q + 6 | 0)] !== 8)) || (t[(q + 2 | 0)] !== level))) continue;
      if ((HBRoom.RoomAt(t, level, t[(q + 3 | 0)], t[(q + 4 | 0)], rect) === 0)) continue;
      if (((((t[(p + 3 | 0)] > rect[0]) && (t[(p + 3 | 0)] < rect[2])) && (t[(p + 4 | 0)] > rect[1])) && (t[(p + 4 | 0)] < rect[3]))) return true;
    }
    return false;
  },
  Clip(t, q, x0, y0, x1, y1, c) {
    let ax = t[(q + 3 | 0)], ay = t[(q + 4 | 0)], dx = (t[(q + 5 | 0)] - ax), dy = (t[(q + 6 | 0)] - ay), from = 0, to = 1;
    for (let k = 0; (k < 4); k++) {
      let p = ((k === 0) ? (-dx) : ((k === 1) ? dx : ((k === 2) ? (-dy) : dy))), r = ((k === 0) ? (ax - x0) : ((k === 1) ? (x1 - ax) : ((k === 2) ? (ay - y0) : (y1 - ay))));
      if ((p === 0)) {
        if ((r < 0)) return false;
        continue;
      }
      let u = (r / p);
      if ((p < 0)) {
        if ((u > from)) from = u;
      }
      else if ((u < to)) to = u;
    }
    if ((from >= to)) return false;
    c[0] = Math.min((ax + (dx * from)), (ax + (dx * to)));
    c[2] = Math.max((ax + (dx * from)), (ax + (dx * to)));
    c[1] = Math.min((ay + (dy * from)), (ay + (dy * to)));
    c[3] = Math.max((ay + (dy * from)), (ay + (dy * to)));
    return true;
  },
  RoomAt(t, level, x, y, rect) {
    let e = new Float64Array(4), c = new Float64Array(4);
    e[0] = (-1000000);
    e[1] = (-1000000);
    e[2] = 1000000;
    e[3] = 1000000;
    let end = HBStore.At(t[0]);
    for (let i = 0; (i < 8); i++) rect[i] = 0;
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
      let ax = t[(q + 3 | 0)], ay = t[(q + 4 | 0)], bx = t[(q + 5 | 0)], by = t[(q + 6 | 0)];
      if ((((ay > y)) !== ((by > y)))) {
        let at = (ax + ((((bx - ax)) * ((y - ay))) / ((by - ay))));
        if ((at <= x)) {
          if ((at > e[0])) e[0] = at;
        }
        else if ((at < e[2])) e[2] = at;
      }
      if ((((ax > x)) !== ((bx > x)))) {
        let at = (ay + ((((by - ay)) * ((x - ax))) / ((bx - ax))));
        if ((at <= y)) {
          if ((at > e[1])) e[1] = at;
        }
        else if ((at < e[3])) e[3] = at;
      }
    }
    if (((((e[0] < (-100000)) || (e[1] < (-100000))) || (e[2] > 100000)) || (e[3] > 100000))) return 0;
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
      if (!HBRoom.Clip(t, q, (e[0] + 60), (e[1] + 60), (e[2] - 60), (e[3] - 60), c)) continue;
      let best = (-1);
      let side = (-1);
      for (let k = 0; (k < 4); k++) {
        let p = (((k % 2 | 0) === 0) ? x : y), line = ((k < 2) ? c[(k + 2 | 0)] : c[(k - 2 | 0)]);
        if (((k < 2) ? (line > p) : (line < p))) continue;
        let wide = ((k === 0) ? (e[2] - line) : ((k === 2) ? (line - e[0]) : (e[2] - e[0]))), deep = ((k === 1) ? (e[3] - line) : ((k === 3) ? (line - e[1]) : (e[3] - e[1])));
        if (((wide * deep) > best)) {
          best = (wide * deep);
          side = k;
        }
      }
      if ((side >= 0)) e[side] = ((side < 2) ? c[(side + 2 | 0)] : c[(side - 2 | 0)]);
    }
    let closed = true;
    for (let k = 0; (k < 4); k++) {
      let axis = (k % 2 | 0), thick = 0;
      let lo = e[(1 - axis | 0)], hi = e[(3 - axis | 0)], longest = 45, sum = 0;
      for (let q = 8; (q < end); q = (q + 12 | 0)) {
        if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
        if (((Math.abs((t[((q + 3 | 0) + axis | 0)] - e[k])) > 40) || (Math.abs((t[((q + 5 | 0) + axis | 0)] - e[k])) > 40))) continue;
        let a = t[(((q + 3 | 0) + 1 | 0) - axis | 0)], b = t[(((q + 5 | 0) + 1 | 0) - axis | 0)];
        let share = (Math.min(hi, Math.max(a, b)) - Math.max(lo, Math.min(a, b)));
        if ((share <= 0)) continue;
        sum = (sum + share);
        if ((share > longest)) {
          longest = share;
          rect[(4 + k | 0)] = t[q];
        }
        if ((t[(q + 8 | 0)] > thick)) thick = t[(q + 8 | 0)];
      }
      rect[k] = HBGrid.Round((e[k] + (((k < 2) ? (thick * 0.5) : ((-thick | 0) * 0.5)))));
      if ((sum < ((hi - lo) - 200))) closed = false;
    }
    return (closed ? 2 : 1);
  },
  NearEnd(t, level, x, y, reach, xy) {
    let best = (reach * reach);
    let found = false;
    let end = HBStore.At(t[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
      for (let e = 0; (e < 2); e++) {
        let px = t[(q + (((e === 0) ? 3 : 5)) | 0)], py = t[(q + (((e === 0) ? 4 : 6)) | 0)];
        let d = ((((px - x)) * ((px - x))) + (((py - y)) * ((py - y))));
        if ((d < best)) {
          best = d;
          xy[0] = px;
          xy[1] = py;
          found = true;
        }
      }
    }
    return found;
  },
  Within(v, a, b) {
    return Math.max(Math.min(a, b), Math.min(Math.max(a, b), v));
  },
  SnapCorner(t, level, x, y, reach, step, xy) {
    if (HBRoom.NearEnd(t, level, x, y, reach, xy)) return;
    HBGrid.Snap(t[3], ((step > 0) ? step : t[4]), x, y, xy);
    let bestX = reach, bestY = reach;
    let end = HBStore.At(t[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
      let ax = t[(q + 3 | 0)], ay = t[(q + 4 | 0)], bx = t[(q + 5 | 0)], by = t[(q + 6 | 0)];
      if (((((ax === bx) && (Math.abs((ax - x)) < bestX)) && (y > (Math.min(ay, by) - reach | 0))) && (y < (Math.max(ay, by) + reach | 0)))) {
        bestX = Math.abs((ax - x));
        xy[0] = ax;
      }
      if (((((ay === by) && (Math.abs((ay - y)) < bestY)) && (x > (Math.min(ax, bx) - reach | 0))) && (x < (Math.max(ax, bx) + reach | 0)))) {
        bestY = Math.abs((ay - y));
        xy[1] = ay;
      }
    }
  },
  SnapWall(t, level, x, y, reach, step, xy) {
    if (HBRoom.NearEnd(t, level, x, y, reach, xy)) return;
    let size = ((step > 0) ? step : t[4]);
    HBGrid.Snap(t[3], size, x, y, xy);
    let s = new Float64Array(1);
    let q = HBTools.NearestWall(t, level, x, y, reach, s);
    if ((q < 0)) return;
    if ((t[(q + 3 | 0)] === t[(q + 5 | 0)])) {
      xy[0] = t[(q + 3 | 0)];
      xy[1] = HBRoom.Within(Math.imul(HBGrid.Round((y / size)), size), t[(q + 4 | 0)], t[(q + 6 | 0)]);
    }
    else if ((t[(q + 4 | 0)] === t[(q + 6 | 0)])) {
      xy[1] = t[(q + 4 | 0)];
      xy[0] = HBRoom.Within(Math.imul(HBGrid.Round((x / size)), size), t[(q + 3 | 0)], t[(q + 5 | 0)]);
    }
    else {
      let len = HBStore.WallLength(t, q), k = (Math.max(0, Math.min(len, Math.imul(HBGrid.Round((s[0] / size)), size))) / len);
      xy[0] = HBGrid.Round((t[(q + 3 | 0)] + (((t[(q + 5 | 0)] - t[(q + 3 | 0)] | 0)) * k)));
      xy[1] = HBGrid.Round((t[(q + 4 | 0)] + (((t[(q + 6 | 0)] - t[(q + 4 | 0)] | 0)) * k)));
    }
  },
  SnapWallTo(t, level, x0, y0, x, y, reach, step, xy) {
    HBGrid.SnapEnd(t[3], ((step > 0) ? step : t[4]), 0, 0, (x - x0), (y - y0), xy);
    let dx = xy[0], dy = xy[1], len = Math.sqrt(((dx * dx) + (dy * dy)));
    xy[0] = (xy[0] + x0 | 0);
    xy[1] = (xy[1] + y0 | 0);
    if ((len < 1)) return;
    let ux = (dx / len), uy = (dy / len), want = ((((x - x0)) * ux) + (((y - y0)) * uy)), best = reach;
    let end = HBStore.At(t[0]);
    for (let q = 8; (q < end); q = (q + 12 | 0)) {
      if (((t[(q + 1 | 0)] !== 2) || (t[(q + 2 | 0)] !== level))) continue;
      for (let e = 0; (e < 3); e++) {
        let s = (-1);
        if ((e === 2)) s = HBRoom.CrossAt(t, q, x0, y0, ux, uy, 0);
        else {
          let ax = (t[(q + (((e === 0) ? 3 : 5)) | 0)] - x0 | 0), ay = (t[(q + (((e === 0) ? 4 : 6)) | 0)] - y0 | 0);
          if ((Math.abs(((ux * ay) - (uy * ax))) <= 5)) s = ((ax * ux) + (ay * uy));
        }
        if (((s < 100) || (Math.abs((s - want)) >= best))) continue;
        best = Math.abs((s - want));
        xy[0] = HBGrid.Round((x0 + (ux * s)));
        xy[1] = HBGrid.Round((y0 + (uy * s)));
      }
    }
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
  NOTHING: 19,
  ROOM_SMALL: 20,
  LOOSE: 21,
  IN_THE_WAY: 22,
  NO_ROOM: 23,
  TOO_MUCH: 24,
  FAR_FROM_WALL: 25,
  LEVEL_BUILT: 26,
  LAST_LEVEL: 27,
  OPENING_BLOCKS: 28,
  NO_FLOOR: 29,
  OUTSIDE_DOOR_UP: 30,
  STAIR_ROOM: 31,
  STAIRS_HERE: 32,
  HOLE_TAKEN: 33,
  LIMIT: 30000,
  Text(code) {
    switch (code) {
      case 0:
        return "Done.";
      case 1:
        return "That did not work. Try again.";
      case 2:
        return "That floor does not exist.";
      case 3:
        return "That is outside the plot.";
      case 4:
        return "Too short. Drag further.";
      case 5:
        return "There is a wall here already.";
      case 6:
        return "Doors and windows need a wall.";
      case 7:
        return "No room here. Try the middle of the wall.";
      case 8:
        return "Too close to the next door or window.";
      case 9:
        return "That did not work. Try again.";
      case 10:
        return "That size is not possible.";
      case 11:
        return "Something still stands on it.";
      case 12:
        return "The house is full. Delete something first.";
      case 13:
        return "Someone else deleted that.";
      case 14:
        return "Someone else changed that.";
      case 16:
        return "The house was just replaced.";
      case 17:
        return "One moment, try again.";
      case 18:
        return "This wall has no room for more.";
      case 15:
        return "That did not work. Try again.";
      case 19:
        return "That is there already.";
      case 20:
        return "A room needs at least 0.6 m each way.";
      case 21:
        return "As far as it goes. A wall would come loose.";
      case 22:
        return "Another wall is in the way.";
      case 23:
        return "Something is in the way.";
      case 24:
        return "Too much at once. Delete parts first.";
      case 25:
        return "Point at a wall.";
      case 26:
        return "The floor above already has walls. Delete them first.";
      case 27:
        return "A house needs at least one floor.";
      case 28:
        return "A door or window is in the way.";
      case 29:
        return "There is no floor here.";
      case 30:
        return "No outside doors up here. Try a window.";
      case 32:
        return "The stairs come up here. Keep the hole free.";
      case 33:
        return "Something stands where the floor above must open.";
      case 31:
        return "Not enough room for stairs here.";
      default:
        return "That did not work. Try again.";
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
    if (((t[(o + 11 | 0)] !== 0) && (((t[(o + 11 | 0)] !== 1) || (kind < 6))))) return 9;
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
      if (((!HBRules.In(t[(o + 7 | 0)], 100, 6000) || !HBRules.In(t[(o + 8 | 0)], 100, 6000)) || !HBRules.In(t[(o + 9 | 0)], 10, 4000))) return 10;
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
    let ma = (105 / la), mb = (105 / lb);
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
  U_AUTO: 11,
  R_AUTO: 11,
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
  FU_WATER_HEATER: 12,
  FU_WASHER: 13,
  FU_DRYER: 14,
  FU_DISHWASHER: 15,
  FU_NIGHTSTAND: 16,
  FU_BOOKSHELF: 17,
  FU_ARMCHAIR: 18,
  FU_CHAIR: 19,
  FU_COFFEE_TABLE: 20,
  FU_TV: 21,
  FU_LAMP: 22,
  FU_PLANT: 23,
  FU_RUG: 24,
  FURNITURE_TYPES: 25,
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
    if (((kind === 3) && (field === 9))) return "start,end,startfar,endfar";
    if (((kind === 4) && (field === 7))) return "solid,void";
    if (((kind === 6) && (field === 6))) return "bed,desk,stove,sofa,table,cabinet,fridge,sink,toilet,shower,bath,wardrobe,waterheater,washer,dryer,dishwasher,nightstand,bookshelf,armchair,chair,coffeetable,tv,lamp,plant,rug";
    if (((kind === 7) && (field === 9))) return "cable,outlet,switch,light,panel";
    if (((kind === 8) && (field === 9))) return "cold,hot,drain,vent";
    return "";
  },
  EnumCount(kind, field) {
    if (((kind === 2) && (field === 9))) return 2;
    if (((kind === 3) && (field === 8))) return 5;
    if (((kind === 3) && (field === 9))) return 4;
    if (((kind === 4) && (field === 7))) return 2;
    if (((kind === 6) && (field === 6))) return 25;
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
      case 12:
        return ((which === 0) ? 560 : ((which === 1) ? 560 : 1520));
      case 13:
        return ((which === 0) ? 690 : ((which === 1) ? 700 : 990));
      case 14:
        return ((which === 0) ? 690 : ((which === 1) ? 700 : 990));
      case 15:
        return ((which === 0) ? 610 : ((which === 1) ? 610 : 914));
      case 16:
        return ((which === 0) ? 500 : ((which === 1) ? 420 : 1000));
      case 17:
        return ((which === 0) ? 900 : ((which === 1) ? 320 : 1900));
      case 18:
        return ((which === 0) ? 850 : ((which === 1) ? 850 : 850));
      case 19:
        return ((which === 0) ? 480 : ((which === 1) ? 520 : 900));
      case 20:
        return ((which === 0) ? 1100 : ((which === 1) ? 600 : 420));
      case 21:
        return ((which === 0) ? 1500 : ((which === 1) ? 420 : 1200));
      case 22:
        return ((which === 0) ? 400 : ((which === 1) ? 400 : 1600));
      case 23:
        return ((which === 0) ? 500 : ((which === 1) ? 500 : 1300));
      case 24:
        return ((which === 0) ? 2000 : ((which === 1) ? 1400 : 12));
      default:
        return 1000;
    }
  },
};

export const HBServices = {
  ELECTRIC: 1,
  PLUMBING: 2,
  WORKING: 0,
  READY: 1,
  CHANGED: 2,
  NO_HOUSE: -1,
  NO_ROOMS: -2,
  NO_FIXTURES: -3,
  NO_PANEL: -4,
  NO_HEATER: -5,
  FULL: -6,
  TOO_BIG: -7,
  Z_OUTLET: 400,
  Z_COUNTER: 1120,
  Z_SWITCH: 1150,
  Z_PANEL: 1500,
  Z_RANGE: 200,
  APART: 3350,
  REACH: 1675,
  WALL_COUNTS: 610,
  PER_CIRCUIT: 10,
  LANE_COLD: -40,
  LANE_HOT: -90,
  DRAIN_TOP: -140,
  MAIN: 22,
  BRANCH: 16,
  SLOPE: 20,
  MAXL: 8,
  MAXN: 400,
  MAXE: 500,
  MAXW: 260,
  MAXO: 320,
  MAXV: 24,
  MAXR: 130,
  MAXU: 260,
  MAXD: 300,
  MAXT: 900,
  MAXB: 48,
  MAXC: 48,
  MAXS: 24,
  MAXA: 1000,
  WHAT: 0,
  CLEAR: 1,
  PH: 2,
  I: 3,
  J: 4,
  REV: 5,
  BASE: 6,
  NL: 7,
  NN: 8,
  NE: 9,
  NW: 10,
  NO: 11,
  NV: 12,
  NR: 13,
  NU: 14,
  ND: 15,
  NOUT: 16,
  NOLD: 17,
  NC: 18,
  NS: 19,
  PX: 20,
  PY: 21,
  SEG0: 22,
  RET: 23,
  DL: 24,
  RE: 25,
  RS: 26,
  DBIT: 27,
  RLO: 28,
  RHI: 29,
  RSIZE: 30,
  NB: 31,
  QE: 32,
  QS: 33,
  UE: 34,
  US: 35,
  BEST: 36,
  TX: 37,
  TY: 38,
  CK: 39,
  CHALF: 40,
  CMODE: 41,
  AX: 42,
  AY: 43,
  HEAT: 45,
  PANEL: 46,
  LOOSE: 47,
  PASS: 48,
  ZR: 49,
  FALL: 50,
  PUTS: 51,
  GONE: 52,
  SENT: 53,
  RAWS: 54,
  ROOFS: 56,
  SERVED: 57,
  KP: 58,
  WAY: 59,
  NET: 61,
  SEED: 62,
  COL_RET: 63,
  XE: 65,
  XS: 66,
  XH: 67,
  OFFC: 68,
  STATE: 69,
  TIGHT: 70,
  KEPT: 71,
  META: 80,
  LV: 80,
  LS: 10,
  L_REC: 0,
  L_ID: 1,
  L_Z: 2,
  L_H: 3,
  L_GAP: 4,
  L_N0: 5,
  L_N1: 6,
  L_E0: 7,
  L_E1: 8,
  L_DEPTH: 9,
  WA: 160,
  WS: 6,
  W_REC: 0,
  W_LV: 1,
  W_O0: 2,
  W_O1: 3,
  W_A: 4,
  W_B: 5,
  OP: 1720,
  OS: 6,
  O_REC: 0,
  O_S0: 1,
  O_S1: 2,
  O_Z0: 3,
  O_Z1: 4,
  O_TYPE: 5,
  VO: 3640,
  VS: 5,
  NO_: 3760,
  NSZ: 6,
  N_X: 0,
  N_Y: 1,
  N_DIST: 2,
  N_PREV: 3,
  N_DONE: 4,
  N_HOP: 5,
  ED: 6160,
  ES: 14,
  E_A: 0,
  E_B: 1,
  E_W: 2,
  E_L: 3,
  E_S0: 4,
  E_S1: 5,
  E_OK: 6,
  E_CA: 7,
  E_CB: 8,
  E_DA: 9,
  E_DB: 10,
  E_HALF: 11,
  E_TOP: 12,
  HA: 13160,
  HSZ: 3,
  H_NEXT: 0,
  H_ROOM: 1,
  H_U: 2,
  RO: 16160,
  RSZ: 8,
  R_START: 0,
  R_LEN: 1,
  R_LV: 2,
  R_AREA: 3,
  R_HAS: 4,
  R_DOORS: 5,
  R_KIND: 6,
  R_SW: 7,
  FU: 17200,
  FS: 16,
  F_REC: 0,
  F_LV: 1,
  F_ROOM: 2,
  F_H: 3,
  F_S: 4,
  F_S0: 5,
  F_S1: 6,
  F_GAP: 7,
  F_TYPE: 8,
  F_SIN: 9,
  F_X: 10,
  F_Y: 11,
  F_HAVE: 12,
  F_VENT: 13,
  F_CL: 14,
  F_ROT: 15,
  DE: 21360,
  DS: 14,
  D_TYPE: 0,
  D_LV: 1,
  D_H: 2,
  D_S: 3,
  D_X: 4,
  D_Y: 5,
  D_Z: 6,
  D_ZIN: 7,
  D_GROUP: 8,
  D_OWN: 9,
  D_ROOM: 10,
  D_C: 11,
  D_UP: 12,
  OU: 25560,
  OSZ: 12,
  BR: 36360,
  CI: 36456,
  CSZ: 4,
  C_NO: 0,
  C_LV: 1,
  C_ROOT: 2,
  C_GROUP: 3,
  ST: 36648,
  SSZ: 6,
  S_LV: 0,
  S_E: 1,
  S_S: 2,
  S_Z: 3,
  S_DONE: 4,
  S_TO: 5,
  CO: 36792,
  OL: 36824,
  OLZ: 3,
  SIZE: 39824,
  CEIL: 1,
  DECK: 2,
  FAR: 1000000000,
  STAIR: 30,
  K_ROOM: 0,
  K_KITCHEN: 1,
  K_BATH: 2,
  K_HALL: 3,
  K_CLOSET: 4,
  G_KITCHEN: 0,
  G_RANGE: 1,
  G_HEATER: 2,
  G_DRYER: 3,
  G_BATH: 4,
  G_LIGHT: 5,
  G_ROOM: 6,
  GROUPS: 7,
  G_PANEL: 8,
  COL_STACK: 0,
  COL_WATER: 1,
  COL_CABLE: 2,
  TO_ISLAND: 400,
  LOST: -9,
  COLD: 0,
  HOT: 1,
  P_LEVELS: 0,
  P_READ: 1,
  P_OPENINGS: 2,
  P_ENDS: 3,
  P_EDGES: 4,
  P_USABLE: 5,
  P_TURN: 6,
  P_ROOMS: 7,
  P_FURN: 8,
  P_KIND: 9,
  P_DEVICES: 10,
  P_OUTLETS: 11,
  P_SPECIAL: 12,
  P_SWITCH: 13,
  P_ROOMSWITCH: 14,
  P_LIGHT: 15,
  P_PANEL: 16,
  P_CIRCUITS: 17,
  P_WIRECOLS: 18,
  P_WIRETREE: 19,
  P_CABLE: 20,
  P_WIREUP: 21,
  P_HEATER: 30,
  P_FIXTURE: 31,
  P_CLUSTER: 32,
  P_STACKTREE: 33,
  P_DRAIN: 34,
  P_EXIT: 35,
  P_VENT: 36,
  P_WATERCOLS: 37,
  P_ENTRY: 38,
  P_NET: 39,
  P_NETDRAW: 40,
  P_TREE: 50,
  P_COLUMN: 51,
  P_MATCH: 60,
  New() {
    return new Int32Array(39824);
  },
  Text(code) {
    switch (code) {
      case (-1):
        return "there are no walls yet";
      case (-2):
        return "no closed room yet; close the walls first";
      case (-3):
        return "nothing uses water yet; place a sink, toilet, shower or bath first";
      case (-4):
        return "no free stretch of wall for the panel; place one by hand";
      case (-5):
        return "no free spot for a water heater; place one by hand";
      case (-6):
        return "the house has too many parts to add this";
      case (-7):
        return "the house is too big for this";
      case 2:
        return "the house changed meanwhile, try again";
      default:
        return "";
    }
  },
  Summary(w) {
    let wires = (w[0] === 1);
    if ((w[1] !== 0)) {
      if ((w[17] === 0)) return "There was nothing drawn to take out.";
      return (((wires ? "Drawn wiring" : "Drawn pipes")) + " taken out. What was placed by hand stays.");
    }
    let s;
    if (wires) s = (((((((("Wiring drawn: " + HBServices.Many(HBServices.Outs(w, 1), "outlet")) + ", ") + HBServices.Many(HBServices.Outs(w, 2), "switch")) + ", ") + HBServices.Many(HBServices.Outs(w, 3), "light")) + ", ") + HBServices.Many(w[18], "circuit")) + ".");
    else if (((w[57] === 0) && (w[47] === 0))) s = "Every fixture has its pipes already.";
    else s = (((("Pipes drawn to " + HBServices.Many(w[57], "fixture")) + ", ") + HBServices.Many(w[56], "vent")) + " through the roof.");
    if ((w[71] > 0)) s = (((s + " ") + HBServices.Many(w[71], "part")) + " placed by hand kept.");
    if (((w[47] > 0) && !wires)) s = (((s + " ") + HBServices.Many(w[47], "fixture")) + " could not be reached.");
    else if ((w[47] > 0)) s = (((s + " ") + HBServices.Num(w[47])) + " could not be wired.");
    if (((w[51] + w[52] | 0) === 0)) s = (s + " Nothing had to change.");
    return (s + " A picture for learning, not a design to build from.");
  },
  Loose(w) {
    return w[47];
  },
  Changes(w) {
    return (w[51] + w[52] | 0);
  },
  Outs(w, type) {
    let n = 0;
    for (let i = 0; (i < w[16]); i++) if (((w[(25560 + Math.imul(i, 12) | 0)] === 7) && (w[(((25560 + Math.imul(i, 12) | 0) + 9 | 0) - 1 | 0)] === type))) n++;
    return n;
  },
  Many(n, word) {
    return (((HBServices.Num(n) + " ") + word) + (((n === 1) ? "" : ((word === "switch") ? "es" : "s"))));
  },
  Num(n) {
    let digits = "0123456789", s = "";
    if ((n === 0)) return "0";
    while ((n > 0)) {
      s = (digits[(n % 10 | 0)] + s);
      n = (n / 10 | 0);
    }
    return s;
  },
  Begin(t, w, what, clear) {
    for (let i = 0; (i < 80); i++) w[i] = 0;
    w[0] = what;
    w[1] = clear;
    w[5] = t[2];
    w[6] = t[5];
    w[2] = 0;
  },
  Step(t, w, budget) {
    if ((w[69] !== 0)) return w[69];
    if (((t[2] !== w[5]) || (t[5] !== w[6]))) {
      w[69] = 2;
      return 2;
    }
    let used = 0;
    while (((used < budget) && (w[69] === 0))) {
      let ph = w[2];
      if ((ph < 10)) used = (used + HBServices.Survey(t, w, ph) | 0);
      else if ((ph < 30)) used = (used + HBServices.Wire(t, w, ph) | 0);
      else if ((ph < 50)) used = (used + HBServices.Pipe(t, w, ph) | 0);
      else if ((ph === 50)) used = (used + HBServices.TreeStep(w) | 0);
      else if ((ph === 51)) used = (used + HBServices.ColumnStep(t, w) | 0);
      else used = (used + HBServices.Match(t, w) | 0);
    }
    return w[69];
  },
  NextBatch(w, ops) {
    ops[0] = 0;
    let room = (((ops.length - 1 | 0)) / 13 | 0);
    while (((ops[0] < room) && (w[53] < (w[17] + w[16] | 0)))) {
      let i = w[53];
      w[53] = (i + 1 | 0);
      if ((i < w[17])) {
        if ((w[((36824 + Math.imul(i, 3) | 0) + 2 | 0)] === 0)) HBEdit.Add(ops, 2, w[(36824 + Math.imul(i, 3) | 0)], 0, 0);
        continue;
      }
      let o = (25560 + Math.imul(((i - w[17] | 0)), 12) | 0);
      if ((w[(o + 11 | 0)] < 0)) continue;
      let r = HBEdit.Add(ops, 1, w[(o + 11 | 0)], w[o], w[(o + 1 | 0)]);
      for (let f = 0; (f < 9); f++) ops[((r + 3 | 0) + f | 0)] = w[((o + 2 | 0) + f | 0)];
    }
    return ops[0];
  },
  Go(w, phase) {
    w[2] = phase;
    w[3] = 0;
    w[4] = 0;
  },
  Stop(w, code) {
    w[69] = code;
    return 1;
  },
  Match(t, w) {
    let i = w[3];
    if ((((w[4] === 0) && (i === 0)) && (w[1] !== 0))) w[16] = 0;
    if ((i >= w[16])) {
      w[3] = 0;
      w[4] = (w[4] + 1 | 0);
      if ((w[4] < 2)) return 1;
      w[52] = 0;
      w[51] = 0;
      for (let k = 0; (k < w[17]); k++) if ((w[((36824 + Math.imul(k, 3) | 0) + 2 | 0)] === 0)) w[52] = (w[52] + 1 | 0);
      let fresh = 0;
      for (let k = 0; (k < w[16]); k++) {
        let s = w[((25560 + Math.imul(k, 12) | 0) + 11 | 0)];
        if ((s >= 0)) w[51] = (w[51] + 1 | 0);
        if ((s === 0)) fresh++;
      }
      w[53] = 0;
      w[69] = ((((t[0] - w[52] | 0) + fresh | 0) > HBStore.Capacity(t)) ? (-6) : 1);
      return (w[16] + w[17] | 0);
    }
    w[3] = (i + 1 | 0);
    let q = (25560 + Math.imul(i, 12) | 0);
    if ((w[(q + 11 | 0)] < 0)) return 1;
    for (let k = 0; (k < w[17]); k++) {
      let a = (36824 + Math.imul(k, 3) | 0), o = w[(a + 1 | 0)];
      if (((w[(a + 2 | 0)] !== 0) || (t[(o + 1 | 0)] !== w[q]))) continue;
      if ((w[4] === 0)) {
        let same = (t[(o + 2 | 0)] === w[(q + 1 | 0)]);
        for (let c = 0; ((c < 9) && same); c++) if ((t[((o + 3 | 0) + c | 0)] !== w[((q + 2 | 0) + c | 0)])) same = false;
        if (!same) continue;
        w[(q + 11 | 0)] = (-1);
      }
      else w[(q + 11 | 0)] = w[a];
      w[(a + 2 | 0)] = 1;
      return (5 + k | 0);
    }
    return (5 + w[17] | 0);
  },
  Survey(t, w, ph) {
    let i = w[3];
    if ((ph === 0)) {
      let end = HBStore.At(t[0]);
      for (let o = 8; (o < end); o = (o + 12 | 0)) {
        if ((t[(o + 1 | 0)] !== 1)) continue;
        if ((w[7] >= 8)) return HBServices.Stop(w, (-7));
        let k = w[7];
        while (((k > 0) && (w[((80 + Math.imul(((k - 1 | 0)), 10) | 0) + 2 | 0)] > t[(o + 3 | 0)]))) {
          for (let c = 0; (c < 10); c++) w[((80 + Math.imul(k, 10) | 0) + c | 0)] = w[((80 + Math.imul(((k - 1 | 0)), 10) | 0) + c | 0)];
          k--;
        }
        let l = (80 + Math.imul(k, 10) | 0);
        w[(l + 0 | 0)] = o;
        w[(l + 1 | 0)] = t[o];
        w[(l + 2 | 0)] = t[(o + 3 | 0)];
        w[(l + 3 | 0)] = t[(o + 4 | 0)];
        w[(l + 9 | 0)] = t[(o + 5 | 0)];
        w[7] = (w[7] + 1 | 0);
      }
      for (let k = 0; (k < w[7]); k++) w[((80 + Math.imul(k, 10) | 0) + 4 | 0)] = (((k + 1 | 0) < w[7]) ? ((w[((80 + Math.imul(((k + 1 | 0)), 10) | 0) + 2 | 0)] - w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] | 0) - w[((80 + Math.imul(k, 10) | 0) + 3 | 0)] | 0) : 300);
      HBServices.Go(w, 1);
      return 100;
    }
    if ((ph === 1)) {
      if ((i >= t[0])) {
        if ((w[1] !== 0)) {
          HBServices.Go(w, 60);
          return 1;
        }
        if ((w[10] === 0)) return HBServices.Stop(w, (-1));
        HBServices.Go(w, 2);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Read(t, w, HBStore.At(i));
    }
    if ((ph === 2)) {
      if ((i >= w[10])) {
        HBServices.Go(w, 3);
        w[85] = 0;
        w[87] = 0;
        return 1;
      }
      w[3] = (i + 1 | 0);
      let wall = (160 + Math.imul(i, 6) | 0), id = t[w[(wall + 0 | 0)]];
      w[(wall + 2 | 0)] = w[11];
      for (let k = 0; (k < w[54]); k++) {
        let o = w[(25560 + k | 0)];
        if ((t[(o + 3 | 0)] !== id)) continue;
        let q = (1720 + Math.imul(w[11], 6) | 0);
        w[(q + 0 | 0)] = o;
        w[(q + 1 | 0)] = t[(o + 4 | 0)];
        w[(q + 2 | 0)] = (t[(o + 4 | 0)] + t[(o + 5 | 0)] | 0);
        w[(q + 3 | 0)] = t[(o + 7 | 0)];
        w[(q + 4 | 0)] = (t[(o + 7 | 0)] + t[(o + 6 | 0)] | 0);
        w[(q + 5 | 0)] = t[(o + 8 | 0)];
        w[11] = (w[11] + 1 | 0);
      }
      w[(wall + 3 | 0)] = w[11];
      return (5 + w[54] | 0);
    }
    if (((ph === 3) || (ph === 4))) {
      let j = w[4];
      if ((j >= w[10])) {
        w[4] = 0;
        if ((ph === 3)) {
          w[2] = 4;
          return 1;
        }
        w[((80 + Math.imul(i, 10) | 0) + 6 | 0)] = w[8];
        w[((80 + Math.imul(i, 10) | 0) + 8 | 0)] = w[9];
        if (((i + 1 | 0) >= w[7])) {
          HBServices.Go(w, 5);
          return 1;
        }
        w[((80 + Math.imul(((i + 1 | 0)), 10) | 0) + 5 | 0)] = w[8];
        w[((80 + Math.imul(((i + 1 | 0)), 10) | 0) + 7 | 0)] = w[9];
        w[3] = (i + 1 | 0);
        w[2] = 3;
        return 1;
      }
      w[4] = (j + 1 | 0);
      let wr = (160 + Math.imul(j, 6) | 0);
      if ((w[(wr + 1 | 0)] !== i)) return 1;
      if ((ph === 4)) return HBServices.Split(t, w, j);
      let o = w[(wr + 0 | 0)];
      w[(wr + 4 | 0)] = HBServices.Node(w, i, t[(o + 3 | 0)], t[(o + 4 | 0)]);
      w[(wr + 5 | 0)] = HBServices.Node(w, i, t[(o + 5 | 0)], t[(o + 6 | 0)]);
      return (Math.imul(2, ((w[8] - w[((80 + Math.imul(i, 10) | 0) + 5 | 0)] | 0))) + 5 | 0);
    }
    if ((ph === 5)) {
      if ((i >= w[9])) {
        HBServices.Go(w, 6);
        return 1;
      }
      w[3] = (i + 1 | 0);
      let e = (6160 + Math.imul(i, 14) | 0), a = (3760 + Math.imul(w[(e + 0 | 0)], 6) | 0), b = (3760 + Math.imul(w[(e + 1 | 0)], 6) | 0), lv = w[(e + 3 | 0)], ok = 0;
      if (((w[(e + 12 | 0)] >= (w[((80 + Math.imul(lv, 10) | 0) + 3 | 0)] - 150 | 0)) && !HBServices.InHole(w, (lv + 1 | 0), w[a], w[(a + 1 | 0)], w[b], w[(b + 1 | 0)]))) ok = (ok + 1 | 0);
      if (!HBServices.InHole(w, lv, w[a], w[(a + 1 | 0)], w[b], w[(b + 1 | 0)])) ok = (ok + 2 | 0);
      w[(e + 6 | 0)] = ok;
      return (10 + Math.imul(w[12], 4) | 0);
    }
    if ((ph === 6)) {
      if ((i >= Math.imul(2, w[9]))) {
        HBServices.Go(w, 7);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Turn(w, i);
    }
    if ((ph === 7)) {
      if ((i >= Math.imul(2, w[9]))) {
        HBServices.Go(w, 8);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return ((w[((13160 + Math.imul(i, 3) | 0) + 1 | 0)] === (-2)) ? HBServices.Trace(w, i) : 1);
    }
    if ((ph === 8)) {
      if ((i >= w[14])) {
        HBServices.Go(w, 9);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Attach(t, w, i);
    }
    if ((i >= w[13])) {
      if ((w[13] === 0)) return HBServices.Stop(w, (-2));
      HBServices.Go(w, ((w[0] === 1) ? 10 : 31));
      w[36] = 1000000000;
      w[32] = (-1);
      w[45] = (-1);
      return 1;
    }
    w[3] = (i + 1 | 0);
    return HBServices.Kind(w, i);
  },
  LevelIndex(w, id) {
    for (let k = 0; (k < w[7]); k++) if ((w[((80 + Math.imul(k, 10) | 0) + 1 | 0)] === id)) return k;
    return (-1);
  },
  Read(t, w, o) {
    let kind = t[(o + 1 | 0)];
    let auto = ((t[(o + 11 | 0)] === 1) && ((((kind === 7) || (kind === 8)) || (kind === 6))));
    if ((auto && (((w[0] === 1)) === ((kind === 7))))) {
      if ((w[17] >= 1000)) return HBServices.Stop(w, (-7));
      let a = (36824 + Math.imul(w[17], 3) | 0);
      w[a] = t[o];
      w[(a + 1 | 0)] = o;
      w[(a + 2 | 0)] = 0;
      w[17] = (w[17] + 1 | 0);
      return 4;
    }
    if ((kind === (((w[0] === 1) ? 7 : 8)))) w[71] = (w[71] + 1 | 0);
    if (((w[1] !== 0) || (kind === 1))) return 2;
    let lv = HBServices.LevelIndex(w, t[(o + 2 | 0)]);
    if ((lv < 0)) return 2;
    if ((kind === 2)) {
      if ((w[10] >= 260)) return HBServices.Stop(w, (-7));
      w[((160 + Math.imul(w[10], 6) | 0) + 0 | 0)] = o;
      w[((160 + Math.imul(w[10], 6) | 0) + 1 | 0)] = lv;
      w[10] = (w[10] + 1 | 0);
    }
    else if ((kind === 3)) {
      if ((w[54] >= 320)) return HBServices.Stop(w, (-7));
      w[(25560 + w[54] | 0)] = o;
      w[54] = (w[54] + 1 | 0);
    }
    else if (((kind === 4) && (t[(o + 7 | 0)] === 1))) {
      if ((w[12] >= 24)) return HBServices.Stop(w, (-7));
      let v = (3640 + Math.imul(w[12], 5) | 0);
      w[v] = lv;
      w[(v + 1 | 0)] = t[(o + 3 | 0)];
      w[(v + 2 | 0)] = t[(o + 4 | 0)];
      w[(v + 3 | 0)] = t[(o + 5 | 0)];
      w[(v + 4 | 0)] = t[(o + 6 | 0)];
      w[12] = (w[12] + 1 | 0);
    }
    else if (((kind === 6) || (kind === 5))) {
      if ((w[14] >= 260)) return HBServices.Stop(w, (-7));
      let f = (17200 + Math.imul(w[14], 16) | 0);
      for (let c = 0; (c < 16); c++) w[(f + c | 0)] = 0;
      w[(f + 0 | 0)] = o;
      w[(f + 1 | 0)] = lv;
      w[(f + 10 | 0)] = t[(o + 3 | 0)];
      w[(f + 11 | 0)] = t[(o + 4 | 0)];
      w[(f + 8 | 0)] = ((kind === 5) ? 30 : t[(o + 6 | 0)]);
      w[(f + 15 | 0)] = t[(o + (((kind === 5) ? 5 : 5)) | 0)];
      if ((kind === 5)) {
        let run = (t[(o + 7 | 0)] * 0.5);
        w[(f + 10 | 0)] = HBGrid.Round((t[(o + 3 | 0)] + (run * HBStore.Cos(w[(f + 15 | 0)]))));
        w[(f + 11 | 0)] = HBGrid.Round((t[(o + 4 | 0)] + (run * HBStore.Sin(w[(f + 15 | 0)]))));
      }
      w[14] = (w[14] + 1 | 0);
    }
    else if (((kind === 7) && (t[(o + 9 | 0)] !== 0))) {
      if ((w[15] >= 300)) return HBServices.Stop(w, (-7));
      let d = (21360 + Math.imul(w[15], 14) | 0);
      w[(d + 0 | 0)] = t[(o + 9 | 0)];
      w[(d + 1 | 0)] = lv;
      w[(d + 9 | 0)] = o;
      w[(d + 4 | 0)] = t[(o + 6 | 0)];
      w[(d + 5 | 0)] = t[(o + 7 | 0)];
      w[(d + 6 | 0)] = t[(o + 5 | 0)];
      w[(d + 7 | 0)] = t[(o + 8 | 0)];
      w[(d + 2 | 0)] = (-1);
      w[(d + 3 | 0)] = 0;
      w[(d + 10 | 0)] = (-1);
      w[(d + 11 | 0)] = (-1);
      w[(d + 12 | 0)] = (-1);
      w[(d + 8 | 0)] = (-1);
      w[15] = (w[15] + 1 | 0);
    }
    return 6;
  },
  Node(w, lv, x, y) {
    for (let n = w[((80 + Math.imul(lv, 10) | 0) + 5 | 0)]; (n < w[8]); n++) {
      let dx = (w[(3760 + Math.imul(n, 6) | 0)] - x), dy = (w[((3760 + Math.imul(n, 6) | 0) + 1 | 0)] - y);
      if ((((dx * dx) + (dy * dy)) <= 5625)) return n;
    }
    if ((w[8] >= 400)) {
      w[69] = (-7);
      return 0;
    }
    let q = (3760 + Math.imul(w[8], 6) | 0);
    w[q] = HBGrid.Round(x);
    w[(q + 1 | 0)] = HBGrid.Round(y);
    w[8] = (w[8] + 1 | 0);
    return (w[8] - 1 | 0);
  },
  Joint(w, s, node) {
    let n = w[31];
    for (let k = 0; (k < n); k++) if ((w[((36360 + Math.imul(k, 2) | 0) + 1 | 0)] === node)) return;
    if ((n >= 48)) {
      w[69] = (-7);
      return;
    }
    while (((n > 0) && (w[((36360 + Math.imul(n, 2) | 0) - 2 | 0)] > s))) {
      w[(36360 + Math.imul(n, 2) | 0)] = w[((36360 + Math.imul(n, 2) | 0) - 2 | 0)];
      w[((36360 + Math.imul(n, 2) | 0) + 1 | 0)] = w[((36360 + Math.imul(n, 2) | 0) - 1 | 0)];
      n--;
    }
    w[(36360 + Math.imul(n, 2) | 0)] = s;
    w[((36360 + Math.imul(n, 2) | 0) + 1 | 0)] = node;
    w[31] = (w[31] + 1 | 0);
  },
  Split(t, w, j) {
    let wr = (160 + Math.imul(j, 6) | 0), o = w[(wr + 0 | 0)], lv = w[(wr + 1 | 0)], a = w[(wr + 4 | 0)], b = w[(wr + 5 | 0)];
    if ((a === b)) return 3;
    let len = HBStore.WallLength(t, o), x = t[(o + 3 | 0)], y = t[(o + 4 | 0)], ux = (((t[(o + 5 | 0)] - x)) / len), uy = (((t[(o + 6 | 0)] - y)) / len);
    let whole = HBGrid.Round(len);
    let reach = Math.max(60, ((t[(o + 8 | 0)] * 0.5) + 10));
    w[31] = 0;
    HBServices.Joint(w, 0, a);
    HBServices.Joint(w, whole, b);
    for (let k = 0; (k < w[10]); k++) {
      let q = (160 + Math.imul(k, 6) | 0);
      if (((k === j) || (w[(q + 1 | 0)] !== lv))) continue;
      let met = false;
      for (let side = 0; (side < 2); side++) {
        let n = w[((q + 4 | 0) + side | 0)];
        if (((n === a) || (n === b))) {
          met = true;
          continue;
        }
        let px = (w[(3760 + Math.imul(n, 6) | 0)] - x), py = (w[((3760 + Math.imul(n, 6) | 0) + 1 | 0)] - y), s = ((px * ux) + (py * uy)), off = ((ux * py) - (uy * px));
        if (((((off > reach) || (off < (-reach))) || (s < (-reach))) || (s > (len + reach)))) continue;
        met = true;
        let at = HBGrid.Round(((s < 1) ? 1 : ((s > (len - 1)) ? (len - 1) : s)));
        if (((s > 60) && (s < (len - 60)))) {
          w[(3760 + Math.imul(n, 6) | 0)] = HBGrid.Round((x + (s * ux)));
          w[((3760 + Math.imul(n, 6) | 0) + 1 | 0)] = HBGrid.Round((y + (s * uy)));
        }
        HBServices.Joint(w, at, n);
      }
      if (met) continue;
      let p = w[(q + 0 | 0)];
      let bx = (t[(p + 3 | 0)] - x), by = (t[(p + 4 | 0)] - y), vx = (t[(p + 5 | 0)] - t[(p + 3 | 0)] | 0), vy = (t[(p + 6 | 0)] - t[(p + 4 | 0)] | 0);
      let den = ((ux * vy) - (uy * vx));
      if (((den < 1) && (den > (-1)))) continue;
      let cut = ((((bx * vy) - (by * vx))) / den), v = ((((bx * uy) - (by * ux))) / den);
      if (((((cut > 60) && (cut < (len - 60))) && (v > 0)) && (v < 1))) HBServices.Joint(w, HBGrid.Round(cut), HBServices.Node(w, lv, (x + (cut * ux)), (y + (cut * uy))));
    }
    for (let k = 1; (k < w[31]); k++) {
      if ((w[9] >= 500)) return HBServices.Stop(w, (-7));
      let e = w[9], g = (6160 + Math.imul(e, 14) | 0);
      w[(g + 0 | 0)] = w[((36360 + Math.imul(k, 2) | 0) - 1 | 0)];
      w[(g + 1 | 0)] = w[((36360 + Math.imul(k, 2) | 0) + 1 | 0)];
      w[(g + 2 | 0)] = j;
      w[(g + 3 | 0)] = lv;
      w[(g + 4 | 0)] = w[((36360 + Math.imul(k, 2) | 0) - 2 | 0)];
      w[(g + 5 | 0)] = Math.max(w[(36360 + Math.imul(k, 2) | 0)], (w[((36360 + Math.imul(k, 2) | 0) - 2 | 0)] + 1 | 0));
      w[(g + 11 | 0)] = (t[(o + 8 | 0)] / 2 | 0);
      w[(g + 12 | 0)] = t[(o + 7 | 0)];
      w[((13160 + Math.imul(Math.imul(2, e), 3) | 0) + 1 | 0)] = (-2);
      w[((13160 + Math.imul(((Math.imul(2, e) + 1 | 0)), 3) | 0) + 1 | 0)] = (-2);
      w[9] = (e + 1 | 0);
    }
    return (10 + Math.imul(6, w[10]) | 0);
  },
  InHole(w, lv, x0, y0, x1, y1) {
    for (let k = 0; (k < w[12]); k++) {
      let v = (3640 + Math.imul(k, 5) | 0);
      if ((w[v] !== lv)) continue;
      let a = 0, b = 1;
      let miss = false;
      for (let axis = 0; (axis < 2); axis++) {
        let lo = (w[((v + 1 | 0) + axis | 0)] + 60 | 0), hi = (w[((v + 3 | 0) + axis | 0)] - 60 | 0), from = ((axis === 0) ? x0 : y0), d = ((axis === 0) ? (x1 - x0) : (y1 - y0));
        if ((d === 0)) {
          if (((from <= lo) || (from >= hi))) miss = true;
          continue;
        }
        let p = (((lo - from)) / d), q = (((hi - from)) / d);
        a = Math.max(a, Math.min(p, q));
        b = Math.min(b, Math.max(p, q));
      }
      if ((!miss && (a < b))) return true;
    }
    return false;
  },
  From(w, h) {
    return w[((6160 + Math.imul((h / 2 | 0), 14) | 0) + ((((h % 2 | 0) === 0) ? 0 : 1)) | 0)];
  },
  To(w, h) {
    return w[((6160 + Math.imul((h / 2 | 0), 14) | 0) + ((((h % 2 | 0) === 0) ? 1 : 0)) | 0)];
  },
  Angle(dx, dy) {
    let p = (dy / ((Math.abs(dx) + Math.abs(dy))));
    return ((dx < 0) ? (2 - p) : ((dy < 0) ? (4 + p) : p));
  },
  Turn(w, h) {
    let v = HBServices.To(w, h), u = HBServices.From(w, h), lv = w[((6160 + Math.imul((h / 2 | 0), 14) | 0) + 3 | 0)], best = (-1);
    let x = w[(3760 + Math.imul(v, 6) | 0)], y = w[((3760 + Math.imul(v, 6) | 0) + 1 | 0)], back = HBServices.Angle((w[(3760 + Math.imul(u, 6) | 0)] - x), (w[((3760 + Math.imul(u, 6) | 0) + 1 | 0)] - y)), least = 9;
    let e0 = w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)], e1 = w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)];
    for (let e = e0; (e < e1); e++) for (let side = 0; (side < 2); side++) {
      let g = (Math.imul(2, e) + side | 0);
      if ((HBServices.From(w, g) !== v)) continue;
      let d = 4;
      if ((e !== (h / 2 | 0))) {
        let n = HBServices.To(w, g);
        d = (back - HBServices.Angle((w[(3760 + Math.imul(n, 6) | 0)] - x), (w[((3760 + Math.imul(n, 6) | 0) + 1 | 0)] - y)));
        if ((d <= 0)) d = (d + 4);
      }
      if ((d < least)) {
        least = d;
        best = g;
      }
    }
    w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)] = best;
    return (5 + Math.imul(((e1 - e0 | 0)), 3) | 0);
  },
  Trace(w, start) {
    let area = 0;
    let h = start, n = 0, u = 0;
    while (((n === 0) || (((h !== start) && (n < 1000))))) {
      let a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0), b = (3760 + Math.imul(HBServices.To(w, h), 6) | 0), e = (6160 + Math.imul((h / 2 | 0), 14) | 0);
      area = (area + ((((w[a] * w[(b + 1 | 0)]) - (w[b] * w[(a + 1 | 0)]))) * 0.5));
      w[((13160 + Math.imul(h, 3) | 0) + 2 | 0)] = u;
      w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)] = (-1);
      u = (u + (w[(e + 5 | 0)] - w[(e + 4 | 0)] | 0) | 0);
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
      n++;
    }
    if ((area < 400000)) return Math.imul(n, 6);
    if ((w[13] >= 130)) return HBServices.Stop(w, (-7));
    let r = w[13], q = (16160 + Math.imul(r, 8) | 0);
    w[(q + 0 | 0)] = start;
    w[(q + 1 | 0)] = u;
    w[(q + 2 | 0)] = w[((6160 + Math.imul((start / 2 | 0), 14) | 0) + 3 | 0)];
    w[(q + 3 | 0)] = HBGrid.Round((area / 100));
    w[(q + 4 | 0)] = 0;
    w[(q + 5 | 0)] = 0;
    w[(q + 6 | 0)] = 0;
    w[(q + 7 | 0)] = 0;
    for (let k = 0; (k < n); k++) {
      w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)] = r;
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
    }
    w[13] = (r + 1 | 0);
    return Math.imul(n, 8);
  },
  InRoom(w, r, x, y) {
    let start = w[((16160 + Math.imul(r, 8) | 0) + 0 | 0)], h = start;
    let on = false, first = true;
    while ((first || (h !== start))) {
      first = false;
      let a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0), b = (3760 + Math.imul(HBServices.To(w, h), 6) | 0);
      if (((((w[(a + 1 | 0)] > y)) !== ((w[(b + 1 | 0)] > y))) && (x < (w[a] + ((((y - w[(a + 1 | 0)])) * ((w[b] - w[a] | 0))) / ((w[(b + 1 | 0)] - w[(a + 1 | 0)] | 0))))))) on = !on;
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
    }
    return on;
  },
  RoomAt(w, lv, x, y) {
    for (let r = 0; (r < w[13]); r++) if (((w[((16160 + Math.imul(r, 8) | 0) + 2 | 0)] === lv) && HBServices.InRoom(w, r, x, y))) return r;
    return (-1);
  },
  Half(t, w, f, which) {
    let o = w[((17200 + Math.imul(f, 16) | 0) + 0 | 0)];
    if ((o < 0)) return (HBSchema.FurnitureSize(w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)], (1 - which | 0)) * 0.5);
    if ((w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)] === 30)) return (t[(o + (((which === 0) ? 7 : 6)) | 0)] * 0.5);
    return (t[(o + (((which === 0) ? 8 : 7)) | 0)] * 0.5);
  },
  UsesWater(type) {
    return (((((((type === 7) || (type === 8)) || (type === 9)) || (type === 10)) || (type === 13)) || (type === 15)) || (type === 12));
  },
  FaceX(w, h) {
    let a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0), b = (3760 + Math.imul(HBServices.To(w, h), 6) | 0);
    let dx = (w[b] - w[a] | 0), dy = (w[(b + 1 | 0)] - w[(a + 1 | 0)] | 0);
    return ((-dy) / Math.sqrt(((dx * dx) + (dy * dy))));
  },
  FaceY(w, h) {
    let a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0), b = (3760 + Math.imul(HBServices.To(w, h), 6) | 0);
    let dx = (w[b] - w[a] | 0), dy = (w[(b + 1 | 0)] - w[(a + 1 | 0)] | 0);
    return (dx / Math.sqrt(((dx * dx) + (dy * dy))));
  },
  Attach(t, w, f) {
    let q = (17200 + Math.imul(f, 16) | 0), lv = w[(q + 1 | 0)], type = w[(q + 8 | 0)], cost = (20 + Math.imul(w[13], 6) | 0);
    let room = HBServices.RoomAt(w, lv, w[(q + 10 | 0)], w[(q + 11 | 0)]);
    w[(q + 2 | 0)] = room;
    if ((room >= 0)) w[((16160 + Math.imul(room, 8) | 0) + 4 | 0)] = (w[((16160 + Math.imul(room, 8) | 0) + 4 | 0)] | ((1 << type)));
    let c = HBStore.Cos(w[(q + 15 | 0)]), s = HBStore.Sin(w[(q + 15 | 0)]), hd = HBServices.Half(t, w, f, 0), hw = HBServices.Half(t, w, f, 1), best = 1000000000;
    w[(q + 3 | 0)] = (-1);
    for (let h = Math.imul(2, w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)]); (h < Math.imul(2, w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)])); h++) {
      if (((room >= 0) && (w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)] !== room))) continue;
      let e = (6160 + Math.imul((h / 2 | 0), 14) | 0);
      if ((((w[(e + 6 | 0)] & 2)) === 0)) continue;
      cost = (cost + 20 | 0);
      let a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0);
      let nx = HBServices.FaceX(w, h), ny = HBServices.FaceY(w, h), ux = ny, uy = (-nx), len = (w[(e + 5 | 0)] - w[(e + 4 | 0)] | 0);
      let px = (w[(q + 10 | 0)] - w[a] | 0), py = (w[(q + 11 | 0)] - w[(a + 1 | 0)] | 0), along = ((px * ux) + (py * uy)), off = ((px * nx) + (py * ny));
      if ((off < 0)) continue;
      let front = ((c * nx) + (s * ny)), side = ((c * ux) + (s * uy));
      let gap = (((off - (hd * Math.abs(front))) - (hw * Math.abs(side))) - w[(e + 11 | 0)]), wide = ((hd * Math.abs(side)) + (hw * Math.abs(front)));
      let score = ((Math.abs(gap) + (((1 - front)) * 400)) + (((along < 0) ? (-along) : ((along > len) ? (along - len) : 0))));
      if ((len < 200)) score = (score + 300);
      if ((score >= best)) continue;
      best = score;
      w[(q + 3 | 0)] = h;
      w[(q + 7 | 0)] = HBGrid.Round(gap);
      let at = (((h % 2 | 0) === 0) ? (w[(e + 4 | 0)] + along) : (w[(e + 5 | 0)] - along));
      w[(q + 4 | 0)] = HBGrid.Round(at);
      w[(q + 5 | 0)] = HBGrid.Round((at - wide));
      w[(q + 6 | 0)] = HBGrid.Round((at + wide));
    }
    return cost;
  },
  Has(w, r, type) {
    return (((w[((16160 + Math.imul(r, 8) | 0) + 4 | 0)] & ((1 << type)))) !== 0);
  },
  Kind(w, r) {
    let q = (16160 + Math.imul(r, 8) | 0), start = w[(q + 0 | 0)], h = start, doors = 0, cost = 5;
    let first = true;
    while ((first || (h !== start))) {
      first = false;
      let e = (6160 + Math.imul((h / 2 | 0), 14) | 0), wr = (160 + Math.imul(w[(e + 2 | 0)], 6) | 0);
      for (let k = w[(wr + 2 | 0)]; (k < w[(wr + 3 | 0)]); k++) {
        let p = (1720 + Math.imul(k, 6) | 0), mid = (((w[(p + 1 | 0)] + w[(p + 2 | 0)] | 0)) / 2 | 0);
        if ((((w[(p + 5 | 0)] !== 3) && (mid >= w[(e + 4 | 0)])) && (mid < w[(e + 5 | 0)]))) doors++;
      }
      cost = (cost + (5 + Math.imul(4, ((w[(wr + 3 | 0)] - w[(wr + 2 | 0)] | 0))) | 0) | 0);
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
    }
    w[(q + 5 | 0)] = doors;
    let wet = ((HBServices.Has(w, r, 8) || HBServices.Has(w, r, 9)) || HBServices.Has(w, r, 10));
    let lived = (((((HBServices.Has(w, r, 0) || HBServices.Has(w, r, 3)) || HBServices.Has(w, r, 1)) || HBServices.Has(w, r, 4)) || HBServices.Has(w, r, 13)) || HBServices.Has(w, r, 21));
    let kind = 0;
    if (((HBServices.Has(w, r, 2) || HBServices.Has(w, r, 6)) || (((HBServices.Has(w, r, 7) && !wet) && HBServices.Has(w, r, 5))))) kind = 1;
    else if (wet) kind = 2;
    else if (lived) kind = 0;
    else if ((HBServices.Has(w, r, 30) || (doors >= 3))) kind = 3;
    else if ((w[(q + 3 | 0)] < 25000)) kind = 4;
    w[(q + 6 | 0)] = kind;
    return cost;
  },
  At(w, e, s) {
    let g = (6160 + Math.imul(e, 14) | 0), a = (3760 + Math.imul(w[(g + 0 | 0)], 6) | 0), b = (3760 + Math.imul(w[(g + 1 | 0)], 6) | 0);
    let k = (((s - w[(g + 4 | 0)] | 0)) / ((w[(g + 5 | 0)] - w[(g + 4 | 0)] | 0)));
    w[20] = HBGrid.Round((w[a] + (((w[b] - w[a] | 0)) * k)));
    w[21] = HBGrid.Round((w[(a + 1 | 0)] + (((w[(b + 1 | 0)] - w[(a + 1 | 0)] | 0)) * k)));
  },
  Along(w, e, x, y) {
    let g = (6160 + Math.imul(e, 14) | 0), a = (3760 + Math.imul(w[(g + 0 | 0)], 6) | 0), b = (3760 + Math.imul(w[(g + 1 | 0)], 6) | 0);
    let dx = (w[b] - w[a] | 0), dy = (w[(b + 1 | 0)] - w[(a + 1 | 0)] | 0), k = ((((((x - w[a])) * dx) + (((y - w[(a + 1 | 0)])) * dy))) / (((dx * dx) + (dy * dy))));
    if ((k < 0)) k = 0;
    if ((k > 1)) k = 1;
    return HBGrid.Round((w[(g + 4 | 0)] + (k * ((w[(g + 5 | 0)] - w[(g + 4 | 0)] | 0)))));
  },
  Keep(w, e, s, margin) {
    let g = (6160 + Math.imul(e, 14) | 0), lo = (w[(g + 4 | 0)] + margin | 0), hi = (w[(g + 5 | 0)] - margin | 0);
    return ((lo > hi) ? (((w[(g + 4 | 0)] + w[(g + 5 | 0)] | 0)) / 2 | 0) : ((s < lo) ? lo : ((s > hi) ? hi : s)));
  },
  Off(w, x, y) {
    let dx = (w[20] - x), dy = (w[21] - y);
    return Math.sqrt(((dx * dx) + (dy * dy)));
  },
  Free(w, e, lo, hi, z0, z1) {
    let wr = (160 + Math.imul(w[((6160 + Math.imul(e, 14) | 0) + 2 | 0)], 6) | 0);
    for (let k = w[(wr + 2 | 0)]; (k < w[(wr + 3 | 0)]); k++) {
      let p = (1720 + Math.imul(k, 6) | 0);
      if (((((w[(p + 1 | 0)] < hi) && (w[(p + 2 | 0)] > lo)) && (w[(p + 3 | 0)] < z1)) && (w[(p + 4 | 0)] > z0))) return false;
    }
    return true;
  },
  WayUp(w, e, s, z) {
    let g = (6160 + Math.imul(e, 14) | 0), lo = (w[(g + 4 | 0)] + 90 | 0), hi = (w[(g + 5 | 0)] - 90 | 0), top = w[(g + 12 | 0)];
    let left = true, right = true;
    for (let d = 0; ((d <= 2400) && ((left || right))); d = (d + 60 | 0)) {
      if (right) {
        if ((((s + d | 0) > hi) || !HBServices.Free(w, e, s, ((s + d | 0) + 20 | 0), (z - 25 | 0), (z + 25 | 0)))) right = false;
        else if (HBServices.Free(w, e, ((s + d | 0) - 20 | 0), ((s + d | 0) + 20 | 0), z, top)) return (s + d | 0);
      }
      if ((left && (d > 0))) {
        if ((((s - d | 0) < lo) || !HBServices.Free(w, e, ((s - d | 0) - 20 | 0), s, (z - 25 | 0), (z + 25 | 0)))) left = false;
        else if (HBServices.Free(w, e, ((s - d | 0) - 20 | 0), ((s - d | 0) + 20 | 0), z, top)) return (s - d | 0);
      }
    }
    return (-1);
  },
  Spot(t, w, h, half, deep, panel) {
    let r = w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)], e = (h / 2 | 0), g = (6160 + Math.imul(e, 14) | 0), pass = w[48], cost = 10;
    if (((r < 0) || (((w[(g + 6 | 0)] & 3)) !== 3))) return 1;
    let kind = w[((16160 + Math.imul(r, 8) | 0) + 6 | 0)], score = 0;
    let laundry = ((HBServices.Has(w, r, 13) || HBServices.Has(w, r, 14)) || HBServices.Has(w, r, 12));
    if ((panel !== 0)) {
      if (((kind === 2) || (((kind === 4) && (pass === 0))))) return 1;
      score = (laundry ? 0 : ((kind === 3) ? 800 : ((kind === 1) ? 1200 : 2000)));
      if ((w[((13160 + Math.imul(((((h % 2 | 0) === 0) ? (h + 1 | 0) : (h - 1 | 0))), 3) | 0) + 1 | 0)] >= 0)) score = (score + 1500 | 0);
    }
    else {
      score = (laundry ? 0 : ((kind === 4) ? 200 : ((kind === 1) ? 800 : ((kind === 2) ? 900 : ((kind === 3) ? 1500 : 3000)))));
      if ((w[((13160 + Math.imul(((((h % 2 | 0) === 0) ? (h + 1 | 0) : (h - 1 | 0))), 3) | 0) + 1 | 0)] >= 0)) score = (score + 300 | 0);
    }
    let nx = HBServices.FaceX(w, h), ny = HBServices.FaceY(w, h), ux = ny, uy = (-nx);
    let lo = ((w[(g + 4 | 0)] + half | 0) + 90 | 0), hi = ((w[(g + 5 | 0)] - half | 0) - 90 | 0);
    for (let s = lo; (s <= hi); s = (s + 100 | 0)) {
      let c = (score + (Math.min((s - lo | 0), (hi - s | 0)) / 10 | 0) | 0);
      if ((c >= w[36])) continue;
      cost = (cost + (12 + Math.imul(w[14], 3) | 0) | 0);
      if (!HBServices.Free(w, e, ((s - half | 0) - 40 | 0), ((s + half | 0) + 40 | 0), 0, w[(g + 12 | 0)])) continue;
      HBServices.At(w, e, s);
      let x = w[20], y = w[21], mx = (x + (nx * ((w[(g + 11 | 0)] + (deep * 0.5))))), my = (y + (ny * ((w[(g + 11 | 0)] + (deep * 0.5)))));
      let ok = true;
      for (let f = 0; (((f < w[14]) && ok) && (pass < 2)); f++) {
        let q = (17200 + Math.imul(f, 16) | 0);
        if ((((w[(q + 1 | 0)] !== 0) || (w[(q + 8 | 0)] === 24)) || (((panel !== 0) && (pass > 0))))) continue;
        let cs = HBStore.Cos(w[(q + 15 | 0)]), sn = HBStore.Sin(w[(q + 15 | 0)]), hd = HBServices.Half(t, w, f, 0), hw = HBServices.Half(t, w, f, 1), dx = (w[(q + 10 | 0)] - mx), dy = (w[(q + 11 | 0)] - my);
        let along = (((Math.abs(((dx * ux) + (dy * uy))) - (hd * Math.abs(((cs * ux) + (sn * uy))))) - (hw * Math.abs(((cs * uy) - (sn * ux))))) - half);
        let away = (((Math.abs(((dx * nx) + (dy * ny))) - (hd * Math.abs(((cs * nx) + (sn * ny))))) - (hw * Math.abs(((cs * ny) - (sn * nx))))) - (deep * 0.5));
        if (((along < 0) && (away < 0))) ok = false;
      }
      for (let k = 0; (((k < w[11]) && ok) && (pass === 0)); k++) {
        let p = (1720 + Math.imul(k, 6) | 0), o = w[(p + 0 | 0)];
        if (((w[(p + 5 | 0)] === 3) || (t[(o + 2 | 0)] !== w[81]))) continue;
        let wall = HBStore.Find(t, t[(o + 3 | 0)]);
        let len = HBStore.WallLength(t, wall), m = ((((w[(p + 1 | 0)] + w[(p + 2 | 0)] | 0)) * 0.5) / len);
        let dx = ((t[(wall + 3 | 0)] + (m * ((t[(wall + 5 | 0)] - t[(wall + 3 | 0)] | 0)))) - mx), dy = ((t[(wall + 4 | 0)] + (m * ((t[(wall + 6 | 0)] - t[(wall + 4 | 0)] | 0)))) - my);
        if ((((dx * dx) + (dy * dy)) < 810000)) ok = false;
      }
      for (let d = 0; (((d < w[15]) && ok) && (panel === 0)); d++) {
        let q = (21360 + Math.imul(d, 14) | 0);
        if (((w[(q + 0 | 0)] === 4) && (w[(q + 1 | 0)] === 0))) {
          let dx = (w[(q + 4 | 0)] - x), dy = (w[(q + 5 | 0)] - y);
          if ((((dx * dx) + (dy * dy)) < 810000)) ok = false;
        }
      }
      if (!ok) continue;
      if (((panel !== 0) && (w[7] > 1))) {
        let u = HBServices.Nearest(w, 1, x, y, 1);
        let above = false;
        if ((u >= 0)) {
          let us = HBServices.Along(w, u, x, y);
          HBServices.At(w, u, us);
          above = ((HBServices.Off(w, x, y) <= 60) && HBServices.Free(w, u, (us - 200 | 0), (us + 200 | 0), 0, w[((6160 + Math.imul(u, 14) | 0) + 12 | 0)]));
        }
        if (!above) c = (c + 1000 | 0);
        if ((c >= w[36])) continue;
      }
      w[36] = c;
      w[32] = e;
      w[33] = s;
      w[67] = h;
    }
    return cost;
  },
  Tree(w, lv, e, s, bit, ret) {
    w[24] = lv;
    w[25] = e;
    w[26] = s;
    w[27] = bit;
    w[23] = ret;
    w[2] = 50;
    for (let n = w[((80 + Math.imul(lv, 10) | 0) + 5 | 0)]; (n < w[((80 + Math.imul(lv, 10) | 0) + 6 | 0)]); n++) {
      let q = (3760 + Math.imul(n, 6) | 0);
      w[(q + 2 | 0)] = 1000000000;
      w[(q + 3 | 0)] = (-1);
      w[(q + 4 | 0)] = 0;
      w[(q + 5 | 0)] = 0;
    }
    let g = (6160 + Math.imul(e, 14) | 0), a = (3760 + Math.imul(w[(g + 0 | 0)], 6) | 0), b = (3760 + Math.imul(w[(g + 1 | 0)], 6) | 0);
    w[(a + 2 | 0)] = (s - w[(g + 4 | 0)] | 0);
    w[(a + 3 | 0)] = e;
    w[(b + 2 | 0)] = (w[(g + 5 | 0)] - s | 0);
    w[(b + 3 | 0)] = e;
  },
  TreeStep(w) {
    let lv = w[24], n0 = w[((80 + Math.imul(lv, 10) | 0) + 5 | 0)], n1 = w[((80 + Math.imul(lv, 10) | 0) + 6 | 0)], best = (-1), least = 1000000000;
    for (let n = n0; (n < n1); n++) {
      let q = (3760 + Math.imul(n, 6) | 0);
      if (((w[(q + 4 | 0)] === 0) && (w[(q + 2 | 0)] < least))) {
        least = w[(q + 2 | 0)];
        best = n;
      }
    }
    if ((best < 0)) return HBServices.Bridge(w, n0, n1);
    w[((3760 + Math.imul(best, 6) | 0) + 4 | 0)] = 1;
    let e0 = w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)], e1 = w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)], bit = w[27];
    for (let e = e0; (e < e1); e++) {
      let g = (6160 + Math.imul(e, 14) | 0), a = w[(g + 0 | 0)], b = w[(g + 1 | 0)];
      if (((((a !== best) && (b !== best))) || (((w[(g + 6 | 0)] & bit)) === 0))) continue;
      let o = (3760 + Math.imul((((a === best) ? b : a)), 6) | 0), d = ((least + w[(g + 5 | 0)] | 0) - w[(g + 4 | 0)] | 0);
      if ((d < w[(o + 2 | 0)])) {
        w[(o + 2 | 0)] = d;
        w[(o + 3 | 0)] = e;
      }
    }
    return ((5 + ((n1 - n0 | 0)) | 0) + Math.imul(2, ((e1 - e0 | 0))) | 0);
  },
  Bridge(w, n0, n1) {
    let from = (-1), to = (-1), lv = w[24], hole = ((w[27] === 1) ? (lv + 1 | 0) : lv), cost = 20;
    let least = 1E+18;
    for (let n = n0; (n < n1); n++) {
      let q = (3760 + Math.imul(n, 6) | 0);
      if ((w[(q + 4 | 0)] !== 0)) continue;
      for (let m = n0; (m < n1); m++) {
        let p = (3760 + Math.imul(m, 6) | 0);
        if ((w[(p + 4 | 0)] === 0)) continue;
        let dx = (w[p] - w[q] | 0), dy = (w[(p + 1 | 0)] - w[(q + 1 | 0)] | 0), d = ((dx * dx) + (dy * dy));
        cost = (cost + 3 | 0);
        if (((d >= least) || HBServices.InHole(w, hole, w[p], w[(p + 1 | 0)], w[q], w[(q + 1 | 0)]))) continue;
        cost = (cost + 30 | 0);
        if ((((HBServices.RoomAt(w, lv, (w[p] - (dx * 0.5)), (w[(p + 1 | 0)] - (dy * 0.5))) < 0) || (HBServices.RoomAt(w, lv, (w[p] - (dx * 0.2)), (w[(p + 1 | 0)] - (dy * 0.2))) < 0)) || (HBServices.RoomAt(w, lv, (w[p] - (dx * 0.8)), (w[(p + 1 | 0)] - (dy * 0.8))) < 0))) continue;
        least = d;
        from = m;
        to = n;
      }
    }
    if ((to < 0)) {
      w[2] = w[23];
      return cost;
    }
    w[((3760 + Math.imul(to, 6) | 0) + 2 | 0)] = (w[((3760 + Math.imul(from, 6) | 0) + 2 | 0)] + HBGrid.Round(Math.sqrt(least)) | 0);
    w[((3760 + Math.imul(to, 6) | 0) + 3 | 0)] = ((-2) - from | 0);
    return cost;
  },
  Dist(w, e, s) {
    let g = (6160 + Math.imul(e, 14) | 0);
    if ((w[(g + 3 | 0)] !== w[24])) return 1000000000;
    if ((e === w[25])) return ((s > w[26]) ? (s - w[26] | 0) : (w[26] - s | 0));
    if ((((w[(g + 6 | 0)] & w[27])) === 0)) return 1000000000;
    let a = w[((3760 + Math.imul(w[(g + 0 | 0)], 6) | 0) + 2 | 0)], b = w[((3760 + Math.imul(w[(g + 1 | 0)], 6) | 0) + 2 | 0)];
    if (((a >= 1000000000) && (b >= 1000000000))) return 1000000000;
    return Math.min(((a + s | 0) - w[(g + 4 | 0)] | 0), ((b + w[(g + 5 | 0)] | 0) - s | 0));
  },
  Uncover(w, at) {
    let lv = w[24];
    for (let e = w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)]; (e < w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)]); e++) {
      let g = (6160 + Math.imul(e, 14) | 0);
      w[(g + 7 | 0)] = w[(g + 4 | 0)];
      w[(g + 8 | 0)] = w[(g + 5 | 0)];
      w[(g + 9 | 0)] = 0;
      w[(g + 10 | 0)] = 0;
    }
    for (let n = w[((80 + Math.imul(lv, 10) | 0) + 5 | 0)]; (n < w[((80 + Math.imul(lv, 10) | 0) + 6 | 0)]); n++) w[((3760 + Math.imul(n, 6) | 0) + 5 | 0)] = 0;
    w[28] = at;
    w[29] = at;
    w[30] = 0;
    w[22] = w[16];
  },
  RootTo(w, s, size) {
    if ((s < w[28])) w[28] = s;
    if ((s > w[29])) w[29] = s;
    if ((size > w[30])) w[30] = size;
  },
  Tap(w, e, s, size) {
    let g = (6160 + Math.imul(e, 14) | 0);
    if ((e === w[25])) {
      HBServices.RootTo(w, s, size);
      return;
    }
    let a = w[(g + 0 | 0)], b = w[(g + 1 | 0)], n;
    if ((((w[((3760 + Math.imul(a, 6) | 0) + 2 | 0)] + s | 0) - w[(g + 4 | 0)] | 0) <= ((w[((3760 + Math.imul(b, 6) | 0) + 2 | 0)] + w[(g + 5 | 0)] | 0) - s | 0))) {
      n = a;
      if ((s > w[(g + 7 | 0)])) w[(g + 7 | 0)] = s;
      if ((size > w[(g + 9 | 0)])) w[(g + 9 | 0)] = size;
    }
    else {
      n = b;
      if ((s < w[(g + 8 | 0)])) w[(g + 8 | 0)] = s;
      if ((size > w[(g + 10 | 0)])) w[(g + 10 | 0)] = size;
    }
    for (let guard = 0; (guard < 400); guard++) {
      let q = (3760 + Math.imul(n, 6) | 0), pe = w[(q + 3 | 0)];
      if ((pe <= (-2))) {
        if ((size > w[(q + 5 | 0)])) w[(q + 5 | 0)] = size;
        n = ((-2) - pe | 0);
        continue;
      }
      let p = (6160 + Math.imul(pe, 14) | 0);
      if ((pe === w[25])) {
        HBServices.RootTo(w, ((w[(p + 0 | 0)] === n) ? w[(p + 4 | 0)] : w[(p + 5 | 0)]), size);
        return;
      }
      if ((w[(p + 1 | 0)] === n)) {
        if (((w[(p + 7 | 0)] === w[(p + 5 | 0)]) && (w[(p + 9 | 0)] >= size))) return;
        w[(p + 7 | 0)] = w[(p + 5 | 0)];
        if ((size > w[(p + 9 | 0)])) w[(p + 9 | 0)] = size;
        n = w[(p + 0 | 0)];
      }
      else {
        if (((w[(p + 8 | 0)] === w[(p + 4 | 0)]) && (w[(p + 10 | 0)] >= size))) return;
        w[(p + 8 | 0)] = w[(p + 4 | 0)];
        if ((size > w[(p + 10 | 0)])) w[(p + 10 | 0)] = size;
        n = w[(p + 1 | 0)];
      }
    }
  },
  Height(w, d) {
    return (w[49] + HBGrid.Round(((d * w[50]) / 1000)) | 0);
  },
  Draw(w, kind, type, size) {
    let lv = w[24];
    if (((w[28] < w[26]) && (w[28] < w[29]))) HBServices.Piece(w, lv, w[25], w[28], Math.min(w[26], w[29]), kind, type, ((size === 0) ? w[30] : size));
    if (((w[29] > w[26]) && (w[28] < w[29]))) HBServices.Piece(w, lv, w[25], w[29], Math.max(w[26], w[28]), kind, type, ((size === 0) ? w[30] : size));
    for (let e = w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)]; (e < w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)]); e++) {
      if ((e === w[25])) continue;
      let g = (6160 + Math.imul(e, 14) | 0);
      if ((w[(g + 7 | 0)] > w[(g + 4 | 0)])) HBServices.Piece(w, lv, e, w[(g + 7 | 0)], w[(g + 4 | 0)], kind, type, ((size === 0) ? w[(g + 9 | 0)] : size));
      if ((w[(g + 8 | 0)] < w[(g + 5 | 0)])) HBServices.Piece(w, lv, e, w[(g + 8 | 0)], w[(g + 5 | 0)], kind, type, ((size === 0) ? w[(g + 10 | 0)] : size));
    }
    for (let n = w[((80 + Math.imul(lv, 10) | 0) + 5 | 0)]; (n < w[((80 + Math.imul(lv, 10) | 0) + 6 | 0)]); n++) {
      let q = (3760 + Math.imul(n, 6) | 0);
      if ((w[(q + 5 | 0)] === 0)) continue;
      let p = (3760 + Math.imul((((-2) - w[(q + 3 | 0)] | 0)), 6) | 0);
      HBServices.Seg(w, kind, lv, type, ((size === 0) ? w[(q + 5 | 0)] : size), w[q], w[(q + 1 | 0)], HBServices.Height(w, w[(q + 2 | 0)]), w[p], w[(p + 1 | 0)], HBServices.Height(w, w[(p + 2 | 0)]));
    }
  },
  Piece(w, lv, e, far, near, kind, type, size) {
    HBServices.At(w, e, far);
    let x = w[20], y = w[21], z = HBServices.Height(w, HBServices.Dist(w, e, far));
    HBServices.At(w, e, near);
    HBServices.Seg(w, kind, lv, type, size, x, y, z, w[20], w[21], HBServices.Height(w, HBServices.Dist(w, e, near)));
  },
  Seg(w, kind, lv, type, size, x0, y0, z0, x1, y1, z1) {
    if ((((x0 === x1) && (y0 === y1)) && (z0 === z1))) return;
    let id = w[((80 + Math.imul(lv, 10) | 0) + 1 | 0)];
    for (let i = w[22]; (i < w[16]); i++) {
      let q = (25560 + Math.imul(i, 12) | 0);
      if (((((w[q] !== kind) || (w[(q + 1 | 0)] !== id)) || (w[(q + 8 | 0)] !== type)) || (w[(q + 9 | 0)] !== size))) continue;
      let after = (((w[(q + 5 | 0)] === x0) && (w[(q + 6 | 0)] === y0)) && (w[(q + 7 | 0)] === z0)), before = (((w[(q + 2 | 0)] === x1) && (w[(q + 3 | 0)] === y1)) && (w[(q + 4 | 0)] === z1));
      let head = (((w[(q + 2 | 0)] === x0) && (w[(q + 3 | 0)] === y0)) && (w[(q + 4 | 0)] === z0)), tail = (((w[(q + 5 | 0)] === x1) && (w[(q + 6 | 0)] === y1)) && (w[(q + 7 | 0)] === z1));
      if ((((!after && !before) && !head) && !tail)) continue;
      if ((((!after && !before) && (kind === 8)) && (type === 2))) continue;
      let start = (after || head), last = (after || tail);
      let sx = (start ? x0 : x1), sy = (start ? y0 : y1), sz = (start ? z0 : z1);
      let ax = (last ? w[(q + 2 | 0)] : w[(q + 5 | 0)]), ay = (last ? w[(q + 3 | 0)] : w[(q + 6 | 0)]), az = (last ? w[(q + 4 | 0)] : w[(q + 7 | 0)]);
      let bx = (start ? x1 : x0), by = (start ? y1 : y0), bz = (start ? z1 : z0);
      let dx = (bx - ax | 0), dy = (by - ay | 0), dz = (bz - az | 0), l2 = (((dx * dx) + (dy * dy)) + (dz * dz));
      if ((l2 === 0)) continue;
      let k = (((((((sx - ax | 0)) * dx) + (((sy - ay | 0)) * dy)) + (((sz - az | 0)) * dz))) / l2);
      if (((k <= 0) || (k >= 1))) continue;
      let ex = ((ax + (k * dx)) - sx), ey = ((ay + (k * dy)) - sy), ez = ((az + (k * dz)) - sz);
      if (((((ex * ex) + (ey * ey)) + (ez * ez)) > 5)) continue;
      w[16] = (w[16] - 1 | 0);
      let end = (25560 + Math.imul(w[16], 12) | 0);
      for (let c = 0; (c < 12); c++) w[(q + c | 0)] = w[(end + c | 0)];
      x0 = (last ? ax : bx);
      y0 = (last ? ay : by);
      z0 = (last ? az : bz);
      x1 = (last ? bx : ax);
      y1 = (last ? by : ay);
      z1 = (last ? bz : az);
      i = (w[22] - 1 | 0);
    }
    HBServices.Out(w, kind, id, x0, y0, z0, x1, y1, z1, type, size);
  },
  Out(w, kind, level, a, b, c, d, e, f, g, h) {
    if ((w[16] >= 900)) {
      w[69] = (-6);
      return;
    }
    let q = (25560 + Math.imul(w[16], 12) | 0);
    w[q] = kind;
    w[(q + 1 | 0)] = level;
    w[(q + 2 | 0)] = a;
    w[(q + 3 | 0)] = b;
    w[(q + 4 | 0)] = c;
    w[(q + 5 | 0)] = d;
    w[(q + 6 | 0)] = e;
    w[(q + 7 | 0)] = f;
    w[(q + 8 | 0)] = g;
    w[(q + 9 | 0)] = h;
    w[(q + 10 | 0)] = 1;
    w[(q + 11 | 0)] = 0;
    w[16] = (w[16] + 1 | 0);
  },
  Column(w, k, half, mode, ret) {
    w[39] = k;
    w[40] = half;
    w[41] = mode;
    w[63] = ret;
    w[36] = 1000000000;
    w[32] = (-1);
    w[68] = w[((80 + Math.imul(k, 10) | 0) + 7 | 0)];
    w[2] = 51;
  },
  ColumnStep(t, w) {
    let e = w[68], k = w[39], half = w[40], mode = w[41], cost = 5;
    if ((e >= w[((80 + Math.imul(k, 10) | 0) + 8 | 0)])) {
      w[2] = w[63];
      return 1;
    }
    w[68] = (e + 1 | 0);
    let g = (6160 + Math.imul(e, 14) | 0), need = ((mode === 2) ? 1 : 3), lo = (w[(g + 4 | 0)] + half | 0), hi = (w[(g + 5 | 0)] - half | 0);
    if (((((w[(g + 6 | 0)] & need)) !== need) || (lo > hi))) return 1;
    let bit = ((mode === 2) ? 1 : 2), first = HBServices.Along(w, e, w[37], w[38]);
    HBServices.At(w, e, first);
    if ((HBServices.Off(w, w[37], w[38]) >= w[36])) return 5;
    first = HBServices.Keep(w, e, first, half);
    for (let side = 0; (side < 2); side++) for (let s = ((side === 0) ? first : (first - 150 | 0)); ((s >= lo) && (s <= hi)); s = (s + ((side === 0) ? 150 : (-150)) | 0)) {
      HBServices.At(w, e, s);
      let x = w[20], y = w[21];
      let c = HBServices.Off(w, w[37], w[38]);
      if ((c >= w[36])) break;
      cost = (cost + 8 | 0);
      if ((!HBServices.Free(w, e, (s - half | 0), (s + half | 0), 0, w[(g + 12 | 0)]) || (HBServices.Upright(w, k, x, y, 0) === 2))) continue;
      if (((mode === 1) && (HBServices.Off(w, w[42], w[43]) < 260))) continue;
      let ue = HBServices.Nearest(w, (k + 1 | 0), x, y, bit);
      cost = (cost + Math.imul(2, ((w[((80 + Math.imul(((k + 1 | 0)), 10) | 0) + 8 | 0)] - w[((80 + Math.imul(((k + 1 | 0)), 10) | 0) + 7 | 0)] | 0))) | 0);
      if ((ue < 0)) continue;
      let us = HBServices.Along(w, ue, x, y);
      HBServices.At(w, ue, us);
      let link = HBServices.Off(w, x, y);
      if (((link > 60) && HBServices.InHole(w, (k + 1 | 0), x, y, w[20], w[21]))) continue;
      if ((mode === 2)) {
        let top = w[((6160 + Math.imul(ue, 14) | 0) + 12 | 0)], u0 = (w[((6160 + Math.imul(ue, 14) | 0) + 4 | 0)] + half | 0), u1 = (w[((6160 + Math.imul(ue, 14) | 0) + 5 | 0)] - half | 0), to = (-1);
        for (let d = 0; ((d <= 1800) && (to < 0)); d = (d + 100 | 0)) {
          if (((((us + d | 0) >= u0) && ((us + d | 0) <= u1)) && HBServices.Free(w, ue, ((us + d | 0) - half | 0), ((us + d | 0) + half | 0), 0, top))) to = (us + d | 0);
          else if (((((us - d | 0) >= u0) && ((us - d | 0) <= u1)) && HBServices.Free(w, ue, ((us - d | 0) - half | 0), ((us - d | 0) + half | 0), 0, top))) to = (us - d | 0);
        }
        cost = (cost + 10 | 0);
        if ((to < 0)) c = (c + 60000);
        else {
          link = (link + ((to > us) ? (to - us | 0) : (us - to | 0)));
          us = to;
        }
      }
      c = (c + (3 * link));
      if ((((mode === 0) && (c < w[36])) && !HBServices.Clear(t, w, (k + 1 | 0), ue, us, 0))) c = (c + 3000);
      if ((c >= w[36])) continue;
      w[36] = HBGrid.Round(c);
      w[32] = e;
      w[33] = s;
      w[34] = ue;
      w[35] = us;
    }
    return cost;
  },
  Nearest(w, lv, x, y, bit) {
    let best = (-1);
    let least = 1E+18;
    for (let e = w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)]; (e < w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)]); e++) {
      let g = (6160 + Math.imul(e, 14) | 0);
      if ((((w[(g + 6 | 0)] & bit)) !== bit)) continue;
      let a = (3760 + Math.imul(w[(g + 0 | 0)], 6) | 0), b = (3760 + Math.imul(w[(g + 1 | 0)], 6) | 0);
      let dx = (w[b] - w[a] | 0), dy = (w[(b + 1 | 0)] - w[(a + 1 | 0)] | 0), px = (x - w[a]), py = (y - w[(a + 1 | 0)]), k = ((((px * dx) + (py * dy))) / (((dx * dx) + (dy * dy))));
      if ((k < 0)) k = 0;
      if ((k > 1)) k = 1;
      px = (px - (k * dx));
      py = (py - (k * dy));
      let d = ((px * px) + (py * py));
      if ((d < least)) {
        least = d;
        best = e;
      }
    }
    return best;
  },
  Upright(w, lv, x, y, z) {
    let on = 0;
    for (let e = w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)]; (e < w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)]); e++) {
      let g = (6160 + Math.imul(e, 14) | 0), a = (3760 + Math.imul(w[(g + 0 | 0)], 6) | 0), b = (3760 + Math.imul(w[(g + 1 | 0)], 6) | 0);
      if (((((x < (Math.min(w[a], w[b]) - 60 | 0)) || (x > (Math.max(w[a], w[b]) + 60 | 0))) || (y < (Math.min(w[(a + 1 | 0)], w[(b + 1 | 0)]) - 60 | 0))) || (y > (Math.max(w[(a + 1 | 0)], w[(b + 1 | 0)]) + 60 | 0)))) continue;
      let s = HBServices.Along(w, e, x, y);
      HBServices.At(w, e, s);
      if ((HBServices.Off(w, x, y) > 60)) continue;
      if (!HBServices.Free(w, e, (s - 40 | 0), (s + 40 | 0), z, w[(g + 12 | 0)])) return 2;
      on = 1;
    }
    return on;
  },
  Clear(t, w, lv, e, s, z) {
    let g = (6160 + Math.imul(e, 14) | 0);
    if (((((s < w[(g + 4 | 0)]) || (s > w[(g + 5 | 0)])) || !HBServices.Free(w, e, (s - 40 | 0), (s + 40 | 0), z, w[(g + 12 | 0)])) || (((w[(g + 6 | 0)] & 1)) === 0))) return false;
    HBServices.At(w, e, s);
    let x = w[20], y = w[21];
    if ((HBServices.Upright(w, lv, x, y, z) === 2)) return false;
    for (let k = (lv + 1 | 0); (k < w[7]); k++) {
      let up = HBServices.Upright(w, k, x, y, 0);
      if (((up === 2) || (((up === 0) && (((HBServices.RoomAt(w, k, x, y) >= 0) || HBGeom.OnFloor(t, w[((80 + Math.imul(k, 10) | 0) + 1 | 0)], x, y))))))) return false;
    }
    return true;
  },
  Wire(t, w, ph) {
    let i = w[3];
    if ((ph === 10)) {
      if ((i >= w[15])) {
        w[54] = w[15];
        HBServices.Go(w, 11);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Placed(t, w, i);
    }
    if ((ph === 11)) {
      if ((i >= w[13])) {
        HBServices.Go(w, 12);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Outlets(t, w, i);
    }
    if ((ph === 12)) {
      if ((i >= w[14])) {
        HBServices.Go(w, 13);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Special(t, w, i);
    }
    if ((ph === 13)) {
      if ((i >= w[9])) {
        HBServices.Go(w, 14);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Switches(t, w, i);
    }
    if ((ph === 14)) {
      if ((i >= w[13])) {
        HBServices.Go(w, 15);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.RoomSwitch(t, w, i);
    }
    if ((ph === 15)) {
      if ((i >= w[13])) {
        HBServices.Go(w, 16);
        w[46] = (-1);
        w[36] = 1000000000;
        w[32] = (-1);
        w[48] = 0;
        for (let d = 0; (d < w[15]); d++) if ((((w[46] < 0) && (w[((21360 + Math.imul(d, 14) | 0) + 0 | 0)] === 4)) && (w[((21360 + Math.imul(d, 14) | 0) + 2 | 0)] >= 0))) w[46] = d;
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Lights(w, i);
    }
    if ((ph === 16)) {
      if ((w[46] >= 0)) {
        HBServices.Go(w, 17);
        return 1;
      }
      if ((i < Math.imul(2, w[88]))) {
        w[3] = (i + 1 | 0);
        return HBServices.Spot(t, w, i, 230, 914, 1);
      }
      if ((w[32] < 0)) {
        w[48] = (w[48] + 1 | 0);
        w[3] = 0;
        return ((w[48] > 1) ? HBServices.Stop(w, (-4)) : 1);
      }
      let n = w[54];
      for (let d = w[54]; (d < w[15]); d++) {
        let q = (21360 + Math.imul(d, 14) | 0);
        if (((((w[(q + 2 | 0)] === w[67]) && ((w[(q + 3 | 0)] - w[33] | 0) < 320)) && ((w[33] - w[(q + 3 | 0)] | 0) < 320)) && (w[(q + 6 | 0)] > 900))) continue;
        if ((n !== d)) for (let c = 0; (c < 14); c++) w[((21360 + Math.imul(n, 14) | 0) + c | 0)] = w[(q + c | 0)];
        n++;
      }
      w[15] = n;
      if (HBServices.AddDevice(w, 4, w[67], w[33], 1500, 8)) w[46] = (w[15] - 1 | 0);
      else return HBServices.Stop(w, (-4));
      return 5;
    }
    if ((ph === 17)) return HBServices.Circuits(w);
    if ((ph === 18)) {
      let kp = w[((21360 + Math.imul(w[46], 14) | 0) + 1 | 0)];
      if ((w[4] === 1)) {
        if (((w[36] >= 60000) && (w[70] === 0))) {
          w[70] = 1;
          w[4] = 0;
          return 1;
        }
        HBServices.KeepColumn(w, i);
        w[4] = 0;
        w[3] = (i + 1 | 0);
        return 2;
      }
      if (((i + 1 | 0) >= w[7])) {
        w[58] = kp;
        w[3] = kp;
        w[59] = 1;
        w[2] = 19;
        return 1;
      }
      if (((kp <= i) ? !HBServices.Needed(w, i, 1) : !HBServices.Needed(w, (i + 1 | 0), (-1)))) {
        w[(36792 + Math.imul(i, 4) | 0)] = (-1);
        w[3] = (i + 1 | 0);
        return 1;
      }
      w[37] = w[((21360 + Math.imul(w[46], 14) | 0) + 4 | 0)];
      w[38] = w[((21360 + Math.imul(w[46], 14) | 0) + 5 | 0)];
      w[4] = 1;
      HBServices.Column(w, i, (40 + (Math.imul(w[18], HBServices.Pitch(w)) / 2 | 0) | 0), 2, 18);
      return 2;
    }
    if ((ph === 19)) {
      let e, s;
      if ((i === w[58])) {
        e = (w[((21360 + Math.imul(w[46], 14) | 0) + 2 | 0)] / 2 | 0);
        s = HBServices.PanelS(w);
      }
      else {
        let c = ((36792 + Math.imul((((w[59] > 0) ? (i - 1 | 0) : i)), 4) | 0) + (((w[59] > 0) ? 2 : 0)) | 0);
        e = w[c];
        s = w[(c + 1 | 0)];
      }
      w[4] = 0;
      HBServices.Tree(w, i, e, s, 1, 20);
      return w[8];
    }
    if ((ph === 20)) {
      if ((w[4] >= w[18])) {
        w[2] = 21;
        return 1;
      }
      w[4] = (w[4] + 1 | 0);
      return HBServices.Cable(t, w, i, (w[4] - 1 | 0));
    }
    if ((w[59] > 0)) {
      if (((((i + 1 | 0) < w[7]) && HBServices.Needed(w, i, 1)) && (w[(36792 + Math.imul(i, 4) | 0)] >= 0))) {
        HBServices.RiseUp(w, i);
        w[3] = (i + 1 | 0);
        w[2] = 19;
        return 60;
      }
      for (let k = (i + 1 | 0); (k < w[7]); k++) HBServices.MissLevel(w, k);
      w[59] = (-1);
      i = w[58];
    }
    if ((((i > 0) && HBServices.Needed(w, i, (-1))) && (w[(36792 + Math.imul(((i - 1 | 0)), 4) | 0)] >= 0))) {
      HBServices.RiseDown(w, i);
      w[3] = (i - 1 | 0);
      w[2] = 19;
      return 60;
    }
    for (let k = (i - 1 | 0); (k >= 0); k--) HBServices.MissLevel(w, k);
    HBServices.Devices(w);
    HBServices.Go(w, 60);
    return Math.imul(w[15], 4);
  },
  KeepColumn(w, k) {
    let c = (36792 + Math.imul(k, 4) | 0);
    w[c] = w[32];
    w[(c + 1 | 0)] = w[33];
    w[(c + 2 | 0)] = w[34];
    w[(c + 3 | 0)] = w[35];
  },
  PanelS(w) {
    let p = (21360 + Math.imul(w[46], 14) | 0);
    return ((w[(p + 12 | 0)] >= 0) ? w[(p + 12 | 0)] : w[(p + 3 | 0)]);
  },
  Needed(w, lv, way) {
    for (let c = 0; (c < w[18]); c++) if ((Math.imul(((w[((36456 + Math.imul(c, 4) | 0) + 1 | 0)] - lv | 0)), way) > 0)) return true;
    return false;
  },
  MissLevel(w, k) {
    for (let d = 0; (d < w[15]); d++) if (((w[((21360 + Math.imul(d, 14) | 0) + 1 | 0)] === k) && (w[((21360 + Math.imul(d, 14) | 0) + 11 | 0)] >= 0))) w[47] = (w[47] + 1 | 0);
  },
  Pitch(w) {
    return Math.min(30, ((((w[70] === 0) ? 380 : 130)) / Math.max(1, w[18]) | 0));
  },
  Beside(w, c) {
    return (Math.imul((((Math.imul(2, c) - w[18] | 0) + 1 | 0)), HBServices.Pitch(w)) / 2 | 0);
  },
  Lane(w, k, c) {
    let gap = w[((80 + Math.imul(k, 10) | 0) + 4 | 0)], h = w[((80 + Math.imul(k, 10) | 0) + 3 | 0)];
    if ((gap < 100)) return ((h - 160 | 0) + (Math.imul(c, 100) / Math.max(1, w[18]) | 0) | 0);
    return ((h + 24 | 0) + Math.imul(c, Math.min(16, (((gap - 60 | 0)) / Math.max(1, w[18]) | 0))) | 0);
  },
  GroupOf(w, room) {
    let kind = ((room < 0) ? 0 : w[((16160 + Math.imul(room, 8) | 0) + 6 | 0)]);
    return ((kind === 1) ? 0 : ((kind === 2) ? 4 : 6));
  },
  Placed(t, w, i) {
    let d = (21360 + Math.imul(i, 14) | 0), o = w[(d + 9 | 0)], lv = w[(d + 1 | 0)], type = w[(d + 0 | 0)], cost = 20;
    let x = t[(o + 3 | 0)], y = t[(o + 4 | 0)], best = 1000000000;
    if ((type === 3)) w[(d + 10 | 0)] = HBServices.RoomAt(w, lv, x, y);
    for (let h = Math.imul(2, w[((80 + Math.imul(lv, 10) | 0) + 7 | 0)]); (h < Math.imul(2, w[((80 + Math.imul(lv, 10) | 0) + 8 | 0)])); h++) {
      let e = (h / 2 | 0), a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0);
      let off = ((((x - w[a])) * HBServices.FaceX(w, h)) + (((y - w[(a + 1 | 0)])) * HBServices.FaceY(w, h)));
      cost = (cost + 6 | 0);
      if (((off < (-1)) || (off > (w[((6160 + Math.imul(e, 14) | 0) + 11 | 0)] + 60 | 0)))) continue;
      let s = HBServices.Along(w, e, x, y);
      HBServices.At(w, e, s);
      let miss = HBServices.Off(w, x, y);
      if (((miss > (w[((6160 + Math.imul(e, 14) | 0) + 11 | 0)] + 60 | 0)) || (miss >= best))) continue;
      best = miss;
      w[(d + 2 | 0)] = h;
      w[(d + 3 | 0)] = s;
      if ((type !== 3)) w[(d + 10 | 0)] = w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)];
    }
    if ((type === 3)) {
      w[(d + 2 | 0)] = (-1);
      w[(d + 12 | 0)] = 0;
    }
    else if ((w[(d + 2 | 0)] >= 0)) w[(d + 12 | 0)] = HBServices.WayUp(w, (w[(d + 2 | 0)] / 2 | 0), w[(d + 3 | 0)], w[(d + 7 | 0)]);
    w[(d + 8 | 0)] = ((type === 4) ? 8 : ((type === 1) ? HBServices.GroupOf(w, w[(d + 10 | 0)]) : 5));
    let end = HBStore.At(t[0]);
    for (let c = 8; (c < end); c = (c + 12 | 0)) {
      if (((((t[(c + 1 | 0)] !== 7) || (t[(c + 9 | 0)] !== 0)) || (t[(c + 11 | 0)] === 1)) || (t[(c + 2 | 0)] !== t[(o + 2 | 0)]))) continue;
      for (let side = 0; (side < 2); side++) {
        let dx = (t[(c + (((side === 0) ? 3 : 6)) | 0)] - x), dy = (t[(c + (((side === 0) ? 4 : 7)) | 0)] - y), dz = (t[(c + (((side === 0) ? 5 : 8)) | 0)] - w[(d + 6 | 0)] | 0);
        if (((((type !== 4) && (((dx * dx) + (dy * dy)) < 22500)) && (dz < 200)) && (dz > (-200)))) w[(d + 8 | 0)] = (-1);
      }
    }
    return (cost + Math.imul(t[0], 2) | 0);
  },
  UOf(w, h, s) {
    let g = (6160 + Math.imul((h / 2 | 0), 14) | 0);
    return (w[((13160 + Math.imul(h, 3) | 0) + 2 | 0)] + ((((h % 2 | 0) === 0) ? (s - w[(g + 4 | 0)] | 0) : (w[(g + 5 | 0)] - s | 0))) | 0);
  },
  Find(w, r, u) {
    let len = w[((16160 + Math.imul(r, 8) | 0) + 1 | 0)], start = w[((16160 + Math.imul(r, 8) | 0) + 0 | 0)], h = start;
    u = (u % len | 0);
    if ((u < 0)) u = (u + len | 0);
    let first = true;
    while ((first || (h !== start))) {
      first = false;
      let g = (6160 + Math.imul((h / 2 | 0), 14) | 0), d = (u - w[((13160 + Math.imul(h, 3) | 0) + 2 | 0)] | 0);
      if (((d >= 0) && (d < (w[(g + 5 | 0)] - w[(g + 4 | 0)] | 0)))) {
        w[67] = h;
        w[66] = (((h % 2 | 0) === 0) ? (w[(g + 4 | 0)] + d | 0) : (w[(g + 5 | 0)] - d | 0));
        return;
      }
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
    }
    w[67] = start;
    w[66] = w[((6160 + Math.imul((start / 2 | 0), 14) | 0) + ((((start % 2 | 0) === 0) ? 4 : 5)) | 0)];
  },
  AddDevice(w, type, h, s, z, group) {
    if ((w[15] >= 300)) {
      w[69] = (-7);
      return false;
    }
    let d = (21360 + Math.imul(w[15], 14) | 0), e = (h / 2 | 0), room = w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)];
    let zin = ((((type === 1) && (z === 400)) && (room >= 0)) ? ((z - 40 | 0) + Math.imul(20, ((room % 5 | 0))) | 0) : z);
    let up = HBServices.WayUp(w, e, s, zin);
    if ((up < 0)) return false;
    HBServices.At(w, e, s);
    w[(d + 0 | 0)] = type;
    w[(d + 1 | 0)] = w[((6160 + Math.imul(e, 14) | 0) + 3 | 0)];
    w[(d + 2 | 0)] = h;
    w[(d + 3 | 0)] = s;
    w[(d + 4 | 0)] = w[20];
    w[(d + 5 | 0)] = w[21];
    w[(d + 6 | 0)] = z;
    w[(d + 7 | 0)] = zin;
    w[(d + 8 | 0)] = group;
    w[(d + 9 | 0)] = (-1);
    w[(d + 10 | 0)] = room;
    w[(d + 11 | 0)] = (-1);
    w[(d + 12 | 0)] = up;
    w[15] = (w[15] + 1 | 0);
    return true;
  },
  Try(t, w, r, u, type, z, group) {
    HBServices.Find(w, r, u);
    let h = w[67], s = w[66], e = (h / 2 | 0), g = (6160 + Math.imul(e, 14) | 0);
    if (((((((w[(g + 6 | 0)] & 1)) === 0) || (s < (w[(g + 4 | 0)] + 130 | 0))) || (s > (w[(g + 5 | 0)] - 130 | 0))) || !HBServices.Free(w, e, (s - 60 | 0), (s + 60 | 0), (z - 90 | 0), (z + 90 | 0)))) return false;
    for (let d = 0; (d < w[15]); d++) {
      let q = (21360 + Math.imul(d, 14) | 0);
      if (((w[(q + 2 | 0)] !== h) || (w[(q + 0 | 0)] === 3))) continue;
      let near = ((w[(q + 0 | 0)] === 4) ? 330 : 150);
      if ((((((w[(q + 3 | 0)] - s | 0) < near) && ((s - w[(q + 3 | 0)] | 0) < near)) && ((w[(q + 6 | 0)] - z | 0) < (near + 50 | 0))) && ((z - w[(q + 6 | 0)] | 0) < (near + 50 | 0)))) return false;
    }
    if (((z > 1000) && (w[48] === 0))) for (let f = 0; (f < w[14]); f++) {
      let q = (17200 + Math.imul(f, 16) | 0), k = w[(q + 8 | 0)];
      if (((((((w[(q + 3 | 0)] !== h) || (w[(q + 7 | 0)] > 250)) || (s < (w[(q + 5 | 0)] - 40 | 0))) || (s > (w[(q + 6 | 0)] + 40 | 0))) || (k === 30)) || (w[(q + 0 | 0)] < 0))) continue;
      if ((((t[(w[(q + 0 | 0)] + 9 | 0)] > (z - 60 | 0)) || (k === 10)) || (k === 9))) return false;
    }
    return HBServices.AddDevice(w, type, h, s, z, group);
  },
  Near(t, w, r, u, lo, hi, reach, type, z, group) {
    for (let d = 0; (d <= reach); d = (d + 50 | 0)) {
      if ((((u + d | 0) <= hi) && HBServices.Try(t, w, r, (u + d | 0), type, z, group))) return true;
      if ((((d > 0) && ((u - d | 0) >= lo)) && HBServices.Try(t, w, r, (u - d | 0), type, z, group))) return true;
    }
    return false;
  },
  Break(w, a, b) {
    let n = w[31];
    if ((n >= 48)) return;
    while (((n > 0) && (w[((36360 + Math.imul(n, 2) | 0) - 2 | 0)] > a))) {
      w[(36360 + Math.imul(n, 2) | 0)] = w[((36360 + Math.imul(n, 2) | 0) - 2 | 0)];
      w[((36360 + Math.imul(n, 2) | 0) + 1 | 0)] = w[((36360 + Math.imul(n, 2) | 0) - 1 | 0)];
      n--;
    }
    w[(36360 + Math.imul(n, 2) | 0)] = a;
    w[((36360 + Math.imul(n, 2) | 0) + 1 | 0)] = b;
    w[31] = (w[31] + 1 | 0);
  },
  Fixed(t, o, type) {
    if ((type === 5)) return (t[(o + 8 | 0)] >= 500);
    return (((((type === 2) || (type === 6)) || ((HBServices.UsesWater(type) && (type !== 8)))) || (type === 14)) || (type === 30));
  },
  Outlets(t, w, r) {
    let q = (16160 + Math.imul(r, 8) | 0), kind = w[(q + 6 | 0)], start = w[(q + 0 | 0)], h = start, len = w[(q + 1 | 0)], cost = 10;
    if ((((kind === 4) || (kind === 2)) || (((kind === 3) && (len < 8000))))) return 2;
    w[31] = 0;
    w[48] = 0;
    let first = true;
    while ((first || (h !== start))) {
      first = false;
      let g = (6160 + Math.imul((h / 2 | 0), 14) | 0), wr = (160 + Math.imul(w[(g + 2 | 0)], 6) | 0), u = w[((13160 + Math.imul(h, 3) | 0) + 2 | 0)], s0 = w[(g + 4 | 0)], s1 = w[(g + 5 | 0)];
      if ((((w[(g + 6 | 0)] & 1)) === 0)) HBServices.Break(w, u, ((u + s1 | 0) - s0 | 0));
      else for (let k = w[(wr + 2 | 0)]; (k < w[(wr + 3 | 0)]); k++) {
        let p = (1720 + Math.imul(k, 6) | 0);
        if ((((w[(p + 3 | 0)] >= 500) || (w[(p + 2 | 0)] <= s0)) || (w[(p + 1 | 0)] >= s1))) continue;
        let a = HBServices.UOf(w, h, Math.max(s0, w[(p + 1 | 0)])), b = HBServices.UOf(w, h, Math.min(s1, w[(p + 2 | 0)]));
        HBServices.Break(w, Math.min(a, b), Math.max(a, b));
      }
      cost = (cost + 6 | 0);
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
    }
    for (let f = 0; (f < w[14]); f++) {
      let p = (17200 + Math.imul(f, 16) | 0);
      if (((((w[(p + 2 | 0)] !== r) || (w[(p + 3 | 0)] < 0)) || (w[(p + 7 | 0)] > 300)) || !HBServices.Fixed(t, w[(p + 0 | 0)], w[(p + 8 | 0)]))) continue;
      let g = (6160 + Math.imul((w[(p + 3 | 0)] / 2 | 0), 14) | 0), s0 = Math.max(w[(g + 4 | 0)], w[(p + 5 | 0)]), s1 = Math.min(w[(g + 5 | 0)], w[(p + 6 | 0)]);
      if ((s1 <= s0)) continue;
      let a = HBServices.UOf(w, w[(p + 3 | 0)], s0), b = HBServices.UOf(w, w[(p + 3 | 0)], s1);
      HBServices.Break(w, Math.min(a, b), Math.max(a, b));
    }
    cost = (cost + w[14] | 0);
    if ((w[31] === 0)) return (cost + HBServices.Span(t, w, r, 0, len, kind) | 0);
    let to = w[36361], bestA = 0, bestB = 0;
    for (let k = 1; (k <= w[31]); k++) {
      let next = ((k < w[31]) ? w[(36360 + Math.imul(k, 2) | 0)] : (w[36360] + len | 0));
      if ((next > to)) {
        if ((kind !== 3)) cost = (cost + HBServices.Span(t, w, r, to, next, kind) | 0);
        else if (((next - to | 0) > (bestB - bestA | 0))) {
          bestA = to;
          bestB = next;
        }
      }
      if (((k < w[31]) && (w[((36360 + Math.imul(k, 2) | 0) + 1 | 0)] > to))) to = w[((36360 + Math.imul(k, 2) | 0) + 1 | 0)];
    }
    if ((bestB > bestA)) cost = (cost + HBServices.Span(t, w, r, bestA, bestB, kind) | 0);
    return cost;
  },
  Span(t, w, r, a, b, kind) {
    if (((b - a | 0) < 610)) return 1;
    let len = w[((16160 + Math.imul(r, 8) | 0) + 1 | 0)], pos = a, cost = 5;
    let edge = true;
    while ((pos < b)) {
      let next = b;
      for (let d = 0; (d < w[54]); d++) {
        let q = (21360 + Math.imul(d, 14) | 0);
        if (((((w[(q + 0 | 0)] !== 1) || (w[(q + 10 | 0)] !== r)) || (w[(q + 2 | 0)] < 0)) || (w[(q + 6 | 0)] > 800))) continue;
        let u = HBServices.UOf(w, w[(q + 2 | 0)], w[(q + 3 | 0)]);
        if ((u < a)) u = (u + len | 0);
        if (((u > pos) && (u < next))) next = u;
      }
      let gap = (next - pos | 0), n;
      let first, step;
      if ((edge && (next === b))) {
        n = ((((gap + 3350 | 0) - 1 | 0)) / 3350 | 0);
        step = (gap / n);
        first = (step * 0.5);
      }
      else if ((!edge && (next < b))) {
        n = (((((gap + 3350 | 0) - 1 | 0)) / 3350 | 0) - 1 | 0);
        step = (gap / ((n + 1 | 0)));
        first = step;
      }
      else {
        n = ((gap <= 1675) ? 0 : (((((gap - 1675 | 0) + 3350 | 0) - 1 | 0)) / 3350 | 0));
        step = (gap / ((n + 0.5)));
        first = (edge ? (step * 0.5) : step);
      }
      if ((kind === 3)) {
        n = ((edge && (next === b)) ? 1 : 0);
        first = (gap * 0.5);
      }
      for (let k = 0; (k < n); k++) HBServices.Near(t, w, r, (pos + HBGrid.Round((first + (k * step))) | 0), (a + 40 | 0), (b - 40 | 0), ((kind === 3) ? gap : 900), 1, 400, HBServices.GroupOf(w, r));
      cost = (cost + (Math.imul(n, 60) + w[54] | 0) | 0);
      pos = next;
      edge = false;
    }
    return cost;
  },
  HasOutlet(w, r, u0, u1, z0, z1) {
    let len = w[((16160 + Math.imul(r, 8) | 0) + 1 | 0)];
    for (let d = 0; (d < w[15]); d++) {
      let q = (21360 + Math.imul(d, 14) | 0);
      if ((((((w[(q + 0 | 0)] !== 1) || (w[(q + 10 | 0)] !== r)) || (w[(q + 2 | 0)] < 0)) || (w[(q + 6 | 0)] < z0)) || (w[(q + 6 | 0)] > z1))) continue;
      let u = HBServices.UOf(w, w[(q + 2 | 0)], w[(q + 3 | 0)]);
      if ((((((u >= u0) && (u <= u1))) || ((((u + len | 0) >= u0) && ((u + len | 0) <= u1)))) || ((((u - len | 0) >= u0) && ((u - len | 0) <= u1))))) return true;
    }
    return false;
  },
  Special(t, w, f) {
    let q = (17200 + Math.imul(f, 16) | 0), r = w[(q + 2 | 0)], type = w[(q + 8 | 0)], h = w[(q + 3 | 0)];
    w[48] = 0;
    if (((((r < 0) || (h < 0)) || (type === 30)) || (w[(q + 7 | 0)] > 600))) return 1;
    let kind = w[((16160 + Math.imul(r, 8) | 0) + 6 | 0)], o = w[(q + 0 | 0)], mid = HBServices.UOf(w, h, w[(q + 4 | 0)]), wide = (w[(q + 6 | 0)] - w[(q + 5 | 0)] | 0), lo = (mid - (wide / 2 | 0) | 0), hi = (mid + (wide / 2 | 0) | 0), outlet = 1;
    if (((((((type === 5) && (kind === 1)) && (t[(o + 8 | 0)] >= 500)) && (t[(o + 9 | 0)] < 1050)) && (w[(q + 7 | 0)] < 250)) && (wide >= 300))) {
      let n = (((wide + 1218 | 0)) / 1219 | 0);
      for (let k = 0; (k < n); k++) {
        let a = (lo + (Math.imul(wide, k) / n | 0) | 0), b = (lo + (Math.imul(wide, ((k + 1 | 0))) / n | 0) | 0);
        if (!HBServices.HasOutlet(w, r, a, b, 900, 1500)) HBServices.Near(t, w, r, (((a + b | 0)) / 2 | 0), (a + 40 | 0), (b - 40 | 0), wide, outlet, 1120, 0);
      }
      return 200;
    }
    if (((kind === 2) && (((type === 7) || ((((((type === 8) || (type === 9)) || (type === 10))) && !HBServices.Has(w, r, 7))))))) {
      let sink = (type === 7);
      if (HBServices.HasOutlet(w, r, (lo - 914 | 0), (hi + 914 | 0), 700, 1500)) return 20;
      for (let d = 150; (d <= ((sink ? 900 : 6000))); d = (d + 50 | 0)) if ((HBServices.Try(t, w, r, (hi + d | 0), outlet, 1120, 4) || HBServices.Try(t, w, r, (lo - d | 0), outlet, 1120, 4))) return 100;
      w[48] = 1;
      if (!HBServices.Near(t, w, r, mid, (lo - 900 | 0), (hi + 900 | 0), 1500, outlet, 1120, 4)) HBServices.Near(t, w, r, mid, (lo - 900 | 0), (hi + 900 | 0), 1500, outlet, 400, 4);
      w[48] = 0;
      return 200;
    }
    let z = 0, group = 0, top = 1500, side = 0;
    if ((type === 2)) {
      z = 200;
      group = 1;
      top = 700;
    }
    else if ((type === 6)) {
      z = 400;
      group = 0;
    }
    else if ((type === 15)) {
      z = 400;
      group = 0;
      top = 700;
      side = 300;
    }
    else if ((type === 13)) {
      z = 1120;
      group = 4;
    }
    else if ((type === 14)) {
      z = 400;
      group = 3;
    }
    else if ((type === 12)) {
      z = 1120;
      group = 2;
    }
    if (((z === 0) || HBServices.HasOutlet(w, r, (lo - side | 0), (hi + side | 0), 0, top))) return 10;
    w[48] = 1;
    HBServices.Near(t, w, r, mid, (lo - 300 | 0), (hi + 300 | 0), 900, outlet, z, group);
    w[48] = 0;
    return 60;
  },
  Switches(t, w, e) {
    let g = (6160 + Math.imul(e, 14) | 0), wr = (160 + Math.imul(w[(g + 2 | 0)], 6) | 0), cost = 2;
    w[48] = 0;
    for (let k = w[(wr + 2 | 0)]; (k < w[(wr + 3 | 0)]); k++) {
      let p = (1720 + Math.imul(k, 6) | 0), mid = (((w[(p + 1 | 0)] + w[(p + 2 | 0)] | 0)) / 2 | 0), type = w[(p + 5 | 0)];
      if (((((type === 3) || (type === 4)) || (mid < w[(g + 4 | 0)])) || (mid >= w[(g + 5 | 0)]))) continue;
      let a = w[((13160 + Math.imul(Math.imul(2, e), 3) | 0) + 1 | 0)], b = w[((13160 + Math.imul(((Math.imul(2, e) + 1 | 0)), 3) | 0) + 1 | 0)], h = Math.imul(2, e);
      if (((a < 0) && (b < 0))) continue;
      if ((a < 0)) h = (Math.imul(2, e) + 1 | 0);
      else if ((b >= 0)) {
        let ra = (16160 + Math.imul(a, 8) | 0), rb = (16160 + Math.imul(b, 8) | 0);
        let hallA = (w[(ra + 6 | 0)] === 3), hallB = (w[(rb + 6 | 0)] === 3);
        if ((hallA !== hallB)) {
          if (hallA) h = (Math.imul(2, e) + 1 | 0);
        }
        else if ((w[(ra + 5 | 0)] !== w[(rb + 5 | 0)])) {
          if ((w[(ra + 5 | 0)] > w[(rb + 5 | 0)])) h = (Math.imul(2, e) + 1 | 0);
        }
        else if ((w[(ra + 3 | 0)] > w[(rb + 3 | 0)])) h = (Math.imul(2, e) + 1 | 0);
      }
      cost = (cost + 60 | 0);
      HBServices.SwitchAt(t, w, h, p);
    }
    return cost;
  },
  SwitchAt(t, w, h, p) {
    let r = w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)], a = HBServices.UOf(w, h, w[(p + 1 | 0)]), b = HBServices.UOf(w, h, w[(p + 2 | 0)]);
    let sw = ((16160 + Math.imul(r, 8) | 0) + 7 | 0), len = w[((16160 + Math.imul(r, 8) | 0) + 1 | 0)], lo = (Math.min(a, b) - 700 | 0), hi = (Math.max(a, b) + 700 | 0);
    for (let d = 0; (d < w[15]); d++) {
      let q = (21360 + Math.imul(d, 14) | 0);
      if ((((w[(q + 0 | 0)] !== 2) || (w[(q + 10 | 0)] !== r)) || (w[(q + 2 | 0)] < 0))) continue;
      let u = HBServices.UOf(w, w[(q + 2 | 0)], w[(q + 3 | 0)]);
      if ((((((u > lo) && (u < hi))) || ((((u + len | 0) > lo) && ((u + len | 0) < hi)))) || ((((u - len | 0) > lo) && ((u - len | 0) < hi))))) {
        w[sw] = (w[sw] + 1 | 0);
        return;
      }
    }
    let ends = (((t[(w[(p + 0 | 0)] + 9 | 0)] & 1)) === 0);
    let latch = (ends ? b : a), other = (ends ? a : b), way = ((latch > other) ? 1 : (-1));
    for (let side = 0; (side < 2); side++) for (let d = 130; (d <= 1000); d = (d + 50 | 0)) if (HBServices.Try(t, w, r, ((side === 0) ? (latch + Math.imul(way, d) | 0) : (other - Math.imul(way, d) | 0)), 2, 1150, 5)) {
      w[sw] = (w[sw] + 1 | 0);
      return;
    }
  },
  RoomSwitch(t, w, r) {
    let q = (16160 + Math.imul(r, 8) | 0), start = w[(q + 0 | 0)], h = start, cost = (5 + w[15] | 0);
    if ((w[(q + 7 | 0)] > 0)) return 1;
    for (let d = 0; (d < w[15]); d++) if (((w[((21360 + Math.imul(d, 14) | 0) + 0 | 0)] === 2) && (w[((21360 + Math.imul(d, 14) | 0) + 10 | 0)] === r))) return cost;
    let first = true;
    while ((first || (h !== start))) {
      first = false;
      let g = (6160 + Math.imul((h / 2 | 0), 14) | 0), wr = (160 + Math.imul(w[(g + 2 | 0)], 6) | 0);
      for (let k = w[(wr + 2 | 0)]; (k < w[(wr + 3 | 0)]); k++) {
        let p = (1720 + Math.imul(k, 6) | 0), mid = (((w[(p + 1 | 0)] + w[(p + 2 | 0)] | 0)) / 2 | 0);
        if ((((w[(p + 5 | 0)] === 3) || (mid < w[(g + 4 | 0)])) || (mid >= w[(g + 5 | 0)]))) continue;
        HBServices.SwitchAt(t, w, h, p);
        cost = (cost + 60 | 0);
        if ((w[(q + 7 | 0)] > 0)) return cost;
      }
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
    }
    return cost;
  },
  Lights(w, r) {
    let q = (16160 + Math.imul(r, 8) | 0), start = w[(q + 0 | 0)], h = start, lv = w[(q + 2 | 0)], n = 0;
    for (let d = 0; (d < w[15]); d++) if (((w[((21360 + Math.imul(d, 14) | 0) + 0 | 0)] === 3) && (w[((21360 + Math.imul(d, 14) | 0) + 10 | 0)] === r))) return w[15];
    let x0 = 1000000000, y0 = 1000000000, x1 = (-1000000000), y1 = (-1000000000);
    while (((n === 0) || (h !== start))) {
      let a = (3760 + Math.imul(HBServices.From(w, h), 6) | 0);
      x0 = Math.min(x0, w[a]);
      x1 = Math.max(x1, w[a]);
      y0 = Math.min(y0, w[(a + 1 | 0)]);
      y1 = Math.max(y1, w[(a + 1 | 0)]);
      h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
      n++;
    }
    let wide = ((x1 - x0 | 0) >= (y1 - y0 | 0));
    let parts = (((((wide ? (x1 - x0 | 0) : (y1 - y0 | 0))) > 6500) && (w[(q + 3 | 0)] > 200000)) ? 2 : 1);
    for (let part = 0; (part < parts); part++) {
      let ax = x0, ay = y0, bx = x1, by = y1, best = (-1000000000);
      if ((parts === 2)) {
        let m = (wide ? (((x0 + x1 | 0)) * 0.5) : (((y0 + y1 | 0)) * 0.5));
        if (wide) {
          if ((part === 0)) bx = m;
          else ax = m;
        }
        else {
          if ((part === 0)) by = m;
          else ay = m;
        }
      }
      let lx = 0, ly = 0;
      for (let i = 1; (i < 8); i++) for (let j = 1; (j < 8); j++) {
        let x = (ax + ((((bx - ax)) * i) / 8)), y = (ay + ((((by - ay)) * j) / 8));
        if (((!HBServices.InRoom(w, r, x, y) || HBServices.InHole(w, (lv + 1 | 0), (x - 160), (y - 160), (x + 160), (y + 160))) || HBServices.InHole(w, (lv + 1 | 0), (x + 160), (y - 160), (x - 160), (y + 160)))) continue;
        let score = 1000000000;
        h = start;
        for (let k = 0; (k < n); k++) {
          HBServices.At(w, (h / 2 | 0), HBServices.Along(w, (h / 2 | 0), x, y));
          score = Math.min(score, HBServices.Off(w, x, y));
          h = w[((13160 + Math.imul(h, 3) | 0) + 0 | 0)];
        }
        if ((score < 200)) continue;
        let cx = (x - (((ax + bx)) * 0.5)), cy = (y - (((ay + by)) * 0.5));
        score = (score - (0.4 * Math.sqrt(((cx * cx) + (cy * cy)))));
        if ((score > best)) {
          best = score;
          lx = HBGrid.Round(x);
          ly = HBGrid.Round(y);
        }
      }
      if ((best < (-100000000))) continue;
      if ((w[15] >= 300)) return HBServices.Stop(w, (-7));
      let p = (21360 + Math.imul(w[15], 14) | 0);
      w[(p + 0 | 0)] = 3;
      w[(p + 1 | 0)] = lv;
      w[(p + 2 | 0)] = (-1);
      w[(p + 3 | 0)] = 0;
      w[(p + 4 | 0)] = lx;
      w[(p + 5 | 0)] = ly;
      w[(p + 6 | 0)] = w[((80 + Math.imul(lv, 10) | 0) + 3 | 0)];
      w[(p + 7 | 0)] = w[(p + 6 | 0)];
      w[(p + 8 | 0)] = 5;
      w[(p + 9 | 0)] = (-1);
      w[(p + 10 | 0)] = r;
      w[(p + 11 | 0)] = (-1);
      w[(p + 12 | 0)] = 0;
      w[15] = (w[15] + 1 | 0);
    }
    return Math.imul(Math.imul(150, parts), n);
  },
  Circuits(w) {
    let used = new Int32Array(7);
    for (let k = 0; (k < w[7]); k++) for (let g = 0; (g < 7); g++) {
      let count = 0, first = w[18], many = 0;
      for (let d = 0; (d < w[15]); d++) if (((w[((21360 + Math.imul(d, 14) | 0) + 1 | 0)] === k) && (w[((21360 + Math.imul(d, 14) | 0) + 8 | 0)] === g))) many++;
      for (let d = 0; (d < w[15]); d++) {
        let q = (21360 + Math.imul(d, 14) | 0);
        if (((w[(q + 1 | 0)] !== k) || (w[(q + 8 | 0)] !== g))) continue;
        if (((w[(q + 2 | 0)] < 0) && (w[(q + 0 | 0)] !== 3))) {
          w[47] = (w[47] + 1 | 0);
          continue;
        }
        let c = (first + (((g === 0) ? (((many > 1) ? (count % 2 | 0) : 0)) : ((g === 4) ? 0 : (count / 10 | 0)))) | 0);
        while ((w[18] <= c)) {
          if ((w[18] >= 48)) return HBServices.Stop(w, (-7));
          let z = (36456 + Math.imul(w[18], 4) | 0), from = ((g === 0) ? 1 : ((g === 1) ? 3 : ((g === 2) ? 4 : ((g === 3) ? 5 : ((g === 4) ? 6 : ((g === 5) ? 10 : 20))))));
          let most = ((g === 0) ? 2 : ((g === 4) ? 4 : ((g === 5) ? 10 : ((g === 6) ? 20 : 1))));
          w[(z + 0 | 0)] = (from + Math.min(used[g], (most - 1 | 0)) | 0);
          w[(z + 1 | 0)] = k;
          w[(z + 3 | 0)] = g;
          w[(z + 2 | 0)] = 0;
          used[g] = (used[g] + 1 | 0);
          w[18] = (w[18] + 1 | 0);
        }
        w[(q + 11 | 0)] = c;
        count++;
      }
    }
    HBServices.Go(w, 18);
    return Math.imul(Math.imul(14, w[7]), w[15]);
  },
  Line(w, k, c, x0, y0, z0, x1, y1, z1) {
    HBServices.Seg(w, 7, k, 0, w[((36456 + Math.imul(c, 4) | 0) + 0 | 0)], x0, y0, z0, x1, y1, z1);
  },
  Cable(t, w, k, c) {
    let ci = (36456 + Math.imul(c, 4) | 0), lv = w[(ci + 1 | 0)], kp = w[58], lane = HBServices.Lane(w, k, c);
    if (((Math.imul(((lv - k | 0)), w[59]) < 0) || (((k === kp) && (lv < kp))))) return 2;
    if ((k === kp)) w[(ci + 2 | 0)] = HBServices.Keep(w, w[25], (w[26] + HBServices.Beside(w, c) | 0), 20);
    w[49] = lane;
    w[50] = 0;
    HBServices.Uncover(w, w[(ci + 2 | 0)]);
    if ((k === kp)) {
      HBServices.At(w, w[25], w[(ci + 2 | 0)]);
      HBServices.Line(w, k, c, w[20], w[21], 1500, w[20], w[21], lane);
    }
    let cost = 60;
    if ((lv !== k)) {
      if (((w[59] > 0) && (w[(36792 + Math.imul(k, 4) | 0)] >= 0))) {
        if ((HBServices.Dist(w, w[(36792 + Math.imul(k, 4) | 0)], w[((36792 + Math.imul(k, 4) | 0) + 1 | 0)]) < 1000000000)) HBServices.Tap(w, w[(36792 + Math.imul(k, 4) | 0)], (w[((36792 + Math.imul(k, 4) | 0) + 1 | 0)] + HBServices.Beside(w, c) | 0), 1);
      }
      if (((w[59] < 0) && (w[(36792 + Math.imul(((k - 1 | 0)), 4) | 0)] >= 0))) {
        let s = HBServices.DownS(w, k);
        if ((HBServices.Dist(w, HBServices.DownE(w, k), s) < 1000000000)) HBServices.Tap(w, HBServices.DownE(w, k), HBServices.Keep(w, HBServices.DownE(w, k), (s + HBServices.Beside(w, c) | 0), 20), 1);
      }
    }
    let prev = (-1);
    for (let d = 0; ((d < w[15]) && (lv === k)); d++) {
      let q = (21360 + Math.imul(d, 14) | 0);
      if ((w[(q + 11 | 0)] !== c)) continue;
      cost = (cost + 60 | 0);
      if ((w[(q + 0 | 0)] === 3)) {
        prev = (-1);
        HBServices.Hang(w, d, k, c, lane);
        continue;
      }
      let e = (w[(q + 2 | 0)] / 2 | 0), s = w[(q + 3 | 0)], up = w[(q + 12 | 0)], z = w[(q + 7 | 0)];
      if (((up < 0) || (HBServices.Dist(w, e, up) >= 1000000000))) {
        w[47] = (w[47] + 1 | 0);
        prev = (-1);
        continue;
      }
      HBServices.At(w, e, s);
      let x = w[20], y = w[21];
      HBServices.Line(w, k, c, w[(q + 4 | 0)], w[(q + 5 | 0)], z, x, y, z);
      if (((((((prev >= 0) && (w[((21360 + Math.imul(prev, 14) | 0) + 0 | 0)] === w[(q + 0 | 0)])) && (w[((21360 + Math.imul(prev, 14) | 0) + 10 | 0)] === w[(q + 10 | 0)])) && (w[(q + 10 | 0)] >= 0)) && (w[((21360 + Math.imul(prev, 14) | 0) + 7 | 0)] === z)) && HBServices.Chain(w, w[(q + 10 | 0)], HBServices.UOf(w, w[((21360 + Math.imul(prev, 14) | 0) + 2 | 0)], w[((21360 + Math.imul(prev, 14) | 0) + 3 | 0)]), HBServices.UOf(w, w[(q + 2 | 0)], s), z, k, c))) {
        prev = d;
        continue;
      }
      HBServices.At(w, e, up);
      HBServices.Line(w, k, c, x, y, z, w[20], w[21], z);
      HBServices.Line(w, k, c, w[20], w[21], z, w[20], w[21], lane);
      HBServices.Tap(w, e, up, 1);
      prev = d;
    }
    HBServices.Draw(w, 7, 0, w[(ci + 0 | 0)]);
    return (cost + Math.imul(3, ((w[((80 + Math.imul(k, 10) | 0) + 8 | 0)] - w[((80 + Math.imul(k, 10) | 0) + 7 | 0)] | 0))) | 0);
  },
  DownE(w, k) {
    return w[((36792 + Math.imul(((k - 1 | 0)), 4) | 0) + 2 | 0)];
  },
  DownS(w, k) {
    return w[((36792 + Math.imul(((k - 1 | 0)), 4) | 0) + 3 | 0)];
  },
  Chain(w, r, ua, ub, z, k, c) {
    let len = w[((16160 + Math.imul(r, 8) | 0) + 1 | 0)], way = (ub - ua | 0);
    if ((way < 0)) way = (way + len | 0);
    if ((way > (len - way | 0))) {
      ua = ub;
      way = (len - way | 0);
    }
    if (((way > 6000) || (way === 0))) return false;
    for (let pass = 0; (pass < 2); pass++) {
      let u = ua, left = way;
      while ((left > 0)) {
        HBServices.Find(w, r, u);
        let h = w[67], s = w[66], e = (h / 2 | 0), g = (6160 + Math.imul(e, 14) | 0), go = Math.min(left, (((h % 2 | 0) === 0) ? (w[(g + 5 | 0)] - s | 0) : (s - w[(g + 4 | 0)] | 0))), to = (((h % 2 | 0) === 0) ? (s + go | 0) : (s - go | 0));
        if ((go <= 0)) return false;
        if ((pass === 0)) {
          if (!HBServices.Free(w, e, (Math.min(s, to) - 20 | 0), (Math.max(s, to) + 20 | 0), (z - 25 | 0), (z + 25 | 0))) return false;
        }
        else {
          HBServices.At(w, e, s);
          let x = w[20], y = w[21];
          HBServices.At(w, e, to);
          HBServices.Line(w, k, c, x, y, z, w[20], w[21], z);
        }
        u = (u + go | 0);
        left = (left - go | 0);
      }
    }
    return true;
  },
  Hang(w, d, k, c, lane) {
    let q = (21360 + Math.imul(d, 14) | 0), r = w[(q + 10 | 0)], x = w[(q + 4 | 0)], y = w[(q + 5 | 0)], be = (-1), bs = 0;
    let best = 1E+18;
    for (let e = w[((80 + Math.imul(k, 10) | 0) + 7 | 0)]; (e < w[((80 + Math.imul(k, 10) | 0) + 8 | 0)]); e++) {
      if ((((r >= 0) && (w[((13160 + Math.imul(Math.imul(2, e), 3) | 0) + 1 | 0)] !== r)) && (w[((13160 + Math.imul(((Math.imul(2, e) + 1 | 0)), 3) | 0) + 1 | 0)] !== r))) continue;
      let s = HBServices.Along(w, e, x, y), far = HBServices.Dist(w, e, s);
      if (((far >= 1000000000) || (((w[((6160 + Math.imul(e, 14) | 0) + 6 | 0)] & 1)) === 0))) continue;
      HBServices.At(w, e, s);
      let cost = (HBServices.Off(w, x, y) + (far * 0.3));
      if (((cost >= best) || HBServices.InHole(w, (k + 1 | 0), x, y, w[20], w[21]))) continue;
      if (((r >= 0) && ((!HBServices.InRoom(w, r, (x + (((w[20] - x | 0)) * 0.5)), (y + (((w[21] - y | 0)) * 0.5))) || !HBServices.InRoom(w, r, (x + (((w[20] - x | 0)) * 0.9)), (y + (((w[21] - y | 0)) * 0.9))))))) continue;
      best = cost;
      be = e;
      bs = s;
    }
    if ((be < 0)) {
      w[47] = (w[47] + 1 | 0);
      return;
    }
    HBServices.At(w, be, bs);
    if ((w[(q + 9 | 0)] < 0)) w[(q + 7 | 0)] = lane;
    HBServices.Line(w, k, c, x, y, w[(q + 7 | 0)], x, y, lane);
    HBServices.Line(w, k, c, x, y, lane, w[20], w[21], lane);
    HBServices.Tap(w, be, bs, 1);
  },
  RiseUp(w, k) {
    let o = (36792 + Math.imul(k, 4) | 0), dz = (w[((80 + Math.imul(((k + 1 | 0)), 10) | 0) + 2 | 0)] - w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] | 0);
    for (let c = 0; (c < w[18]); c++) {
      if ((w[((36456 + Math.imul(c, 4) | 0) + 1 | 0)] <= k)) continue;
      let lane = HBServices.Lane(w, k, c);
      w[22] = w[16];
      HBServices.At(w, w[o], w[(o + 1 | 0)]);
      let mx = w[20], my = w[21];
      HBServices.At(w, w[o], (w[(o + 1 | 0)] + HBServices.Beside(w, c) | 0));
      let x = w[20], y = w[21];
      HBServices.At(w, w[(o + 2 | 0)], w[(o + 3 | 0)]);
      let s = HBServices.Along(w, w[(o + 2 | 0)], ((w[20] + x | 0) - mx | 0), ((w[21] + y | 0) - my | 0));
      HBServices.At(w, w[(o + 2 | 0)], s);
      HBServices.Line(w, k, c, x, y, lane, w[20], w[21], lane);
      HBServices.Line(w, (k + 1 | 0), c, w[20], w[21], (lane - dz | 0), w[20], w[21], HBServices.Lane(w, (k + 1 | 0), c));
      w[((36456 + Math.imul(c, 4) | 0) + 2 | 0)] = s;
    }
  },
  RiseDown(w, k) {
    let o = (36792 + Math.imul(((k - 1 | 0)), 4) | 0), dz = (w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] - w[((80 + Math.imul(((k - 1 | 0)), 10) | 0) + 2 | 0)] | 0);
    for (let c = 0; (c < w[18]); c++) {
      if ((w[((36456 + Math.imul(c, 4) | 0) + 1 | 0)] >= k)) continue;
      let below = HBServices.Lane(w, (k - 1 | 0), c), e = ((k === w[58]) ? (w[((21360 + Math.imul(w[46], 14) | 0) + 2 | 0)] / 2 | 0) : HBServices.DownE(w, k)), s = ((k === w[58]) ? HBServices.PanelS(w) : HBServices.DownS(w, k));
      w[22] = w[16];
      HBServices.At(w, e, HBServices.Keep(w, e, (s + HBServices.Beside(w, c) | 0), 20));
      let x = w[20], y = w[21], qs = (w[(o + 1 | 0)] + HBServices.Beside(w, c) | 0);
      HBServices.Line(w, k, c, x, y, ((k === w[58]) ? 1500 : HBServices.Lane(w, k, c)), x, y, (below - dz | 0));
      HBServices.At(w, w[o], qs);
      HBServices.Line(w, (k - 1 | 0), c, x, y, below, w[20], w[21], below);
      w[((36456 + Math.imul(c, 4) | 0) + 2 | 0)] = qs;
    }
  },
  Devices(w) {
    for (let d = 0; (d < w[15]); d++) {
      let q = (21360 + Math.imul(d, 14) | 0), id = w[((80 + Math.imul(w[(q + 1 | 0)], 10) | 0) + 1 | 0)];
      if ((w[(q + 9 | 0)] >= 0)) continue;
      let x = w[(q + 4 | 0)], y = w[(q + 5 | 0)], fx = x, fy = y;
      if ((w[(q + 2 | 0)] >= 0)) {
        let h = w[(q + 2 | 0)];
        let half = w[((6160 + Math.imul((h / 2 | 0), 14) | 0) + 11 | 0)];
        fx = HBGrid.Round((x + (HBServices.FaceX(w, h) * half)));
        fy = HBGrid.Round((y + (HBServices.FaceY(w, h) * half)));
      }
      HBServices.Out(w, 7, id, fx, fy, w[(q + 6 | 0)], x, y, w[(q + 7 | 0)], w[(q + 0 | 0)], ((w[(q + 11 | 0)] < 0) ? 0 : w[((36456 + Math.imul(w[(q + 11 | 0)], 4) | 0) + 0 | 0)]));
    }
  },
  Pipe(t, w, ph) {
    let i = w[3];
    if ((ph === 30)) return HBServices.Heater(t, w);
    if ((ph === 31)) {
      if ((i >= w[14])) {
        HBServices.Go(w, 30);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Fixture(t, w, i);
    }
    if ((ph === 32)) return HBServices.Cluster(w);
    if ((ph === 33)) {
      let k = (w[39] + 1 | 0);
      if ((w[32] < 0)) {
        if ((w[40] > 50)) {
          HBServices.Column(w, (k - 1 | 0), 50, 0, 33);
          return 1;
        }
        if ((w[62] >= 0)) HBServices.Lose(w, w[62]);
        else HBServices.LoseStack(w, ((-1) - w[62] | 0));
        w[2] = 32;
        w[3] = k;
        return 1;
      }
      HBServices.Tree(w, k, w[34], w[35], 2, 34);
      return w[8];
    }
    if ((ph === 34)) return HBServices.Drain(t, w);
    if (((ph === 35) || (ph === 38))) {
      if ((i < Math.imul(2, w[88]))) {
        w[3] = (i + 1 | 0);
        return HBServices.Outside(w, i);
      }
      let entry = (ph === 38);
      if ((w[32] < 0)) {
        if ((w[48] === 0)) {
          w[48] = 1;
          w[3] = 0;
          return 1;
        }
        if (!entry) {
          for (let f = 0; (f < w[14]); f++) if (((w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] === 0) && (w[((17200 + Math.imul(f, 16) | 0) + 14 | 0)] === 0))) HBServices.Lose(w, f);
          HBServices.Go(w, 37);
          return 5;
        }
        HBServices.Go(w, 60);
        return 1;
      }
      HBServices.At(w, w[32], w[33]);
      if (entry) {
        let ox = HBGrid.Round((w[20] + (HBServices.FaceX(w, w[67]) * 900))), oy = HBGrid.Round((w[21] + (HBServices.FaceY(w, w[67]) * 900)));
        w[22] = w[16];
        HBServices.Water(w, 0, 0, 22, ox, oy, (-650), w[20], w[21], (-650));
        HBServices.Water(w, 0, 0, 22, w[20], w[21], (-650), w[20], w[21], (-40));
        w[61] = 0;
        w[58] = 0;
        w[59] = 1;
        w[65] = w[32];
        w[66] = w[33];
        HBServices.Go(w, 39);
        return 5;
      }
      w[42] = w[20];
      w[43] = w[21];
      HBServices.Tree(w, 0, w[32], w[33], 2, 34);
      return w[8];
    }
    if ((ph === 36)) {
      if ((i >= w[14])) {
        HBServices.Go(w, 37);
        return 1;
      }
      w[3] = (i + 1 | 0);
      return HBServices.Vent(t, w, i);
    }
    if ((ph === 37)) {
      if ((w[4] === 1)) {
        if (((w[32] < 0) && (w[40] > 60))) {
          HBServices.Column(w, i, 60, 1, 37);
          return 1;
        }
        HBServices.KeepColumn(w, i);
        w[4] = 0;
        w[3] = (i + 1 | 0);
        return 2;
      }
      if (((i + 1 | 0) >= w[7])) {
        HBServices.Go(w, 38);
        let hf = (17200 + Math.imul(w[45], 16) | 0);
        for (let f = 0; ((f < w[14]) && (w[45] < 0)); f++) if (HBServices.Needs(w, f, 0)) hf = (17200 + Math.imul(f, 16) | 0);
        w[37] = w[(hf + 10 | 0)];
        w[38] = w[(hf + 11 | 0)];
        w[32] = (-1);
        w[36] = 1000000000;
        w[48] = 0;
        return 1;
      }
      w[(36792 + Math.imul(i, 4) | 0)] = (-1);
      let want = (-1);
      for (let f = 0; (f < w[14]); f++) if (((HBServices.Wet(w, f) && (w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] > i)) && (want < 0))) want = f;
      if ((want < 0)) {
        w[3] = (i + 1 | 0);
        return w[14];
      }
      w[37] = w[((17200 + Math.imul(want, 16) | 0) + 10 | 0)];
      w[38] = w[((17200 + Math.imul(want, 16) | 0) + 11 | 0)];
      let ax = (-900000), ay = (-900000);
      for (let k = 0; (k < w[19]); k++) if ((w[((36648 + Math.imul(k, 6) | 0) + 0 | 0)] === i)) {
        HBServices.At(w, w[((36648 + Math.imul(k, 6) | 0) + 1 | 0)], w[((36648 + Math.imul(k, 6) | 0) + 2 | 0)]);
        ax = w[20];
        ay = w[21];
        w[37] = ax;
        w[38] = ay;
      }
      w[42] = ax;
      w[43] = ay;
      w[4] = 1;
      HBServices.Column(w, i, 110, 1, 37);
      return w[14];
    }
    if ((ph === 39)) {
      HBServices.Tree(w, i, w[65], w[66], 2, 40);
      return w[8];
    }
    return HBServices.Net(t, w, i);
  },
  Wet(w, f) {
    return (HBServices.UsesWater(w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)]) && (w[((17200 + Math.imul(f, 16) | 0) + 14 | 0)] !== (-9)));
  },
  Needs(w, f, type) {
    let k = w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)];
    if ((!HBServices.Wet(w, f) || (((w[((17200 + Math.imul(f, 16) | 0) + 12 | 0)] & ((1 << type)))) !== 0))) return false;
    if ((type === 0)) return (k !== 15);
    if ((type === 1)) return ((k !== 8) && (f !== w[45]));
    return (k !== 12);
  },
  Lose(w, f) {
    if ((w[((17200 + Math.imul(f, 16) | 0) + 14 | 0)] === (-9))) return;
    w[((17200 + Math.imul(f, 16) | 0) + 14 | 0)] = (-9);
    w[47] = (w[47] + 1 | 0);
    if ((w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)] !== 12)) w[57] = (w[57] - 1 | 0);
  },
  LoseStack(w, stack) {
    w[((36648 + Math.imul(stack, 6) | 0) + 4 | 0)] = 1;
    for (let f = 0; (f < w[14]); f++) {
      if (((w[((17200 + Math.imul(f, 16) | 0) + 14 | 0)] !== 2) || (w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] === 0))) continue;
      let s = w[((17200 + Math.imul(f, 16) | 0) + 6 | 0)];
      while (((s >= 0) && (s !== stack))) s = w[((36648 + Math.imul(s, 6) | 0) + 5 | 0)];
      if ((s === stack)) HBServices.Lose(w, f);
    }
  },
  Water(w, k, type, size, x0, y0, z0, x1, y1, z1) {
    HBServices.Seg(w, 8, k, type, size, x0, y0, z0, x1, y1, z1);
  },
  Heater(t, w) {
    let i = w[3];
    if (((i === 0) && (w[48] === 0))) {
      let uses = 0;
      let hot = false;
      for (let f = 0; (f < w[14]); f++) if (((w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)] === 12) && (w[45] < 0))) w[45] = f;
      w[57] = 0;
      for (let f = 0; (f < w[14]); f++) {
        let k = w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)];
        if ((!HBServices.UsesWater(k) || (k === 12))) continue;
        uses++;
        if (((HBServices.Needs(w, f, 0) || HBServices.Needs(w, f, 1)) || HBServices.Needs(w, f, 2))) w[57] = (w[57] + 1 | 0);
        if (HBServices.Needs(w, f, 1)) hot = true;
      }
      if ((uses === 0)) return HBServices.Stop(w, (-3));
      if ((w[57] === 0)) {
        HBServices.Go(w, 60);
        return w[14];
      }
      if (((w[45] >= 0) || !hot)) {
        HBServices.ToDrains(w);
        return w[14];
      }
    }
    if ((i < Math.imul(2, w[88]))) {
      w[3] = (i + 1 | 0);
      return HBServices.Spot(t, w, i, 300, 1000, 0);
    }
    if ((w[32] < 0)) {
      w[48] = (w[48] + 1 | 0);
      w[3] = 0;
      return ((w[48] > 1) ? HBServices.Stop(w, (-5)) : 1);
    }
    if ((w[14] >= 260)) return HBServices.Stop(w, (-7));
    let q = (17200 + Math.imul(w[14], 16) | 0), h = w[67], e = (h / 2 | 0), type = 12, size = HBSchema.FurnitureSize(type, 1), turn = 0;
    let nx = HBServices.FaceX(w, h), ny = HBServices.FaceY(w, h), best = (-2), off = ((w[((6160 + Math.imul(e, 14) | 0) + 11 | 0)] + 40 | 0) + (size * 0.5));
    for (let r = 0; (r < 360); r = (r + 15 | 0)) {
      let c = ((HBStore.Cos(r) * nx) + (HBStore.Sin(r) * ny));
      if ((c > best)) {
        best = c;
        turn = r;
      }
    }
    HBServices.At(w, e, w[33]);
    for (let c = 0; (c < 16); c++) w[(q + c | 0)] = 0;
    w[(q + 0 | 0)] = (-1);
    w[(q + 8 | 0)] = type;
    w[(q + 2 | 0)] = w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)];
    w[(q + 3 | 0)] = h;
    w[(q + 4 | 0)] = w[33];
    w[(q + 5 | 0)] = (w[33] - 280 | 0);
    w[(q + 6 | 0)] = (w[33] + 280 | 0);
    w[(q + 7 | 0)] = 40;
    w[(q + 15 | 0)] = turn;
    w[(q + 10 | 0)] = HBGrid.Round((w[20] + (nx * off)));
    w[(q + 11 | 0)] = HBGrid.Round((w[21] + (ny * off)));
    w[45] = w[14];
    w[14] = (w[14] + 1 | 0);
    HBServices.Out(w, 6, w[81], w[(q + 10 | 0)], w[(q + 11 | 0)], turn, type, HBSchema.FurnitureSize(type, 0), size, HBSchema.FurnitureSize(type, 2), 0);
    HBServices.ToDrains(w);
    return (100 + HBServices.Fixture(t, w, w[45]) | 0);
  },
  ToDrains(w) {
    HBServices.Go(w, 32);
    w[3] = (w[7] - 1 | 0);
  },
  StubZ(type) {
    if ((type === 8)) return 200;
    if ((type === 9)) return 1050;
    if ((type === 13)) return 900;
    if ((type === 10)) return 480;
    if ((type === 15)) return 150;
    if ((type === 12)) return 1400;
    return 520;
  },
  Fixture(t, w, f) {
    let q = (17200 + Math.imul(f, 16) | 0), type = w[(q + 8 | 0)], lv = w[(q + 1 | 0)];
    if (!HBServices.UsesWater(type)) return 1;
    w[(q + 14 | 0)] = 0;
    w[(q + 13 | 0)] = 0;
    w[(q + 12 | 0)] = 0;
    if ((w[(q + 3 | 0)] < 0)) {
      HBServices.Lose(w, f);
      return 5;
    }
    let e = (w[(q + 3 | 0)] / 2 | 0), mid = HBServices.Keep(w, e, w[(q + 4 | 0)], 130), top = (HBServices.StubZ(type) + 40 | 0), cost = 40;
    w[(q + 9 | 0)] = mid;
    if ((w[(q + 7 | 0)] <= 400)) {
      let found = false;
      for (let d = 0; ((d <= 600) && !found); d = (d + 50 | 0)) {
        let a = HBServices.Keep(w, e, (mid + d | 0), 130), b = HBServices.Keep(w, e, (mid - d | 0), 130);
        if (HBServices.Free(w, e, (a - 110 | 0), (a + 110 | 0), 0, top)) {
          w[(q + 9 | 0)] = a;
          found = true;
        }
        else if (HBServices.Free(w, e, (b - 110 | 0), (b + 110 | 0), 0, top)) {
          w[(q + 9 | 0)] = b;
          found = true;
        }
      }
      if (!found) w[(q + 7 | 0)] = 401;
    }
    let reach = (Math.max(HBServices.Half(t, w, f, 0), HBServices.Half(t, w, f, 1)) + 250);
    let end = HBStore.At(t[0]), id = w[((80 + Math.imul(lv, 10) | 0) + 1 | 0)];
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if ((((t[(o + 1 | 0)] !== 8) || (t[(o + 11 | 0)] === 1)) || (t[(o + 2 | 0)] !== id))) continue;
      for (let side = 0; (side < 2); side++) {
        let dx = (t[(o + (((side === 0) ? 3 : 6)) | 0)] - w[(q + 10 | 0)] | 0), dy = (t[(o + (((side === 0) ? 4 : 7)) | 0)] - w[(q + 11 | 0)] | 0);
        if ((((((dx < reach) && (dx > (-reach))) && (dy < reach)) && (dy > (-reach))) && (t[(o + (((side === 0) ? 5 : 8)) | 0)] > (-100)))) w[(q + 12 | 0)] = (w[(q + 12 | 0)] | ((1 << t[(o + 9 | 0)])));
      }
    }
    return (cost + Math.imul(2, t[0]) | 0);
  },
  Reach(t, w, f, s) {
    let q = (17200 + Math.imul(f, 16) | 0), h = w[(q + 3 | 0)], e = (h / 2 | 0);
    let c = HBStore.Cos(w[(q + 15 | 0)]), sn = HBStore.Sin(w[(q + 15 | 0)]), hd = (HBServices.Half(t, w, f, 0) - 60), hw = (HBServices.Half(t, w, f, 1) - 30), nx = HBServices.FaceX(w, h), ny = HBServices.FaceY(w, h);
    if ((w[(q + 7 | 0)] > 400)) return false;
    HBServices.At(w, e, s);
    let x = w[20], y = w[21];
    for (let d = w[((6160 + Math.imul(e, 14) | 0) + 11 | 0)]; (d <= ((w[((6160 + Math.imul(e, 14) | 0) + 11 | 0)] + 400 | 0) + 100 | 0)); d = (d + 20 | 0)) {
      let px = ((x + (nx * d)) - w[(q + 10 | 0)]), py = ((y + (ny * d)) - w[(q + 11 | 0)]);
      if (((Math.abs(((px * c) + (py * sn))) > hd) || (Math.abs(((py * c) - (px * sn))) > hw))) continue;
      w[20] = HBGrid.Round((x + (nx * d)));
      w[21] = HBGrid.Round((y + (ny * d)));
      return true;
    }
    return false;
  },
  FromFloor(type) {
    return (((type === 8) || (type === 9)) || (type === 10));
  },
  DrainSize(type) {
    return ((type === 8) ? 80 : 50);
  },
  Cluster(w) {
    let k = w[3], seed = 1000000000;
    if ((k === 0)) {
      for (let s = 0; (s < w[19]); s++) if (((seed === 1000000000) && (w[((36648 + Math.imul(s, 6) | 0) + 0 | 0)] === 0))) seed = ((-1) - s | 0);
      for (let pass = 0; (pass < 2); pass++) for (let f = 0; (f < w[14]); f++) if (((((seed === 1000000000) && (w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] === 0)) && HBServices.Needs(w, f, 2)) && (((pass === 1) || (w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)] === 8))))) seed = f;
      if ((seed === 1000000000)) {
        HBServices.Go(w, 36);
        return 5;
      }
      w[62] = seed;
      HBServices.Target(w, seed);
      HBServices.Go(w, 35);
      w[32] = (-1);
      w[36] = 1000000000;
      w[48] = 0;
      w[42] = (-900000);
      w[43] = (-900000);
      return (5 + w[14] | 0);
    }
    for (let s = 0; (s < w[19]); s++) if ((((seed === 1000000000) && (w[((36648 + Math.imul(s, 6) | 0) + 0 | 0)] === k)) && (w[((36648 + Math.imul(s, 6) | 0) + 4 | 0)] === 0))) seed = ((-1) - s | 0);
    for (let pass = 0; (pass < 2); pass++) for (let f = 0; (f < w[14]); f++) if ((((((seed === 1000000000) && (w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] === k)) && (w[((17200 + Math.imul(f, 16) | 0) + 14 | 0)] === 0)) && HBServices.Needs(w, f, 2)) && (((pass === 1) || (w[((17200 + Math.imul(f, 16) | 0) + 8 | 0)] === 8))))) seed = f;
    if ((seed === 1000000000)) {
      w[3] = (k - 1 | 0);
      return (5 + w[14] | 0);
    }
    w[62] = seed;
    HBServices.Target(w, seed);
    HBServices.Column(w, (k - 1 | 0), 90, 0, 33);
    return (5 + w[14] | 0);
  },
  Target(w, seed) {
    if ((seed < 0)) HBServices.At(w, w[((36648 + Math.imul((((-1) - seed | 0)), 6) | 0) + 1 | 0)], w[((36648 + Math.imul((((-1) - seed | 0)), 6) | 0) + 2 | 0)]);
    else HBServices.At(w, (w[((17200 + Math.imul(seed, 16) | 0) + 3 | 0)] / 2 | 0), w[((17200 + Math.imul(seed, 16) | 0) + 9 | 0)]);
    w[37] = w[20];
    w[38] = w[21];
  },
  Across(t, w, f) {
    let q = (17200 + Math.imul(f, 16) | 0), e = (w[(q + 3 | 0)] / 2 | 0), s = w[(q + 9 | 0)];
    if ((!HBServices.FromFloor(w[(q + 8 | 0)]) && HBServices.Reach(t, w, f, s))) return 0;
    HBServices.At(w, e, s);
    return HBGrid.Round(HBServices.Off(w, w[(q + 10 | 0)], w[(q + 11 | 0)]));
  },
  Drain(t, w) {
    let k = w[24], seed = w[62], cost = 50, far = 1, joined = 0;
    for (let f = 0; (f < w[14]); f++) {
      let q = (17200 + Math.imul(f, 16) | 0);
      if ((((w[(q + 1 | 0)] !== k) || (w[(q + 14 | 0)] !== 0)) || !HBServices.Needs(w, f, 2))) continue;
      cost = (cost + 40 | 0);
      let e = (w[(q + 3 | 0)] / 2 | 0), d = HBServices.Dist(w, e, w[(q + 9 | 0)]);
      if ((d >= 1000000000)) {
        if (((k === 0) || (f === seed))) HBServices.Lose(w, f);
        continue;
      }
      if (((k > 0) && (f !== seed))) {
        HBServices.At(w, e, w[(q + 9 | 0)]);
        if (((d > 7000) || (HBServices.Off(w, w[37], w[38]) > 4800))) continue;
      }
      d = (d + HBServices.Across(t, w, f) | 0);
      if ((d > far)) far = d;
      w[(q + 14 | 0)] = 1;
    }
    for (let s = 0; (s < w[19]); s++) {
      let q = (36648 + Math.imul(s, 6) | 0);
      if (((w[(q + 0 | 0)] !== k) || (w[(q + 4 | 0)] !== 0))) continue;
      let d = HBServices.Dist(w, w[(q + 1 | 0)], w[(q + 2 | 0)]);
      if ((d >= 1000000000)) {
        if (((k === 0) || (((-1) - s | 0) === seed))) HBServices.LoseStack(w, s);
        continue;
      }
      if ((((k > 0) && (((-1) - s | 0) !== seed)) && (d > 7000))) continue;
      if ((d > far)) far = d;
      w[(q + 4 | 0)] = 2;
      joined++;
    }
    let top = ((k === 0) ? (-Math.max(200, (w[89] + 60 | 0)) | 0) : (-140)), room = ((k === 0) ? 1500 : Math.max(60, ((w[((80 + Math.imul(k, 10) | 0) + 9 | 0)] + (-140) | 0) - 40 | 0)));
    w[50] = Math.max(10, Math.min(20, (Math.imul(room, 1000) / far | 0)));
    w[49] = (top - HBGrid.Round(((far * w[50]) / 1000)) | 0);
    HBServices.Uncover(w, w[26]);
    for (let f = 0; (f < w[14]); f++) {
      let q = (17200 + Math.imul(f, 16) | 0);
      if (((w[(q + 1 | 0)] !== k) || (w[(q + 14 | 0)] !== 1))) continue;
      cost = (cost + 60 | 0);
      w[(q + 14 | 0)] = 2;
      let type = w[(q + 8 | 0)], e = (w[(q + 3 | 0)] / 2 | 0), s = w[(q + 9 | 0)], size = HBServices.DrainSize(type), z = HBServices.Height(w, HBServices.Dist(w, e, s)), across = HBServices.Across(t, w, f), x = w[(q + 10 | 0)], y = w[(q + 11 | 0)], dr = 2;
      w[(q + 5 | 0)] = z;
      w[(q + 6 | 0)] = w[19];
      if ((across > 0)) {
        let zf = (z + Math.max(1, HBGrid.Round(((across * w[50]) / 1000))) | 0);
        HBServices.Water(w, k, dr, size, x, y, (HBServices.FromFloor(type) ? 40 : 450), x, y, zf);
        HBServices.At(w, e, s);
        HBServices.Water(w, k, dr, size, x, y, zf, w[20], w[21], z);
      }
      else {
        HBServices.Reach(t, w, f, s);
        let sx = w[20], sy = w[21];
        HBServices.At(w, e, s);
        HBServices.Water(w, k, dr, size, sx, sy, 455, w[20], w[21], 450);
        HBServices.Water(w, k, dr, size, w[20], w[21], 450, w[20], w[21], z);
      }
      HBServices.Tap(w, e, s, size);
      if ((((k > 0) && (joined === 0)) && (HBServices.Dist(w, e, s) < (((type === 8) ? 3600 : 2400))))) w[(q + 13 | 0)] = 1;
    }
    for (let s = 0; (s < w[19]); s++) {
      let q = (36648 + Math.imul(s, 6) | 0);
      if (((w[(q + 0 | 0)] !== k) || (w[(q + 4 | 0)] !== 2))) continue;
      w[(q + 4 | 0)] = 1;
      w[(q + 5 | 0)] = w[19];
      HBServices.At(w, w[(q + 1 | 0)], w[(q + 2 | 0)]);
      HBServices.Water(w, k, 2, 80, w[20], w[21], w[(q + 3 | 0)], w[20], w[21], HBServices.Height(w, HBServices.Dist(w, w[(q + 1 | 0)], w[(q + 2 | 0)])));
      HBServices.Tap(w, w[(q + 1 | 0)], w[(q + 2 | 0)], 80);
    }
    HBServices.Draw(w, 8, 2, ((k === 0) ? 0 : 80));
    HBServices.At(w, w[25], w[26]);
    let rx = w[20], ry = w[21];
    if ((k === 0)) {
      HBServices.Water(w, 0, 2, 100, rx, ry, w[49], HBGrid.Round((rx + (HBServices.FaceX(w, w[67]) * 1200))), HBGrid.Round((ry + (HBServices.FaceY(w, w[67]) * 1200))), (w[49] - 24 | 0));
      HBServices.Go(w, 36);
      return cost;
    }
    if ((w[19] >= 24)) return HBServices.Stop(w, (-7));
    HBServices.At(w, w[32], w[33]);
    let link = (w[49] - HBGrid.Round((((HBServices.Off(w, rx, ry) * 20) / 1000) + 0.49)) | 0), n = (36648 + Math.imul(w[19], 6) | 0);
    HBServices.Water(w, k, 2, 80, rx, ry, w[49], w[20], w[21], link);
    w[(n + 0 | 0)] = (k - 1 | 0);
    w[(n + 1 | 0)] = w[32];
    w[(n + 2 | 0)] = w[33];
    w[(n + 3 | 0)] = ((link + w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] | 0) - w[((80 + Math.imul(((k - 1 | 0)), 10) | 0) + 2 | 0)] | 0);
    w[(n + 4 | 0)] = 0;
    w[(n + 5 | 0)] = (-1);
    w[19] = (w[19] + 1 | 0);
    if ((joined === 0)) {
      if (HBServices.Clear(t, w, k, w[34], w[35], 0)) {
        HBServices.ToRoof(w, k, rx, ry, w[49]);
      }
      else for (let f = 0; (f < w[14]); f++) if ((w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] === k)) w[((17200 + Math.imul(f, 16) | 0) + 13 | 0)] = 0;
    }
    w[2] = 32;
    w[3] = k;
    w[4] = 0;
    return (cost + 50 | 0);
  },
  ToRoof(w, k, x, y, z) {
    let l = (80 + Math.imul(((w[7] - 1 | 0)), 10) | 0);
    HBServices.Water(w, k, 3, 50, x, y, z, x, y, Math.min(7900, (((w[(l + 2 | 0)] + w[(l + 3 | 0)] | 0) + 700 | 0) - w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] | 0)));
    w[56] = (w[56] + 1 | 0);
  },
  Vent(t, w, f) {
    let q = (17200 + Math.imul(f, 16) | 0);
    if (((w[(q + 14 | 0)] !== 2) || (w[(q + 13 | 0)] !== 0))) return 1;
    let k = w[(q + 1 | 0)], e = (w[(q + 3 | 0)] / 2 | 0), s = w[(q + 9 | 0)], g = (6160 + Math.imul(e, 14) | 0), from = ((HBServices.FromFloor(w[(q + 8 | 0)]) || (HBServices.Across(t, w, f) > 0)) ? w[(q + 5 | 0)] : 450), cost = 50;
    w[22] = w[16];
    HBServices.At(w, e, s);
    let x = w[20], y = w[21], at = (-1), high = 0;
    for (let pass = 0; ((pass < 3) && (at < 0)); pass++) {
      high = ((pass === 0) ? 1010 : ((pass === 1) ? 700 : 520));
      if (!HBServices.Free(w, e, (s - 30 | 0), (s + 30 | 0), 0, (high + 30 | 0))) continue;
      let left = true, right = true;
      for (let d = 0; (((d <= 1800) && (at < 0)) && ((left || right))); d = (d + 60 | 0)) {
        cost = (cost + 30 | 0);
        if ((right && ((((s + d | 0) > (w[(g + 5 | 0)] - 90 | 0)) || !HBServices.Free(w, e, s, ((s + d | 0) + 30 | 0), (high - 30 | 0), (high + 30 | 0)))))) right = false;
        if ((right && HBServices.Clear(t, w, k, e, (s + d | 0), high))) at = (s + d | 0);
        if ((left && ((((s - d | 0) < (w[(g + 4 | 0)] + 90 | 0)) || !HBServices.Free(w, e, ((s - d | 0) - 30 | 0), s, (high - 30 | 0), (high + 30 | 0)))))) left = false;
        if ((((at < 0) && left) && HBServices.Clear(t, w, k, e, (s - d | 0), high))) at = (s - d | 0);
      }
    }
    let v = 3;
    if ((at >= 0)) {
      HBServices.Water(w, k, v, 50, x, y, from, x, y, high);
      HBServices.At(w, e, at);
      HBServices.Water(w, k, v, 50, x, y, high, w[20], w[21], high);
      HBServices.ToRoof(w, k, w[20], w[21], high);
    }
    else {
      for (let d = 60; ((d <= 2400) && (at < 0)); d = (d + 60 | 0)) {
        cost = (cost + 30 | 0);
        if ((((s + d | 0) <= (w[(g + 5 | 0)] - 90 | 0)) && HBServices.Clear(t, w, k, e, (s + d | 0), 0))) at = (s + d | 0);
        else if ((((s - d | 0) >= (w[(g + 4 | 0)] + 90 | 0)) && HBServices.Clear(t, w, k, e, (s - d | 0), 0))) at = (s - d | 0);
      }
      let deck = w[(q + 5 | 0)];
      if ((at >= 0)) {
        HBServices.At(w, e, at);
        HBServices.Water(w, k, v, 50, x, y, deck, w[20], w[21], (deck + 10 | 0));
        HBServices.ToRoof(w, k, w[20], w[21], (deck + 10 | 0));
      }
      else if (HBServices.Free(w, e, (s - 30 | 0), (s + 30 | 0), 0, 510)) HBServices.Water(w, k, v, 50, x, y, from, x, y, (HBServices.Free(w, e, (s - 30 | 0), (s + 30 | 0), 0, 930) ? 900 : 480));
      else HBServices.Water(w, k, v, 50, w[(q + 10 | 0)], w[(q + 11 | 0)], (HBServices.FromFloor(w[(q + 8 | 0)]) ? 40 : 450), w[(q + 10 | 0)], w[(q + 11 | 0)], (HBServices.FromFloor(w[(q + 8 | 0)]) ? 300 : 700));
    }
    for (let o = 0; (o < w[14]); o++) {
      let p = (17200 + Math.imul(o, 16) | 0);
      if ((((w[(p + 1 | 0)] !== k) || (w[(p + 14 | 0)] !== 2)) || (w[(p + 13 | 0)] !== 0))) continue;
      HBServices.At(w, (w[(p + 3 | 0)] / 2 | 0), w[(p + 9 | 0)]);
      if ((HBServices.Off(w, x, y) <= (((w[(p + 8 | 0)] === 8) ? 3000 : 2000)))) w[(p + 13 | 0)] = 1;
    }
    w[(q + 13 | 0)] = 1;
    return (cost + Math.imul(w[14], 4) | 0);
  },
  Outside(w, h) {
    if (((w[((13160 + Math.imul(h, 3) | 0) + 1 | 0)] >= 0) || (((w[((6160 + Math.imul((h / 2 | 0), 14) | 0) + 6 | 0)] & 2)) === 0))) return 1;
    let e = (h / 2 | 0), s = HBServices.Keep(w, e, HBServices.Along(w, e, w[37], w[38]), 200);
    for (let k = 0; (k < 2); k++) {
      HBServices.At(w, e, s);
      if ((HBServices.Off(w, w[42], w[43]) >= 450)) break;
      s = HBServices.Keep(w, e, (s + (((s > (((w[((6160 + Math.imul(e, 14) | 0) + 4 | 0)] + w[((6160 + Math.imul(e, 14) | 0) + 5 | 0)] | 0)) / 2 | 0)) ? (-500) : 500)) | 0), 200);
    }
    HBServices.At(w, e, s);
    let d = HBServices.Off(w, w[37], w[38]);
    if (((d >= w[36]) || (((w[48] === 0) && (HBServices.Off(w, w[42], w[43]) < 450))))) return 10;
    if ((HBServices.RoomAt(w, 0, (w[20] + (HBServices.FaceX(w, h) * 1200)), (w[21] + (HBServices.FaceY(w, h) * 1200))) >= 0)) return 40;
    w[36] = HBGrid.Round(d);
    w[32] = e;
    w[33] = s;
    w[67] = h;
    return 40;
  },
  LaneOf(type) {
    return ((type === 0) ? (-40) : (-90));
  },
  Aside(w, h, s, type) {
    let left = (((h % 2 | 0) === 0) ? 75 : (-75));
    return HBServices.Keep(w, (h / 2 | 0), (s + (((type === 1) ? left : (-left | 0))) | 0), 20);
  },
  Net(t, w, k) {
    let type = w[61], lane = HBServices.LaneOf(type), cost = 40, up = (36792 + Math.imul(k, 4) | 0), down = (36792 + Math.imul(((k - 1 | 0)), 4) | 0), off = ((type === 0) ? (-45) : 45);
    w[49] = lane;
    w[50] = 0;
    HBServices.Uncover(w, w[26]);
    if (((type === 1) && (k === w[58]))) HBServices.Supply(t, w, w[45], 1, lane, false);
    let above = false, below = false;
    for (let f = 0; (f < w[14]); f++) {
      if (!HBServices.Needs(w, f, type)) continue;
      let q = (17200 + Math.imul(f, 16) | 0);
      if ((w[(q + 1 | 0)] > k)) above = true;
      if ((w[(q + 1 | 0)] < k)) below = true;
      if ((w[(q + 1 | 0)] !== k)) continue;
      cost = (cost + 80 | 0);
      if ((HBServices.Dist(w, (w[(q + 3 | 0)] / 2 | 0), HBServices.Aside(w, w[(q + 3 | 0)], w[(q + 9 | 0)], type)) >= 1000000000)) {
        HBServices.Lose(w, f);
        continue;
      }
      HBServices.Supply(t, w, f, type, lane, true);
    }
    let goUp = (((above && (w[59] > 0)) && (w[up] >= 0)) && (HBServices.Dist(w, w[up], (w[(up + 1 | 0)] + off | 0)) < 1000000000));
    if (goUp) HBServices.Tap(w, w[up], (w[(up + 1 | 0)] + off | 0), 22);
    let goDown = false;
    let ds = 0, qx = 0, qy = 0, dz = 0;
    if ((((below && (k > 0)) && (((w[59] < 0) || (k === w[58])))) && (w[down] >= 0))) {
      HBServices.At(w, w[down], (w[(down + 1 | 0)] + off | 0));
      qx = w[20];
      qy = w[21];
      ds = HBServices.Along(w, w[(down + 2 | 0)], qx, qy);
      goDown = (HBServices.Dist(w, w[(down + 2 | 0)], ds) < 1000000000);
      if (goDown) HBServices.Tap(w, w[(down + 2 | 0)], ds, 22);
    }
    HBServices.Draw(w, 8, type, 22);
    if (goDown) {
      dz = (w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] - w[((80 + Math.imul(((k - 1 | 0)), 10) | 0) + 2 | 0)] | 0);
      HBServices.At(w, w[(down + 2 | 0)], ds);
      HBServices.Water(w, k, type, 22, w[20], w[21], lane, qx, qy, lane);
      HBServices.Water(w, (k - 1 | 0), type, 22, qx, qy, (lane + dz | 0), qx, qy, lane);
    }
    if (goUp) {
      dz = (w[((80 + Math.imul(((k + 1 | 0)), 10) | 0) + 2 | 0)] - w[((80 + Math.imul(k, 10) | 0) + 2 | 0)] | 0);
      HBServices.At(w, w[up], (w[(up + 1 | 0)] + off | 0));
      qx = w[20];
      qy = w[21];
      HBServices.Water(w, k, type, 22, qx, qy, lane, qx, qy, (lane + dz | 0));
      let s = HBServices.Along(w, w[(up + 2 | 0)], qx, qy);
      HBServices.At(w, w[(up + 2 | 0)], s);
      HBServices.Water(w, (k + 1 | 0), type, 22, qx, qy, lane, w[20], w[21], lane);
      w[65] = w[(up + 2 | 0)];
      w[66] = s;
      w[3] = (k + 1 | 0);
      w[2] = 39;
      return cost;
    }
    if ((w[59] > 0)) {
      if (above) HBServices.MissAbove(w, k, type);
      w[59] = (-1);
      k = w[58];
    }
    for (let f = 0; (f < w[14]); f++) if ((HBServices.Needs(w, f, type) && (w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] < k))) goDown = true;
    if ((((k > 0) && goDown) && (w[(36792 + Math.imul(((k - 1 | 0)), 4) | 0)] >= 0))) {
      w[65] = w[(36792 + Math.imul(((k - 1 | 0)), 4) | 0)];
      w[66] = (w[((36792 + Math.imul(((k - 1 | 0)), 4) | 0) + 1 | 0)] + off | 0);
      w[3] = (k - 1 | 0);
      w[2] = 39;
      return cost;
    }
    if ((type === 1)) {
      HBServices.Go(w, 60);
      return cost;
    }
    let hq = (17200 + Math.imul(w[45], 16) | 0);
    if (((w[45] < 0) || (w[(hq + 14 | 0)] === (-9)))) {
      HBServices.Go(w, 60);
      return cost;
    }
    w[61] = 1;
    w[58] = w[(hq + 1 | 0)];
    w[59] = 1;
    w[65] = (w[(hq + 3 | 0)] / 2 | 0);
    w[66] = HBServices.Aside(w, w[(hq + 3 | 0)], w[(hq + 9 | 0)], 1);
    w[3] = w[58];
    w[2] = 39;
    return cost;
  },
  MissAbove(w, k, type) {
    for (let f = 0; (f < w[14]); f++) if (((w[((17200 + Math.imul(f, 16) | 0) + 1 | 0)] > k) && HBServices.Needs(w, f, type))) HBServices.Lose(w, f);
  },
  Supply(t, w, f, type, lane, tap) {
    let q = (17200 + Math.imul(f, 16) | 0), h = w[(q + 3 | 0)], e = (h / 2 | 0), k = w[(q + 1 | 0)], s = HBServices.Aside(w, h, w[(q + 9 | 0)], type), z = HBServices.StubZ(w[(q + 8 | 0)]), size = ((w[(q + 8 | 0)] === 12) ? 22 : 16);
    let wall = HBServices.Reach(t, w, f, s);
    let x = w[20], y = w[21];
    HBServices.At(w, e, s);
    if (wall) {
      HBServices.Water(w, k, type, size, w[20], w[21], lane, w[20], w[21], z);
      HBServices.Water(w, k, type, size, w[20], w[21], z, x, y, z);
    }
    else {
      let side = ((type === 1) ? 60 : (-60));
      x = HBGrid.Round((w[(q + 10 | 0)] + (HBServices.FaceY(w, h) * side)));
      y = HBGrid.Round((w[(q + 11 | 0)] - (HBServices.FaceX(w, h) * side)));
      HBServices.Water(w, k, type, size, w[20], w[21], lane, x, y, lane);
      HBServices.Water(w, k, type, size, x, y, lane, x, y, z);
    }
    if (tap) HBServices.Tap(w, e, s, 22);
  },
};

export const HBSets = {
  BEDROOM: 0,
  BATHROOM: 1,
  KITCHEN: 2,
  LIVING: 3,
  DINING: 4,
  STUDY: 5,
  UTILITY: 6,
  LISTS: 7,
  I_NUMBER: 0,
  I_OF: 1,
  I_CLOSED: 2,
  I_EXTRA: 8,
  INFO: 9,
  Letters(list) {
    switch (list) {
      case 0:
        return "ALQQLB";
      case 1:
        return "IHKX";
      case 2:
        return "CHPGFEFF";
      case 3:
        return "DVUSRSRWXY";
      case 4:
        return "EFX";
      case 5:
        return "BRD";
      case 6:
        return "NOMF";
      default:
        return "";
    }
  },
  ListName(list) {
    switch (list) {
      case 0:
        return "Bedroom";
      case 1:
        return "Bathroom";
      case 2:
        return "Kitchen";
      case 3:
        return "Living room";
      case 4:
        return "Dining room";
      case 5:
        return "Study";
      case 6:
        return "Utility room";
      default:
        return "";
    }
  },
  Needed(list) {
    return (((list === 0) || (list === 5)) ? 2 : ((list === 2) ? 6 : ((list === 4) ? 1 : 3)));
  },
  ListLength(list) {
    return HBSets.Letters(list).length;
  },
  ListPiece(list, i) {
    let s = HBSets.Letters(list);
    if (((i < 0) || (i >= s.length))) return (-1);
    let c = s[i];
    return (c.charCodeAt(0) - 65 | 0);
  },
  NextPiece(t, level, list, x, y, info) {
    let room = new Int32Array(8);
    info[2] = ((HBRoom.RoomAt(t, level, x, y, room) === 2) ? 1 : 0);
    let i = HBSets.Missing(t, level, list, room, (info[2] === 1), 0), needed = HBSets.Needed(list);
    info[8] = ((i >= needed) ? 1 : 0);
    info[0] = ((i < 0) ? 0 : ((i >= needed) ? ((i - needed | 0) + 1 | 0) : (i + 1 | 0)));
    info[1] = ((i >= needed) ? (HBSets.ListLength(list) - needed | 0) : needed);
    if ((i < 0)) return (-1);
    let type = HBSets.ListPiece(list, i);
    if (((type === 10) && (info[2] === 1))) {
      let at = new Int32Array(5);
      if (!HBSets.Spot(t, level, room, type, x, y, at)) return 9;
    }
    return type;
  },
  Missing(t, level, list, room, closed, start) {
    let have = new Int32Array(64);
    if (closed) {
      let end = HBStore.At(t[0]);
      for (let o = 8; (o < end); o = (o + 12 | 0)) if ((((t[(o + 1 | 0)] === 6) && (t[(o + 2 | 0)] === level)) && HBSets.Within(room, t[(o + 3 | 0)], t[(o + 4 | 0)]))) {
        let type = t[(o + 6 | 0)];
        if ((type === 9)) type = 10;
        have[type] = (have[type] + 1 | 0);
      }
    }
    let n = HBSets.ListLength(list);
    for (let i = 0; (i < n); i++) {
      let type = HBSets.ListPiece(list, i);
      if ((have[type] > 0)) have[type] = (have[type] - 1 | 0);
      else if ((i >= start)) return i;
    }
    return (-1);
  },
  Within(room, x, y) {
    return ((((x > room[0]) && (x < room[2])) && (y > room[1])) && (y < room[3]));
  },
  Furnish(t, ops, level, list, x, y) {
    ops[0] = 0;
    let room = new Int32Array(8);
    if ((HBRoom.RoomAt(t, level, x, y, room) !== 2)) return 21;
    let w = HBRoom.Copy(t), at = new Int32Array(5), rec = new Int32Array(12);
    let i = HBSets.Missing(w, level, list, room, true, 0), needed = HBSets.Needed(list);
    if (((i < 0) || (i >= needed))) return 19;
    while (((i >= 0) && (i < needed))) {
      let type = HBSets.ListPiece(list, i);
      let found = HBSets.Spot(w, level, room, type, x, y, at);
      if ((!found && (type === 10))) {
        type = 9;
        found = HBSets.Spot(w, level, room, type, x, y, at);
      }
      if ((!found && (i === 0))) {
        ops[0] = 0;
        return 20;
      }
      if (found) {
        let r = HBEdit.Add(ops, 1, 0, 6, level);
        if ((r < 0)) return 24;
        ops[(r + 3 | 0)] = at[0];
        ops[(r + 4 | 0)] = at[1];
        ops[(r + 5 | 0)] = at[2];
        ops[(r + 6 | 0)] = type;
        ops[(r + 7 | 0)] = at[3];
        ops[(r + 8 | 0)] = at[4];
        ops[(r + 9 | 0)] = HBSchema.FurnitureSize(type, 2);
        copy(ops, r, rec, 0, 12);
        rec[0] = w[1];
        if (!HBStore.Put(w, rec, 0)) return 12;
        w[1] = (w[1] + 1 | 0);
      }
      i = HBSets.Missing(w, level, list, room, true, (i + 1 | 0));
    }
    return ((ops[0] === 0) ? 20 : 0);
  },
  OSTRIDE: 5,
  MAX_OBSTACLES: 60,
  SOLID: 1,
  VIEW: 2,
  FRONT: 3,
  DOORWAY: 4,
  NoteIn(room, list, n, x0, y0, x1, y1, what) {
    if ((((((n >= 60) || (x1 <= room[0])) || (x0 >= room[2])) || (y1 <= room[1])) || (y0 >= room[3]))) return n;
    let p = Math.imul(n, 5);
    list[p] = HBGrid.Round(x0);
    list[(p + 1 | 0)] = HBGrid.Round(y0);
    list[(p + 2 | 0)] = HBGrid.Round(x1);
    list[(p + 3 | 0)] = HBGrid.Round(y1);
    list[(p + 4 | 0)] = what;
    return (n + 1 | 0);
  },
  Reach(type) {
    if ((((((type === 24) || (type === 23)) || (type === 22)) || (type === 20)) || (type === 16))) return 0;
    return 600;
  },
  Obstacles(t, level, room, list) {
    let n = 0, end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if ((t[(o + 2 | 0)] !== level)) continue;
      let kind = t[(o + 1 | 0)];
      if ((kind === 3)) {
        let w = HBStore.Find(t, t[(o + 3 | 0)]);
        if ((w < 0)) continue;
        let len = HBStore.WallLength(t, w), a = t[(o + 4 | 0)], b = (a + t[(o + 5 | 0)]);
        let ux = (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) / len), uy = (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) / len);
        let window = (t[(o + 8 | 0)] === 3);
        let deep = ((t[(w + 8 | 0)] * 0.5) + ((window ? 100 : Math.max(800, t[(o + 5 | 0)]))));
        let ax = (t[(w + 3 | 0)] + (ux * a)), ay = (t[(w + 4 | 0)] + (uy * a)), bx = (t[(w + 3 | 0)] + (ux * b)), by = (t[(w + 4 | 0)] + (uy * b));
        let sx = (Math.abs(uy) * deep), sy = (Math.abs(ux) * deep);
        n = HBSets.NoteIn(room, list, n, (Math.min(ax, bx) - sx), (Math.min(ay, by) - sy), (Math.max(ax, bx) + sx), (Math.max(ay, by) + sy), (window ? 2 : 4));
      }
      else if (((kind === 4) && (t[(o + 7 | 0)] === 1))) n = HBSets.NoteIn(room, list, n, t[(o + 3 | 0)], t[(o + 4 | 0)], t[(o + 5 | 0)], t[(o + 6 | 0)], 1);
      else if ((kind === 5)) {
        let c = HBStore.Cos(t[(o + 5 | 0)]), s = HBStore.Sin(t[(o + 5 | 0)]), half = (t[(o + 6 | 0)] * 0.5), run = t[(o + 7 | 0)];
        let ax = (t[(o + 3 | 0)] - (800 * c)), ay = (t[(o + 4 | 0)] - (800 * s)), bx = (t[(o + 3 | 0)] + (run * c)), by = (t[(o + 4 | 0)] + (run * s));
        let sx = (Math.abs(s) * half), sy = (Math.abs(c) * half);
        n = HBSets.NoteIn(room, list, n, (Math.min(ax, bx) - sx), (Math.min(ay, by) - sy), (Math.max(ax, bx) + sx), (Math.max(ay, by) + sy), 1);
      }
      else if (((kind === 6) && (t[(o + 6 | 0)] !== 24))) {
        let type = t[(o + 6 | 0)];
        let c = HBStore.Cos(t[(o + 5 | 0)]), s = HBStore.Sin(t[(o + 5 | 0)]), d = (t[(o + 8 | 0)] * 0.5), w = (t[(o + 7 | 0)] * 0.5);
        let hx = ((Math.abs(c) * d) + (Math.abs(s) * w)), hy = ((Math.abs(s) * d) + (Math.abs(c) * w)), x = t[(o + 3 | 0)], y = t[(o + 4 | 0)];
        n = HBSets.NoteIn(room, list, n, (x - hx), (y - hy), (x + hx), (y + hy), 1);
        let k = ((type === 1) ? (-HBSets.Reach(type) | 0) : HBSets.Reach(type));
        if ((type === 4)) n = HBSets.NoteIn(room, list, n, ((x - hx) - 500), ((y - hy) - 500), ((x + hx) + 500), ((y + hy) + 500), 3);
        else if ((k !== 0)) n = HBSets.NoteIn(room, list, n, ((x - hx) + (c * k)), ((y - hy) + (s * k)), ((x + hx) + (c * k)), ((y + hy) + (s * k)), 3);
      }
    }
    return n;
  },
  Hits(list, n, x0, y0, x1, y1, tall, front, solid) {
    for (let i = 0; (i < n); i++) {
      let p = Math.imul(i, 5), what = list[(p + 4 | 0)];
      if ((((((what === 2) && !tall)) || (((what === 3) && !front))) || (((what === 4) && solid)))) continue;
      if (((((x0 < (list[(p + 2 | 0)] - 3 | 0)) && (x1 > (list[p] + 3 | 0))) && (y0 < (list[(p + 3 | 0)] - 3 | 0))) && (y1 > (list[(p + 1 | 0)] + 3 | 0)))) return true;
    }
    return false;
  },
  Find(t, level, room, type, x, y) {
    let best = (-1), end = HBStore.At(t[0]);
    let near = 1000000000000;
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if (((((t[(o + 1 | 0)] !== 6) || (t[(o + 2 | 0)] !== level)) || (t[(o + 6 | 0)] !== type)) || !HBSets.Within(room, t[(o + 3 | 0)], t[(o + 4 | 0)]))) continue;
      let dx = (t[(o + 3 | 0)] - x), dy = (t[(o + 4 | 0)] - y), d = ((dx * dx) + (dy * dy));
      if ((d < near)) {
        near = d;
        best = o;
      }
    }
    return best;
  },
  PartnerOf(type) {
    if (((type === 16) || (type === 11))) return 0;
    if ((((((type === 21) || (type === 20)) || (type === 18)) || (type === 24)) || (type === 22))) return 3;
    if ((((type === 7) || (type === 5)) || (type === 6))) return 2;
    if ((((type === 15) || (type === 10)) || (type === 9))) return 7;
    if ((type === 14)) return 13;
    if ((type === 12)) return 14;
    return (-1);
  },
  Spot(t, level, room, type, x, y, at) {
    let list = new Int32Array(300);
    let n = HBSets.Obstacles(t, level, room, list), mate = HBSets.PartnerOf(type), partner = ((mate < 0) ? (-1) : HBSets.Find(t, level, room, mate, x, y));
    at[3] = HBSchema.FurnitureSize(type, 0);
    at[4] = HBSchema.FurnitureSize(type, 1);
    let wide = (room[2] - room[0] | 0), deep = (room[3] - room[1] | 0);
    if (((type === 7) && (partner < 0))) {
      at[3] = 600;
      at[4] = 480;
    }
    if (((type === 5) && (partner >= 0))) at[3] = ((HBSets.Find(t, level, room, 5, x, y) < 0) ? 600 : 900);
    if (((type === 4) && (Math.min(wide, deep) < 3600))) {
      at[3] = 1200;
      at[4] = 800;
    }
    if (((type === 20) && (partner >= 0))) return HBSets.BeforeSofa(t, partner, list, n, room, at, 400);
    if (((type === 24) && (partner >= 0))) return HBSets.BeforeSofa(t, partner, list, 0, room, at, 100);
    if ((((type === 4) || (type === 24)) || (type === 20))) return HBSets.InTheMiddle(list, n, room, at);
    if (HBSets.AtWall(t, level, list, n, room, type, partner, x, y, at)) return true;
    if (((type !== 11) && (type !== 5))) return false;
    at[3] = ((type === 11) ? 1000 : 600);
    return HBSets.AtWall(t, level, list, n, room, type, partner, x, y, at);
  },
  DSTRIDE: 5,
  MAX_DOORS: 8,
  BATH_DOOR: 4,
  Judged(type) {
    return ((((type === 0) || (type === 1)) || (type === 2)) || (type === 3));
  },
  Wet(type) {
    return (((type === 8) || (type === 10)) || (type === 9));
  },
  HasBath(t, level, room) {
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) if (((((t[(o + 1 | 0)] === 6) && (t[(o + 2 | 0)] === level)) && HBSets.Wet(t[(o + 6 | 0)])) && HBSets.Within(room, t[(o + 3 | 0)], t[(o + 4 | 0)]))) return true;
    return false;
  },
  Doors(t, level, room, doors) {
    let n = 0, end = HBStore.At(t[0]);
    let beyond = new Int32Array(8);
    let own = HBSets.HasBath(t, level, room);
    for (let o = 8; ((o < end) && (n < 8)); o = (o + 12 | 0)) {
      if ((((t[(o + 1 | 0)] !== 3) || (t[(o + 2 | 0)] !== level)) || (t[(o + 8 | 0)] === 3))) continue;
      let w = HBStore.Find(t, t[(o + 3 | 0)]);
      if ((w < 0)) continue;
      let len = HBStore.WallLength(t, w), k = (((t[(o + 4 | 0)] + (t[(o + 5 | 0)] * 0.5))) / len), reach = (t[(w + 8 | 0)] + 30 | 0);
      let x = (t[(w + 3 | 0)] + (((t[(w + 5 | 0)] - t[(w + 3 | 0)] | 0)) * k)), y = (t[(w + 4 | 0)] + (((t[(w + 6 | 0)] - t[(w + 4 | 0)] | 0)) * k));
      let along = (Math.abs((t[(w + 3 | 0)] - t[(w + 5 | 0)] | 0)) < Math.abs((t[(w + 4 | 0)] - t[(w + 6 | 0)] | 0)));
      let side = (-1);
      if (((along && (y > room[1])) && (y < room[3]))) side = ((Math.abs((x - room[0])) < reach) ? 0 : ((Math.abs((x - room[2])) < reach) ? 2 : (-1)));
      if (((!along && (x > room[0])) && (x < room[2]))) side = ((Math.abs((y - room[1])) < reach) ? 1 : ((Math.abs((y - room[3])) < reach) ? 3 : (-1)));
      if ((side < 0)) continue;
      let out0 = ((side < 2) ? (-400) : 400);
      let bath = ((!own && (HBRoom.RoomAt(t, level, (((side % 2 | 0) === 0) ? (x + out0) : x), (((side % 2 | 0) === 0) ? y : (y + out0)), beyond) === 2)) && HBSets.HasBath(t, level, beyond));
      let p = Math.imul(n, 5);
      doors[p] = HBGrid.Round(x);
      doors[(p + 1 | 0)] = HBGrid.Round(y);
      doors[(p + 2 | 0)] = (t[(o + 5 | 0)] / 2 | 0);
      doors[(p + 3 | 0)] = (side + ((((t[(o + 8 | 0)] === 4) && (t[(o + 5 | 0)] > 1200)) ? 8 : 0)) | 0);
      doors[(p + 4 | 0)] = (bath ? 1 : 0);
      n++;
    }
    return n;
  },
  Findings(t, level, room, list, n, doors, count, type, x, y, c, s, hx, hy, hd, hw) {
    let bed = (type === 0), desk = (type === 1), stove = (type === 2);
    let at = (bed ? ((-hd) + 300) : (desk ? ((-hd) - 350) : (stove ? (hd + 350) : 0))), look = (stove ? (-1) : 1), px = (x + (c * at)), py = (y + (s * at)), bad = 0;
    let any = false, sees = false, back = false, line = false;
    for (let i = 0; (i < count); i++) {
      let p = Math.imul(i, 5);
      let vx = (doors[p] - px), vy = (doors[(p + 1 | 0)] - py), dist = (Math.sqrt(((vx * vx) + (vy * vy))) + 1), ahead = (((((vx * c) + (vy * s))) * look) / dist);
      let bath = (doors[(p + 4 | 0)] === 1);
      if (!bath) {
        any = true;
        if ((ahead > (-0.25))) sees = true;
        if ((ahead < (-0.7))) back = true;
      }
      if ((((type === 3) || (doors[(p + 3 | 0)] >= 8)) || line)) continue;
      let off = (((doors[(p + 3 | 0)] % 2 | 0) === 0) ? (Math.abs((y - doors[(p + 1 | 0)])) - hy) : (Math.abs((x - doors[p])) - hx));
      if ((off > doors[(p + 2 | 0)])) continue;
      line = true;
      let wx = (doors[p] - x), wy = (doors[(p + 1 | 0)] - y), feet = ((((wx * c) + (wy * s))) / ((Math.sqrt(((wx * wx) + (wy * wy))) + 1)));
      bad = (bad + (desk ? 1500 : (((bed && !bath) && (feet > 0.8)) ? 3000000 : 2000000)));
    }
    let bx = (x - (c * ((hd + ((desk ? 1000 : 60)))))), by = (y - (s * ((hd + ((desk ? 1000 : 60)))))), tx = (((Math.abs(s) * hw) * 0.7) + 20), ty = (((Math.abs(c) * hw) * 0.7) + 20);
    for (let i = 0; (i < n); i++) {
      let p = Math.imul(i, 5);
      if ((((((list[(p + 4 | 0)] === 2) && ((bx - tx) < list[(p + 2 | 0)])) && ((bx + tx) > list[p])) && ((by - ty) < list[(p + 3 | 0)])) && ((by + ty) > list[(p + 1 | 0)]))) {
        bad = (bad + (bed ? 2000000 : 1500));
        break;
      }
    }
    if (((bed && any) && !sees)) bad = (bad + 2000000);
    if (((desk && any) && ((back || !sees)))) bad = (bad + 2000000);
    if (((!bed && !desk) && back)) bad = (bad + 1500);
    if (!bed) return bad;
    let end = HBStore.At(t[0]);
    for (let o = 8; (o < end); o = (o + 12 | 0)) {
      if (((((t[(o + 1 | 0)] !== 6) || (t[(o + 2 | 0)] !== level)) || !HBSets.Wet(t[(o + 6 | 0)])) || HBSets.Within(room, t[(o + 3 | 0)], t[(o + 4 | 0)]))) continue;
      let dx = (t[(o + 3 | 0)] - ((x - (c * hd)))), dy = (t[(o + 4 | 0)] - ((y - (s * hd)))), past = (-(((dx * c) + (dy * s)))), lat = Math.abs(((dy * c) - (dx * s)));
      if ((((past < 0) || (past > 1300)) || (lat > (hw + 500)))) continue;
      bad = (bad + ((t[(o + 6 | 0)] === 8) ? 2000000 : 1500));
    }
    return bad;
  },
  BeforeSofa(t, sofa, list, n, room, at, gap) {
    let rot = t[(sofa + 5 | 0)];
    let c = HBStore.Cos(rot), s = HBStore.Sin(rot), k = (((t[(sofa + 8 | 0)] * 0.5) + gap) + (at[4] * 0.5));
    at[0] = HBGrid.Round((t[(sofa + 3 | 0)] + (c * k)));
    at[1] = HBGrid.Round((t[(sofa + 4 | 0)] + (s * k)));
    at[2] = rot;
    let hx = ((((Math.abs(c) * at[4]) + (Math.abs(s) * at[3]))) * 0.5), hy = ((((Math.abs(s) * at[4]) + (Math.abs(c) * at[3]))) * 0.5);
    if ((((((at[0] - hx) < room[0]) || ((at[0] + hx) > room[2])) || ((at[1] - hy) < room[1])) || ((at[1] + hy) > room[3]))) return false;
    return !HBSets.Hits(list, n, (at[0] - hx), (at[1] - hy), (at[0] + hx), (at[1] + hy), false, false, false);
  },
  InTheMiddle(list, n, room, at) {
    let CHAIRS = 550, STEP = 250;
    let best = 1000000000000, mx = (((room[0] + room[2] | 0)) * 0.5), my = (((room[1] + room[3] | 0)) * 0.5);
    let wide = ((room[2] - room[0] | 0) >= (room[3] - room[1] | 0));
    for (let turn = 0; ((turn < 2) && (best > 100000000000)); turn++) {
      let flat = ((turn === 0) ? wide : !wide);
      let hx = ((((flat ? at[3] : at[4])) * 0.5) + ((flat ? 150 : 550))), hy = ((((flat ? at[4] : at[3])) * 0.5) + ((flat ? 550 : 150)));
      for (let px = (room[0] + hx); (px <= ((room[2] - hx) + 1)); px = (px + 250)) for (let py = (room[1] + hy); (py <= ((room[3] - hy) + 1)); py = (py + 250)) {
        let d = ((((px - mx)) * ((px - mx))) + (((py - my)) * ((py - my))));
        if (((d >= best) || HBSets.Hits(list, n, (px - hx), (py - hy), (px + hx), (py + hy), false, true, false))) continue;
        best = d;
        at[0] = HBGrid.Round(px);
        at[1] = HBGrid.Round(py);
        at[2] = (flat ? 90 : 0);
      }
    }
    return (best < 100000000000);
  },
  AtWall(t, level, list, n, room, type, partner, x, y, at) {
    let w = at[3], d = at[4], gap = ((type === 1) ? 900 : 0);
    let use = ((type === 1) ? (-HBSets.Reach(type) | 0) : HBSets.Reach(type));
    let tall = (HBSchema.FurnitureSize(type, 2) > 1200), corner = ((((((type === 23) || (type === 22)) || (type === 8)) || (type === 13)) || (type === 10)) || (type === 9));
    let best = 1000000000000;
    let doors = new Int32Array(40);
    let doorCount = (HBSets.Judged(type) ? HBSets.Doors(t, level, room, doors) : 0);
    let apart = ((((partner >= 0) && (t[(partner + 6 | 0)] === 2)) && (((type === 7) || (type === 6)))) ? 600 : 0);
    for (let side = 0; (side < 4); side++) {
      if ((room[(4 + side | 0)] === 0)) continue;
      let upright = ((side % 2 | 0) === 0);
      let from = (upright ? room[1] : room[0]), to = (upright ? room[3] : room[2]), rot = Math.imul(side, 90);
      if (((to - from | 0) < w)) continue;
      let c = HBStore.Cos(rot), s = HBStore.Sin(rot), off = ((gap + (d * 0.5)) + 5);
      let line = ((side < 2) ? (room[side] + off) : (room[side] - off)), away = ((side === 0) ? (x - room[0]) : ((side === 1) ? (y - room[1]) : ((side === 2) ? (room[2] - x) : (room[3] - y))));
      let coarse = ((((to - from | 0) - w | 0)) / 300 | 0);
      for (let k = ((-3) - Math.imul(n, 2) | 0); (k <= coarse); k++) {
        let p;
        if ((k >= 0)) p = ((from + (w * 0.5)) + Math.imul(k, 300));
        else if ((k === (-1))) p = ((from + (w * 0.5)) + 5);
        else if ((k === (-2))) p = ((to - (w * 0.5)) - 5);
        else if ((k === (-3))) p = (((from + to | 0)) * 0.5);
        else {
          let j = ((-k | 0) - 4 | 0), q = Math.imul((j / 2 | 0), 5);
          p = (((j % 2 | 0) === 0) ? ((list[(q + ((upright ? 1 : 0)) | 0)] - (w * 0.5)) - apart) : ((list[(q + ((upright ? 3 : 2)) | 0)] + (w * 0.5)) + apart));
        }
        if ((((p - (w * 0.5)) < from) || ((p + (w * 0.5)) > to))) continue;
        let px = (upright ? line : p), py = (upright ? p : line);
        let score = ((partner < 0) ? (away * 3) : 0);
        if (corner) score = (score + Math.min(((p - (w * 0.5)) - from), ((to - p) - (w * 0.5))));
        else if ((partner < 0)) score = (score + Math.abs((p - (((from + to | 0)) * 0.5))));
        if ((partner >= 0)) {
          let dx = (px - t[(partner + 3 | 0)]), dy = (py - t[(partner + 4 | 0)]);
          let fc = HBStore.Cos(t[(partner + 5 | 0)]), fs = HBStore.Sin(t[(partner + 5 | 0)]);
          if (((type === 16) && (rot !== t[(partner + 5 | 0)]))) continue;
          if ((type === 21)) score = (score + (Math.abs(((dy * fc) - (dx * fs))) + (((((dx * fc) + (dy * fs)) > 1500) ? 0 : 9000))));
          else score = (score + (Math.sqrt(((dx * dx) + (dy * dy))) + (((rot === t[(partner + 5 | 0)]) ? 0 : 400))));
          if ((apart > 0)) {
            let ahead = Math.abs(((dx * fc) + (dy * fs))), lat = (Math.abs(((dy * fc) - (dx * fs))) - (((w + t[(partner + 7 | 0)] | 0)) * 0.5));
            if (((rot === t[(partner + 5 | 0)]) ? ((ahead < 700) && (lat < (apart - 5 | 0))) : ((lat < (-100)) && (ahead < 1900)))) score = (score + ((type === 7) ? 2000000 : 1500));
          }
        }
        if ((score >= best)) continue;
        let hx = (upright ? (d * 0.5) : (w * 0.5)), hy = (upright ? (w * 0.5) : (d * 0.5));
        if ((((((px - hx) < room[0]) || ((px + hx) > room[2])) || ((py - hy) < room[1])) || ((py + hy) > room[3]))) continue;
        if (HBSets.Hits(list, n, (px - hx), (py - hy), (px + hx), (py + hy), tall, (type !== 16), false)) continue;
        if ((use !== 0)) {
          let reach = Math.abs(use), side0 = ((use > 0) ? 1 : (-1));
          let ax = (px + (((c * side0) * d) * 0.5)), ay = (py + (((s * side0) * d) * 0.5)), bx = (ax + ((c * side0) * reach)), by = (ay + ((s * side0) * reach));
          let qx0 = (upright ? Math.min(ax, bx) : (px - hx)), qx1 = (upright ? Math.max(ax, bx) : (px + hx));
          let qy0 = (upright ? (py - hy) : Math.min(ay, by)), qy1 = (upright ? (py + hy) : Math.max(ay, by));
          if (((((qx0 < (room[0] - 5 | 0)) || (qx1 > (room[2] + 5 | 0))) || (qy0 < (room[1] - 5 | 0))) || (qy1 > (room[3] + 5 | 0)))) continue;
          if (HBSets.Hits(list, n, qx0, qy0, qx1, qy1, false, false, true)) continue;
        }
        if (HBSets.Judged(type)) {
          score = (score + HBSets.Findings(t, level, room, list, n, doors, doorCount, type, px, py, c, s, hx, hy, (d * 0.5), (w * 0.5)));
          if ((score >= best)) continue;
        }
        best = score;
        at[0] = HBGrid.Round(px);
        at[1] = HBGrid.Round(py);
        at[2] = rot;
      }
    }
    return (best < 100000000000);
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
    let WIDTH = 1000, TREAD = 260, RISER = 190;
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
    let hole = new Int32Array(4);
    if (((up < 0) || !HBTools.StairHole(ops, r, rise, t[(up + 5 | 0)], hole))) return;
    if (!HBGeom.OnFloor(t, t[up], (x + ((run * 0.7) * HBStore.Cos(dir))), (y + ((run * 0.7) * HBStore.Sin(dir))))) return;
    let h = HBEdit.Add(ops, 1, 0, 4, t[up]);
    if ((h < 0)) return;
    copy(hole, 0, ops, (h + 3 | 0), 4);
    ops[(h + 7 | 0)] = 1;
  },
  STAIR_FOOT: 550,
  StairHole(a, o, rise, depth, hole) {
    let TALL = 2400, REACH = 300;
    let dir = a[(o + 5 | 0)], steps = a[(o + 8 | 0)], run = a[(o + 7 | 0)];
    if (((dir % 90 | 0) !== 0)) return false;
    let tread = (run / ((steps - 1 | 0))), room = Math.max(0, ((rise - depth | 0) - 2400 | 0));
    let start = (Math.floor(((((((room * ((run + tread))) / rise) - tread) - 300)) / 10)) * 10);
    start = Math.max((-550), Math.min((run * 0.5), start));
    let c = HBStore.Cos(dir), s = HBStore.Sin(dir), from = start, half = (a[(o + 6 | 0)] * 0.5);
    let ax = (a[(o + 3 | 0)] + (from * c)), ay = (a[(o + 4 | 0)] + (from * s)), bx = (a[(o + 3 | 0)] + (run * c)), by = (a[(o + 4 | 0)] + (run * s));
    let sideX = (Math.abs(s) * half), sideY = (Math.abs(c) * half);
    hole[0] = HBGrid.Round((Math.min(ax, bx) - sideX));
    hole[2] = HBGrid.Round((Math.max(ax, bx) + sideX));
    hole[1] = HBGrid.Round((Math.min(ay, by) - sideY));
    hole[3] = HBGrid.Round((Math.max(ay, by) + sideY));
    return true;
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
  MoveWall(t, ops, id, dx, dy) {
    let o = HBStore.Find(t, id);
    if (((o < 0) || (((dx === 0) && (dy === 0))))) return true;
    let len = HBStore.WallLength(t, o);
    let d = ((((dy * ((t[(o + 5 | 0)] - t[(o + 3 | 0)] | 0))) - (dx * ((t[(o + 6 | 0)] - t[(o + 4 | 0)] | 0))))) / len);
    let code = HBRoom.MoveWall(t, ops, id, HBGrid.Round(d));
    return ((code === 0) || (code === 19));
  },
};
