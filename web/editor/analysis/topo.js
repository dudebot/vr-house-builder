// Runs the feng shui of a whole house: every floor's picture and rules (HBFlow, HBAdvice), then the net of all rooms
// (HBTopo). No page and no drawing, so checks/digest.mjs uses it as well. The C# twin is HouseRun in src/hb/FengShui.cs.
import * as K from '../../kernel.js';
import { Flow } from '../../layout.js';
const { HBFlow: F, HBAdvice: A, HBTopo: T, HBSchema: S, HBStore } = K;

/// Gives { g, q, on, levels, findings, bad, score, parts, nodes, edges }, or null when tick() said stop.
/// on: Map of level id to its Flow. findings: { level, rule, sev, id, other, line }, worst first.
export async function runHouse(t, tick = () => true) {
  const g = T.NewGraph(), q = T.NewValues(), tmp = A.NewTmp(), on = new Map(), bad = [0, 0, 0, 0]; T.Begin(t, g);
  const levels = Array.from({ length: T.Levels(g) }, (_, i) => T.LevelId(g, i));
  for (const level of levels) {
    const r = new Flow(); r.begin(t, level); on.set(level, r);
    while (r.step(t, 4000) !== F.DONE) if (await tick() === false) return null;
    r.advise(t); while (!T.Gather(t, r.m, r.f, r.pull, r.fix, r.job, tmp, g, q)); if (await tick() === false) return null;
  }
  while (!T.Step(g, q, 4000)) if (await tick() === false) return null;
  const findings = [];
  for (const [level, r] of on) {
    A.Net(g, q, r.job, r.found); g[T.G_PAINT] = 0; while (!T.Paint(g, q, r.m, r.cls, r.right, r.up, r.pull, r.phi, r.speed, 5000));
    for (let k = 0; k < A.Count(r.job); k++) { const [rule, sev, id, other, ...line] = r.found.subarray(k * A.FSTRIDE, (k + 1) * A.FSTRIDE); findings.push({ level, rule, sev, id, other, line }); bad[sev]++; }
  }
  findings.sort((a, b) => b.sev - a.sev);
  const nodes = Array.from({ length: g[T.G_NODES] }, (_, i) => {
    const n = i + 1, I = k => T.Node(g, n, k), V = k => T.Value(q, n, k);
    return { n, level: I(T.N_LEVEL), room: I(T.N_ROOM), role: I(T.N_ROLE), flags: I(T.N_FLAGS), uses: I(T.N_USES), via: I(T.N_VIA), area: V(T.N_AREA), x: V(T.N_X), y: V(T.N_Y), strength: V(T.N_P), in: V(T.N_IN), stays: V(T.N_STAY), leaks: V(T.N_LEAK), lingers: V(T.N_LINGER) };
  });
  const edges = Array.from({ length: g[T.G_EDGES] }, (_, e) => {
    const I = k => T.Edge(g, e, k), o = HBStore.Find(t, I(T.E_ID)), stair = I(T.E_KIND) === T.STAIR;
    return { e, kind: I(T.E_KIND), id: I(T.E_ID), a: I(T.E_A), b: I(T.E_B), type: I(T.E_TYPE), level: I(T.E_LEVEL), x: I(T.E_X), y: I(T.E_Y), nx: I(T.E_NX) / 1000, ny: I(T.E_NY) / 1000, x1: I(T.E_X1), y1: I(T.E_Y1), width: I(T.E_WIDTH), half: I(T.E_HALF), flags: I(T.E_FLAGS), flow: T.Flow(q, e), run: stair && o >= 0 ? t[o + S.S_RUN] : 0 };
  });
  return { g, q, on, levels, findings, bad, nodes, edges, score: T.Score(q, bad[3], bad[2], bad[1]), parts: Array.from({ length: T.PARTS }, (_, i) => ({ name: T.PartName(i), got: T.PartPoints(q, i, bad[3], bad[2], bad[1]), most: T.PartMost(i) })) };
}
