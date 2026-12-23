// Joins the plan's polylines into one road graph: every crossing and every road end that meets another road becomes
// a node; dangling ends are joined to the nearest road when close, else kept only if intended (closes, lanes' gates).
// Nodes closer than MERGE metres are collapsed into one junction.
const sub = (a, b) => [a[0] - b[0], a[1] - b[1]], add = (a, b) => [a[0] + b[0], a[1] + b[1]], mul = (a, k) => [a[0] * k, a[1] * k];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1], len = (a) => Math.hypot(a[0], a[1]);
const SNAP = 14, MERGE = 16;

function segX(a, b, c, d) {
  const r = sub(b, a), s = sub(d, c), den = r[0] * s[1] - r[1] * s[0];
  if (Math.abs(den) < 1e-9) return null;
  const t = ((c[0] - a[0]) * s[1] - (c[1] - a[1]) * s[0]) / den, u = ((c[0] - a[0]) * r[1] - (c[1] - a[1]) * r[0]) / den;
  return t >= 0 && t <= 1 && u >= 0 && u <= 1 ? { t, u } : null;
}
function project(p, pts) {
  let best = { d: Infinity };
  for (let i = 0; i + 1 < pts.length; i++) {
    const a = pts[i], b = pts[i + 1], d = sub(b, a), L2 = dot(d, d) || 1;
    const t = Math.max(0, Math.min(1, dot(sub(p, a), d) / L2)), q = add(a, mul(d, t)), dd = len(sub(q, p));
    if (dd < best.d) best = { d: dd, seg: i, t, at: q };
  }
  return best;
}

