// Netro (Leeko, 26 Dec 2026): "making each station feel alive".
using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The passengers at the station you're near: they wait along the platform, sit, stand talking, get on when a train is in and get off it, and
    /// walk to and from the way in. Drawn like the people on the pavements and, like them, no part of any fight. Pooled; a dozen at the most.
    /// </summary>
    public sealed class NetroFolk : MonoBehaviour
    {
        sealed class One { public Fighter f; public HumanRigView v; public Vector3 at; public float yaw, speed, slack, wait; public string pose; public readonly List<Vector3> way = new List<Vector3>(); public bool boarding, leaving, set; public int side, seat = -1; public GameObject body; }
        readonly List<One> folk = new List<One>(); readonly Stack<One> spare = new Stack<One>();
        const float Near = 85, Edge = Netro.Edge, Back = Netro.Edge + Netro.Wide; static readonly float[] Doors = { -25.33f, -19.93f, -11.05f, -2.9f, 2.9f, 11.05f, 19.93f, 25.33f }, Benches = { -18f, 23.5f };
        Netro.Line line; int mid; string stop; System.Random rnd = new System.Random(5); CharacterLibrary lib; float next; int ids; Areas.AreaRuntime areas; readonly HashSet<string> let = new HashSet<string>();

        internal static void Begin() { new GameObject("Netro passengers").AddComponent<NetroFolk>(); }
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>A point on the platform: along the line, how far out from it on a side.</summary>
        Vector3 P(float a, float x) { float i = Mathf.Clamp(mid + a / Netro.Step, 0, line.p.Length - 1.001f); int k = (int)i; var o = line.p[mid]; return new Vector3(o.x, Mathf.Lerp(line.p[k].y, line.p[k + 1].y, i - k) + Netro.Platform, o.z) + line.u[mid] * a + line.r[mid] * x; }
        /// <summary>Where a side's people come and go: the way in from the street, or the foot of the bridge stairs.</summary>
        (Vector3 door, Vector3 gone) Exit(int side) { var k = NetroStations.Kinds[stop]; if (side == k.street && k.sort != NetroStations.Sort.High && k.sort != NetroStations.Sort.Over && k.sort != NetroStations.Sort.Halt) return (P(0, side * (Back - 0.8f)), P(0, side * (Back + 3f))); float a = k.sort == NetroStations.Sort.High ? 0.2f : k.sort == NetroStations.Sort.Over ? 22.8f : k.sort == NetroStations.Sort.Halt && side == k.street ? 7.2f : 11.7f; return (P(a, side * (Back - 0.9f)), P(a, side * (Back + 0.9f))); }

        void Update()
        {
            var cam = Camera.main; if (cam == null) return; if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>(); if (lib == null) { lib = FindAnyObjectByType<CharacterLibrary>(); if (lib == null) return; }
            var eye = cam.transform.position; bool outside = areas == null || !areas.InInterior; Pick(outside ? eye : new Vector3(1e6f, 0, 0)); if (stop == null) return; float dt = Mathf.Min(Time.deltaTime, 0.1f), now = NetroTrains.Now;
            Trains(now); if ((next -= dt) <= 0) { next = R(5, 12); if (folk.Count < Wanted) Arrive(); }
            for (int i = folk.Count - 1; i >= 0; i--) if (!Step(folk[i], dt, cam)) { Away(folk[i]); folk.RemoveAt(i); }
        }
        int Wanted { get { float h = Core.GameClock.minuteOfDay(GameSession.Clock) / 60; int busy = stop == "Brack Central" ? 11 : stop == "Northgate" || stop == "Kingsbarrow" ? 9 : stop == "Burn Dene" ? 5 : 7; return h < 5 || h > 23.5f ? 2 : h < 7 || h > 21 ? busy / 2 : busy; } }
        void Pick(Vector3 eye)
        {
            string was = stop; float best = Near * Near; stop = null; foreach (var l in Netro.Lines) foreach (var s in l.stops) { if (!NetroStations.Kinds.ContainsKey(s.name)) continue; float d = (l.p[s.at] - eye).sqrMagnitude; if (d < best) { best = d; line = l; mid = s.at; stop = s.name; } }
            if (stop == was) return; foreach (var o in folk) Away(o); folk.Clear(); let.Clear(); if (stop == null) return; if (lib == null) lib = FindAnyObjectByType<CharacterLibrary>(); rnd = new System.Random(stop.Length * 101 + stop[0] + (Application.isPlaying ? (int)Time.time : 0)); Fill();
        }
        void Fill() { int n = Application.isPlaying ? Wanted : 9; for (int i = 0; i < n; i++) { var o = Make(rnd.Next(2) * 2 - 1); if (o == null) return; Settle(o); if (o.way.Count > 0) { o.at = o.way[o.way.Count - 1]; o.way.Clear(); } Stand(o); folk.Add(o); } }

        One Make(int side)
        {
            One o; if (spare.Count > 0) { o = spare.Pop(); o.v.gameObject.SetActive(true); }
            else
            {
                People.PersonLook look = null; for (int k = 0; k < 30; k++) { look = People.PeopleLooks.Passer(lib, rnd.Next(1, 999999)); if (look?.entry != null && look.entry.Valid) break; } if (look?.entry == null || !look.entry.Valid) return null; FightWorld.LoadMocap();
                o = new One { f = new Fighter(new FighterConfig { id = 95000 + ids++, name = "Passenger", team = "neutral", attributes = Attributes.All(4), level = 1, style = GameData.Combat.Style("street") }) { background = true } }; o.f.state = "idle"; o.v = HumanRigView.Create(o.f, look.entry.prefab, look.entry.info.text); o.v.transform.SetParent(transform, true); if (!Application.isPlaying) foreach (var t in o.v.GetComponentsInChildren<Transform>()) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
                o.body = new GameObject("passenger body"); o.body.transform.SetParent(transform, false); var c = o.body.AddComponent<CapsuleCollider>(); c.radius = 0.22f; c.height = 1.8f;
            }
            o.side = side; o.speed = R(1.15f, 1.55f); o.way.Clear(); o.boarding = o.leaving = false; o.pose = null; o.set = false; o.seat = -1; o.wait = 0; o.body.SetActive(false); return o;
        }
        void Away(One o) { if (o.v == null) return; o.v.gameObject.SetActive(false); o.body.SetActive(false); o.seat = -1; spare.Push(o); }
        /// <summary>Somewhere to wait: a free seat now and then, else a space along the platform, clear of everyone.</summary>
        void Settle(One o)
        {
            var face = line.r[mid] * -o.side; o.yaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg; float a = 0, x = 0;
            if (rnd.NextDouble() < 0.32) for (int t = 0; t < 6; t++) { int s = rnd.Next(8); bool taken = false; foreach (var q in folk) taken |= q.side == o.side && q.seat == s; if (taken) continue; o.seat = s; o.pose = "sit"; Walk(o, Benches[s / 4] + (s % 4 - 1.5f) * 0.60f, Back - 0.12f - 0.45f + 0.02f); return; }
            for (int t = 0; t < 20; t++) { a = R(-26, 26); x = R(Edge + 1.35f, Back - 1.25f); var p = P(a, o.side * x); bool free = true; foreach (var q in folk) if (((q.way.Count > 0 ? q.way[q.way.Count - 1] : q.at) - p).sqrMagnitude < 2.2f) free = false; if (free) break; }
            o.pose = rnd.NextDouble() < 0.3 ? "talk" : rnd.NextDouble() < 0.3 ? "arms" : "look"; o.yaw += R(-35, 35); Walk(o, a, x);
        }
        /// <summary>Along the clear strip between the seats and the edge, then across to the spot.</summary>
        void Walk(One o, float a, float x) { float lane = Edge + 1.7f; if (o.set) { var from = o.at - line.p[mid]; float a0 = Vector3.Dot(from, line.u[mid]); o.way.Add(P(a0, o.side * lane)); } o.way.Add(P(a, o.side * lane)); o.way.Add(P(a, o.side * x)); }
        void Arrive() { var o = Make(rnd.Next(2) * 2 - 1); if (o == null) return; var (door, gone) = Exit(o.side); o.at = gone; o.set = true; o.way.Add(door); o.at = door; Settle(o); o.at = gone; folk.Add(o); }

        /// <summary>A train is in: those waiting on its side get on by the nearest door, and a few get off.</summary>
        void Trains(float now)
        {
            foreach (var r in NetroTrains.Routes) for (int i = 0; i < r.calls.Count; i++)
            {
                if (r.calls[i].stop != stop) continue; float q = Mathf.Repeat(now - r.phase - r.calls[i].arrive, r.every); if (q < 3.0f || q > 11f) continue; string id = r.name + r.towards + Mathf.FloorToInt((now - r.phase - r.calls[i].arrive) / r.every); if (!let.Add(id)) continue; if (let.Count > 40) { let.Clear(); let.Add(id); }
                int side = Vector3.Dot(r.At(r.calls[i].s) - line.p[mid], line.r[mid]) > 0 ? 1 : -1;
                foreach (var o in folk) { if (o.side != side || o.leaving || o.boarding || o.way.Count > 0 || rnd.NextDouble() > 0.75) continue; float a = Vector3.Dot(o.at - line.p[mid], line.u[mid]), d = Doors[0]; foreach (float x in Doors) if (Mathf.Abs(x - a) < Mathf.Abs(d - a)) d = x; if (Mathf.Abs(d - a) > 9) continue; o.boarding = true; o.seat = -1; o.wait = R(0, 1.6f); o.body.SetActive(false); d += R(-0.25f, 0.25f); o.way.Add(P(d, side * (Edge + 0.9f))); o.way.Add(P(d, side * (Edge - 0.3f))); o.way.Add(P(d, side * (Edge - 1.5f)) + Vector3.up * 0.03f); }
                int off = Mathf.Min(rnd.Next(1, 4), 12 - folk.Count); for (int k = 0; k < off; k++) { var o = Make(side); if (o == null) return; float d = Doors[rnd.Next(1, 7)] + R(-0.2f, 0.2f); o.at = P(d, side * (Edge - 1.4f)); o.set = true; o.leaving = true; o.wait = R(0, 2.5f); o.way.Add(P(d, side * (Edge + 0.7f))); var (door, gone) = Exit(side); float da = Vector3.Dot(door - line.p[mid], line.u[mid]); o.way.Add(P(d + Mathf.Sign(da - d) * 0.8f, side * (Edge + 1.7f))); o.way.Add(P(da, side * (Edge + 1.7f))); o.way.Add(door); o.way.Add(gone); folk.Add(o); }
            }
        }

        bool Step(One o, float dt, Camera cam)
        {
            o.set = true; if (o.wait > 0) o.wait -= dt;
            else if (o.way.Count > 0)
            {
                var to = o.way[0] - o.at; to.y = 0; float d = to.magnitude, go = o.speed * dt; if (d <= go) { o.at = o.way[0]; o.way.RemoveAt(0); if (o.way.Count == 0) { if (o.boarding || o.leaving) return false; Stand(o); } }
                else { var way = to / d; o.at += way * go; o.at.y = Mathf.MoveTowards(o.at.y, o.way[0].y, dt * 0.8f); o.f.activity = null; o.f.vel = new V3(way.x * o.speed, 0, way.z * o.speed); float want = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, cur = Mathf.Atan2((float)o.f.fwd.x, (float)o.f.fwd.z) * Mathf.Rad2Deg; o.f.fwd = V2.FromYaw(Mathf.MoveTowardsAngle(cur, want, dt * 300) * Mathf.Deg2Rad); Draw(o, dt, cam); return true; }
            }
            Draw(o, dt, cam); return true;
        }
        void Stand(One o) { o.set = true; o.f.vel = default; o.f.activity = o.pose == "sit" && o.seat % 3 == 0 ? "sit_talk" : o.pose; o.f.fwd = V2.FromYaw(o.yaw * Mathf.Deg2Rad); o.body.transform.position = o.at + Vector3.up * 0.9f; o.body.SetActive(true); }
        void Draw(One o, float dt, Camera cam)
        {
            var at = new V3(o.at.x, 0, o.at.z); o.f.pos = o.f.prevPos = o.f.drawPos = at; o.slack += dt; var to = o.at - cam.transform.position; bool far = to.sqrMagnitude > 35 * 35; if (to.sqrMagnitude > 9 && Vector3.Dot(o.at + Vector3.up - cam.transform.position, cam.transform.forward) < 0) { o.slack = Mathf.Min(o.slack, 0.1f); return; }
            if (far && (Time.frameCount + o.f.id) % 3 != 0) return; o.v.Render(o.slack, Time.time, o.at.y); o.slack = 0;
        }
        /// <summary>For pictures in the editor: who'd be at the station by an eye, standing where they'd stand.</summary>
        public static GameObject Preview(Vector3 eye)
        {
            var go = new GameObject("netro passengers (preview)") { hideFlags = HideFlags.HideAndDontSave }; var me = go.AddComponent<NetroFolk>(); me.lib = FindAnyObjectByType<CharacterLibrary>(); if (me.lib == null) return go; me.Pick(eye);
            foreach (var o in me.folk) { var at = new V3(o.at.x, 0, o.at.z); o.f.pos = o.f.prevPos = o.f.drawPos = at; for (int k = 8; k > 0; k--) o.v.Render(0.05f, k * -0.05f + o.f.id * 0.7f, o.at.y); } return go;
        }
    }

    /// <summary>A departure board: the next two trains on its side, from the timetable, in minutes.</summary>
    public sealed class NetroBoard : MonoBehaviour
    {
        public string stop; public int side; public Vector3 mid, right; public readonly List<TextMesh> faces = new List<TextMesh>(); float next; string said;
        void Update() { if ((next -= Time.deltaTime) > 0) return; next = 1; Show(NetroTrains.Now); }
        public void Show(float now)
        {
            var l = new List<(string to, float w)>(); foreach (var r in NetroTrains.Routes) foreach (var c in r.calls) if (c.stop == stop && Vector3.Dot(r.At(c.s) - mid, right) * side > 0) { float w = Mathf.Repeat(c.arrive + r.phase - now, r.every); if (r.every - w < NetroTrains.Dwell - 2) l.Add((Name(r), 0)); l.Add((Name(r), w)); l.Add((Name(r), w + r.every)); }
            l.Sort((a, b) => a.w.CompareTo(b.w)); string t = ""; for (int i = 0; i < 2 && i < l.Count; i++) { int m = Mathf.CeilToInt(l[i].w / 60); t += (i > 0 ? "\n" : "") + (i + 1) + "  " + l[i].to + "   " + (l[i].w == 0 ? "now" : l[i].w < 25 ? "due" : m + (m == 1 ? " min" : " mins")); }
            if (t == said) return; said = t; foreach (var f in faces) if (f != null) f.text = t;
        }
        static string Name(NetroTrains.Route r) => r.name == "Loop" ? "Loop " + r.towards : r.towards;
    }
}
