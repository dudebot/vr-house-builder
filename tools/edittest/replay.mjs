// The JavaScript kernel must answer the calls recorded by "edittest trace FILE" exactly like C#. Usage: node replay.mjs KERNEL.js FILE
import { createHash } from 'node:crypto'; import { readFileSync } from 'node:fs'; import { pathToFileURL } from 'node:url';
const K = await import(pathToFileURL(process.argv[2])), { HBEdit, HBStore, HBPack } = K;
const t = HBStore.Create(1500, 0, 100), ops = HBEdit.NewBatch(HBEdit.MAX_OPS), undo = HBEdit.NewBatch(HBEdit.MAX_OPS);
const l = HBEdit.Add(ops, 1, 0, 1, 0); ops[l + 4] = 2440; ops[l + 5] = 300; HBEdit.Apply(t, ops, undo);
let n = 0;
for (const line of readFileSync(process.argv[3], 'utf8').trim().split(/\r?\n/)) {
  const [c, f, a, code, hash] = line.split(' '), got = K[c][f](t, ops, ...a.split(',').map(Number)); if (got === 0) HBEdit.Apply(t, ops, undo); n++;
  const h = createHash('sha256').update(HBPack.Pack(t)).digest('hex').slice(0, 16);
  if (got !== +code || h !== hash) { console.log(`DIFFERENT at call ${n}: ${line} but ${got} ${h}`); process.exit(1); }
}
console.log(`ok: ${n} calls give the same house in C# and JavaScript`);
