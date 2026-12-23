// A tiny rasterizer and PNG writer for plan previews (no dependencies).
import zlib from 'node:zlib';
import { writeFileSync } from 'node:fs';
export class Canvas {
  constructor(w, h, bg = [236, 232, 222]) { this.w = w; this.h = h; this.px = new Uint8Array(w * h * 3); for (let i = 0; i < w * h; i++) this.px.set(bg, i * 3); }
  set(x, y, c, a = 1) { x |= 0; y |= 0; if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const i = (y * this.w + x) * 3; for (let k = 0; k < 3; k++) this.px[i + k] = this.px[i + k] * (1 - a) + c[k] * a; }
  poly(pts, c, a = 1) { // even-odd scanline fill
    let y0 = Infinity, y1 = -Infinity; for (const p of pts) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
    for (let y = Math.max(0, Math.floor(y0)); y <= Math.min(this.h - 1, Math.ceil(y1)); y++) {
      const xs = []; const yc = y + 0.5;
      for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) { const [xi, yi] = pts[i], [xj, yj] = pts[j]; if ((yi > yc) !== (yj > yc)) xs.push(xi + (yc - yi) * (xj - xi) / (yj - yi)); }
      xs.sort((p, q) => p - q);
      for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.max(0, Math.ceil(xs[k] - 0.5)); x <= Math.min(this.w - 1, Math.floor(xs[k + 1] - 0.5)); x++) this.set(x, y, c, a);
    }
  }
  line(a, b, width, c, alpha = 1) { // thick segment as a quad + round caps
    const dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, nx = -dy / l * width / 2, ny = dx / l * width / 2;
    this.poly([[a[0] + nx, a[1] + ny], [b[0] + nx, b[1] + ny], [b[0] - nx, b[1] - ny], [a[0] - nx, a[1] - ny]], c, alpha);
    if (width > 2) { this.disc(a, width / 2, c, alpha); this.disc(b, width / 2, c, alpha); }
  }
  polyline(pts, width, c, alpha = 1) { for (let i = 0; i + 1 < pts.length; i++) this.line(pts[i], pts[i + 1], width, c, alpha); }
  disc(p, r, c, a = 1) { const pts = []; for (let i = 0; i < 16; i++) pts.push([p[0] + Math.cos(i / 16 * 6.283) * r, p[1] + Math.sin(i / 16 * 6.283) * r]); this.poly(pts, c, a); }
  save(file) {
    const raw = Buffer.alloc((this.w * 3 + 1) * this.h);
    for (let y = 0; y < this.h; y++) { raw[y * (this.w * 3 + 1)] = 0; Buffer.from(this.px.buffer, y * this.w * 3, this.w * 3).copy(raw, y * (this.w * 3 + 1) + 1); }
    const crcT = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crcT[n] = c >>> 0; }
    const crc = (b) => { let c = 0xffffffff; for (const x of b) c = crcT[(c ^ x) & 0xff] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
    const chunk = (t, d) => { const len = Buffer.alloc(4); len.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
    const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(this.w, 0); ihdr.writeUInt32BE(this.h, 4); ihdr[8] = 8; ihdr[9] = 2;
    writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
  }
}
// 5x7 bitmap font for labels (uppercase, digits).
const F = {A:'0E11111F111111',B:'1E11111E11111E',C:'0E11101010110E',D:'1E11111111111E',E:'1F10101E10101F',F:'1F10101E101010',G:'0E1110171111 0F',H:'1111111F111111',I:'0E04040404040E',J:'07020202021204'.slice(0,14),K:'11121418141211',L:'1010101010101F',M:'111B1515111111',N:'11191513111111',O:'0E11111111110E',P:'1E11111E101010',Q:'0E111111151209',R:'1E11111E141211',S:'0F10100E01011E',T:'1F040404040404',U:'1111111111110E',V:'11111111110A04',W:'11111115151B11',X:'11110A040A1111',Y:'11110A04040404',Z:'1F01020408101F',' ':'00000000000000','0':'0E11131519110E','1':'040C040404040E','2':'0E11010204081F','3':'1F02040201110E','4':'02060A121F0202','5':'1F101E0101110E','6':'06081E1111110E','7':'1F010204080808','8':'0E11110E11110E','9':'0E11110F01020C','’':'04040800000000',"'":'04040800000000','-':'0000001F000000','.':'0000000000000C',',':'00000000000C08','&':'0C12140815120D','/':'01010204081010'};
export function text(cv, s, x, y, c, scale = 2) {
  s = s.toUpperCase();
  for (const ch of s) { const g = (F[ch] || F[' ']).replace(/ /g, ''); for (let r = 0; r < 7; r++) { const bits = parseInt(g.slice(r * 2, r * 2 + 2), 16) || 0; for (let k = 0; k < 5; k++) if (bits & (16 >> k)) for (let a = 0; a < scale; a++) for (let b = 0; b < scale; b++) cv.set(x + k * scale + a, y + r * scale + b, c); } x += 6 * scale; }
}
