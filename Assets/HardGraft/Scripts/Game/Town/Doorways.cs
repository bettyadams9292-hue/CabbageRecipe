using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>A door that's been hung by itself: swings on its edge, tips up (a garage) or rolls up (a shutter). Solid only when it's shut.</summary>
    public sealed class DoorLeaf : MonoBehaviour
    {
        public int door; public char kind; public float open, high; public Vector3 along, inward; public Quaternion shut; public BoxCollider solid; public bool want; float now; System.Func<bool> clear;
        /// <summary>0 shut to 1 open.</summary>
        public float Now => now;
        public void Set(bool isOpen, System.Func<bool> nobodyInTheWay) { want = isOpen; clear = nobodyInTheWay; enabled = true; if (isOpen && solid != null) solid.enabled = false; }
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
        static void Notch(GameObject go, Rebuilt.Openings has)
        {
            if (!go.TryGetComponent<BoxCollider>(out var box)) return; var left = new List<Rect> { new Rect(box.center.x - box.size.x / 2, box.center.z - box.size.z / 2, box.size.x, box.size.z) }; float high = box.size.y, mid = box.center.y;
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
            var q = d.plots[plot]; string id = d.models[q.model]; bool works = d.profs[q.prof] is "works" or "workshops"; bool opens = works || Properties.Open(d, plot);
            // A pair is one block: the other half may open though this one doesn't.
            if (!opens && q.half == 1) for (int i = plot + 1; i < Mathf.Min(plot + 3, d.plots.Length) && !opens; i++) opens = d.plots[i].half == 2 && (d.plots[i].house - q.house).sqrMagnitude < 0.01f && Properties.Open(d, i);
            if (opens && !Rebuilt.Off) Notch(go, Rebuilt.Of(works ? id : Estates.DoneUp(id, TownBuildings.Hash(q.seed, 823)))); Solid(House(plot), go);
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
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { stood.Clear(); solids.Clear(); plates.Clear(); places.Clear(); Allowed = null; Shader.SetGlobalVector(Home, Vector4.zero); Shader.SetGlobalVector(HomeSize, Vector4.zero); }
        static readonly int Home = Shader.PropertyToID("_HGHome"), HomeSize = Shader.PropertyToID("_HGHomeSize");

        /// <summary>For locks, keys and ownership later: false keeps you out. Who, and which of its doors.</summary>
        public static System.Func<int, int, bool> Allowed;
        static string Stops(int who, int door) => Allowed != null && !Allowed(who, door) ? "Locked" : null;

        /// <summary>A building with a door of its own hung, and its rooms.</summary>
        sealed class Place
        {
            public int who; public string id; public Transform body, root; public Rebuilt.Openings has; public readonly Dictionary<int, DoorLeaf> hung = new Dictionary<int, DoorLeaf>(); Mesh was, cut; readonly List<Mesh> mine = new List<Mesh>(); readonly List<Material> coats = new List<Material>(); GameObject blocked; public bool AnyOpen { get { foreach (var l in hung.Values) if (l != null && (l.want || l.Now > 0)) return true; return false; } }
            public bool shed; string Station(int room) => "room " + who + " " + room; readonly List<string> floors = new List<string>(); readonly HashSet<int> made = new HashSet<int>();

            public Place(int who, string id, Transform body) { this.who = who; this.id = id; this.body = body; has = Rebuilt.Of(id); shed = who >= 1000000 && !has.doors[0].Lifts; root = new GameObject("doorway " + id).transform; root.SetPositionAndRotation(body.position, body.rotation); root.localScale = body.lossyScale; was = body.GetComponent<MeshFilter>().sharedMesh; }
            /// <summary>How big the building is.</summary>
            public Bounds Size => was != null ? was.bounds : new Bounds();
            /// <summary>Which room is behind a door.</summary>
            public int RoomOf(int door) { var d = has.doors[door]; var p = d.hinge + (d.Lifts ? Vector3.zero : d.along * d.w / 2) - d.outward * 0.3f; for (int i = 0; i < has.rooms.Length; i++) if (has.rooms[i].Holds(p.x, p.z, 0.05f)) return i; return -1; }
            /// <summary>A garage in a block of them: its door runs back under the roof, so there's less height than there looks.</summary>
            public bool Lockup { get { foreach (var d in has.doors) if (d.kind == 'g') return true; return false; } }
            public void Block(GameObject go) { if (blocked != null && blocked != go) blocked.SetActive(true); blocked = go; go.SetActive(false); }

            public DoorLeaf Hang(int k)
            {
                if (hung.TryGetValue(k, out var l) && l != null) return l; var d = has.doors[k]; var mesh = leafFor == k ? leafReady : null; if (mesh == null) { mesh = Rebuilt.Leaf(id, k); mine.Add(mesh); } var body_ = body.GetComponent<MeshRenderer>();
                var hinge = new GameObject("hinge").transform; hinge.SetParent(root, false); hinge.localPosition = d.hinge; var go = new GameObject("leaf"); go.transform.SetParent(hinge, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); var ms = body_.sharedMaterials; for (int i = 0; i < ms.Length; i++) { ms[i] = new Material(ms[i]) { hideFlags = HideFlags.HideAndDontSave }; ms[i].SetVector("_OwnAt", new Vector4(body.position.x, body.position.y, body.position.z, 1)); coats.Add(ms[i]); } r.sharedMaterials = ms;
                l = go.AddComponent<DoorLeaf>(); l.door = k; l.kind = d.kind; l.along = d.along; l.shut = Quaternion.identity; l.high = d.h; l.inward = -d.outward; var b = go.AddComponent<BoxCollider>(); var mid = d.Lifts ? Vector3.down * d.h / 2 : d.along * d.w / 2 + Vector3.up * d.h / 2; b.center = mid + d.outward * 0.04f; b.size = new Vector3(Mathf.Abs(d.along.x) * d.w + Mathf.Abs(d.outward.x) * 0.07f, d.h, Mathf.Abs(d.along.z) * d.w + Mathf.Abs(d.outward.z) * 0.07f); l.solid = b; l.enabled = false;
                // House doors open into the house, a shed's out over the grass; a garage door tips up and back.
                float way = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, d.along), d.outward)); if (way == 0) way = 1; l.open = d.kind == 'g' ? 86 * Mathf.Sign(Vector3.Dot(Vector3.Cross(d.along, Vector3.down), d.outward)) : shed ? 105 * way : -88 * way;
                hung[k] = l; Fix(k, l); cut = Swap(k); int room = RoomOf(k); if (room >= 0 && made.Add(room)) Rooms.Make(root, id, has, room, shed); if (room >= 0) Floor(room); if (solids.TryGetValue(who, out var s) && s != null) Block(s); return l;
            }
            readonly List<(Transform t, Transform from, Vector3 at, Quaternion turn)> moved = new List<(Transform, Transform, Vector3, Quaternion)>();
            public void Fix(int k, DoorLeaf l) { if (!plates.TryGetValue((who, k), out var t) || t == null) return; moved.Add((t, t.parent, t.localPosition, t.localRotation)); var now = l.transform.localRotation; l.transform.localRotation = l.shut; t.SetParent(l.transform, true); l.transform.localRotation = now; }
            /// <summary>Somebody's coming up to this door: its steps can be stood on before it's opened.</summary>
            public void Ready(int k) { int room = RoomOf(k); if (room >= 0 && !floors.Contains(Station(room))) Floor(room); }
            Mesh leafReady, cutReady; int leafFor = -1, cutFor = -1;
            /// <summary>You're at the door: the next piece of what opening it will need, one a frame, so there's nothing left to make when it's opened. False when it's all there.</summary>
            public bool Warm(int k)
            {
                if (hung.ContainsKey(k)) return false; if (leafFor != k) { leafReady = Rebuilt.Leaf(id, k); mine.Add(leafReady); leafFor = k; return true; }
                if (cutFor != k) { cutReady = Rebuilt.Without(id, new List<int>(hung.Keys) { k }); mine.Add(cutReady); cutFor = k; return true; }
                int room = RoomOf(k); if (room < 0 || !made.Add(room)) return false; Rooms.Make(root, id, has, room, shed); return true;
            }
            Mesh Swap(int k) { if (cut != null) Object.Destroy(cut); cut = cutFor == k && cutReady != null ? cutReady : Rebuilt.Without(id, new List<int>(hung.Keys)); cutFor = -1; cutReady = null; body.GetComponent<MeshFilter>().sharedMesh = cut; return cut; }
            /// <summary>Somewhere to stand: the room's floor, and the way up to each of its doors from the ground outside.</summary>
            void Floor(int room)
            {
                string name = Station(room); var r = has.rooms[room]; float inset = shed ? 0 : 0.10f; Vector3 W(float x, float z, float y) => root.TransformPoint(new Vector3(x, y, z)); var mid = W((r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2, r.floor); NetroFloors.Start(name, mid); if (!floors.Contains(name)) floors.Add(name);
                NetroFloors.Add(name, W((r.x0 + r.x1) / 2, r.z0 + inset, r.floor), W((r.x0 + r.x1) / 2, r.z1 - inset, r.floor), r.x1 - r.x0 - inset * 2);
                for (int k = 0; k < has.doors.Length; k++)
                {
                    var d = has.doors[k]; if (RoomOf(k) != room) continue; var c = d.hinge + (d.Lifts ? Vector3.zero : d.along * d.w / 2); c.y = r.floor; var at = W(c.x, c.z, r.floor); var o = root.TransformDirection(d.outward);
                    // The steps: as long as it takes to climb them at a stride, and the threshold level through the thickness of the wall.
                    float run = 0.9f; for (int i = 0; i < 6; i++) { var q = at + o * run; float up = at.y - Land.At(q.x, q.z); float need = Mathf.Max(0.5f, up * 1.5f); if (need <= run + 0.05f) break; run = need; } var foot = at + o * (run + 0.25f); foot.y = Land.At(foot.x, foot.z);
                    NetroFloors.Add(name, at - o * 0.35f, at + o * 0.25f, d.w + 0.1f); NetroFloors.Add(name, at + o * 0.22f, foot, d.w + 0.5f);
                }
            }
            public void PutBack()
            {
                foreach (var (t, from, at, turn) in moved) if (t != null && from != null) { t.SetParent(from, false); t.localPosition = at; t.localRotation = turn; } moved.Clear();
                foreach (var f in floors) NetroFloors.Drop(f); floors.Clear(); if (body != null && was != null) body.GetComponent<MeshFilter>().sharedMesh = was; if (cut != null) Object.Destroy(cut); foreach (var m in mine) if (m != null) Object.Destroy(m); foreach (var m in coats) if (m != null) Object.Destroy(m); if (blocked != null) blocked.SetActive(true); if (root != null) Object.Destroy(root.gameObject);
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
                foreach (int i in d.itemsIn.In(cell)) { var q = d.items[i]; if ((q.p - p).sqrMagnitude > 100) continue; Doors(Thing(i), d.names[q.m], d.names[q.m] is "dkktgfjd" or "eiq97w2s" ? "Lock-up" : "Shed", null); }
                foreach (int i in d.plotsIn.In(cell))
                {
                    var q = d.plots[i]; if ((q.house - p).sqrMagnitude > 900) continue; string id = d.models[q.model]; bool works = d.profs[q.prof] is "works" or "workshops"; if (!works && !Properties.Open(d, i)) continue;
                    string real = Rebuilt.Off ? id : Estates.DoneUp(id, TownBuildings.Hash(q.seed, 823)); Doors(House(i), real, works ? "Works" : q.no > 0 ? "No. " + q.no : "Front door", works ? null : q);
                }
            }
        }
        void Doors(int who, string id, string what, TownData.Plot home)
        {
            if (!stood.TryGetValue(who, out var t) || t == null) return; var has = Rebuilt.Of(id); var street = home != null ? (home.f1 - home.f0).normalized : Vector2.zero; float width = home != null ? (home.f1 - home.f0).magnitude : 0;
            for (int k = 0; k < has.doors.Length; k++)
            {
                var o = has.doors[k]; if (has.rooms.Length == 0) break; var mid = o.hinge + (o.Lifts ? Vector3.down * o.h : o.along * o.w / 2); var at = t.TransformPoint(mid); if ((new Vector2(at.x, at.z) - new Vector2(looked.x, looked.z)).sqrMagnitude > 36) continue;
                // Next door's, in the other half of the same building.
                if (home != null && home.half != 0) { float s = Vector2.Dot(new Vector2(at.x, at.z) - home.f0, street); if (s < 0 || s > width) continue; }
                if (t.TryGetComponent<MeshFilter>(out _)) { if (!places.TryGetValue(who, out var p)) places[who] = p = new Place(who, id, t); p.Ready(k); }
                near.Add(new Near { who = who, door = k, id = id, what = o.kind == 'r' ? "Shutter" : o.kind == 'b' ? "Back door" : o.kind == 's' && who < 1000000 ? "Yard door" : what, at = at });
            }
        }

        public override IEnumerable<WorldInteraction> Interactions(Vector3 me)
        {
            var d = TownData.Load(); if (d == null || Ctx?.areas == null || Ctx.areas.InInterior) yield break; Look(d, me); var ahead = Ahead(); var eye = Camera.main; var seen = eye != null ? new Vector2(eye.transform.forward.x, eye.transform.forward.z).normalized : ahead;
            foreach (var n in near)
            {
                float range = n.what is "Shutter" or "Lock-up" ? 1.9f : 1.5f; var flat = new Vector2(n.at.x - me.x, n.at.z - me.z); if (flat.sqrMagnitude > range * range) continue; float from = flat.magnitude; bool faced = from < 0.3f || Vector2.Dot(flat / from, ahead) > 0.55f || Vector2.Dot(flat / from, seen) > 0.7f; bool open = places.TryGetValue(n.who, out var p) && p.hung.TryGetValue(n.door, out var l) && l != null && l.want; string stops = open ? null : Stops(n.who, n.door); var q = n;
                yield return new WorldInteraction { /* the door you're looking at before the gate behind you */ at = faced ? new Vector3(me.x + flat.x * 0.1f, me.y, me.z + flat.y * 0.1f) : new Vector3(n.at.x, me.y, n.at.z), range = range, what = n.what, verb = open ? "Shut it" : "Open it", locked = stops != null, use = () => { if (stops != null) { StreetSounds.Play("rattle", q.at + Vector3.up, 0.5f); GameSession.Toast(stops, "warn"); } else Toggle(q.who, q.id, q.door); } };
            }
        }
        /// <summary>Is this one of the doors that open? Then nobody knocks at it (StreetThings).</summary>
        public static bool Opens(TownData d, int plot) => Properties.Open(d, plot);

        public static bool Toggle(int who, string id, int door)
        {
            if (!places.TryGetValue(who, out var p)) { if (!stood.TryGetValue(who, out var t) || t == null || !t.TryGetComponent<MeshFilter>(out _)) return false; places[who] = p = new Place(who, id, t); }
            var l = p.Hang(door); bool open = !l.want; var o = p.has.doors[door]; var at = p.root.TransformPoint(o.hinge + (o.Lifts ? Vector3.zero : o.along * o.w / 2));
            var outward = p.root.TransformDirection(o.outward); l.Set(open, () => { var v = new Vector3(me.x - at.x, 0, me.z - at.z); float off = Vector3.Dot(v, outward); return Mathf.Abs(off) > 0.40f || (v - outward * off).magnitude > o.w / 2 + 0.4f; }); StreetSounds.Play(o.Lifts ? "gate-iron" : "gate-wood", at + Vector3.up, 0.5f); return open;
        }
        static Vector3 me;
        /// <summary>For checks: the doors of a building, where each is and which way is out; the room he's in (-1: none).</summary>
        public static (Vector3 at, Vector3 outward, char kind)[] DoorsOf(int who, string id) { if (!stood.TryGetValue(who, out var t) || t == null) return null; var h = Rebuilt.Of(id); var l = new (Vector3, Vector3, char)[h.doors.Length]; for (int i = 0; i < l.Length; i++) { var o = h.doors[i]; l[i] = (t.TransformPoint(o.hinge + (o.Lifts ? Vector3.down * o.h : o.along * o.w / 2)), t.TransformDirection(o.outward), o.kind); } return l; }
        public static int RoomAt(int who, Vector3 p) => places.TryGetValue(who, out var q) ? q.In(p) : -1;
        public static int Live => places.Count;

        public override void Tick(float dt)
        {
            if (Ctx == null) return; me = Ctx.PlayerPos; if (places.Count == 0) { Storeys.StepOut(); return; } bool inside = false; Place at = null; float best = 400; gone.Clear();
            foreach (var kv in places)
            {
                var p = kv.Value; if (p.body == null || p.root == null) { gone.Add(kv.Key); continue; } float far = (new Vector2(p.root.position.x, p.root.position.z) - new Vector2(me.x, me.z)).sqrMagnitude; int room = p.In(me);
                if (room >= 0 && !Ctx.areas.InInterior) { var r = p.has.rooms[room]; float s = p.shed ? 0.02f : Rooms.Wall; Storeys.Stand(p.root.position, p.root.rotation, Rect.MinMaxRect(r.x0 + s, r.z0 + s, r.x1 - s, r.z1 - s), p.root.position.y + (p.shed ? r.top : Mathf.Min(r.top, r.floor + (p.Lockup ? 2.1f : Rooms.High)))); inside = true; best = -1; at = p; }
                else if (far < best) { best = far; at = p; }
                float big = 14 + p.Size.extents.magnitude; if (room < 0 && (far > 75 * 75 || !p.AnyOpen && far > big * big)) gone.Add(kv.Key);
            }
            // The one you're nearest, got ready.
            int next = -1; float close = 2.6f * 2.6f; for (int i = 0; i < near.Count; i++) { float s = new Vector2(near[i].at.x - me.x, near[i].at.z - me.z).sqrMagnitude; if (s < close) { close = s; next = i; } }
            if (next >= 0 && places.TryGetValue(near[next].who, out var soon) && soon.body != null) soon.Warm(near[next].door);
            if (!inside) Storeys.StepOut();
            // Once you're in, the painted rooms behind its downstairs windows step aside for the real one (Look/LitWindow.shader).
            if (inside && at != null && !at.shed && at.who < 1000000) { var b = at.Size; var c = at.root.TransformPoint(new Vector3(b.center.x, 0, b.center.z)); float a = at.root.eulerAngles.y * Mathf.Deg2Rad; var r = at.has.rooms[0]; Shader.SetGlobalVector(Home, new Vector4(c.x, c.z, Mathf.Cos(a), Mathf.Sin(a))); Shader.SetGlobalVector(HomeSize, new Vector4(b.extents.x + 0.3f, b.extents.z + 0.3f, at.root.position.y + r.floor + Rooms.High + 0.25f, 1)); } else Shader.SetGlobalVector(HomeSize, Vector4.zero);
            foreach (int k in gone) { if (places.TryGetValue(k, out var p)) p.PutBack(); places.Remove(k); }
        }
        public override void AreaEntered(string id, string entry, bool interior) { foreach (var p in places.Values) p.PutBack(); places.Clear(); Storeys.StepOut(); Shader.SetGlobalVector(HomeSize, Vector4.zero); looked = Vector3.positiveInfinity; }
    }
}
