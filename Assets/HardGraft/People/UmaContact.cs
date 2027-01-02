using System.Collections.Generic;
using System.Linq;
using HardGraft.Anim;
using HardGraft.Game;
using HardGraft.Game.Look;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Nobody goes through anybody. Once every body's been put where its fight wants it, whoever's near enough to touch is worked
    /// out as solid (<see cref="Flesh"/>), each as thick as they really are, and their bones are moved the little it takes: the fist
    /// stops at the jaw, the arm goes round the back and not into it. Before anything's put in their hands is drawn.
    /// </summary>
    [DefaultExecutionOrder(650)]
    public sealed class UmaContact : MonoBehaviour
    {
        static UmaContact me; public static readonly List<UmaBody> Everyone = new List<UmaBody>();
        /// <summary>For the tests: the worst this frame before and after, what's in what, and how far anything was moved, metres.</summary>
        public static float before, after, moved; public static string what = ""; public static bool measure, off; internal static float missed; internal static string missing = "", solid = "";

        public static void Join(UmaBody b)
        {
            if (!Everyone.Contains(b)) Everyone.Add(b);
            if (me == null && Application.isPlaying) { var go = new GameObject("People touching"); DontDestroyOnLoad(go); me = go.AddComponent<UmaContact>(); PeopleBridge.Touching = () => { measure = true; return (before, after, moved, what + (missed > 0.008f ? ", " + missing + " " + (missed * 100).ToString("0.0") + " short" : "")); }; PeopleBridge.Solid = on => { off = !on; if (on) foreach (var o in Everyone) o.flesh?.Fresh(); }; PeopleBridge.Through = Through; PeopleBridge.Lands = Lands; PeopleBridge.Loose = () => (loose, loosest); PeopleBridge.Poking = Poking; PeopleBridge.Strain = (v, into) => { into.Clear(); foreach (var o in Everyone) if (o.rig == v) o.Strained(into); }; }
        }
        static (float, string) Lands(HumanRigView x, HumanRigView y, string with, int side)
        {
            var a = Everyone.Find(b => b.rig == x); var c = Everyone.Find(b => b.rig == y); if (a == null || c == null) return (9, "nobody"); a.Swap(); c.Swap(); var m = a.Solid(); var o = c.Solid(); a.Swap(); c.Swap();
            double best = 9; string on = ""; void Piece(string n) { if (!m.Place(n, out var p, out var q, out var r)) return; for (int i = 0; i <= 8; i++) { var (past, what, _) = o.Past(Sk.Lerp(p, q, i / 8.0)); if (past - r < best) { best = past - r; on = what; } } }
            string s = side == 0 ? "L" : "R"; if (with == "head") { Piece("head"); Piece("face"); } else if (with == "foot") { Piece("foot" + s); Piece("ankle" + s); Piece("shin" + s); } else if (with == "fist") Piece("hand" + s); else foreach (var e in new[] { "L", "R" }) if (with == "both") Piece("hand" + e); else if (with == "knee") { Piece("thigh" + e); Piece("shin" + e); } else { Piece("forearm" + e); }
            return ((float)best, on);
        }
        /// <summary>Not by the pieces it was worked out with, but by the bodies as they're drawn: each point of one against the nearest bit of the other's surface.</summary>
        static (float, int, string) Through(HumanRigView x, HumanRigView y)
        {
            var a = Everyone.Find(b => b.rig == x); var c = Everyone.Find(b => b.rig == y); if (a == null || c == null) return (0, 0, "nobody"); var one = In(a, c, false); var two = In(a, c, true); float Low(int s, float floor) { float low = 9; for (int i = 0; i < sv[s].Count; i++) { string n = sw[s][i]; if (sv[s][i].y < low && (n.StartsWith("Hips") || n.StartsWith("Spine") || n.StartsWith("LowerBack") || n.Contains("UpLeg"))) low = sv[s][i].y; } return low - floor; } PeopleBridge.Seat = (Low(0, x.transform.position.y), Low(1, y.transform.position.y)); return one.Item1 > two.Item1 ? (one.Item1, one.Item2 + two.Item2, "a's " + one.Item3 + solid) : (two.Item1, one.Item2 + two.Item2, "b's " + two.Item3 + solid);
        }
        sealed class Worn { public int[] pick; public byte[] bone; public string[] names; }
        static readonly Dictionary<Mesh, Worn> worn = new Dictionary<Mesh, Worn>(); static readonly List<Vector3> vs = new List<Vector3>(), ns = new List<Vector3>();
        /// <summary>Every fourth point of what's drawn, less the inside of the mouth and the eyes.</summary>
        static void Skin(UmaBody b, List<Vector3> v, List<Vector3> n, List<string> w, List<Vector3> whole, List<int> tr)
        {
            whole.Clear(); tr.Clear();
            foreach (var r in b.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var sm = r.sharedMesh; if (sm == null || !sm.isReadable) continue;
                if (!worn.TryGetValue(sm, out var k)) { var bw = sm.boneWeights; var names = System.Array.ConvertAll(r.bones, t => t.name); var inside = System.Array.ConvertAll(names, s => s.Contains("Mandible") || s.Contains("Eye") || s.Contains("Tongue") || s.Contains("Lip") || s.Contains("Mouth")); var pick = new List<int>(); var bone = new List<byte>(); for (int i = 0; i < bw.Length; i += 4) if (!inside[bw[i].boneIndex0]) { pick.Add(i); bone.Add((byte)Mathf.Min(255, bw[i].boneIndex0)); } worn[sm] = k = new Worn { pick = pick.ToArray(), bone = bone.ToArray(), names = names }; }
                var m = new Mesh(); r.BakeMesh(m, true); var to = r.transform.localToWorldMatrix; m.GetVertices(vs); m.GetNormals(ns); if (!tris.TryGetValue(sm, out var ts)) tris[sm] = ts = sm.triangles; int from = whole.Count; foreach (var q in vs) whole.Add(to.MultiplyPoint3x4(q)); foreach (int q in ts) tr.Add(from + q); for (int i = 0; i < k.pick.Length; i++) { int p = k.pick[i]; v.Add(to.MultiplyPoint3x4(vs[p])); n.Add(to.MultiplyVector(ns[p])); w.Add(k.names[k.bone[i]]); } Destroy(m);
            }
        }
        static string Poking(HumanRigView x)
        {
            var b = Everyone.Find(o => o.rig == x); if (b == null) return "nobody"; var m = b.Solid(); var v = new List<Vector3>(); var n = new List<Vector3>(); var w = new List<string>(); Skin(b, v, n, w, all[0], tri[0]); var by = new Dictionary<string, List<(double, string)>>(); var to = b.rig.transform;
            for (int i = 0; i < v.Count; i++) { var (past, piece, along) = m.Past(new D3(v[i].x, v[i].y, v[i].z)); string k = w[i].Replace("Adjust", "").Replace("Left", "").Replace("Right", ""); int cut = k.IndexOf("Finger"); if (cut >= 0) k = "Finger"; if (!by.TryGetValue(k, out var l)) by[k] = l = new List<(double, string)>(); var q = to.InverseTransformPoint(v[i]); l.Add((past, $"{piece} {along:0.0} ({q.x * 100:0} {q.y * 100:0} {q.z * 100:0})")); }
            var sb = new System.Text.StringBuilder(); foreach (var k in by.OrderBy(o => o.Key)) { var l = k.Value; l.Sort((p, q) => p.Item1.CompareTo(q.Item1)); if (l.Count < 8) continue; var top = l[l.Count - 1]; sb.Append($"\n      {k.Key,-14} {l.Count,5}  middle {l[l.Count / 2].Item1 * 100:0.0}  nine in ten {l[l.Count * 9 / 10].Item1 * 100:0.0} at {l[l.Count * 9 / 10].Item2}  most {top.Item1 * 100:0.0} at {top.Item2}"); } return sb.ToString();
        }
        // Every point of both, and every triangle, for making sure.
        static readonly List<Vector3>[] all = { new List<Vector3>(), new List<Vector3>() }; static readonly List<int>[] tri = { new List<int>(), new List<int>() }; static readonly Dictionary<Mesh, int[]> tris = new Dictionary<Mesh, int[]>();
        /// <summary>Inside what's drawn or not: how much of the sky round that place is it (a whole one inside, none outside), and how far to the nearest bit.</summary>
        static bool Within(Vector3 p, int B, out float deep)
        {
            var v = all[B]; var t = tri[B]; double sum = 0; for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = v[t[i]] - p, b = v[t[i + 1]] - p, c = v[t[i + 2]] - p; float la = a.magnitude, lb = b.magnitude, lc = c.magnitude; if (la < 1e-6f || lb < 1e-6f || lc < 1e-6f) continue;
                float num = a.x * (b.y * c.z - b.z * c.y) - a.y * (b.x * c.z - b.z * c.x) + a.z * (b.x * c.y - b.y * c.x), den = la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb; sum += 2 * System.Math.Atan2(num, den);
            }
            float best = 1e9f; for (int i = 0; i < v.Count; i++) { float d = (v[i] - p).sqrMagnitude; if (d < best) best = d; } deep = Mathf.Sqrt(best); return System.Math.Abs(sum) > 2 * System.Math.PI;
        }
        static readonly List<(float deep, Vector3 at, string where)> maybe = new List<(float, Vector3, string)>();
        static readonly List<Vector3>[] sv = { new List<Vector3>(), new List<Vector3>() }, sn = { new List<Vector3>(), new List<Vector3>() }; static readonly List<string>[] sw = { new List<string>(), new List<string>() };
        static readonly Dictionary<int, int> first = new Dictionary<int, int>(); static int[] then = new int[0];
        static (float, int, string) In(UmaBody a, UmaBody b, bool again)
        {
            int A = again ? 1 : 0, B = 1 - A; if (!again) for (int s = 0; s < 2; s++) { sv[s].Clear(); sn[s].Clear(); sw[s].Clear(); Skin(s == 0 ? a : b, sv[s], sn[s], sw[s], all[s], tri[s]); }
            const float C = 0.05f; Vector3 lo = Vector3.one * 1e9f, hi = -lo; foreach (var p in sv[A]) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } lo -= Vector3.one * 0.12f; hi += Vector3.one * 0.12f;
            int Key(int x, int y, int z) => (x & 1023) | (y & 1023) << 10 | (z & 1023) << 20; int F(float p) => Mathf.FloorToInt(p / C);
            first.Clear(); var bv = sv[B]; if (then.Length < bv.Count) then = new int[bv.Count + 4096]; int held = 0; for (int i = 0; i < bv.Count; i++) { var p = bv[i]; if (p.x < lo.x || p.y < lo.y || p.z < lo.z || p.x > hi.x || p.y > hi.y || p.z > hi.z) continue; int k = Key(F(p.x), F(p.y), F(p.z)); then[i] = first.TryGetValue(k, out int o) ? o : -1; first[k] = i; held++; }
            Vector3 spot = default; float worst = 0; int many = 0; string where = ""; if (held == 0) return (0, 0, ""); maybe.Clear();
            for (int i = 0; i < sv[A].Count; i += 5)
            {
                var p = sv[A][i]; int px = F(p.x), py = F(p.y), pz = F(p.z); float best = 0.0169f; int at = -1;
                for (int r = 0; r <= 2; r++) { if (at >= 0 && r > 1 && best < C * C) break; for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) for (int z = -r; z <= r; z++) { if (r > 0 && x > -r && x < r && y > -r && y < r && z > -r && z < r) continue; if (!first.TryGetValue(Key(px + x, py + y, pz + z), out int q)) continue; for (; q >= 0; q = then[q]) { float d = (bv[q] - p).sqrMagnitude; if (d < best) { best = d; at = q; } } } }
                if (at < 0) continue; var gap = p - bv[at]; float deep = gap.magnitude; if (deep < 0.004f || Vector3.Dot(gap, sn[B][at].normalized) > -deep * 0.6f) continue; if (deep > 0.01f) maybe.Add((deep, p, sw[A][i] + " in " + sw[B][at]));
            }
            // A cap or a hood's open underneath, and a place beside one can count as in it: nothing's 4 cm deep in somebody that isn't in the solid shape of them.
            // The nearest bit can face away from somewhere that's outside (the lip of a shoe, a cuff): so the likeliest are looked at properly.
            many = maybe.Count; maybe.Sort((x, y) => y.deep.CompareTo(x.deep)); int step = Mathf.Max(1, maybe.Count / 10); for (int i = 0; i < maybe.Count; i += step) if (Within(maybe[i].at, B, out float d) && d > worst && (d < 0.045f || Sk.Len((again ? a : b).flesh.Out(new D3(maybe[i].at.x, maybe[i].at.y, maybe[i].at.z), 0.01)) > 0)) { worst = d; where = maybe[i].where; spot = maybe[i].at; }
            if (where != "") { string Of(UmaBody x, string who) { x.Swap(); var (past, piece, along) = x.Solid().Past(new D3(spot.x, spot.y, spot.z)); x.Swap(); return $" {who} {past * 100:0.0} off {piece} {along:0.0}"; } where += " [" + Of(again ? b : a, "its own") + "," + Of(again ? a : b, "the other's") + "]"; }
            return (worst, many, where.Replace("Adjust", ""));
        }
        /// <summary>Going in on somebody's legs, or being gone in on: a body thrown at another picks up speed sooner than one that's only leant on.</summary>
        static bool Diving(HardGraft.Sim.Fighter f)
        {
            var tie = f.grapple?.tie; if (tie?.doing != null) return tie.doing.id.StartsWith("hold_shot") && tie.age < 14; if (f.grapple != null) return false; var mv = f.IsAttacking ? f.move : null; if (mv != null && mv.data.anim == "shoot") return true; var by = f.target; return by != null && by.target == f && by.IsAttacking && by.move != null && by.move.data.anim == "shoot";
        }
        public static void Leave(UmaBody b) => Everyone.Remove(b);

        readonly Flesh flesh = new Flesh(); readonly List<UmaBody> who = new List<UmaBody>(); readonly List<Flesh.Man> men = new List<Flesh.Man>();
        const float NEAR = 1.7f, RUSH = 3.5f; const int MOST = 8; float rush = 1;

        /// <summary>For the tests: the furthest anything that should have hold of them is off, metres.</summary>
        public static float loose; public static string loosest = "";
        struct Lock { public int a, b; public string p, q; public float k; public bool going; }
        readonly List<Lock> locks = new List<Lock>(); readonly List<(string p, string q, bool own)> touches = new List<(string, string, bool)>();
        /// <summary>Who's got hold of what of whose just now, and how firmly yet: it comes on over a fifth of a second.</summary>
        void Locks()
        {
            locks.Clear(); for (int i = 0; i < who.Count; i++)
            {
                var b = who[i]; var g = b.rig.fighter.grapple; string seq = g == null || b.rig.animator == null ? null : b.rig.animator.locked; if (seq == null) { b.firm.Clear(); continue; } int j = who.FindIndex(o => o.rig.fighter == g.partner); if (j < 0) continue; Keyed.Touches(seq, b.rig.animator.lockedAt, touches);
                b.firmed.Clear(); foreach (var (p, q, own) in touches) { string key = p + (own ? ">own." : ">") + q; float k = Mathf.Min(1, (b.firm.TryGetValue(key, out float was) ? was : 0) + Time.deltaTime * 5); b.firmed[key] = k; locks.Add(new Lock { a = i, b = own ? i : j, p = p, q = q, k = k * k * (3 - 2 * k) }); }
                foreach (var (key, was) in b.firm) { float k = was - Time.deltaTime * 5; if (k <= 0 || b.firmed.ContainsKey(key)) continue; b.firmed[key] = k; int at = key.IndexOf('>'); string q = key.Substring(at + 1); bool own = q.StartsWith("own."); locks.Add(new Lock { a = i, b = own ? i : j, p = key.Substring(0, at), q = own ? q.Substring(4) : q, k = k * k * (3 - 2 * k), going = true }); } (b.firm, b.firmed) = (b.firmed, b.firm);
            }
        }
        /// <summary>How fast somebody's got out of somebody at the very end, metres a second.</summary>
        const float LAST = 3.6f;
        void Grip() { flesh.LetGo(); foreach (var l in locks) flesh.Hold(men[l.a], l.p, men[l.b], l.q, l.k); }

        // For finding out whose a jump is: where hands and feet are after each stage of all this, every frame, into Logs/jolt-trace.txt. Only while there's a file called Logs/trace-jolts (looked for once), and only in a test.
        static readonly bool tracing = Application.isEditor && System.IO.File.Exists("Logs/trace-jolts");
        static readonly System.Text.StringBuilder tr8 = new System.Text.StringBuilder(); static int trN;
        void Trace(int stage) { if (!tracing || !measure || who.Count != 2) return; for (int w = 0; w < 2; w++) for (int k = 0; k < 4; k++) { var p = stage >= 5 ? who[w].sub8[stage - 5, k] : stage == 1 ? UmaBody.V(men[w].now[k < 2 ? 4 + k : 10 + k]) : who[w].End8(k); var f = who[w].rig.fighter; tr8.Append(Time.frameCount).Append(' ').Append(f.team == "player" ? "you" : "them").Append(' ').Append(k).Append(' ').Append(stage).Append(' ').Append(p.x.ToString("0.0000")).Append(' ').Append(p.y.ToString("0.0000")).Append(' ').Append(p.z.ToString("0.0000")).Append(' ').Append(f.move?.data.id ?? f.state).Append(' ').Append(f.stateFrame).Append(' ').Append(rush.ToString("0.0")).Append(' ').Append(who[w].atEnd[k] ? 1 : 0).Append(' ').Append(who[w].stopped.ToString("0")).Append('\n'); } if (++trN % 200 == 0) { System.IO.File.AppendAllText("Logs/jolt-trace.txt", tr8.ToString()); tr8.Clear(); } }

        // And how the two of them were posed, before any of it, into Logs/posed.txt: to hold up against the same moment worked out away from the game.
        void Posed()
        {
            if (!tracing || !measure || who.Count != 2) return; var s = new System.Text.StringBuilder(); void N(double v) => s.Append(v.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)).Append(' '); void P(D3 v) { N(v.x); N(v.y); N(v.z); }
            for (int w = 0; w < 2; w++)
            {
                var f = who[w].rig.fighter; var a = who[w].rig.animator; var m = men[w]; var b = who[w].Shape; s.Append(w == 0 ? "" : " | ").Append(f.team == "player" ? "you " : "them ").Append(a?.locked ?? "-").Append(' '); N(a?.lockedAt ?? 0); s.Append(f.move?.data.id ?? f.state).Append(' ').Append(f.stateFrame).Append(' ');
                N(m.floor); for (int i = 0; i < 3; i++) P(m.joint[i]); for (int i = 0; i < 3; i++) { var t = m.turn[i]; N(t.a0); N(t.a1); N(t.a2); N(t.a3); N(t.a4); N(t.a5); N(t.a6); N(t.a7); N(t.a8); } for (int i = 0; i < 16; i++) P(m.p[i]);
                foreach (var v in b.wide) N(v); foreach (var v in b.thick) N(v); foreach (var v in b.up) N(v); foreach (var v in b.fwd) N(v); foreach (var v in new[] { b.neck, b.skull, b.upper, b.elbow, b.wrist, b.hand, b.thigh, b.knee, b.ankle, b.foot, b.low, b.headUp, b.headFwd, b.headTall, b.faceFwd, b.chin, b.brow, b.face }) N(v); var o = who[w].rig.Shown; var mt = who[w].rig.Metrics; N(who[w].rig.transform.lossyScale.y); foreach (var v in o.joints) P(v); P(o.hips); P(o.hands[0]); P(o.hands[1]); N(o.pitch); N(o.lift); N(o.yaw); N(who[w].rig.transform.position.x); N(who[w].rig.transform.position.y); N(who[w].rig.transform.position.z); N(mt.hipsY); P(mt.spine); P(mt.head); P(mt.shoulder); N(mt.upperArm); N(mt.foreArm); P(mt.hip); N(mt.thigh); N(mt.shin); N(mt.ankleH); N(mt.footFwd); N(mt.footBack); P(m.heel[0]); P(m.heel[1]);
            }
            System.IO.File.AppendAllText("Logs/posed.txt", s.Append('\n').ToString());
        }

        static bool Busy(UmaBody b)
        {
            var f = b.rig.fighter; if (f == null) return false; if (f.grapple != null || f.IsKO || f.IsAttacking || f.IsBlocking || f.IsReeling || f.laid != null) return true; return b.rig.animator != null && b.rig.animator.CombatLevel > 0.05;
        }

        void LateUpdate()
        {
            who.Clear(); men.Clear(); if (off) return; var cam = Camera.main; var eye = cam != null ? cam.transform.position : Vector3.zero;
            for (int i = 0; i < Everyone.Count; i++)
            {
                var b = Everyone[i]; b.near = false; if (!b.Ready || b.rig == null || !b.rig.gameObject.activeInHierarchy || b.rig.fighter == null || !Busy(b) || (b.transform.position - eye).sqrMagnitude > 900) continue; b.near = true;
            }
            // Anybody stood in the way of it, too.
            for (int i = 0; i < Everyone.Count; i++)
            {
                var b = Everyone[i]; if (b.near || !b.Ready || b.rig == null || b.rig.fighter == null || !b.rig.gameObject.activeInHierarchy) continue;
                for (int j = 0; j < Everyone.Count && !b.near; j++) { var o = Everyone[j]; if (o != b && o.near && o.Ready && (o.transform.position - b.transform.position).sqrMagnitude < 1.1f) { b.near = true; break; } }
            }
            for (int i = 0; i < Everyone.Count; i++) if (Everyone[i].near) who.Add(Everyone[i]); else { Everyone[i].Loosed(); if (Everyone[i].Ready && Everyone[i].rig != null && Everyone[i].rig.gameObject.activeInHierarchy) { Everyone[i].Steady(1); Everyone[i].Soles(); } }
            if (who.Count == 0) { before = after = moved = 0; rush = 1; return; }
            if (who.Count > MOST) { who.Sort((a, b) => (a.transform.position - eye).sqrMagnitude.CompareTo((b.transform.position - eye).sqrMagnitude)); for (int i = MOST; i < who.Count; i++) who[i].flesh?.Fresh(); who.RemoveRange(MOST, who.Count - MOST); }
            foreach (var b in who) men.Add(b.Solid());
            if (measure) (before, what) = ((float)Flesh.Worst(men, false).deep, Flesh.Worst(men, false).what);
            Trace(0); Posed(); Locks(); Grip(); flesh.Solve(men, Time.deltaTime); bool blow = false; foreach (var b in who) blow |= b.rig.fighter.IsAttacking && b.rig.fighter.grapple == null; float swift = PeopleBridge.Quick * rush * (blow ? 9f : 3.2f) * Mathf.Max(Time.deltaTime, 0.008f); for (int i = 0; i < who.Count; i++) who[i].Slow(men[i], true, swift); Trace(1);
            if (measure && men.Count == 2) { float R(Vector3 v) => new Vector2(v.x, v.z).magnitude * 100; string J(int k, bool to) => R(UmaBody.V(men[0].joint[k] + (to ? men[0].to[k] : default) - men[1].joint[k] - (to ? men[1].to[k] : default))).ToString("0"); what += " apart " + R(who[0].rig.transform.position - who[1].rig.transform.position).ToString("0") + " hips " + J(0, false) + ">" + J(0, true) + " neck " + J(2, false) + ">" + J(2, true); }
            if (measure) { after = (float)Flesh.Worst(men, true).deep; moved = 0; foreach (var m in men) moved = Mathf.Max(moved, (float)m.moved); }
            if (measure && men.Count == 2) { int me1 = who[0].rig.fighter.team == "player" ? 0 : 1; double a = 9, b = 9; for (int k = 2; k < 8; k++) if (k < 4 || k > 5) { var (x, y) = men[me1].ToFace(k, men[1 - me1]); a = System.Math.Min(a, x); b = System.Math.Min(b, y); } PeopleBridge.Fist = ((float)a, (float)b); }
            missed = 0; foreach (var b in who) System.Array.Clear(b.atEnd, 0, 4); for (int i = 0; i < who.Count; i++) if (men[i].moved > 0.0015) { who[i].stopped = 0; who[i].Settle(); } else who[i].stopped = 0;
            // Somebody's arm or leg wouldn't go where that put it: once more from where it did go, or it's left in whoever it was got out of.
            // It doesn't always get nearer each time: the best of them's kept, the least in anybody and the least of a jump from the frame before.
            float most = 0, best = 99; for (int i = 0; i < who.Count; i++) most = Mathf.Max(most, who[i].stopped);
            for (int again = 0; most > 1 || again > 0; again++)
            {
                men.Clear(); foreach (var b in who) { b.Swap(); men.Add(b.Solid()); } float bad = (float)Flesh.Inside(men); foreach (var b in who) bad += 0.2f * Mathf.Max(0, b.Flung() - 0.02f); bool good = bad < best; if (good) { best = bad; foreach (var b in who) b.Keep(); }
                if (again == 3 || most <= 1) { foreach (var b in who) { b.Swap(); if (!good) b.Back(); } break; }
                missed = 0; for (int i = 0; i < who.Count; i++) { men[i].Fresh(); for (int k = 0; k < 4; k++) men[i].held[k] = who[i].atEnd[k]; } Grip(); flesh.Solve(men, Time.deltaTime, 14); for (int i = 0; i < who.Count; i++) who[i].Slow(men[i], false, swift); for (int i = 0; i < who.Count; i++) { who[i].leftOver = men[i].left; who[i].stopped = 0; if (men[i].moved > 0.0015) who[i].Settle(again < 2 ? 2 : 3); } most = 0; for (int i = 0; i < who.Count; i++) most = Mathf.Max(most, who[i].stopped); foreach (var b in who) b.Swap();
            }
            Trace(2);
            // Where everything ended up, against where it was sent.
            if (measure && who.Count == 2) { men.Clear(); foreach (var b in who) { b.Swap(); men.Add(b.Solid()); } var (d, w) = Flesh.Worst(men, false); Grip(); (loose, loosest) = ((float)flesh.Loosest().gap, flesh.Loosest().what); if (locks.Count == 0) loose = 0; solid = $" (as solids {d * 100:0.0} {w}, solved {System.Math.Max(who[0].leftOver, who[1].leftOver) * 100:0.0}, held {who[0].Ends4()} {who[1].Ends4()}; {missing} {missed * 100:0.0} short)"; foreach (var b in who) b.Swap(); men.Clear(); foreach (var b in who) men.Add(b.flesh); }
            for (int i = 0; i < who.Count; i++) { who[i].Slowed(); var mv = who[i].rig.fighter.IsAttacking ? who[i].rig.fighter.move : null; bool dive = Diving(who[i].rig.fighter); who[i].Steady(PeopleBridge.Quick * rush * (blow ? 3 : 1), dive ? 2 : mv == null ? blow ? 2.5f : 1 : mv.data.hold == null || mv.data.hold.act == "strike" ? 4 : 1, dive ? 2.5f : 1); }
            Trace(3); Trace(5); Trace(6); Trace(7); Trace(8); Trace(9);
            // Anybody still inside anybody, once it's all been slowed to what a body does, gets out of it faster from here: a shove, not a stroll. It builds up and dies away.
            men.Clear(); foreach (var b in who) { b.Swap(); men.Add(b.Solid()); } float inside = (float)Flesh.Inside(men);
            // Slowing them down can bring one back into the other, and nothing looks again after that: so the last word's that nobody's in anybody, as far as a limb goes in a frame.
            // (Worked out on a copy: how they were posed, and how far they'd been moved, is what blows are aimed by and what the next frame starts from.)
            bool last = who.Count > 1 && inside > 0.006f; if (last) foreach (var b in who) b.Aside();
            for (int go = 0; last && go < 2 && inside > 0.006f; go++)
            {
                foreach (var b in who) b.Keep(); for (int i = 0; i < men.Count; i++) { men[i].Fresh(); System.Array.Clear(men[i].held, 0, 4); } Grip(); flesh.Solve(men, Time.deltaTime); foreach (var m in men) m.Cap(LAST * Mathf.Max(Time.deltaTime, 0.008f));
                for (int i = 0; i < who.Count; i++) if (men[i].moved > 0.0015) { who[i].Settle(2); who[i].Tight(); }
                men.Clear(); foreach (var b in who) { b.Swap(); men.Add(b.Solid()); } float still = (float)Flesh.Inside(men);
                if (still < inside - 0.001f) { inside = still; foreach (var b in who) b.Stay(); continue; }
                foreach (var b in who) b.Back(); men.Clear(); foreach (var b in who) { b.Swap(); men.Add(b.Solid()); } break;
            }
            if (last) foreach (var b in who) b.Aback();
            if (measure && who.Count == 2) solid = solid.TrimEnd(')') + $", left at the end {inside * 100:0.0})";
            rush = Mathf.MoveTowards(rush, 1 + (RUSH - 1) * Mathf.InverseLerp(0.006f, 0.035f, inside), Mathf.Max(Time.deltaTime, 0.008f) * (inside > 0.006f ? 30 : 12));
            for (int i = 0; i < who.Count; i++) who[i].Lay(men, i); Trace(4); foreach (var b in who) b.Swap(); men.Clear(); foreach (var b in who) men.Add(b.flesh);
            if (measure) foreach (var b in who) { float s = b.Stretched(); if (s > 0.032f) { after = Mathf.Max(after, s); before = 9; what = "STRETCHED " + (s * 100).ToString("0.0"); } }
        }
    }

    public sealed partial class UmaBody
    {
        internal Flesh.Man flesh, spare; Flesh.Man aside; internal void Aside() { if (aside == null) aside = new Flesh.Man(build); else aside.Set(build); (aside, spare) = (spare, aside); } internal void Aback() => (aside, spare) = (spare, aside); internal bool near; internal Flesh.Build Shape => build; internal void Swap() { if (spare == null) spare = new Flesh.Man(build); (flesh, spare) = (spare, flesh); } Flesh.Build build;
        readonly Quaternion[] upright = new Quaternion[3];
        static readonly string[] Ends = { "LeftArm", "RightArm", "LeftForeArm", "RightForeArm", "LeftHand", "RightHand", null, null, "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase" };
        Transform[] ends; Transform bHips, bLow, bSpine, bRibs, bNeck, bHead;

        static D3 D(Vector3 v) => new D3(v.x, v.y, v.z);
        internal Vector3 End8(int k) => ends[k < 2 ? 4 + k : 10 + k].position;
        internal static Vector3 V(D3 v) => new Vector3((float)v.x, (float)v.y, (float)v.z);
        static M3 M(Quaternion q) { Vector3 x = q * Vector3.right, y = q * Vector3.up, z = q * Vector3.forward; return new M3(x.x, y.x, z.x, x.y, y.y, z.y, x.z, y.z, z.z); }
        static Quaternion Q(M3 m) => Quaternion.LookRotation(new Vector3((float)m.a2, (float)m.a5, (float)m.a8), new Vector3((float)m.a1, (float)m.a4, (float)m.a7));

        /// <summary>In a fight, on the floor from one, or getting up.</summary>
        bool Scrapping { get { var f = rig.fighter; return f != null && f.activity == null && (f.grapple != null || f.IsKO || f.IsReeling || f.IsAttacking || f.laid != null || rig.animator.CombatLevel > 0.3); } }

        /// <summary>Remeasured when they next need it: dressed again, or grown.</summary>
        void Remeasure() { build = null; ends = null; }

        /// <summary>For the tests: how long everything in them is, and how much longer anything's got than it was made.</summary>
        float[] made;
        float[] Lengths() { float D2(Transform a, Transform b) => Vector3.Distance(a.position, b.position); return new[] { D2(bSpine, bNeck), D2(bNeck, bHead), D2(ends[0], ends[2]), D2(ends[1], ends[3]), D2(ends[2], ends[4]), D2(ends[3], ends[5]), D2(ends[8], ends[10]), D2(ends[9], ends[11]), D2(ends[10], ends[12]), D2(ends[11], ends[13]) }; }
        internal float Stretched() { if (made == null || ends == null) return 0; var now = Lengths(); float most = 0; for (int i = 0; i < now.Length; i++) most = Mathf.Max(most, Mathf.Abs(now[i] - made[i])); return most; }
        /// <summary>Where they are now, as something solid.</summary>
        internal Flesh.Man Solid()
        {
            if (rig != null && rig.animator != null) rig.animator.Skin = build;
            if (ends == null)
            {
                ends = new Transform[Ends.Length]; for (int i = 0; i < Ends.Length; i++) if (Ends[i] != null) ends[i] = U(Ends[i]); bHips = U("Hips"); bLow = U("LowerBack"); bSpine = U("Spine"); bRibs = U("Spine1"); bNeck = U("Neck"); bHead = U("Head"); made = Lengths();
                foreach (var l in limbs) { if (l.bone == bHips) upright[0] = Quaternion.Inverse(l.rest); else if (l.bone == bRibs) upright[1] = Quaternion.Inverse(l.rest); else if (l.bone == bHead) upright[2] = Quaternion.Inverse(l.rest); }
            }
            if (build == null)
            {
                build = UmaFlesh.Measure(gameObject, uma, bHips.rotation * upright[0], bRibs.rotation * upright[1], bHead.rotation * upright[2], out var said) ?? new Flesh.Build(); PeopleBridge.Said?.Invoke("flesh " + rig.name + ": " + said);
                if (flesh == null) flesh = new Flesh.Man(build); else flesh.Set(build); spare?.Set(build);
            }
            var m = flesh; m.floor = rig.transform.position.y; m.give = rig.fighter != null && rig.fighter.IsKO ? 1.25 : 1;
            m.joint[0] = D((ends[8].position + ends[9].position) / 2); m.joint[1] = D(bSpine.position); m.joint[2] = D(bNeck.position);
            m.turn[0] = M(bHips.rotation * upright[0]); m.turn[1] = M(bRibs.rotation * upright[1]); m.turn[2] = M(bHead.rotation * upright[2]);
            for (int i = 0; i < Ends.Length; i++) if (ends[i] != null) m.p[i] = D(ends[i].position);
            for (int n = 0; n < 2; n++)
            {
                var hand = ends[4 + n]; var away = grips[n] != null ? hand.rotation * grips[n].away : (hand.position - ends[2 + n].position).normalized; bool fist = was[n] == GripShape.Fist || was[n] != null && was[n].kind == GripShape.Kind.Bar;
                m.p[6 + n] = D(fist && grips[n] != null ? grips[n].Middle : hand.position + away * 0.125f); m.Hand(n, fist ? build.hand + 0.012 : 0.033);
                m.spread = 0.015f * Mathf.InverseLerp(0.75f, 0.45f, bHips.position.y - (float)m.floor); m.wrist[n] = Mathf.Lerp(74, 14, stiff[n]) * Mathf.Deg2Rad;
                m.p[14 + n] = D(ends[14 + n].position + (ends[14 + n].position - ends[12 + n].position).normalized * 0.055f);
                // The heel's under the ankle and a bit behind it.
                var foot = ends[12 + n].rotation * FootDown(n); m.heel[n] = D(foot * new Vector3(0, -0.05f, -0.055f));
            }
            return m;
        }

        readonly D3[] first = new D3[16], last = new D3[16], went = new D3[16], keptLast = new D3[16]; Flesh.Man done;
        internal void Slow(Flesh.Man m, bool start, double most) { if (start) System.Array.Copy(m.p, first, 16); m.Slow(first, last, most); done = m; for (int i = 0; i < 16; i++) went[i] = m.now[i] - first[i]; }
        // How it was all left by one go at it, to come back to.
        readonly Vector3[] keptAt = new Vector3[18]; readonly Quaternion[] keptTurn = new Quaternion[18]; readonly (Transform bone, Vector3 before, Vector3 after)[] keptNudge = new (Transform, Vector3, Vector3)[2]; double keptLeft; bool wentBack;
        Transform Moved(int n) => n switch { 0 => bHips, 1 => bLow, 2 => bSpine, 3 => bRibs, 4 => bNeck, 5 => bHead, _ => chain[(n - 6) / 3, (n - 6) % 3] };
        internal void Keep() { for (int n = 0; n < 18; n++) { var t = Moved(n); if (t == null) continue; keptAt[n] = t.localPosition; keptTurn[n] = t.localRotation; } keptNudge[0] = nudged[0]; keptNudge[1] = nudged[1]; keptLeft = leftOver; System.Array.Copy(went, keptLast, 16); wentBack = false; }
        internal void Back() { for (int n = 0; n < 18; n++) { var t = Moved(n); if (t == null) continue; t.localPosition = keptAt[n]; t.localRotation = keptTurn[n]; } nudged[0] = keptNudge[0]; nudged[1] = keptNudge[1]; leftOver = keptLeft; wentBack = done != null; rig.posed?.Invoke(); }
        internal void Slowed() { if (wentBack) { wentBack = false; System.Array.Copy(keptLast, last, 16); done = null; return; } if (done != null) System.Array.Copy(went, last, 16); done = null; }
        internal void Loosed() { flesh?.Fresh(); System.Array.Clear(last, 0, 16); }
        internal Dictionary<string, float> firm = new Dictionary<string, float>(), firmed = new Dictionary<string, float>(); internal double leftOver; internal string Ends4() => (atEnd[0] ? "l" : "-") + (atEnd[1] ? "r" : "-") + (atEnd[2] ? "L" : "-") + (atEnd[3] ? "R" : "-");
        /// <summary>Fingers along whatever they're on, theirs or their own.</summary>
        internal void Lay(List<Flesh.Man> men, int me)
        {
            for (int n = 0; n < 2; n++)
            {
                var g = grips[n]; if (g == null) continue; double let = was[n] == GripShape.Fist ? 0.012 : 0; var mid = D(g.wrist.position); near2.Clear(); for (int k = 0; k < men.Count; k++) if (k == me || Sk.Len(men[k].joint[1] - mid) < 1.3) near2.Add(k);
                Vector3 Way(Vector3 at, float r) { var p = D(at); D3 best = default; double most = 0; foreach (int k in near2) { var o = men[k].Out(p, k != me ? r + 0.01 : r, k != me); double l = Sk.Len(o); if (l > most) { most = l; best = o; } } return most > let ? V(best * ((most - let) / most)) : Vector3.zero; } if (was[n] != GripShape.Fist) { g.Rock(Way); Wrist(n, 78); } g.Lift(Way);
                // A knuckle doesn't bend out of the way: what's left in them, the whole hand comes off by. Not a hand that's hitting them.
                var mv = rig.fighter != null && rig.fighter.IsAttacking && rig.fighter.grapple == null ? rig.fighter.move : null; if (mv != null && !(mv.data.limb ?? "").EndsWith("Foot") && mv.data.limb != "knee") continue;
                Vector3 Off(Vector3 at) { var p = D(at); D3 best = default; double most = 0; foreach (int k in near2) { if (k == me) continue; var o = men[k].Out(p, CLEAR, true, 0.03); double l = Sk.Len(o); if (l > most) { most = l; best = o; } } return V(best); }
                Transform a = ends[n], b = ends[2 + n], c = ends[4 + n];
                // Nor does getting the hand out put the arm in.
                double Arm() { double most = 0; for (int i = 0; i <= 8; i++) { var p = D(i <= 4 ? Vector3.Lerp(a.position, b.position, i / 4f) : Vector3.Lerp(b.position, c.position, (i - 4) / 4f)); foreach (int k in near2) if (k != me) most = System.Math.Max(most, Sk.Len(men[k].Out(p, i <= 4 ? 0.05 : 0.04))); } return most; }
                for (int go = 0; go < 2; go++)
                {
                    var off = Vector3.ClampMagnitude(g.Deepest(Off), 0.045f); if (off.sqrMagnitude < 1e-6f) break; double arm = Arm(); Quaternion qa = a.rotation, qb = b.rotation, turn = c.rotation; Reach(a, b, c, c.position + off, b.position, 0.998f); c.rotation = turn; Wrist(n, 78);
                    if (Arm() <= arm + 0.003) continue; a.rotation = qa; b.rotation = qb; c.rotation = turn;
                    // No way round: it's drawn back in towards him instead.
                    Reach(a, b, c, c.position + (a.position - c.position).normalized * off.magnitude * 1.4f, b.position, 0.998f); c.rotation = turn; Wrist(n, 78); if (Arm() > arm + 0.003) { a.rotation = qa; b.rotation = qb; c.rotation = turn; break; }
                }
            }
            Soles();
        }
        const double CLEAR = 0.02;
        /// <summary>After everything else that's moved them, nobody's foot is left through the floor: the leg brings it up, or the toes come up.</summary>
        float scrapped = -9;
        internal void Soles()
        {
            if (rig == null || ends == null) return;
            if (Scrapping) scrapped = Time.time; else if (Time.time - scrapped > 0.6f) return; float floor = rig.transform.position.y;
            for (int n = 0; n < 2; n++)
            {
                Transform a = ends[8 + n], b = ends[10 + n], c = ends[12 + n], toe = ends[14 + n]; if (a == null || b == null || c == null || toe == null) continue;   // on its way out of the game
                float up = floor + 0.045f - c.position.y; if (up > 0) { var turn = c.rotation; Reach(a, b, c, c.position + Vector3.up * up, b.position, 0.998f); c.rotation = turn; }
                up = floor + 0.004f - toe.position.y; if (up > 0) { var d = toe.position - c.position; c.rotation = Quaternion.FromToRotation(d, d + Vector3.up * up) * c.rotation; Ankle(n + 2); }
                // Toes pointed straight down don't come up by turning: the leg takes the rest.
                up = floor + 0.002f - toe.position.y; if (up > 0.001f) { var turn = c.rotation; Reach(a, b, c, c.position + Vector3.up * up, b.position, 0.998f); c.rotation = turn; }
            }
        }
        readonly List<int> near2 = new List<int>();

        /// <summary>A foot's own turn: as if stood flat, looking ahead.</summary>
        Quaternion FootDown(int n) { foreach (var l in limbs) if (l.bone == ends[12 + n]) return Quaternion.Inverse(l.rest); return Quaternion.identity; }

        readonly (Transform bone, Vector3 before, Vector3 after)[] nudged = new (Transform, Vector3, Vector3)[2];
        /// <summary>What was made up at a joint is for that frame only: back where it lives before the next, or a neck would grow.</summary>
        internal void Unnudge() { for (int k = 1; k >= 0; k--) { var n = nudged[k]; if (n.bone != null && (n.bone.localPosition - n.after).sqrMagnitude < 1e-10f) n.bone.localPosition = n.before; nudged[k] = default; } }
        /// <summary>The bones to where that's put them.</summary>
        internal void Settle(int pass = 1)
        {
            var m = flesh; Quaternion b0 = Q(m.by[0]), b1 = Q(m.by[1]), b2 = Q(m.by[2]); Vector3 P(int i) => V(m.now[i]);
            Quaternion low = bLow.rotation, spine = bSpine.rotation, ribs = bRibs.rotation, neck = bNeck.rotation, head = bHead.rotation; var hand = new Quaternion[4]; for (int i = 0; i < 2; i++) { hand[i] = ends[4 + i].rotation; hand[2 + i] = ends[12 + i].rotation; }
            bHips.rotation = b0 * bHips.rotation; bHips.position += V(m.joint[0] + m.to[0]) - (ends[8].position + ends[9].position) / 2;
            // What the turning leaves short is made up at the joint: a centimetre in the small of the back doesn't show, a head a centimetre into somebody does.
            void Onto(Transform t, int k) { var was = t.localPosition; t.position += Vector3.ClampMagnitude(V(m.joint[k] + m.to[k]) - t.position, 0.03f); var old = nudged[k - 1]; if (old.bone == t && (was - old.after).sqrMagnitude < 1e-10f) was = old.before; nudged[k - 1] = (t, was, t.localPosition); }
            bLow.rotation = b0 * low; bSpine.rotation = b1 * spine; Onto(bSpine, 1); bRibs.rotation = b1 * ribs; bNeck.rotation = b2 * neck; Onto(bNeck, 2); bHead.rotation = b2 * head;
            if (UmaContact.measure) { void Off(Vector3 at, Vector3 want, string n) { float d = Vector3.Distance(at, want); if (d > UmaContact.missed) { UmaContact.missed = d; UmaContact.missing = n; } } Off(bSpine.position, V(m.joint[1] + m.to[1]), "back"); Off(bNeck.position, V(m.joint[2] + m.to[2]), "neck"); }
            for (int i = 0; i < 2; i++)
            {
                for (int k = 0; k < 2; k++)
                {
                    int top = k == 0 ? i : 8 + i; Transform a = ends[top], b = ends[top + 2], c = ends[top + 4]; Vector3 to = P(top + 4), tip = P(top + 6), wasTo = V(m.p[top + 4]), wasTip = V(m.p[top + 6]);
                    Reach(a, b, c, to, P(top + 2), 0.998f); var turn = Quaternion.FromToRotation(wasTip - wasTo, tip - to); turn.ToAngleAxis(out float deg, out var axis); if (deg > 180) deg -= 360; c.rotation = Quaternion.AngleAxis(Mathf.Clamp(deg, -86, 86), axis) * hand[k * 2 + i];
                    if (UmaContact.measure) { float miss = Vector3.Distance(c.position + c.rotation * Quaternion.Inverse(hand[k * 2 + i]) * (wasTip - wasTo), tip); if (miss > UmaContact.missed) { UmaContact.missed = miss; UmaContact.missing = Ends[top + 4] + " turned " + deg.ToString("0") + " wrist " + (Vector3.Distance(c.position, to) * 100).ToString("0.0"); } }
                }
            }
            Jointed(Scrapping, pass); rig.posed?.Invoke();
        }
    }
}
