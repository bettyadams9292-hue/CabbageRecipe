// Render an Overpass extract to PNG with a 500 m grid (labels A1…) for picking sample areas.
import { readFileSync } from 'node:fs';
import { Canvas, text } from './raster.mjs';
const [file, out, scaleArg, bb] = process.argv.slice(2);
const d = JSON.parse(readFileSync(file));
let lat0 = 0, lon0 = 0, n = 0, minLat = 90, maxLat = -90, minLon = 180, maxLon = -180;
for (const e of d.elements) for (const g of e.geometry || []) { minLat = Math.min(minLat, g.lat); maxLat = Math.max(maxLat, g.lat); minLon = Math.min(minLon, g.lon); maxLon = Math.max(maxLon, g.lon); }
if (bb) [minLat, minLon, maxLat, maxLon] = bb.split(",").map(Number);
lat0 = (minLat + maxLat) / 2; lon0 = (minLon + maxLon) / 2;
const kx = 111320 * Math.cos(lat0 * Math.PI / 180), kz = 110540;
const X = (lon) => (lon - minLon) * kx, Z = (lat) => (maxLat - lat) * kz;
const W = X(maxLon), H = (maxLat - minLat) * kz, S = +(scaleArg || 0.6);
const cv = new Canvas(Math.ceil(W * S), Math.ceil(H * S), [240, 238, 230]);
const P = (g) => [X(g.lon) * S, Z(g.lat) * S];
const area = (e, c) => { if (e.geometry && e.geometry.length > 3) cv.poly(e.geometry.map(P), c, 0.8); };
for (const e of d.elements) { const t = e.tags || {}; if (t.landuse === 'industrial') area(e, [215, 205, 215]); else if (t.landuse === 'cemetery') area(e, [190, 210, 190]); else if (t.leisure || t.landuse) area(e, [190, 220, 170]); if (t.natural === 'water' || t.waterway === 'riverbank') area(e, [150, 190, 220]); }
const W_ = { motorway: 10, trunk: 9, primary: 8, secondary: 7, tertiary: 6, residential: 3.2, unclassified: 3.2, living_street: 3, service: 1.6, pedestrian: 2.5, footway: 0.8, path: 0.8, cycleway: 0.8, steps: 0.8, track: 1 };
for (const e of d.elements) {
  const t = e.tags || {}; if (!e.geometry) continue;
  if (t.railway) { cv.polyline(e.geometry.map(P), 2.5, [90, 60, 60]); continue; }
  if (t.waterway) { cv.polyline(e.geometry.map(P), 3, [110, 160, 200]); continue; }
  if (!t.highway) continue;
  const h = t.highway.replace('_link', '');
  const w = (W_[h] ?? 1.5) * S * 2.2;
  const c = ['footway', 'path', 'cycleway', 'steps', 'track'].includes(h) ? [170, 130, 90] : h === 'service' ? (t.service === 'alley' ? [200, 80, 60] : [140, 140, 140]) : [40, 40, 40];
  cv.polyline(e.geometry.map(P), Math.max(1, w), c);
}
for (let x = 0; x < W; x += 500) { cv.line([x * S, 0], [x * S, H * S], 1, [0, 120, 255], 0.5); text(cv, String.fromCharCode(65 + x / 500), x * S + 4, 4, [0, 90, 220], 3); }
for (let z = 0; z < H; z += 500) { cv.line([0, z * S], [W * S, z * S], 1, [0, 120, 255], 0.5); text(cv, String(1 + z / 500), 4, z * S + 4, [0, 90, 220], 3); }
cv.save(out);
console.log(JSON.stringify({ minLat, maxLat, minLon, maxLon, W: Math.round(W), H: Math.round(H) }));
