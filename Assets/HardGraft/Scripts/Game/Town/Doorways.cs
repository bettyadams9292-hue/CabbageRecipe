using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>A door that's been hung by itself: swings on its edge, tips up (a garage) or rolls up (a shutter). Solid only when it's shut.</summary>
    public sealed class DoorLeaf : MonoBehaviour
    {
        public int door; public char kind; public float open, high; public Vector3 along, inward; public Quaternion shut; public BoxCollider solid; public bool want; /// <summary>The other one of two.</summary>
        public DoorLeaf pair; float now; System.Func<bool> clear;
        /// <summary>0 shut to 1 open.</summary>
        public float Now => now;
        /// <summary>Stood open from the start, as the inside doors of a house are.</summary>
        public void Ajar() { now = 1; want = true; enabled = false; }
        public void Set(bool isOpen, System.Func<bool> nobodyInTheWay) { if (pair != null) pair.Set(isOpen, nobodyInTheWay); want = isOpen; clear = nobodyInTheWay; enabled = true; if (isOpen && solid != null) solid.enabled = false; }
        void Update()
        {
            float to = want ? 1 : 0; now = Mathf.MoveTowards(now, to, Time.deltaTime * (kind == 'r' ? 0.45f : kind == 'g' ? 0.9f : 0.5f + Mathf.Abs(to - now) * 1.7f)); Turn(); if (now != to) return;
            // It never shuts solid on anybody.
            if (!want && solid != null) { if (clear != null && !clear()) return; solid.enabled = true; } enabled = false;
        }
        public void Turn()
        {
            if (kind == 'r') { transform.localScale = new Vector3(1, Mathf.Lerp(1, 0.06f, now), 1); return; }
            transform.localRotation = Quaternion.AngleAxis(open * now, kind == 'g' ? along : Vector3.up) * shut;
            // An up-and-over: the foot of it kicks out into the lane and up, while the top runs back along its tracks under the roof. Nothing behind it is ever touched.
            if (kind == 'g') transform.localPosition = inward * (0.68f * high * (1 - Mathf.Cos(open * now * Mathf.Deg2Rad)));
        }
    }

    /// <summary>
    /// Every door in the town that opens, whatever it's on: houses, garden sheds, lock-ups, works units. From the street a shut door is only part of its building. Opening one hangs its leaf
    /// by itself, takes the building's single solid block away and puts walls there with a way through, and makes the room behind it, where it really is; when you've gone and the doors are
    /// shut it's all put back. So nobody walking down a street pays for what's indoors. Which property a door belongs to is known (<see cref="Properties"/>); there's a place for locks and for
    /// who's allowed in (<see cref="Stops"/>), and nothing behind it yet.
    /// </summary>
    public sealed class Doorways : GameSystem
    {
        // ---- what's standing: told by the layers that stand it
        public static int House(int plot) => plot; public static int Thing(int item) => 1000000 + item;
        static readonly Dictionary<int, Transform> stood = new Dictionary<int, Transform>(); static readonly Dictionary<int, GameObject> solids = new Dictionary<int, GameObject>();
        public static void Stood(int who, Transform t) { if (t != null) stood[who] = t; }
        /// <summary>Cuts a way up to each door out of a building's solid block, which is as big as its bays and steps: without it you can't get within reach of a door set back between them.</summary>
        static void Notch(GameObject go, Rebuilt.Openings has, bool rooms = false /* only as big as its rooms, not what stands out from them: you can walk up to the glass under a canopy */)
        {
            if (!go.TryGetComponent<BoxCollider>(out var box)) return; var left = new List<Rect> { new Rect(box.center.x - box.size.x / 2, box.center.z - box.size.z / 2, box.size.x, box.size.z) }; if (rooms) { left.Clear(); foreach (var r in has.rooms) left.Add(Rect.MinMaxRect(r.x0, r.z0, r.x1, r.z1)); } float high = box.size.y, mid = box.center.y;
            foreach (var d in has.doors)
            {
                var c = d.hinge + (d.Lifts ? Vector3.zero : d.along * d.w / 2); var a = new Vector2(c.x, c.z); var o = new Vector2(d.outward.x, d.outward.z); var u = new Vector2(-o.y, o.x) * (d.w / 2 + 0.3f); var p = a - u; var q = a + u + o * 8; var cut = Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y)); var next = new List<Rect>();
                // Only out from the door: what's in front of a back door is the yard, never the rest of the house.
                foreach (var r in left)
                {
                    if (!r.Overlaps(cut)) { next.Add(r); continue; } void Keep(float x0, float z0, float x1, float z1) { if (x1 - x0 > 0.03f && z1 - z0 > 0.03f) next.Add(Rect.MinMaxRect(x0, z0, x1, z1)); }
                    float l0 = Mathf.Max(r.xMin, cut.xMin), l1 = Mathf.Min(r.xMax, cut.xMax); Keep(r.xMin, r.yMin, l0, r.yMax); Keep(l1, r.yMin, r.xMax, r.yMax); Keep(l0, r.yMin, l1, Mathf.Max(r.yMin, cut.yMin)); Keep(l0, Mathf.Min(r.yMax, cut.yMax), l1, r.yMax);
                }
                left = next;
            }
            if (left.Count < 2 && left.Count > 0 && left[0].size == new Vector2(box.size.x, box.size.z)) return;
            for (int i = 0; i < left.Count; i++) { var b = i == 0 ? box : go.AddComponent<BoxCollider>(); b.center = new Vector3(left[i].center.x, mid, left[i].center.y); b.size = new Vector3(left[i].width, high, left[i].height); }
        }
        /// <summary>A house or works that opens: its block, with the way up to its doors left clear.</summary>
        public static void Solid(int plot, GameObject go, TownData d)
        {
            var q = d.plots[plot]; string id = d.models[q.model]; bool works = d.profs[q.prof] is "works" or "workshops" || Halls.Kind(id) >= 0; bool opens = works || Properties.Open(d, plot);
            // A pair is one block: the other half may open though this one doesn't.
            if (!opens && q.half == 1) for (int i = plot + 1; i < Mathf.Min(plot + 3, d.plots.Length) && !opens; i++) opens = d.plots[i].half == 2 && (d.plots[i].house - q.house).sqrMagnitude < 0.01f && Properties.Open(d, i);
            if (opens && !Rebuilt.Off) Notch(go, Shop(d, plot) ? shops[plot].has : Rebuilt.Of(works ? id : Estates.DoneUp(id, TownBuildings.Hash(q.seed, 823))), Stores.Is(id)); Solid(House(plot), go);
        }
        // ---- shops: the front is ShopFit's, the building behind it Rebuilt's
        sealed class Shopfront { public Rebuilt.Openings has, inside; public int front; public ShopFit.Way way; public readonly Transform[] pivot = new Transform[2]; public GameObject behind; public readonly List<GameObject> fine = new List<GameObject>(); }
        static readonly Dictionary<int, Shopfront> shops = new Dictionary<int, Shopfront>();
        /// <summary>Can you go into this shop? Not the pubs on corners yet, whose ways in are cut across them.</summary>
        static readonly Dictionary<int, int> trade = new Dictionary<int, int>();
        /// <summary>What kind of shop it is inside (Shops.Kind), or -1 if it's no shop you can go into.</summary>
        public static int Trade(TownData d, int plot)
        {
            if (trade.TryGetValue(plot, out int k)) return k; var p = d.plots[plot]; k = Rebuilt.Off ? -1 : Stores.Kind(d.models[p.model]); if (k >= 0) return trade[plot] = k; /* the nine with a building of their own always open */ if (!Rebuilt.Off && p.half != 2 && ModelFix.Shop(d.models[p.model], out var f) && !f.corner && !f.stone && TownShopSigns.Look(d, p, out var look)) { k = Shops.Kind(look); if (k >= 0 && (TownBuildings.Hash(p.seed, 919 + Properties.Save * 7907) % 1000) / 1000f >= Shops.Share(k)) k = -1; } return trade[plot] = k;
        }
        /// <summary>For looking at one without the town: its room and its ways in.</summary>
        public static Rebuilt.Openings Inside(TownData d, int plot) => Shop(d, plot) ? shops[plot].inside : null;
        public static bool Shop(TownData d, int plot)
        {
            if (shops.TryGetValue(plot, out var s)) return s != null; shops[plot] = null; var p = d.plots[plot]; string id = d.models[p.model]; if (Rebuilt.Off || p.half == 2 || !ModelFix.Shop(id, out var f0) || f0.corner || f0.stone || Trade(d, plot) < 0) return false;
            var b = Rebuilt.Of(id); if (b.rooms.Length == 0 || !TownShopFit.Of(d, plot, out var f, out var look, out float at, out float leaf)) return false; var w = ShopFit.Plan(f, at - f.mid, leaf, look, (uint)p.seed); var (hx, run) = w.Hinge(0); const float foot = 0.043f, tall = 2.04f;
            // As you look at it, right is the model's -x.
            Rebuilt.Door Front(float x, float z, float along, float wide, float high) => new Rebuilt.Door { kind = 'h', hinge = new Vector3(-x - f.mid, foot, z), along = new Vector3(-along, 0, 0), outward = Vector3.forward, w = wide, h = high };
            var r = b.rooms[0]; r.z1 = w.back; r.floor = 0.04f; r.x0 = Mathf.Max(r.x0, -w.half - f.mid); r.x1 = Mathf.Min(r.x1, w.half - f.mid); var doors = new List<Rebuilt.Door>(b.doors); int n = doors.Count; var way = new List<Rebuilt.Door>(b.doors) { Front(w.d0, w.back - 0.02f, 1, w.d1 - w.d0, w.head - 0.03f - foot) }; doors.Add(Front(hx, w.dz - 0.03f, run, w.w, tall));
            shops[plot] = new Shopfront { way = w, front = n, has = new Rebuilt.Openings { doors = doors.ToArray(), rooms = new[] { r } }, inside = new Rebuilt.Openings { doors = way.ToArray(), rooms = new[] { r } } }; return true;
        }
        static Rebuilt.Openings Has(int who, string id) => who < 1000000 && shops.TryGetValue(who, out var s) && s != null ? s.has : Rebuilt.Of(id);
        /// <summary>A shopfront's loose pieces, as they're stood: the leaves, what's seen through them, and the same again for the lettering and handles when you're near.</summary>
        public static void Front(int plot, ShopFit.Way way, GameObject[] parts, Transform at, bool far)
        {
            if (!shops.TryGetValue(plot, out var s) || s == null) return; if (!far) { foreach (var g in s.fine) if (g != null) Object.Destroy(g); s.fine.Clear(); }
            for (int i = 0; i < way.leaves; i++)
            {
                if (far) { var p = new GameObject("shop door hinge").transform; p.SetParent(at, false); p.localPosition = new Vector3(-way.Hinge(i).at, 0, way.dz - 0.03f); s.pivot[i] = p; }
                if (parts[i] == null || s.pivot[i] == null) continue; var turned = s.pivot[i].localRotation; s.pivot[i].localRotation = Quaternion.identity; parts[i].transform.SetParent(s.pivot[i], true); s.pivot[i].localRotation = turned; if (!far) s.fine.Add(parts[i]);
            }
            if (far) { s.behind = parts[2]; if (places.TryGetValue(plot, out var p)) { p.PutBack(); places.Remove(plot); } }
        }

        /// <summary>Which way he's looking.</summary>
        Vector2 Ahead() { var f = Ctx?.Player; if (f == null) return Vector2.up; var v = GameData.ToUnity(new Sim.V3(f.fwd.x, 0, f.fwd.z)); return new Vector2(v.x, v.z).normalized; }

        static readonly Dictionary<(int, int), Transform> plates = new Dictionary<(int, int), Transform>();
        /// <summary>Which door of a house that opens this spot is on, or -1 (on the wall, or nothing here opens).</summary>
        public static int OnLeaf(TownData d, int plot, Vector3 at)
        {
            if (Rebuilt.Off || !Application.isPlaying || !Properties.Open(d, plot)) return -1; var q = d.plots[plot]; var has = Rebuilt.Of(Estates.DoneUp(d.models[q.model], TownBuildings.Hash(q.seed, 823)));
            for (int i = 0; i < has.doors.Length; i++) { var o = has.doors[i]; if (o.Lifts) continue; var v = at - o.hinge; float a = Vector3.Dot(v, o.along); if (a > 0 && a < o.w && v.y > 0 && v.y < o.h && Mathf.Abs(Vector3.Dot(v, o.outward)) < 0.2f) return i; } return -1;
        }
        /// <summary>Something fixed to a door: it goes where the door goes.</summary>
        public static void Screwed(int plot, int door, Transform t) { plates[(House(plot), door)] = t; if (places.TryGetValue(House(plot), out var p) && p.hung.TryGetValue(door, out var l) && l != null) p.Fix(door, l); }

        public static void Solid(int who, GameObject go) { if (go == null) return; solids[who] = go; if (places.TryGetValue(who, out var p)) p.Block(go); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { stood.Clear(); solids.Clear(); plates.Clear(); shops.Clear(); trade.Clear(); places.Clear(); Allowed = null; Shader.SetGlobalInt(HomeCount, 0); }
        static readonly int Home = Shader.PropertyToID("_HGHomes"), HomeSize = Shader.PropertyToID("_HGHomeSizes"), HomeCount = Shader.PropertyToID("_HGHomeCount"), Windows = Shader.PropertyToID("_HGWindows"); static readonly Vector4[] homes = new Vector4[8], homeSizes = new Vector4[8];

        /// <summary>For locks, keys and ownership later: false keeps you out. Who, and which of its doors.</summary>
        public static System.Func<int, int, bool> Allowed;
        static string Stops(int who, int door) => Allowed != null && !Allowed(who, door) ? "Locked" : null;

        /// <summary>A building with a door of its own hung, and its rooms.</summary>
        sealed class Place
        {
            public int who; public string id; public Transform body, root; public Rebuilt.Openings has; public readonly Dictionary<int, DoorLeaf> hung = new Dictionary<int, DoorLeaf>(); Mesh was, cut; readonly List<Mesh> mine = new List<Mesh>(); readonly List<Material> coats = new List<Material>(); GameObject blocked; public bool AnyOpen { get { foreach (var l in hung.Values) if (l != null && (l.want || l.Now > 0)) return true; return false; } }
            readonly Shopfront shop; public bool shed; string Station(int room) => "room " + who + " " + room; readonly List<string> floors = new List<string>(); readonly HashSet<int> made = new HashSet<int>();

            public Place(int who, string id, Transform body) { this.who = who; this.id = id; this.body = body; has = Has(who, id); shop = who < 1000000 && shops.TryGetValue(who, out var s) ? s : null; shed = who >= 1000000 && !has.doors[0].Lifts; root = new GameObject("doorway " + id).transform; root.SetPositionAndRotation(body.position, body.rotation); root.localScale = body.lossyScale; was = body.GetComponent<MeshFilter>().sharedMesh; }
            /// <summary>How big the building is.</summary>
            public Bounds Size => was != null ? was.bounds : new Bounds();
            /// <summary>It's had its rooms made to be seen from the street.</summary>
            public bool Lived; Light[] lamps; public bool Glazed(int room) => made.Contains(room) && shop == null;
            public void Lamps(bool on) { if (lamps == null || lamps.Length == 0 || lamps[0] == null) { if (made.Count == 0) return; lamps = root.GetComponentsInChildren<Light>(true); } foreach (var l in lamps) if (l != null && l.enabled != on) l.enabled = on; }
            /// <summary>The next of its rooms; false when they're all there.</summary>
            public bool Live(TownData d, TownData.Plot q)
            {
                if (Lived) return false; for (int k = 0; k < has.doors.Length; k++)
                {
                    if (has.doors[k].kind != 'f' && !(Stores.Is(id) && has.doors[k].kind == 'w')) continue; if (q.half != 0) { var at = root.TransformPoint(has.doors[k].hinge + has.doors[k].along * has.doors[k].w / 2); var u = q.f1 - q.f0; float s = Vector2.Dot(new Vector2(at.x, at.z) - q.f0, u.normalized); if (s < 0 || s > u.magnitude) continue; }
                    int room = RoomOf(k); if (room < 0 || !made.Add(room)) continue; Build(room); return true;
                }
                Lived = true; return false;
            }
            readonly Dictionary<int, Homes.Plan> plans = new Dictionary<int, Homes.Plan>(); readonly List<(Homes.Plan p, Homes.Cell c)> bare = new List<(Homes.Plan, Homes.Cell)>(); Property? lives; Property Lives => lives ??= Properties.Of(TownData.Load(), who);
            public Homes.Plan Plan(int room) { if (who >= 1000000 || shop != null || room < 0 || Stores.Is(id)) return null; if (plans.TryGetValue(room, out var p)) return p; return plans[room] = Homes.Of(has, room, id); }
            /// <summary>Everything a room is: walls now, and a list of what's still to be furnished, a room a frame.</summary>
            readonly List<GameObject> away = new List<GameObject>();
            void Build(int room) { lamps = null; if (id.StartsWith("consbase", System.StringComparison.Ordinal)) { Renewed.Solids(root, id); return; } if (Stores.Is(id)) { fitting.AddRange(Stores.Make(root, id, has, room, TownBuildings.Hash(who, 5147 + Properties.Save * 7907))); return; } var p = Plan(room); Rooms.Make(root, id, shop != null ? shop.inside : has, room, shed, Taste(), p, p != null ? Lives : default, who, who < 1000000 && shop == null && p == null ? Works.Kind(TownData.Load(), who) : -1); if (p != null) foreach (var c in p.cells) bare.Add((p, c)); }
            /// <summary>The next room furnished; false when there's none left.</summary>
            readonly List<System.Action> fitting = new List<System.Action>();
            public bool Furnish() { if (fitting.Count > 0) { var next = fitting[0]; fitting.RemoveAt(0); try { next(); } catch (System.Exception e) { Debug.LogError("[stores] " + id + ": " + e); } lamps = null; return true; } if (bare.Count == 0) return false; var (p, c) = bare[0]; bare.RemoveAt(0); try { Homes.Furnish(root, p, c, Lives); } catch (System.Exception e) { Debug.LogError("[rooms] " + id + " " + c.kind + ": " + e); } lamps = null; return true; }
            Rooms.Taste? Taste() { if (who >= 1000000) return null; var p = Properties.Of(TownData.Load(), who); return new Rooms.Taste { own = p.own, wealth = p.wealth, upkeep = p.upkeep }; }
            /// <summary>Which room is behind a door.</summary>
            public int RoomOf(int door) { var d = has.doors[door]; if (d.kind == 'h') return 0; var p = d.hinge + (d.Lifts ? Vector3.zero : d.along * d.w / 2) - d.outward * 0.3f; for (int i = 0; i < has.rooms.Length; i++) if (has.rooms[i].Holds(p.x, p.z, 0.05f)) return i; return -1; }
            /// <summary>A garage in a block of them: its door runs back under the roof, so there's less height than there looks.</summary>
            public bool Lockup { get { foreach (var d in has.doors) if (d.kind == 'g') return true; return false; } }
            public void Block(GameObject go) { if (blocked != null && blocked != go) blocked.SetActive(true); blocked = go; go.SetActive(false); }

            public DoorLeaf Hang(int k)
            {
                if (hung.TryGetValue(k, out var l) && l != null) return l; var d = has.doors[k]; if (d.kind == 'h') return Front(k); var mesh = leafFor == k ? leafReady : null; if (mesh == null) { mesh = Rebuilt.Leaf(id, k); mine.Add(mesh); } var body_ = body.GetComponent<MeshRenderer>();
                var hinge = new GameObject("hinge").transform; hinge.SetParent(root, false); hinge.localPosition = d.hinge; var go = new GameObject("leaf"); go.transform.SetParent(hinge, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); var ms = body_.sharedMaterials; for (int i = 0; i < ms.Length; i++) { ms[i] = new Material(ms[i]) { hideFlags = HideFlags.HideAndDontSave }; ms[i].SetVector("_OwnAt", new Vector4(body.position.x, body.position.y, body.position.z, 1)); coats.Add(ms[i]); } r.sharedMaterials = ms;
                l = go.AddComponent<DoorLeaf>(); l.door = k; l.kind = d.kind; l.along = d.along; l.shut = Quaternion.identity; l.high = d.h; l.inward = -d.outward; var b = go.AddComponent<BoxCollider>(); var mid = d.Lifts ? Vector3.down * d.h / 2 : d.along * d.w / 2 + Vector3.up * d.h / 2; b.center = mid + d.outward * 0.04f; b.size = new Vector3(Mathf.Abs(d.along.x) * d.w + Mathf.Abs(d.outward.x) * 0.07f, d.h, Mathf.Abs(d.along.z) * d.w + Mathf.Abs(d.outward.z) * 0.07f); l.solid = b; l.enabled = false;
                // House doors open into the house, a shed's out over the grass; a garage door tips up and back.
                float way = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, d.along), d.outward)); if (way == 0) way = 1; l.open = d.kind == 'g' ? 86 * Mathf.Sign(Vector3.Dot(Vector3.Cross(d.along, Vector3.down), d.outward)) : shed ? 105 * way : -88 * way;
                if (id.StartsWith("consbase", System.StringComparison.Ordinal)) Renewed.Glaze(go.transform, d, body, away); hung[k] = l; Fix(k, l); cut = Swap(k); int room = RoomOf(k); if (room >= 0) foreach (int j in Halls.Joined(id, room)) { if (made.Add(j)) Build(j); Floor(j); } lamps = null; if (solids.TryGetValue(who, out var s) && s != null) Block(s); return l;
            }
            readonly List<(Transform t, Transform from, Vector3 at, Quaternion turn)> moved = new List<(Transform, Transform, Vector3, Quaternion)>();
            public void Fix(int k, DoorLeaf l) { if (!plates.TryGetValue((who, k), out var t) || t == null) return; moved.Add((t, t.parent, t.localPosition, t.localRotation)); var now = l.transform.localRotation; l.transform.localRotation = l.shut; t.SetParent(l.transform, true); l.transform.localRotation = now; }
            /// <summary>Somebody's coming up to this door: its steps can be stood on before it's opened.</summary>
            public void Ready(int k) { int room = RoomOf(k); if (room >= 0 && !floors.Contains(Station(room))) Floor(room); }
            /// <summary>Which of the building's own doors are off it (a shop's front door never was on it).</summary>
            List<int> Cut { get { var c = new List<int>(); foreach (int k in hung.Keys) if (has.doors[k].kind != 'h') c.Add(k); return c; } }
            /// <summary>A shop's front door: it's there already, and only wants to swing. The picture through the glass goes, and the windows either side stay solid.</summary>
            DoorLeaf Front(int k)
            {
                DoorLeaf first = null; var d = has.doors[k]; for (int i = 0; i < shop.way.leaves; i++)
                {
                    if (shop.pivot[i] == null) continue; var (_, along) = shop.way.Hinge(i); float w = shop.way.w / shop.way.leaves; var l = shop.pivot[i].gameObject.AddComponent<DoorLeaf>(); l.door = k; l.kind = 'h'; l.along = new Vector3(-along, 0, 0); l.shut = Quaternion.identity; l.high = d.h; l.open = -86 * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, l.along), Vector3.forward));
                    var b = l.gameObject.AddComponent<BoxCollider>(); b.center = l.along * w / 2 + Vector3.up * d.h / 2; b.size = new Vector3(w, d.h, 0.07f); l.solid = b; l.enabled = false; if (first == null) first = l; else first.pair = l;
                }
                if (first == null) return null; hung[k] = first; if (shop.behind != null) shop.behind.SetActive(false); if (made.Add(0)) Rooms.Make(root, id, shop.inside, 0, false, null, null, default, who, Trade(TownData.Load(), who)); Floor(0);
                foreach (var (a, b_) in new[] { (-shop.way.half, shop.way.d0), (shop.way.d1, shop.way.half) }) { var g = new GameObject("shop window"); g.transform.SetParent(root, false); var c = g.AddComponent<BoxCollider>(); float z0 = shop.way.back - 0.05f, z1 = shop.way.wall + 0.03f; c.center = new Vector3(-(a + b_) / 2 - shop.way.mid, 1.6f, (z0 + z1) / 2); c.size = new Vector3(b_ - a, 3.4f, z1 - z0); }
                if (solids.TryGetValue(who, out var s) && s != null) Block(s); return first;
            }
            Mesh leafReady, cutReady; int leafFor = -1, cutFor = -1;
            /// <summary>You're at the door: the next piece of what opening it will need, one a frame, so there's nothing left to make when it's opened. False when it's all there.</summary>
            public bool Warm(int k)
            {
                if (hung.ContainsKey(k)) return false; if (has.doors[k].kind == 'h') { if (!made.Add(0)) return false; Rooms.Make(root, id, shop.inside, 0, false, null, null, default, who, Trade(TownData.Load(), who)); return true; }
                if (leafFor != k) { leafReady = Rebuilt.Leaf(id, k); mine.Add(leafReady); leafFor = k; return true; }
                if (cutFor != k) { cutReady = Rebuilt.Without(id, new List<int>(Cut) { k }); mine.Add(cutReady); cutFor = k; return true; }
                if (shed) return false; int room = RoomOf(k); if (room < 0) return false; foreach (int j in Halls.Joined(id, room)) if (made.Add(j)) { Build(j); return true; } return false;
            }
            Mesh Swap(int k) { if (cut != null) Object.Destroy(cut); cut = cutFor == k && cutReady != null ? cutReady : Rebuilt.Without(id, Cut); cutFor = -1; cutReady = null; body.GetComponent<MeshFilter>().sharedMesh = cut; return cut; }
            /// <summary>Somewhere to stand: the room's floor, and the way up to each of its doors from the ground outside.</summary>
            void Floor(int room)
            {
                string name = Station(room); var r = has.rooms[room]; float inset = shed ? 0 : 0.10f; Vector3 W(float x, float z, float y) => root.TransformPoint(new Vector3(x, y, z)); var mid = W((r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2, r.floor); NetroFloors.Start(name, mid); if (!floors.Contains(name)) floors.Add(name);
                NetroFloors.Add(name, W((r.x0 + r.x1) / 2, r.z0 + inset, r.floor), W((r.x0 + r.x1) / 2, r.z1 - inset, r.floor), r.x1 - r.x0 - inset * 2);
                var plan = Plan(room); if (plan != null) Homes.Floors(name, root, plan);
                // Through to the next of its rooms, up or down whatever there is between them.
                foreach (var w in Halls.Ways(id)) if (w.a == room || w.b == room) { var o = has.rooms[w.a == room ? w.b : w.a]; int side = Halls.Side(r, o); float s = side is 0 or 2 ? 1 : -1, face = side == 0 ? r.z1 : side == 1 ? r.z0 : side == 2 ? r.x1 : r.x0; Vector3 T(float u, float y) => side < 2 ? W(w.at, face + s * u, y) : W(face + s * u, w.at, y); bool up = r.floor < o.floor; float own = up ? o.floor : r.floor; NetroFloors.Add(name, T(-0.30f, own), T(0.32f, own), w.wide); if (up) NetroFloors.Add(name, T(-0.95f, r.floor), T(-0.28f, o.floor), w.wide); }
                for (int k = 0; k < has.doors.Length; k++)
                {
                    var d = has.doors[k]; if (RoomOf(k) != room) continue; var c = d.hinge + (d.Lifts ? Vector3.zero : d.along * d.w / 2); c.y = r.floor; var at = W(c.x, c.z, r.floor); var o = root.TransformDirection(d.outward);
                    // The steps: as long as it takes to climb them at a stride, and the threshold level through the thickness of the wall.
                    float out_ = 0.22f; if (who < 1000000) foreach (var w in TownFootings.Ways(id)) if ((w.at - c).sqrMagnitude < 0.5f) out_ = Mathf.Max(out_, w.reach - 0.06f); float run = out_ + 0.7f; for (int i = 0; i < 6; i++) { var q = at + o * run; float up = at.y - Land.At(q.x, q.z); float need = out_ + Mathf.Max(0.3f, up * 1.66f); if (need <= run + 0.05f) break; run = need; } var foot = at + o * (run + 0.25f); foot.y = Land.At(foot.x, foot.z);
                    NetroFloors.Add(name, at - o * (d.kind == 'h' ? 1.0f : 0.35f), at + o * (out_ + 0.03f), d.w + 0.1f); NetroFloors.Add(name, at + o * out_, foot, d.w + 0.5f);
                }
            }
            public void PutBack()
            {
                foreach (var g in away) if (g != null) g.SetActive(true); away.Clear();
                foreach (var (t, from, at, turn) in moved) if (t != null && from != null) { t.SetParent(from, false); t.localPosition = at; t.localRotation = turn; } moved.Clear(); if (shop != null) { foreach (var p in shop.pivot) if (p != null) { p.localRotation = Quaternion.identity; if (p.TryGetComponent<DoorLeaf>(out var l)) Object.Destroy(l); if (p.TryGetComponent<BoxCollider>(out var b)) Object.Destroy(b); } if (shop.behind != null) shop.behind.SetActive(true); }
                foreach (var f in floors) NetroFloors.Drop(f); floors.Clear(); if (body != null && was != null) body.GetComponent<MeshFilter>().sharedMesh = was; if (cut != null) Object.Destroy(cut); foreach (var m in mine) if (m != null) Object.Destroy(m); foreach (var m in coats) if (m != null) Object.Destroy(m); if (blocked != null) blocked.SetActive(true); if (root != null) { /* the boxes its walls are made of are its own */ foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.hideFlags == HideFlags.None && f.sharedMesh.name == f.name && !f.TryGetComponent<OwnMesh>(out _)) Object.Destroy(f.sharedMesh); Object.Destroy(root.gameObject); }
            }
            /// <summary>The room he's in, or -1.</summary>
            public int In(Vector3 p, float spare = 0) { var l = root.InverseTransformPoint(p); for (int i = 0; i < has.rooms.Length; i++) if (made.Contains(i) && has.rooms[i].Holds(l.x, l.z, spare)) return i; return -1; }
        }
        static readonly Dictionary<int, Place> places = new Dictionary<int, Place>(); static readonly List<int> gone = new List<int>();

        // ------------------------------------------------------------------------------------------ what you can open near here
        struct Near { public int who, door; public string id, what; public Vector3 at; }
        readonly List<Near> near = new List<Near>(); Vector3 looked = Vector3.positiveInfinity; int count;

        void Look(TownData d, Vector3 me)
        {
            if ((me - looked).sqrMagnitude < 1 && count == stood.Count) return; looked = me; count = stood.Count; near.Clear(); var p = new Vector2(me.x, me.z);
            for (int cx = Mathf.FloorToInt((p.x - 14) / Cells.Size); cx <= Mathf.FloorToInt((p.x + 14) / Cells.Size); cx++) for (int cz = Mathf.FloorToInt((p.y - 14) / Cells.Size); cz <= Mathf.FloorToInt((p.y + 14) / Cells.Size); cz++)
            {
                var cell = new RectInt(cx * Cells.Size, cz * Cells.Size, Cells.Size, Cells.Size);
                foreach (int i in d.itemsIn.In(cell)) { var q = d.items[i]; if ((q.p - p).sqrMagnitude > 100) continue; string name = d.names[q.m]; if (name.StartsWith("cons_", System.StringComparison.Ordinal)) { int own = Renewed.Owner(i); if (own >= 0 && Properties.Open(d, own)) Doors(Thing(i), Renewed.Base(name), "Conservatory", null); continue; } Doors(Thing(i), name, name is "dkktgfjd" or "eiq97w2s" ? "Lock-up" : "Shed", null); }
                foreach (int i in d.plotsIn.In(cell))
                {
                    var q = d.plots[i]; if ((q.house - p).sqrMagnitude > 900) continue; string id = d.models[q.model]; bool works = d.profs[q.prof] is "works" or "workshops", hall = Halls.Kind(id) >= 0; works |= hall; if (!works && !Properties.Open(d, i)) continue;
                    if (Stores.Is(id)) { Doors(House(i), id, "Shop", null); continue; } if (!hall && (Trade(d, i) >= 0 || d.profs[q.prof] is "shops" or "highstreet")) { if (Shop(d, i)) Doors(House(i), id, "Shop", null); continue; } string real = Rebuilt.Off ? id : Estates.DoneUp(id, TownBuildings.Hash(q.seed, 823)); Doors(House(i), real, hall ? "Door" : works ? "Works" : q.no > 0 ? "No. " + q.no : "Front door", works ? null : q);
                }
            }
        }
        /// <summary>The other one of two doors that meet in the middle, or -1.</summary>
        static int Pair(Rebuilt.Openings has, int k)
        {
            var o = has.doors[k]; if (o.kind != 'w') return -1; var m = o.hinge + o.along * o.w; for (int i = 0; i < has.doors.Length; i++) { var b = has.doors[i]; if (i != k && b.kind == 'w' && Vector3.Dot(b.along, o.along) < -0.9f && Vector3.Dot(b.outward, o.outward) > 0.9f && (b.hinge + b.along * b.w - m).sqrMagnitude < 0.01f) return i; } return -1;
        }
        void Doors(int who, string id, string what, TownData.Plot home)
        {
            if (!stood.TryGetValue(who, out var t) || t == null) return; var has = Has(who, id); var street = home != null ? (home.f1 - home.f0).normalized : Vector2.zero; float width = home != null ? (home.f1 - home.f0).magnitude : 0;
            for (int k = 0; k < has.doors.Length; k++)
            {
                var o = has.doors[k]; if (has.rooms.Length == 0) break; var mid = o.hinge + (o.Lifts ? Vector3.down * o.h : o.along * o.w / 2); var at = t.TransformPoint(mid); if ((new Vector2(at.x, at.z) - new Vector2(looked.x, looked.z)).sqrMagnitude > 36) continue;
                // A pair of doors opens as one.
                int pair = Pair(has, k); if (pair >= 0) { if (pair < k) continue; var b = has.doors[pair]; at = (at + t.TransformPoint(b.hinge + b.along * b.w / 2)) / 2; }
                // Next door's, in the other half of the same building.
                if (home != null && home.half != 0) { float s = Vector2.Dot(new Vector2(at.x, at.z) - home.f0, street); if (s < 0 || s > width) continue; }
                if (t.TryGetComponent<MeshFilter>(out _)) { if (!places.TryGetValue(who, out var p)) places[who] = p = new Place(who, id, t); p.Ready(k); }
                near.Add(new Near { who = who, door = k, id = id, what = o.kind == 'r' ? "Shutter" : (o.kind == 'b' || o.outward.z < 0.5f) && what == "Shop" ? "Back door" : o.kind == 'b' ? "Back door" : o.kind == 's' && who < 1000000 ? "Yard door" : what, at = at });
            }
        }

        public override IEnumerable<WorldInteraction> Interactions(Vector3 me)
        {
            var d = TownData.Load(); if (d == null || Ctx?.areas == null || Ctx.areas.InInterior) yield break; foreach (var q in Security.Interactions(me)) yield return q; Look(d, me); var ahead = Ahead(); var eye = Camera.main; var seen = eye != null ? new Vector2(eye.transform.forward.x, eye.transform.forward.z).normalized : ahead;
            foreach (var n in near)
            {
                float range = n.what is "Shutter" or "Lock-up" ? 1.9f : 1.5f; var flat = new Vector2(n.at.x - me.x, n.at.z - me.z); if (flat.sqrMagnitude > range * range) continue; float from = flat.magnitude; bool faced = from < 0.3f || Vector2.Dot(flat / from, ahead) > 0.55f || Vector2.Dot(flat / from, seen) > 0.7f; bool open = places.TryGetValue(n.who, out var p) && p.hung.TryGetValue(n.door, out var l) && l != null && l.want; string stops = open ? null : Stops(n.who, n.door); int hour = Core.GameClock.hourOf(GameSession.Clock); if (!open && stops == null && n.what == "Shop" && (hour < 8 || hour >= 18) && (p == null || p.In(me) < 0)) stops = "Shut. Opens at 08:00"; var q = n;
                yield return new WorldInteraction { /* the door you're looking at before the gate behind you */ at = faced ? new Vector3(me.x + flat.x * 0.1f, me.y, me.z + flat.y * 0.1f) : new Vector3(n.at.x, me.y, n.at.z), range = range, what = n.what, verb = open ? "Shut it" : "Open it", locked = stops != null, use = () => { if (stops != null) { StreetSounds.Play("rattle", q.at + Vector3.up, 0.5f); GameSession.Toast(stops, "warn"); } else Toggle(q.who, q.id, q.door); } };
            }
        }
        /// <summary>Is this one of the doors that open? Then nobody knocks at it (StreetThings).</summary>
        public static bool Opens(TownData d, int plot) => Properties.Open(d, plot);

        public static bool Toggle(int who, string id, int door)
        {
            if (!places.TryGetValue(who, out var p)) { if (!stood.TryGetValue(who, out var t) || t == null || !t.TryGetComponent<MeshFilter>(out _)) return false; places[who] = p = new Place(who, id, t); }
            long was = System.Diagnostics.Stopwatch.GetTimestamp(); var l = p.Hang(door); if (l == null) return false; Took = (System.Diagnostics.Stopwatch.GetTimestamp() - was) * 1000f / System.Diagnostics.Stopwatch.Frequency; bool open = !l.want; if (open && Security_(who, id) is int plot && p.In(me) < 0) Security.Breach(plot, "door"); int other = Pair(p.has, door); if (other >= 0 && l.pair == null) l.pair = p.Hang(other); var o = p.has.doors[door]; var at = p.root.TransformPoint(o.hinge + (o.Lifts ? Vector3.zero : o.along * o.w / 2));
            var outward = p.root.TransformDirection(o.outward); l.Set(open, () => { var v = new Vector3(me.x - at.x, 0, me.z - at.z); float off = Vector3.Dot(v, outward); return Mathf.Abs(off) > 0.40f || (v - outward * off).magnitude > o.w * (other >= 0 ? 1.5f : 0.5f) + 0.4f; }); StreetSounds.Play(o.Lifts ? "gate-iron" : "gate-wood", at + Vector3.up, 0.5f); return open;
        }
        /// <summary>Whose alarm a door is on: the house's own, or the house its conservatory's built on. None for sheds, shops and works.</summary>
        static int? Security_(int who, string id) { if (who >= 1000000) { int own = Renewed.Owner(who - 1000000); return own >= 0 ? own : null; } return Stores.Is(id) || Trade(TownData.Load(), who) >= 0 ? null : who; }
        static Vector3 me;
        /// <summary>How long the last door took to hang, in milliseconds.</summary>
        public static float Took;
        /// <summary>For checks: the doors of a building, where each is and which way is out; the room he's in (-1: none).</summary>
        /// <summary>For checks: the ways through inside a public building, from a step one side to a step the other, and the room each is in.</summary>
        public static List<(Vector3 from, Vector3 to, int a, int b)> Gates(int who, string id)
        {
            var l = new List<(Vector3, Vector3, int, int)>(); if (!stood.TryGetValue(who, out var t) || t == null) return l; var h = Has(who, id);
            foreach (var w in Halls.Ways(id)) { var r = h.rooms[w.a]; int side = Halls.Side(r, h.rooms[w.b]); float s = side is 0 or 2 ? 1 : -1, face = side == 0 ? r.z1 : side == 1 ? r.z0 : side == 2 ? r.x1 : r.x0; Vector3 T(float u) => t.TransformPoint(side < 2 ? new Vector3(w.at, r.floor, face + s * u) : new Vector3(face + s * u, r.floor, w.at)); l.Add((T(-1.0f), T(0.95f), w.a, w.b)); }
            return l;
        }
        public static (Vector3 at, Vector3 outward, char kind)[] DoorsOf(int who, string id) { if (!stood.TryGetValue(who, out var t) || t == null) return null; var h = Has(who, id); var l = new (Vector3, Vector3, char)[h.doors.Length]; for (int i = 0; i < l.Length; i++) { var o = h.doors[i]; l[i] = (t.TransformPoint(o.hinge + (o.Lifts ? Vector3.down * o.h : o.along * o.w / 2)), t.TransformDirection(o.outward), o.kind); } return l; }
        /// <summary>Whose rooms he's in, and everything in them; -1 when he's in none.</summary>
        public static int Within(Vector3 p, out Transform root, out string id) { foreach (var q in places.Values) if (q.In(p) >= 0) { root = q.root; id = q.id; return q.who; } root = null; id = null; return -1; }
        public static int RoomAt(int who, Vector3 p) => places.TryGetValue(who, out var q) ? q.In(p) : -1;
        /// <summary>For checks: the stairs of the home he's in, from the foot to the landing, and how high the landing is.</summary>
        public static bool StairsAt(int who, Vector3 p, out Vector3 foot, out Vector3 head) { foot = head = default; if (!places.TryGetValue(who, out var q)) return false; int room = q.In(p); if (room < 0 || !(q.Plan(room) is Homes.Plan h) || !h.up) return false; foot = q.root.TransformPoint(new Vector3(h.stair.center.x, h.low, h.foot + 0.40f)); head = q.root.TransformPoint(new Vector3(h.stair.center.x, h.mid, h.head - 0.40f)); return true; }
        public static int Live => places.Count; public static bool Standing(int who) => places.ContainsKey(who);

        /// <summary>Real rooms, furnished, seen from the street through the glass (on since 1 January 2027, when they'd got furniture in them).</summary>
        public static bool LookIn = true;
        /// <summary>From how far off a home's own room shows through its windows. Beyond that a painted one does.</summary>
        const float See = 34; float asked; readonly List<int> seen_ = new List<int>();
        /// <summary>The homes you could see into from here get their rooms, nearest first, one thing a frame.</summary>
        void Ahead_()
        {
            if (!LookIn || Ctx.areas == null || Ctx.areas.InInterior || Rebuilt.Off) return; var d = TownData.Load(); if (d == null) return; var p = new Vector2(me.x, me.z);
            if (Time.time - asked > 0.5f || Time.time < asked) { asked = Time.time; seen_.Clear(); foreach (int i in Properties.Opened(d)) if ((d.plots[i].house - p).sqrMagnitude < (Stores.Is(d.models[d.plots[i].model]) ? (See + 14) * (See + 14) : See * See) && stood.TryGetValue(i, out var t) && t != null && !Shop(d, i)) seen_.Add(i); seen_.Sort((a, b) => (d.plots[a].house - p).sqrMagnitude.CompareTo((d.plots[b].house - p).sqrMagnitude)); if (seen_.Count > 6) seen_.RemoveRange(6, seen_.Count - 6); }
            foreach (int i in seen_)
            {
                if (!stood.TryGetValue(i, out var t) || t == null || !t.TryGetComponent<MeshFilter>(out _)) continue; var q = d.plots[i]; if (!places.TryGetValue(i, out var place)) { string id = Estates.DoneUp(d.models[q.model], TownBuildings.Hash(q.seed, 823)); if (Rebuilt.Of(id).rooms.Length == 0) continue; places[i] = new Place(i, id, t); return; }
                if (place.Live(d, q)) return;
            }
        }

        public override void Tick(float dt)
        {
            if (Ctx == null) return; me = Ctx.PlayerPos; Security.Tick(me); Ahead_(); if (places.Count == 0) { Storeys.StepOut(); Shader.SetGlobalInt(HomeCount, 0); return; } bool inside = false; Place at = null; float best = 400; gone.Clear();
            foreach (var kv in places)
            {
                var p = kv.Value; if (p.body == null || p.root == null) { gone.Add(kv.Key); continue; } float far = (new Vector2(p.root.position.x, p.root.position.z) - new Vector2(me.x, me.z)).sqrMagnitude; int room = p.In(me);
                if (room >= 0 && !Ctx.areas.InInterior) { var r = p.has.rooms[room]; float s = p.shed ? 0.02f : Rooms.Wall; Storeys.Stand(p.root.position, p.root.rotation, Rect.MinMaxRect(r.x0 + s, r.z0 + s, r.x1 - s, r.z1 - s), p.root.position.y + (p.shed ? r.top : p.Plan(room) is Homes.Plan h ? NetroFloors.At(me.x, me.z) - p.root.position.y > h.low + 0.4f ? h.high : h.lowTop : Stores.Is(p.id) ? Stores.Top(p.id, r) : Mathf.Min(r.top, r.floor + (p.Lockup ? 2.1f : Rooms.High)))); inside = true; best = -1; at = p; }
                else if (far < best) { best = far; at = p; }
                float big = (p.Lived ? See + 10 : 14) + p.Size.extents.magnitude; if (room < 0 && (far > 75 * 75 || !p.AnyOpen && far > big * big)) gone.Add(kv.Key);
            }
            // What's in the rooms, one a frame: where he is first.
            bool did = at != null && at.body != null && at.Furnish(); if (!did) foreach (var p in places.Values) if (p.body != null && p.Furnish()) break;
            // The one you're nearest, got ready.
            int next = -1; float close = 2.6f * 2.6f; for (int i = 0; i < near.Count; i++) { float s = new Vector2(near[i].at.x - me.x, near[i].at.z - me.z).sqrMagnitude; if (s < close) { close = s; next = i; } }
            if (next >= 0 && places.TryGetValue(near[next].who, out var soon) && soon.body != null) soon.Warm(near[next].door);
            if (!inside) Storeys.StepOut();
            // Wherever there's a real room, the painted ones behind its windows step aside for it (Look/LitWindow.shader), whether you're in it or looking in from the street.
            int real = 0; float dark = Shader.GetGlobalFloat(Windows); foreach (var p in places.Values) { if (p.shed || p.who >= 1000000 || p.body == null) continue; p.Lamps(p.AnyOpen || p.In(me) >= 0 || TownBuildings.Hash(p.who, 921) % 1000 / 1000f < dark); for (int i = 0; i < p.has.rooms.Length && real < homes.Length; i++) { if (!p.Glazed(i) || !LookIn && !(p.has.rooms[i].Holds(p.root.InverseTransformPoint(me).x, p.root.InverseTransformPoint(me).z))) continue; var r = p.has.rooms[i]; var c = p.root.TransformPoint(new Vector3((r.x0 + r.x1) / 2, 0, (r.z0 + r.z1) / 2)); float a = p.root.eulerAngles.y * Mathf.Deg2Rad; homes[real] = new Vector4(c.x, c.z, Mathf.Cos(a), Mathf.Sin(a)); homeSizes[real++] = new Vector4((r.x1 - r.x0) / 2 - 0.02f, (r.z1 - r.z0) / 2 + 1.3f, p.root.position.y + (p.Plan(i) is Homes.Plan h ? h.high : Stores.Is(p.id) ? Stores.Top(p.id, r) : r.floor + Works.High(p.id, r)) + 0.25f, 1); } }
            Shader.SetGlobalVectorArray(Home, homes); Shader.SetGlobalVectorArray(HomeSize, homeSizes); Shader.SetGlobalInt(HomeCount, real);
            foreach (int k in gone) { if (places.TryGetValue(k, out var p)) p.PutBack(); places.Remove(k); }
        }
        public override void AreaEntered(string id, string entry, bool interior) { foreach (var p in places.Values) p.PutBack(); places.Clear(); Storeys.StepOut(); Shader.SetGlobalInt(HomeCount, 0); looked = Vector3.positiveInfinity; }
    }
}
