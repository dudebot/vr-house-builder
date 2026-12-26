// A pen that writes SVG instead of painting, with the part of the canvas interface the plan uses. So paper and screen come from the same drawing code.
const n = v => +v.toFixed(2), esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
export class SvgPen {
  constructor(width, height, measure) {
    Object.assign(this, { width, height, measure, out: [], defs: [], stack: [], m: [1, 0, 0, 1, 0, 0], d: '', dash: [], clipId: 0, ids: 0, fillStyle: '#000', strokeStyle: '#000', lineWidth: 1, lineJoin: 'miter', lineCap: 'butt', globalAlpha: 1, font: '12px sans-serif', textAlign: 'start', textBaseline: 'alphabetic' });
  }
  save() { this.stack.push([this.m, this.dash, this.clipId, this.fillStyle, this.strokeStyle, this.lineWidth, this.lineJoin, this.lineCap, this.globalAlpha, this.font, this.textAlign, this.textBaseline]); }
  restore() { const s = this.stack.pop(); if (s) [this.m, this.dash, this.clipId, this.fillStyle, this.strokeStyle, this.lineWidth, this.lineJoin, this.lineCap, this.globalAlpha, this.font, this.textAlign, this.textBaseline] = s; }
  mul(a, b, c, d, e, f) { const m = this.m; this.m = [m[0] * a + m[2] * b, m[1] * a + m[3] * b, m[0] * c + m[2] * d, m[1] * c + m[3] * d, m[0] * e + m[2] * f + m[4], m[1] * e + m[3] * f + m[5]]; }
  translate(x, y) { this.mul(1, 0, 0, 1, x, y); } scale(x, y) { this.mul(x, 0, 0, y, 0, 0); } rotate(a) { const c = Math.cos(a), s = Math.sin(a); this.mul(c, s, -s, c, 0, 0); }
  pt(x, y) { const m = this.m; return `${n(m[0] * x + m[2] * y + m[4])} ${n(m[1] * x + m[3] * y + m[5])}`; }
  beginPath() { this.d = ''; } moveTo(x, y) { this.d += 'M' + this.pt(x, y); } lineTo(x, y) { this.d += (this.d ? 'L' : 'M') + this.pt(x, y); } closePath() { this.d += 'Z'; }
  bezierCurveTo(a, b, c, d, e, f) { this.d += `C${this.pt(a, b)} ${this.pt(c, d)} ${this.pt(e, f)}`; } quadraticCurveTo(a, b, c, d) { this.d += `Q${this.pt(a, b)} ${this.pt(c, d)}`; }
  rect(x, y, w, h) { this.moveTo(x, y); this.lineTo(x + w, y); this.lineTo(x + w, y + h); this.lineTo(x, y + h); this.closePath(); }
  roundRect(x, y, w, h, r) { this.moveTo(x + r, y); for (const [ax, ay, bx, by, cx, cy] of [[x + w - r, y, x + w, y, x + w, y + r], [x + w, y + h - r, x + w, y + h, x + w - r, y + h], [x + r, y + h, x, y + h, x, y + h - r], [x, y + r, x, y, x + r, y]]) { this.lineTo(ax, ay); this.quadraticCurveTo(bx, by, cx, cy); } this.closePath(); }
  arc(x, y, r, a, b, back = false) { this.ellipse(x, y, r, r, 0, a, b, back); }
  ellipse(x, y, rx, ry, turn, a, b, back = false) {
    let w = b - a; const full = Math.PI * 2; if (!back) { if (w >= full) w = full; else w = ((w % full) + full) % full; } else if (w <= -full) w = -full; else w = -(((-w % full) + full) % full);
    const steps = Math.max(1, Math.ceil(Math.abs(w) / (Math.PI / 2) - 1e-9)), k = w / steps, t = 4 / 3 * Math.tan(k / 4), ct = Math.cos(turn), st = Math.sin(turn), P = (u, v) => [x + u * rx * ct - v * ry * st, y + u * rx * st + v * ry * ct];
    for (let i = 0; i < steps; i++) { const p = a + i * k, q = p + k, cp = Math.cos(p), sp = Math.sin(p), cq = Math.cos(q), sq = Math.sin(q); if (!i) this.lineTo(...P(cp, sp)); this.bezierCurveTo(...P(cp - t * sp, sp + t * cp), ...P(cq + t * sq, sq - t * cq), ...P(cq, sq)); }
    if (Math.abs(w) >= full - 1e-9) this.closePath();
  }
  setLineDash(d) { this.dash = d; }
  put(tag, more) { this.out.push(`<${tag}${this.globalAlpha < 1 ? ` opacity="${n(this.globalAlpha)}"` : ''}${this.clipId ? ` clip-path="url(#c${this.clipId})"` : ''} ${more}`); }
  color(c, name) { const m = /^rgba\(([^)]+),\s*([\d.]+)\)$/.exec(c); return m ? `${name}="rgb(${m[1]})" ${name}-opacity="${m[2]}"` : `${name}="${esc(c)}"`; }
  fill(rule) { if (this.d) this.put('path', `d="${this.d}" ${this.color(this.fillStyle, 'fill')}${rule === 'evenodd' ? ' fill-rule="evenodd"' : ''}/>`); }
  stroke() { const s = Math.hypot(this.m[0], this.m[1]); if (this.d) this.put('path', `d="${this.d}" fill="none" ${this.color(this.strokeStyle, 'stroke')} stroke-width="${n(this.lineWidth * s)}"${this.lineJoin !== 'miter' ? ` stroke-linejoin="${this.lineJoin}"` : ''}${this.lineCap !== 'butt' ? ` stroke-linecap="${this.lineCap}"` : ''}${this.dash.length ? ` stroke-dasharray="${this.dash.map(v => n(v * s)).join(' ')}"` : ''}/>`); }
  clip(rule) { const id = ++this.ids; this.defs.push(`<clipPath id="c${id}"${this.clipId ? ` clip-path="url(#c${this.clipId})"` : ''}><path d="${this.d || 'M0 0'}"${rule === 'evenodd' ? ' clip-rule="evenodd"' : ''}/></clipPath>`); this.clipId = id; }
  fillRect(x, y, w, h) { this.beginPath(); this.rect(x, y, w, h); this.fill(); } strokeRect(x, y, w, h) { this.beginPath(); this.rect(x, y, w, h); this.stroke(); }
  measureText(s) { this.measure.font = this.font; return this.measure.measureText(s); }
  text(s, x, y, paint) {
    const f = /^(?:(italic) )?(?:(\d+|bold) )?([\d.]+)px (.*)$/.exec(this.font) ?? [, , , 12, 'sans-serif'], down = { middle: 0.35, top: 0.8, bottom: -0.2 }[this.textBaseline] ?? 0, m = this.m, at = { center: 'middle', right: 'end', end: 'end' }[this.textAlign] ?? 'start';
    this.put('text', `transform="matrix(${m.map(v => +v.toFixed(4)).join(' ')})" x="${n(x)}" y="${n(y + down * f[3])}" font-family="${esc(f[4])}" font-size="${f[3]}"${f[2] ? ` font-weight="${f[2]}"` : ''}${f[1] ? ' font-style="italic"' : ''} text-anchor="${at}" ${paint}>${esc(s)}</text>`);
  }
  fillText(s, x, y) { this.text(s, x, y, this.color(this.fillStyle, 'fill')); }
  strokeText(s, x, y) { this.text(s, x, y, `fill="none" ${this.color(this.strokeStyle, 'stroke')} stroke-width="${n(this.lineWidth)}" stroke-linejoin="round"`); }
  toString(mm) { return `<svg xmlns="http://www.w3.org/2000/svg" width="${mm ? mm[0] + 'mm' : this.width}" height="${mm ? mm[1] + 'mm' : this.height}" viewBox="0 0 ${this.width} ${this.height}"><defs>${this.defs.join('')}</defs>\n${this.out.join('\n')}\n</svg>\n`; }
}