export function buildGraph(lines, opts = {}) {
  // 1. Snap dangling ends onto other lines (T junctions), extending a little if short of them.
  for (const L of lines) {
    if (L.fixed) continue;
    for (const end of [0, 1]) {
      const p = end ? L.pts[L.pts.length - 1] : L.pts[0];
      let best = null;
      for (const M of lines) {
        if (M === L) continue;
        const pr = project(p, M.pts);
        if (pr.d < SNAP && (!best || pr.d < best.d)) best = { ...pr, M };
      }
      if (best && best.d > 0.01) {
        if (end) L.pts.push(best.at); else L.pts.unshift(best.at);
      }
    }
  }
  // 2. Split every line where it meets another (crossings and the snapped ends).
  const cuts = lines.map(() => []);
  for (let i = 0; i < lines.length; i++)
    for (let j = i + 1; j < lines.length; j++) {
      const A = lines[i].pts, B = lines[j].pts;
      for (let a = 0; a + 1 < A.length; a++)
        for (let b = 0; b + 1 < B.length; b++) {
          const minA = [Math.min(A[a][0], A[a + 1][0]), Math.min(A[a][1], A[a + 1][1])], maxA = [Math.max(A[a][0], A[a + 1][0]), Math.max(A[a][1], A[a + 1][1])];
          if (Math.max(B[b][0], B[b + 1][0]) < minA[0] - 0.1 || Math.min(B[b][0], B[b + 1][0]) > maxA[0] + 0.1 || Math.max(B[b][1], B[b + 1][1]) < minA[1] - 0.1 || Math.min(B[b][1], B[b + 1][1]) > maxA[1] + 0.1) continue;
          const x = segX(A[a], A[a + 1], B[b], B[b + 1]);
          if (!x) continue;
          const at = add(A[a], mul(sub(A[a + 1], A[a]), x.t));
          cuts[i].push({ s: a + x.t, at }); cuts[j].push({ s: b + x.u, at });
        }
    }
  // 3. Nodes: every cut and every end, merged within a few metres.
  const nodes = [];
  const nodeAt = (p) => { for (const n of nodes) if (len(sub(n.at, p)) < 3) return n.id; nodes.push({ id: nodes.length, at: p }); return nodes.length - 1; };
  let edges = [];
  lines.forEach((L, i) => {
    L.attrs = { ...L.attrs, line: i };
    const cs = cuts[i].sort((a, b) => a.s - b.s);
    let from = nodeAt(L.pts[0]), cur = [L.pts[0]], seg = 0;
    const flush = (to, at) => { cur.push(at); if (cur.length >= 2 && from !== to) edges.push({ ...L.attrs, from, to, pts: cur }); };
    for (const c of cs) {
      while (seg < Math.floor(c.s) && seg + 1 < L.pts.length) { seg++; cur.push(L.pts[seg]); }
      const to = nodeAt(c.at);
      if (to === from) continue;
      flush(to, c.at); from = to; cur = [c.at];
    }
    while (seg + 1 < L.pts.length) { seg++; cur.push(L.pts[seg]); }
    const to = nodeAt(L.pts[L.pts.length - 1]);
    if (to !== from) edges.push({ ...L.attrs, from, to, pts: cur });
  });
  // 4. Collapse junctions closer than MERGE (short connecting pieces), never shortening the game's streets.
  for (let pass = 0; pass < 6; pass++) {
    let changed = false;
    for (const e of edges) {
      if (e.dead || e.street) continue;
      const l = pathLen(e.pts);
      if (l >= MERGE) continue;
      const a = nodes[e.from], b = nodes[e.to];
      const keep = edges.some((f) => !f.dead && f.street && (f.from === b.id || f.to === b.id)) ? b : a, gone = keep === a ? b : a;
      e.dead = true;
      for (const f of edges) {
        if (f.dead) continue;
        if (f.from === gone.id) { f.from = keep.id; f.pts[0] = keep.at; }
        if (f.to === gone.id) { f.to = keep.id; f.pts[f.pts.length - 1] = keep.at; }
        if (f.from === f.to) f.dead = true;
      }
      changed = true;
    }
    if (!changed) break;
  }
  edges = edges.filter((e) => !e.dead);
  // Duplicate edges between the same two nodes (a loop's two halves both short): keep the longer.
  const seen = new Map();
  for (const e of edges) { const k = Math.min(e.from, e.to) + ':' + Math.max(e.from, e.to); const o = seen.get(k); if (!o || pathLen(e.pts) > pathLen(o.pts)) seen.set(k, e); }
  edges = [...seen.values()];
  // 5. Loose ends: reach on to a road ahead (up to REACH m), or become a close with a turning head (residential spurs
  // up to 90 m), or go (stubs). Repeated until nothing changes.
  const REACH = opts.reachDist || 45;
  for (let pass = 0; pass < (opts.prune === false && !opts.reach ? 0 : 8); pass++) {
    const deg = new Map();
    for (const e of edges) for (const n of [e.from, e.to]) deg.set(n, (deg.get(n) || 0) + 1);
    let changed = false;
    for (const e of edges) {
      if (e.dead || e.street) continue;
      for (const endIsTo of [false, true]) {
        const nid = endIsTo ? e.to : e.from;
        if (deg.get(nid) !== 1 || e.close) continue;
        // Main roads leave the town at its edges: those ends are meant.
        const at0 = nodes[nid].at;
        if ((e.cls === 'Main' || e.cls === 'Avenue') && (Math.abs(at0[0]) > 1440 || Math.abs(at0[1]) > 740 || at0[1] < -440)) continue;
        const pts = endIsTo ? e.pts : [...e.pts].reverse();
        const p = pts[pts.length - 1], q = pts[Math.max(0, pts.length - 3)];
        const d = sub(p, q), dl = len(d) || 1, u = mul(d, 1 / dl);
        // Reach: the nearest crossing of the ray ahead with another edge.
        let hit = null;
        for (const f of edges) {
          if (f === e || f.dead) continue;
          for (let i = 0; i + 1 < f.pts.length; i++) {
            const x = segX(p, add(p, mul(u, REACH)), f.pts[i], f.pts[i + 1]);
            if (x && (!hit || x.t < hit.t)) hit = { t: x.t, f, i, u: x.u };
          }
        }
        if (hit && e.cls !== 'Close') {
          const at = add(p, mul(u, REACH * hit.t));
          const f = hit.f;
          // Split f at the hit and join the end to the new node.
          const nn = nodes.length; nodes.push({ id: nn, at });
          const a = f.pts.slice(0, hit.i + 1).concat([at]), b = [at].concat(f.pts.slice(hit.i + 1));
          edges.push({ ...f, pts: b, from: nn, to: f.to }); f.pts = a; f.to = nn;
          if (endIsTo) { e.pts.push(at); e.to = nn; } else { e.pts.unshift(at); e.from = nn; }
          changed = true; break;
        }
        if (opts.prune === false) continue;
        const l = pathLen(e.pts);
        if ((e.cls === 'Residential' || e.cls === 'Close') && l > 25 && l < 110 && deg.get(endIsTo ? e.from : e.to) > 1) { e.cls = 'Close'; e.close = true; changed = true; break; }
        e.dead = true; changed = true; break;
      }
    }
    edges = edges.filter((x) => !x.dead);
    if (!changed) break;
  }
  // 6. Renumber the nodes in use; degree and intended ends.
  const used = new Map();
  for (const e of edges) for (const id of [e.from, e.to]) if (!used.has(id)) used.set(id, used.size);
  const outNodes = [...used.entries()].map(([old, id]) => ({ id, at: nodes[old].at.map((v) => Math.round(v * 100) / 100) }));
  const outEdges = edges.map((e, id) => ({ ...e, id, from: used.get(e.from), to: used.get(e.to), pts: e.pts.map((p) => p.map((v) => Math.round(v * 100) / 100)) }));
  return { nodes: outNodes, edges: outEdges };
}
export function pathLen(pts) { let l = 0; for (let i = 1; i < pts.length; i++) l += len(sub(pts[i], pts[i - 1])); return l; }
