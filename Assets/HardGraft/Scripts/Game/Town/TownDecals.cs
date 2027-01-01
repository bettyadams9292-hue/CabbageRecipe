using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What's let into the streets, spilt on them and sprayed over them: trenches made good, cracks right across, the covers
    /// over what runs underneath, tyre marks where people brake and turn, oil where cars stand, silt by the gullies, and the
    /// paint left by whoever came to find the pipes. Each has a reason to be where it is, and there's more of it where the
    /// district's let go (TownDistrict). One flat mesh a cell, one draw call; Resources/Look/StreetMark.shader works out the
    /// look of each. The plan's own gullies and round covers (TownData.flat) and the game streets' (StreetBuilder) are models:
    /// nothing here goes on top of one.
    /// </summary>
    public sealed class TownDecals : IWorldLayer, ITrueHeight
    {
        public string Name => "town decals"; public int Order => 4; public float Radius => 112;
        public void Unload(RectInt cell) { }

        /// <summary>The numbers are shared with StreetMark.shader.</summary>
        enum What { Patch, Tyres, Stain, Oil, Spray, RoundLid, RoadLid, StopTap, BoxLid, Gully, Crack }

        // ------------------------------------------------------------------------------------------ the mesh
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector4> t = new List<Vector4>(), place = new List<Vector4>(), own = new List<Vector4>();
        // What's under is drawn first: the road's own repairs, then what's on them, then iron, then paint.
        readonly List<int>[] tris = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        static int Over(What w) => w switch { What.Patch => 0, What.Crack => 0, What.Tyres => 1, What.Stain => 1, What.Oil => 1, What.Spray => 3, _ => 2 };
        Vector3 origin;

        void Point(Vector2 p, float y, Vector2 across, float x, float z, float hx, float hz, Vector4 o)
        {
            v.Add(new Vector3(p.x, Land.At(p.x, p.y) + y, p.y) - origin); n.Add(Land.Normal(p.x, p.y)); t.Add(new Vector4(across.x, 0, across.y, -1)); place.Add(new Vector4(x, z, hx, hz)); own.Add(o);
        }
        void Square(List<int> to, int a, int b, int c, int d) { to.Add(a); to.Add(c); to.Add(d); to.Add(a); to.Add(d); to.Add(b); }   // a, b near; c, d beyond them

        /// <summary>One flat piece: hx either side of the middle, hz along u each way, y above the lie of the land.</summary>
        void Put(What what, Vector2 at, Vector2 u, float hx, float hz, float y, float seed, float much = 1, float tone = 0.5f)
        {
            var r = new Vector2(u.y, -u.x); var o = new Vector4((float)what, seed, much, tone); int nx = Mathf.Max(1, Mathf.CeilToInt(hx / 1.2f)), nz = Mathf.Max(1, Mathf.CeilToInt(hz / 1.2f)), b = v.Count;
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float x = (i / (float)nx * 2 - 1) * hx, z = (j / (float)nz * 2 - 1) * hz; Point(at + r * x + u * z, y, r, x, z, hx, hz, o); }
            var to = tris[Over(what)]; for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = b + j * (nx + 1) + i; Square(to, a, a + 1, a + nx + 1, a + nx + 2); }
        }

        readonly List<Vector2> line = new List<Vector2>();
        /// <summary>The same, bent along <see cref="line"/>.</summary>
        void Along(What what, float hx, float y, float seed, float much, float tone)
        {
            int count = line.Count; if (count < 2) return; float whole = 0; for (int i = 1; i < count; i++) whole += (line[i] - line[i - 1]).magnitude; if (whole < 0.2f) return;
            var o = new Vector4((float)what, seed, much, tone); float half = whole / 2, run = 0; int b = v.Count;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) run += (line[i] - line[i - 1]).magnitude; var u = line[Mathf.Min(count - 1, i + 1)] - line[Mathf.Max(0, i - 1)]; u = u.sqrMagnitude > 1e-8f ? u.normalized : Vector2.up; var r = new Vector2(u.y, -u.x);
                Point(line[i] - r * hx, y, r, -hx, run - half, hx, half, o); Point(line[i] + r * hx, y, r, hx, run - half, hx, half, o);
            }
            var to = tris[Over(what)]; for (int i = 0; i + 1 < count; i++) { int a = b + i * 2; Square(to, a, a + 1, a + 2, a + 3); }
        }

        static Material mat;
        static Material Look()
        {
            if (mat != null) return mat; var s = Resources.Load<Shader>("Look/StreetMark"); if (s == null) return null;
            var tar = TownMaterials.Get("TarmacNew"); mat = new Material(s) { name = "street marks", hideFlags = global::HardGraft.Game.Made.Kept };
            if (tar.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tar.GetTexture("_BaseMap")); mat.SetTextureScale("_BaseMap", tar.GetTextureScale("_BaseMap")); }
            if (tar.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", tar.GetTexture("_BumpMap")); if (tar.HasProperty("_Noise")) mat.SetTexture("_Noise", tar.GetTexture("_Noise")); if (tar.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tar.GetColor("_BaseColor"));
            return mat;
        }

        void Finish(Transform parent)
        {
            if (v.Count == 0) return; var m = Look(); if (m == null) return;
            for (int k = 1; k < tris.Length; k++) tris[0].AddRange(tris[k]);
            var mesh = new Mesh { name = "street marks", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(t); mesh.SetUVs(0, place); mesh.SetUVs(1, own); mesh.SetTriangles(tris[0], 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            var go = new GameObject("street marks"); go.transform.SetParent(parent, false); go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off;
            var mine = go.AddComponent<OwnMesh>(); mine.mesh = mesh; mine.draped = true;
        }

        // ------------------------------------------------------------------------------------------ where things can go
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 6) & 65535) / 65536f;
        static Vector2 Left(Vector2 u) => new Vector2(-u.y, u.x);
        static bool Mine(RectInt cell, Vector2 p) => Cells.Owns(cell, new Vector3(p.x, 0, p.y));

        /// <summary>One of the plan's own gullies or covers (a model) as near as that?</summary>
        static bool ByIron(TownData d, Vector2 p, float r)
        {
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) foreach (int i in d.flatIn.In(Cells.At(new Vector3(p.x + a * r, 0, p.y + b * r)))) if ((d.flat[i].p - p).sqrMagnitude < r * r) return true;
            return false;
        }
        /// <summary>Well on a footway the town paves itself, where it isn't dropping to the road for a drive or a lane.</summary>
        static bool OnPavement(TownData d, Vector2 p, float room)
        {
            if (d.OnStrip(p) || TownGround.Kerb(d, p) < TownGround.KerbWide + room) return false; var cell = Cells.At(new Vector3(p.x, 0, p.y)); float back = 99;
            foreach (int i in d.segsNear.In(cell)) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; float e = TownData.SegDist(p, g.a, g.b, out _) - s.w / 2; if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) { if (e < 1.1f + room) return false; } else back = Mathf.Min(back, e - s.fw); }
            if (back > -room) return false;
            foreach (int i in d.dropsNear.In(cell)) if ((d.drops[i].p - p).sqrMagnitude < Sq(d.drops[i].w / 2 + 1.9f)) return false;
            foreach (int i in d.lampsIn.In(cell)) if ((d.lamps[i].p - p).sqrMagnitude < Sq(room + 0.25f)) return false;
            foreach (int i in d.zebrasNear.In(cell)) if ((d.zebras[i].p - p).sqrMagnitude < 49) return false;
            return true;
        }
        static float Sq(float x) => x * x;
        static bool OnRoad(TownData d, Vector2 p, float room) => TownGround.Kerb(d, p) < -room;

        // ------------------------------------------------------------------------------------------ building
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<Vector2> iron = new List<Vector2>();   // this cell's own covers
        bool Clear(Vector2 p, float r) { foreach (var q in iron) if ((q - p).sqrMagnitude < r * r) return false; return true; }
        void Cover(What what, Vector2 p, Vector2 u, float hx, float hz, float y, float seed, float tone) { iron.Add(p); Put(what, p, u, hx, hz, y, seed, 1, tone); }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null || Look() == null) yield break;
            origin = new Vector3(cell.xMin, 0, cell.yMin); v.Clear(); n.Clear(); t.Clear(); place.Clear(); own.Clear(); foreach (var l in tris) l.Clear(); iron.Clear(); seen.Clear();
            foreach (int i in d.segsNear.In(cell)) seen.Add(d.segs[i].street);
            foreach (var e in d.edges)
            {
                if (!seen.Contains(e.street)) continue; var s = d.streets[e.street]; if (s.cls == TownData.Cls.Footpath || !Near(e, cell)) continue;
                bool lane = s.cls == TownData.Cls.BackLane; float a0 = lane ? 1 : TownGround.Clear(d, e, true), a1 = e.Length - (lane ? 1 : TownGround.Clear(d, e, false));
                Trenches(d, cell, e, s, a0, a1, lane); yield return null;
                if (!lane) { Cracks(d, cell, e, s, a0, a1); Surveyed(d, cell, e, s, a0, a1); yield return null; Chambers(d, cell, e, s, a0, a1); yield return null; foreach (bool from in Ends) Braking(d, cell, e, s, from); yield return null; }
            }
            Gullies(d, cell); yield return null;
            int k = 0; foreach (int i in d.plotsIn.In(cell)) { House(d, i); if ((++k & 7) == 0) yield return null; }
            foreach (int i in d.carsIn.In(cell)) Drips(d, i); yield return null;
            for (int j = 0; j < 8; j++) { for (int i = 0; i < 8; i++) Yard(d, cell, i, j); yield return null; }
            Finish(parent);
        }
        static readonly bool[] Ends = { true, false };
        static bool Near(TownData.Edge e, RectInt cell)
        {
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var p in e.pts) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y); }
            return x1 > cell.xMin - 12 && x0 < cell.xMax + 12 && z1 > cell.yMin - 12 && z0 < cell.yMax + 12;
        }

        /// <summary>Where the road has been dug up and made good: squares, runs along it, and cuts across it that carry on under the pavement.</summary>
        void Trenches(TownData d, RectInt cell, TownData.Edge e, TownData.Street s, float a0, float a1, bool lane)
        {
            float w = s.w / 2 - (s.cls == TownData.Cls.Game ? 0.85f : 0), y = (lane ? TownGround.PathY : TownGround.RoadY) + 0.003f; int k = 0;
            for (float at = a0 + 4; at < a1 - 4; at += 11 + TownBuildings.Hash(e.id * 97 + k, 5) % 13, k++)
            {
                var p = TownData.At(e.pts, e.along, at, out var u); if (!Mine(cell, p)) continue; uint h = TownBuildings.Hash(e.id * 97 + k, 11); float wear = TownDistrict.At(p).wear; if (h % 100 > (lane ? 8 : 12) + (lane ? 25 : 58) * wear || TownGround.ByZebra(d, cell, p)) continue;
                var side = Left(u); float seed = (h >> 8 & 1023) / 1023f, fresh = (h >> 7) % 3 == 0 ? 0.12f + 0.2f * seed : 0.55f + 0.45f * seed;
                if ((h >> 10) % 4 == 0)
                {
                    // Across: half the road, or all of it and on under one pavement to a house.
                    bool all = (h >> 18) % 3 == 0; float wide = 0.29f + (h >> 13) % 5 * 0.04f; int way = ((h >> 12) & 1) == 0 ? 1 : -1; var c = all ? p : p + side * (way * w * 0.5f); Put(What.Patch, c, side, wide + 0.10f, (all ? w : w * 0.5f) + 0.05f, y, seed, 1, fresh);
                    if (all && !lane && s.cls != TownData.Cls.Game) { float in_ = s.w / 2 + TownGround.KerbWide + 0.05f, out_ = s.Half - 0.06f; var q = p + side * (way * (in_ + out_) / 2); if (OnPavement(d, q, wide + 0.1f)) Put(What.Patch, q, side, wide + 0.10f, (out_ - in_) / 2 + 0.10f, TownGround.PaveY + 0.003f, seed + 0.31f, 1, fresh); }
                }
                else if (!lane && (h >> 10) % 4 == 1 && a1 - at > 16)
                {
                    // Along: a gas main or a cable, dug in the one lane a bit out from the kerb.
                    float len = Mathf.Min(a1 - at - 3, 9 + (h >> 19) % 14), off = (((h >> 12) & 1) == 0 ? 1 : -1) * Mathf.Max(0.8f, w - 1.05f - 0.5f * seed); line.Clear(); int m = Mathf.CeilToInt(len / 1.8f); bool crossing = false;
                    for (int i = 0; i <= m; i++) { var q = TownData.At(e.pts, e.along, at + len * i / m, out var f); crossing |= TownGround.ByZebra(d, cell, q); line.Add(q + Left(f) * off); }
                    if (!crossing) Along(What.Patch, 0.26f + 0.10f + 0.08f * seed, y, seed, 1, fresh);
                }
                else { float off = ((h >> 12) % 100 / 100f - 0.5f) * Mathf.Max(0, 2 * w - 2.2f), len = 0.6f + (h >> 19) % 60 / 24f, wide = 0.32f + (h >> 25) % 8 * 0.07f; Put(What.Patch, p + side * off, u, wide + 0.10f, len + 0.10f, y, seed, 1, fresh); }
            }
        }

        /// <summary>Right across, where a joint underneath comes through: run over with bitumen where somebody looks after the road, open where they don't.</summary>
        void Cracks(TownData d, RectInt cell, TownData.Edge e, TownData.Street s, float a0, float a1)
        {
            if (Homesteads.Raw.ContainsKey(s.id)) return;   // nothing laid this year has cracked yet
            float w = s.w / 2 - (s.cls == TownData.Cls.Game ? 0.85f : 0); int k = 0;
            for (float at = a0 + 6 * R(e.id, 401); at < a1 - 1; at += 7 + 9 * R(e.id * 131 + k, 403), k++)
            {
                var p = TownData.At(e.pts, e.along, at, out var u); if (!Mine(cell, p)) continue; int h = e.id * 131 + k; float wear = TownDistrict.At(p).wear; if (R(h, 405) > 0.10f + 0.55f * wear || TownGround.ByZebra(d, cell, p)) continue;
                bool half = R(h, 407) < 0.4f; float way = R(h, 409) < 0.5f ? -0.5f : 0.5f; var v2 = Left(u); var lean = (v2 + u * ((R(h, 411) - 0.5f) * 0.22f)).normalized; Put(What.Crack, half ? p + v2 * (w * way) : p, lean, 0.34f, half ? w * 0.5f : w - 0.04f, TownGround.RoadY + 0.003f, R(h, 413), 0.9f, R(h, 415) > 0.25f + 0.65f * wear ? 1 : 0);
            }
        }

        /// <summary>Somebody's found the pipes and marked them, and hasn't dug yet, or has and left it: arrows and ticks in a run, one colour for each sort.</summary>
        void Surveyed(TownData d, RectInt cell, TownData.Edge e, TownData.Street s, float a0, float a1)
        {
            if (a1 - a0 < 22 || R(e.id, 431) > 0.20f) return; float at = a0 + 4 + (a1 - a0 - 18) * R(e.id, 433), off = (R(e.id, 435) < 0.5f ? -1 : 1) * Mathf.Max(0.5f, s.w / 2 - 1.5f); int many = 4 + (int)(5 * R(e.id, 437)); float hue = (int)(5.99f * R(e.id, 439)) / 5f;
            for (int k = 0; k < many; k++)
            {
                int h = e.id * 61 + k; var p = TownData.At(e.pts, e.along, at + k * 1.9f, out var u); p += Left(u) * (off + (R(h, 441) - 0.5f) * 0.25f); if (!Mine(cell, p) || TownGround.ByZebra(d, cell, p) || !OnRoad(d, p, 0.4f)) continue;
                bool end = k == 0 || k == many - 1; Put(What.Spray, p, k == 0 ? -u : u, end ? 0.34f : 0.28f, 0.34f + 0.22f * R(h, 443), TownGround.RoadY + 0.004f, end ? 0.01f + (int)(R(h, 445) * 9) / 13.7f : R(h, 445), 0.55f + 0.4f * R(e.id, 447), k == many / 2 ? 0 : hue);
            }
        }

        /// <summary>The way down to what's underneath: covers in the road by the junctions, and a footway chamber every so often along the back of the pavement.</summary>
        void Chambers(TownData d, RectInt cell, TownData.Edge e, TownData.Street s, float a0, float a1)
        {
            if (s.cls == TownData.Cls.Game) return;   // StreetBuilder's
            foreach (bool from in Ends)
            {
                int h = e.id * 2 + (from ? 1 : 0); var node = d.nodes[from ? e.from : e.to]; if (node.edges.Count < 3 || R(h, 451) > 0.72f) continue; float back = 5 + 6 * R(h, 453), at = from ? a0 + back : a1 - back; if (at < a0 + 1 || at > a1 - 1) continue;
                var p = TownData.At(e.pts, e.along, at, out var u); p += Left(u) * ((R(h, 455) < 0.5f ? -1 : 1) * (0.55f + 0.7f * R(h, 457))); if (!Mine(cell, p) || ByIron(d, p, 1.6f) || !Clear(p, 1.6f) || !OnRoad(d, p, 0.7f) || TownGround.ByZebra(d, cell, p)) continue;
                if (R(h, 459) < 0.6f) Cover(What.RoadLid, p, u, 0.40f, 0.40f, TownGround.RoadY + 0.004f, R(h, 461), 0.5f); else Cover(What.RoundLid, p, u, 0.39f, 0.39f, TownGround.RoadY + 0.004f, R(h, 461), 0.5f);
            }
            int k = 0; bool left = R(e.id, 471) < 0.5f;
            for (float at = a0 + 8 + 12 * R(e.id, 473); at < a1 - 5; at += 24 + 22 * R(e.id * 37 + k, 475), k++)
            {
                int h = e.id * 37 + k; if (R(h, 477) < 0.3f) left = !left; var p = TownData.At(e.pts, e.along, at, out var u); bool big = s.fw > 2.1f && R(h, 479) < 0.4f; float hx = big ? 0.36f : 0.28f, hz = big ? 0.28f + 0.24f * (1 + (int)(2.99f * R(h, 481))) : 0.36f;
                p += Left(u) * ((left ? 1 : -1) * (s.Half - hx - 0.16f - 0.35f * R(h, 483))); if (!Mine(cell, p) || !Clear(p, 1.4f) || !OnPavement(d, p, hx + 0.03f)) continue; Cover(What.BoxLid, p, u, hx, hz, TownGround.PaveY + 0.003f, R(h, 485), R(h, 487));
            }
        }

        /// <summary>Black on the road where people leave their braking late, and where they swing out of a side street in a hurry.</summary>
        void Braking(TownData d, RectInt cell, TownData.Edge e, TownData.Street s, bool from)
        {
            if (!TownGround.Yields(d, e, from)) return; int h = e.id * 2 + (from ? 1 : 0); float back = TownGround.Clear(d, e, from), len = 3.5f + 5 * R(h, 501); if (e.Length < back + len + 4) return; float wear = TownDistrict.At(d.nodes[from ? e.from : e.to].p).wear;
            // Away from the junction; and the left of somebody coming up to it.
            var near = TownData.At(e.pts, e.along, from ? back : e.Length - back, out var dir); if (!from) dir = -dir; var side = new Vector2(dir.y, -dir.x); float y = TownGround.RoadY + 0.004f, w = s.w / 2 - (s.cls == TownData.Cls.Game ? 0.4f : 0);
            if (R(h, 503) < 0.24f + 0.34f * wear)
            {
                line.Clear(); int m = Mathf.CeilToInt(len / 1.5f); float drift = (R(h, 505) - 0.5f) * 0.5f; for (int i = 0; i <= m; i++) { float b = back + 1.1f + len * (1 - i / (float)m); var p = TownData.At(e.pts, e.along, from ? b : e.Length - b, out _); line.Add(p + side * (w * 0.5f + drift * i / m)); }
                if (Mine(cell, line[line.Count / 2])) Along(What.Tyres, 0.92f, y, R(h, 507), 0.55f + 0.4f * R(h, 509), 0.2f);
            }
            if (R(h, 511) > 0.16f + 0.34f * wear) return;
            var node = d.nodes[from ? e.from : e.to]; Vector2 o = node.p, along = Vector2.zero; float major = 0; foreach (int q in node.edges) { if (d.edges[q].street == e.street) continue; var g = d.edges[q]; var r = d.streets[g.street]; if (r.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) continue; TownData.At(g.pts, g.along, g.from == node.id ? 0.5f : g.Length - 0.5f, out along); major = r.w / 2; break; }
            if (major <= 0) return; if (Vector2.Dot(along, side) < 0) along = -along; var over = dir - along * Vector2.Dot(dir, along); if (over.sqrMagnitude < 0.2f) return; over = over.normalized;
            // Round to the left, onto the near side of the road it joins.
            Vector2 a = near + dir * 0.6f + side * (w * 0.5f), bend = o + over * (major * 0.5f) + side * (w * 0.5f), to = o + over * (major * 0.5f) + along * (7 + 4 * R(h, 513)); line.Clear(); for (int i = 0; i <= 9; i++) { float f = i / 9f, g = 1 - f; line.Add(a * (g * g) + bend * (2 * f * g) + to * (f * f)); }
            foreach (var p in line) if (!OnRoad(d, p, 0.75f)) return; if (Mine(cell, line[4])) Along(What.Tyres, 0.92f, y, R(h, 515), 0.35f + 0.45f * R(h, 517), 0.2f);
        }

        /// <summary>
        /// One more gully between the plan's, only where the water would really end up: the low side of a road that leans, or a dip.
        /// And at every one, the silt that's washed down the channel to it.
        /// </summary>
        void Gullies(TownData d, RectInt cell)
        {
            foreach (int i in d.segsNear.In(cell))
            {
                var g = d.segs[i]; var s = d.streets[g.street]; if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath or TownData.Cls.Game) continue; var u = g.b - g.a; float len = u.magnitude; if (len < 0.5f) continue; u /= len; var side = Left(u); const float gap = 36;
                for (float at = Mathf.Ceil((g.at - 24) / gap) * gap + 24; at < g.at + len; at += gap)
                {
                    if (at < 6 || at > s.Length - 6) continue; var p = g.a + u * (at - g.at); float tilt = Land.At(p.x + side.x * s.w / 2, p.y + side.y * s.w / 2) - Land.At(p.x - side.x * s.w / 2, p.y - side.y * s.w / 2), here = Land.At(p.x, p.y); bool dip = Land.At(p.x + u.x * 9, p.y + u.y * 9) > here + 0.02f && Land.At(p.x - u.x * 9, p.y - u.y * 9) > here + 0.02f; if (Mathf.Abs(tilt) < 0.04f && !dip) continue;
                    p += side * ((tilt > 0 ? -1 : 1) * (s.w / 2 - 0.30f)); if (!Mine(cell, p) || ByIron(d, p, 9) || !Clear(p, 2) || Mathf.Abs(TownGround.Kerb(d, p) + 0.30f) > 0.06f || TownGround.ByZebra(d, cell, p)) continue; bool drive = false; foreach (int q in d.dropsNear.In(cell)) if ((d.drops[q].p - p).sqrMagnitude < Sq(d.drops[q].w / 2 + 1.4f)) { drive = true; break; } if (drive) continue;
                    int h = g.street * 1009 + (int)at; Cover(What.Gully, p, u, 0.265f, 0.275f, TownGround.RoadY + 0.004f, R(h, 521), 0.5f); Silt(p, u, h);
                }
            }
            foreach (int i in d.flatIn.In(cell)) { var q = d.flat[i]; if (d.names[q.m] != "3a8aav1l" || R(i, 523) > 0.25f + 0.75f * TownDistrict.At(q.p).wear) continue; float a = q.yaw * Mathf.Deg2Rad; Silt(q.p, new Vector2(Mathf.Sin(a), Mathf.Cos(a)), 7000000 + i); }
        }
        void Silt(Vector2 p, Vector2 u, int h)
        {
            // From the grating back up the hill.
            if (Land.At(p.x + u.x * 3, p.y + u.y * 3) < Land.At(p.x - u.x * 3, p.y - u.y * 3)) u = -u; float len = 0.7f + 1.3f * R(h, 525); Put(What.Stain, p + u * (0.24f + len), u, 0.24f, len, TownGround.RoadY + 0.003f, R(h, 527), 0.45f + 0.5f * TownDistrict.At(p).wear, 0.1f);
        }

        /// <summary>Outside each house: the little cover over its stop tap; now and then a stain across the pavement where a downpipe's never run into anything.</summary>
        void House(TownData d, int i)
        {
            var p = d.plots[i]; if (p.half == 2) return; var s = d.streets[p.street]; if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) return; var u = p.f1 - p.f0; float wide = u.magnitude; if (wide < 2) return; u /= wide; var o = Left(u); var mid = (p.f0 + p.f1) / 2; if (Vector2.Dot(o, mid - p.Centre) < 0) o = -o;
            if (R(p.id, 541) < 0.78f)
            {
                bool twin = R(p.id, 543) < 0.12f; float hx = 0.105f, hz = twin ? 0.15f : 0.115f; var q = Vector2.Lerp(p.f0, p.f1, 0.2f + 0.6f * R(p.id, 545)) + o * (0.28f + 0.5f * R(p.id, 547)); if (Clear(q, 0.7f) && OnPavement(d, q, 0.14f)) Cover(What.StopTap, q, R(p.id, 549) < 0.5f ? o : u, hx, hz, TownGround.PaveY + 0.003f, R(p.id, 551), 0.5f);
            }
            float wear = TownDistrict.At(mid).wear; if (p.set > 2.2f || R(p.id, 553) > 0.05f + 0.38f * wear) return; float reach = Mathf.Min(s.fw - 0.25f, 0.9f + 1.2f * R(p.id, 555)) / 2; var from = Vector2.Lerp(p.f0, p.f1, R(p.id, 557) < 0.5f ? 0.04f : 0.96f); var c = from + o * reach;
            if (OnPavement(d, c, 0.2f)) Put(What.Stain, c, o, 0.34f, reach, TownGround.PaveY + 0.003f, R(p.id, 559), 0.5f + 0.4f * wear, R(p.id, 561));
        }

        /// <summary>Under the front of a car that always stands in the same place.</summary>
        void Drips(TownData d, int i)
        {
            var c = d.cars[i]; float wear = TownDistrict.At(c.p).wear; if (R(i, 571) > 0.30f + 0.45f * wear) return; float a = c.yaw * Mathf.Deg2Rad; var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var p = c.p + f * (0.7f + 0.9f * R(i, 573)) + Left(f) * ((R(i, 575) - 0.5f) * 0.5f); if (ByIron(d, p, 0.7f)) return;
            float e = TownGround.Kerb(d, p); if (e > -0.3f && e < TownGround.KerbWide + 0.3f) return; float r = 0.24f + 0.34f * R(i, 577), y = e < 0 ? TownGround.RoadY : c.drive ? TownGround.TopY : TownGround.LandY; Put(What.Oil, p, f, r, r, y + 0.004f, R(i, 579), 0.55f + 0.4f * wear);
        }

        /// <summary>Car parks, works yards, the backs of the garages and the quay: oil, mud off the wheels, patches, and rubber where somebody's been showing off.</summary>
        void Yard(TownData d, RectInt cell, int i, int j)
        {
            int h = (cell.xMin / 8 + i) * 92821 + (cell.yMin / 8 + j) * 68917; var p = new Vector2(cell.xMin + (i + R(h, 601)) * 8, cell.yMin + (j + R(h, 603)) * 8); string kind = d.kinds[d.KindAt(p.x, p.y)]; if (kind is not ("carpark" or "yard" or "service" or "garages" or "quay")) return;
            float roll = R(h, 605); bool cars = kind == "carpark"; if (roll > 0.72f) return; if (d.Carriageway(p, true) < 2.5f || TownExtras.InPlot(d, p) >= 0) return; foreach (var b in Land.PadsIn(cell)) if (b.Out(p.x, p.y) < 2.2f) return;
            float turn = R(h, 607) * 6.283f, wear = TownDistrict.At(p).wear, seed = R(h, 609); var u = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)); const float y = TownGround.LandY + 0.004f;
            bool On(Vector2 q) => d.kinds[d.KindAt(q.x, q.y)] == kind && d.Carriageway(q, true) > 1;
            if (roll < 0.36f) { float r = 0.25f + (cars ? 0.35f : 0.65f) * R(h, 611); Put(What.Oil, p, u, r, r, y, seed, 0.6f + 0.35f * wear); }
            else if (roll < 0.50f) { if (On(p + u) && On(p - u)) Put(What.Patch, p, u, 0.5f + 0.6f * R(h, 613), 0.7f + 1.1f * R(h, 615), y, seed, 1, R(h, 617)); }
            else if (roll < 0.66f)
            {
                // Tracks in and out: rubber on a car park, mud and clinker in a yard.
                line.Clear(); float len = 5 + 6 * R(h, 619), bend = (R(h, 621) - 0.5f) * 0.12f, way = turn; var q = p - u * (len / 2); int m = Mathf.CeilToInt(len / 1.2f); for (int k = 0; k <= m; k++) { if (!On(q)) return; line.Add(q); q += new Vector2(Mathf.Sin(way), Mathf.Cos(way)) * (len / m); way += bend; }
                Along(What.Tyres, 0.92f, y, seed, cars ? 0.5f : 0.8f, cars ? 0.2f : 0.9f);
            }
            else if (cars && roll < 0.66f + 0.05f * wear)
            {
                // Round and round of a Friday night.
                line.Clear(); float r = 3.2f + 1.2f * R(h, 623), all = 4.4f + 1.6f * R(h, 625); for (int k = 0; k <= 26; k++) { float a = turn + all * k / 26f, g = r * (1 + 0.05f * Mathf.Sin(k * 1.3f + turn)); var q = p + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * g; if (!On(q)) return; line.Add(q); } Along(What.Tyres, 0.92f, y, seed, 0.9f, 0.1f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { if (mat != null) Object.DestroyImmediate(mat); mat = null; }
    }
}
