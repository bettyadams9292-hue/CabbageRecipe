#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Parts "tug, drag, pole, flirt, hurdles, tyre, weave, tunnel, aframe, planks, course, recall, fetch" (or "drills" for the lot): each one set out in a
    /// park and played through with the real keys (you're walked alongside by the test), for each breed asked for. "wander": the dog left on its lead with you stood still.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        static readonly string[] DRILLS = { "tug", "drag", "pole", "flirt", "hurdles", "tyre", "weave", "tunnel", "aframe", "planks", "course", "recall", "fetch" };
        Vector3? park;

        IEnumerator InThePark(string breed, float months, string coat = null)
        {
            Hud.Current.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(0.8f);
            D.Adopt(breed, coat ?? D.Data.breeds[breed].coats[0], "Rex"); D.Life.months = months; D.Life.food = D.Life.water = D.Life.rest = 0.9f; D.Life.love = D.Life.trust = 0.6f; D.Restless = false;
            if (park == null)
            {
                var map = World.Town.Map; float best = 0; var arena = ctx.world.Sim.arena;
                foreach (var o in map.Open)
                {
                    if (o.kind == null || o.kind.Contains("car") || o.kind.Contains("yard") || o.kind.Contains("quay") || o.kind.Contains("water")) continue; var b = new Bounds(o.outline[0], Vector3.zero); foreach (var c in o.outline) b.Encapsulate(c);
                    // The clearest patch of it: a grid of open spots round each point.
                    for (float x = b.min.x + 8; x < b.max.x - 8; x += 6) for (float z = b.min.z + 8; z < b.max.z - 8; z += 6) { int ok = 0; for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) if (!arena.Blocked(x + i * 4.5f, z + j * 4.5f, 0.4f) && Sound.Ground.OnGrass(new Vector3(x + i * 4.5f, 0, z + j * 4.5f))) ok++; if (ok > best) { best = ok; park = new Vector3(x, 0, z); } if (best >= 49) break; }
                }
                Say($"  the park: {park} ({best} of 49 spots clear)");
            }
            if (park == null) { Check("a park to do it in", false); yield break; }
            P.pos.x = park.Value.x; P.pos.z = park.Value.z; yield return Until(() => D.PetView != null, 3); yield return Secs(3.5f);
        }

        IEnumerator Drills(string which)
        {
            var breeds = only.Length > 0 ? only : new[] { "german_shepherd", "staffie" };
            foreach (var breed in breeds)
            {
                yield return InThePark(breed, 30); if (park == null) yield break; if (D.PetView == null) { Check(breed + " in the park", false); continue; }
                foreach (var id in which == "drills" ? DRILLS : new[] { which })
                {
                    D.Life.strength = D.Life.agility = D.Life.handling = 0.3f; D.Life.rest = 0.95f; D.Life.workouts = 0; D.Restless = false; D.Life.food = D.Life.water = 0.9f; GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60;
                    P.pos.x = park.Value.x; P.pos.z = park.Value.z; yield return Secs(1.2f); yield return Drill(breed, id); Hud.Current.CloseAll(); D.EndSession(); yield return Secs(1.5f);
                }
            }
        }

        /// <summary>What's lowest of each paw against what it's stood on, at this moment: under it, or over it.</summary>
        static (float under, float over) Stood(DogView v) { float u = 0, o = 9; for (int i = 0; i < 4; i++) { var p = v.Sole(i); float d = p.y - v.Floor(p); u = Mathf.Min(u, d); o = Mathf.Min(o, d); } return (u, o); }

        IEnumerator Drill(string breed, string id)
        {
            string tag = breed + " " + id; var no = D.Begin(id); if (no != null) { Check(tag + ": starts", false, no); yield break; }
            var s = D.Session; var v = D.PetView; Check(tag + ": starts, off the lead", s != null, $"{(s.at - GameData.ToUnity(P.pos)).magnitude:0} m off"); float t0 = Time.realtimeSinceStartup, tap = 0, most = id == "course" ? 170 : id == "pole" || id == "flirt" || id == "drag" ? 130 : 110; yield return Secs(0.4f); yield return Picture(breed + "-" + id + "-0screen");
            var phases = new List<string>(); var shots = new HashSet<string>(); var showed = new HashSet<string>(); float under = 0, hover = 0, off = 0, hands = 0, stretch = 0, short_ = 9, jerk = 0, snap = 0; string jerked = "", sank = ""; float reachFor = 0, slip = 0; var floats = new Dictionary<string, float>(); var spent = new Dictionary<string, float>(); int looks = 0, air = 0; Vector3 was = default, head = default, vel = default; int have = 0; float nextE = 0; bool space = false; float shotAt = 0, swingAt = 0, spun = 0, last = 0, unclip = -1; int swingWay = 1; Key swinging = Key.None; bool worn = D.Lead != null; Vector3 stood = default; float moved = 0;
            void Shot(string name, float right, float up, float fwd, float fov = 42, float aim = 0.5f, bool wide = false) { if (!shots.Add(name)) return; Shoot(breed + "-" + id + "-" + name, v, right, up, fwd, fov, aim, wide); have = 0; }
            while (D.Session == s && !s.Over && Time.realtimeSinceStartup - t0 < most)
            {
                yield return new WaitForEndOfFrame(); if (D.Session != s || s.Over) break; float now = Time.realtimeSinceStartup, dt = Time.deltaTime; string ph = s.Phase; if (phases.Count == 0 || phases[phases.Count - 1] != ph) { phases.Add(ph); shotAt = now; } float inPhase = now - shotAt; showed.Add(v.Showing);
                // ---- playing it
                bool e = false, brace = false; var it = v.transform.position; Vector3 stand = GameData.ToUnity(P.pos); bool walk = false; bool sent = D.Release == "none", word = sent && !D.SteppingBack && s.Word != null && now > nextE;
                if (D.Release == "unclip") { have = 0; if (D.Lead != null) slip = Mathf.Max(slip, D.Lead.Slip); if (s.Hands.to[1].HasValue && s.Hands.stoop > 0.1f) { reachFor += dt; if (reachFor > 0.45f && !shots.Contains("00unclip")) { shots.Add("00unclip"); CloseUp(breed + "-" + id + "-00unclip", Vector3.Lerp(v.Head.position, GameData.ToUnity(P.pos) + Vector3.up, 0.5f), v.transform.forward * 2.2f + (v.transform.position - GameData.ToUnity(P.pos)).normalized * 0.7f + Vector3.up * 0.3f, 48); CloseUp(breed + "-" + id + "-00ring", v.CollarRing.position, (v.transform.position - GameData.ToUnity(P.pos)).normalized * 0.7f + v.transform.forward * 0.35f + Vector3.up * 0.3f, 38); } } continue; }
                if (unclip < 0) { unclip = now - t0; if (worn) Check(tag + ": you unclip it and leave it to work", D.Lead == null && D.LeadReach < 0.10f, $"{unclip:0.0} s, fingers {D.LeadReach * 100:0} cm from the ring"); }
                if (D.SteppingBack || now - t0 < unclip + 1.6f) { last = P.fwd.Yaw; stood = GameData.ToUnity(P.pos); } else { if (stood == default) { stood = GameData.ToUnity(P.pos); last = P.fwd.Yaw; } spun += Mathf.Abs(Mathf.DeltaAngle(last * Mathf.Rad2Deg, P.fwd.Yaw * Mathf.Rad2Deg)); last = P.fwd.Yaw; moved = Mathf.Max(moved, (GameData.ToUnity(P.pos) - stood).magnitude); }
                if (s is TugSession tug) { brace = ph == "pull" && tug.Doing != "shake"; e = word && (ph == "ready" || ph == "drop" && inPhase > 0.4f); if (ph == "pull" && inPhase > 0.5f) { Shot("1pull", -2.6f, 0.55f, -0.4f, 42, 0.8f, true); if (inPhase > 1.2f) Near("2mouth", v.Mouth.position, (v.transform.right * 0.8f + v.transform.forward * 0.35f + Vector3.up * 0.25f) * 0.9f); if (tug.Doing == "shake") Shot("3shake", 2.6f, 0.5f, 0.2f, 42, 0.8f, true); if (tug.Doing == "dig" && inPhase > 2) { Shot("4dig", 2.2f, 0.4f, 1.6f, 42, 0.8f, true); Hands("4hands"); } } if (ph == "ready") Shot("0ready", -2.8f, 0.5f, 0.4f, 42, 0.8f, true); if (ph == "rest" && inPhase > 0.5f) Shot("5rest", -2.6f, 0.5f, 0.2f, 42, 0.8f, true); }
                else if (s is DragSession drag) { if (ph == "pull") { e = word && drag.Effort < drag.Need + 0.02f; if (inPhase > 1.5f) { Shot("1pull", -3.0f, 0.6f, -0.7f, 45, 0.5f); Shot("2front", 1.0f, 0.5f, 2.2f, 42, 0.5f); } if (inPhase > 2.5f) { Shot("3traces", -1.5f, 0.7f, -1.1f, 42, 0.4f); Shot("4behind", 0.5f, 1.2f, -2.8f, 45, 0.3f); } } else if (ph == "hitch") { Shot("0hitch", -3f, 0.9f, 0.6f, 45, 0.5f); } }
                else if (s is PoleSession pole) { e = word && (ph == "wait" || pole.Left < 0.38f && pole.Left > 0.16f); if (ph == "wait") Shot("0wait", -3.4f, 0.8f, 1.5f, 52, 1.2f); if (ph == "hang" && inPhase > 1) { Shot("1hang", -2.8f, 0.7f, 0.4f, 52, 1.2f); Shot("2front", 1.0f, 0.5f, 2.6f, 50, 1.0f); if (inPhase > 1.6f) { Near("3mouth", v.Mouth.position, (v.transform.right * 0.8f + v.transform.forward * 0.4f - Vector3.up * 0.1f) * 1.0f); Shot("4paws", -1.2f, 0.2f, -0.8f, 40, 0.3f); } } }
                else if (s is FlirtSession fl) { bool win = ph == "chase" && inPhase > 11.5f; if (now > swingAt && (fl.Gap < 0.28f || fl.Swing * swingWay > 0.93f && fl.Gap < 1.3f)) { swingAt = now + 0.5f; swingWay = -swingWay; } var go = ph != "chase" || win || fl.Gap > 1.6f ? Key.None : swingWay > 0 ? Key.D : Key.A; if (go != swinging) { if (swinging != Key.None) Release(swinging); if (go != Key.None) Press(go); swinging = go; } e = word && inPhase > 1.2f; if (ph == "wait") Shot("0wait", -3f, 0.8f, 0.5f, 48, 0.8f, true); if (ph == "chase" && inPhase > 3) { Shot("1chase", -2.6f, 0.8f, 1.6f, 48, 0.6f, true); if (inPhase > 5) Shot("2run", 2.4f, 0.4f, 0.6f, 42, 0.5f); } if (ph == "got" && inPhase > 0.4f) Shot("3got", 1.2f, 0.4f, 1.2f, 38, 0.8f); }
                else if (s is AgilitySession ag)
                {
                    if (ph == "run" && ag.Window(out float d, out float lo, out float hi)) e = word && d < hi * 0.75f && d > lo; else e = word && ph != "run"; if (ph == "wait") Shot("0kit", -5.5f, 1.8f, 1.5f, 55, 0.3f);
                    if (ag.Acting) { var p = ag.Now.p; string k = p.kind.ToString().ToLowerInvariant(); float a = ag.Along * 1f, h = p.half; bool jump = p.kind == AgilitySession.Kind.Hurdle || p.kind == AgilitySession.Kind.Tyre || p.kind == AgilitySession.Kind.Long; if (jump) { if (a > -0.75f && a < -0.3f) Shot("1" + k + "-up", -2.9f, 0.3f, 0.5f, 42, 0.4f); if (a > -0.1f && a < 0.25f) { Shot("2" + k + "-over", -2.9f, 0.2f, 0.2f, 42, 0.4f); if (shots.Contains("3" + k + "-front") == false && a > 0) Shot("3" + k + "-front", 0.7f, 0.3f, 2.8f, 38, 0.4f); } if (a > 0.7f && a < 1.2f) Shot("4" + k + "-land", -2.9f, 0.3f, 0.3f, 42, 0.4f); } else { if (a > -h * 0.75f && a < -h * 0.4f) { Shot("1" + k, -2.9f, 0.7f, 0.9f, 45, 0.4f); if (a > -h * 0.6f) Shot("2" + k + "-front", 0.8f, 0.6f, 2.6f, 42, 0.4f); } if (a > -0.1f && a < 0.3f) Shot("3" + k + "-mid", -2.6f, 0.8f, 0.8f, 45, 0.4f); if (a > h * 0.55f && a < h * 0.8f) Shot("4" + k + "-down", -2.6f, 0.7f, 0.9f, 45, 0.4f); if (a > h * 0.9f) Shot("5" + k + "-off", -2.4f, 0.5f, 1.0f, 45, 0.4f); } }
                }
                else if (s is RecallSession rc) { e = word && (ph == "sit" || ph == "stay" && Vector3.Distance(it, GameData.ToUnity(P.pos)) >= rc.Want); if (ph == "stay") { stand = GameData.ToUnity(P.pos) + s.turn * Vector3.forward * 2; walk = true; if (inPhase > 1) Shot("0stay", 1.6f, 0.4f, 1.8f, 45, 0.5f); } if (ph == "come" && inPhase > 0.6f) Shot("1come", -2.2f, 0.4f, 1.4f, 45, 0.5f); if (ph == "home" && inPhase > 0.6f) Shot("2home", -2.4f, 0.5f, 0.3f, 45, 0.7f, true); if (ph == "sit" && inPhase < 0.1f) s.turn *= Quaternion.Euler(0, 180, 0); }
                else if (s is FetchSession fe) { e = word && inPhase > 0.8f; if (ph == "throw" && inPhase > 0.3f) Shot("0throw", -2.6f, 0.6f, 0.4f, 48, 1.0f, true); if (ph == "chase" && inPhase > 0.8f) Shot("1chase", -2.4f, 0.4f, 1.2f, 45, 0.4f); if (ph == "pick" && inPhase > 0.3f) Shot("2pick", -1.5f, 0.3f, 0.7f, 38, 0.2f); if (ph == "back" && inPhase > 0.3f) { Shot("3carry", 0.7f, 0.3f, 1.3f, 36, 0.8f); if (fe.Teasing && v.Showing == "playbow") Shot("4tease", -2f, 0.4f, 0.8f, 42, 0.5f); } if (fe.Teasing && ph == "back" && inPhase > 1.5f && Apart < 3.6f) { stand = GameData.ToUnity(P.pos) + (GameData.ToUnity(P.pos) - it).normalized; walk = true; } if (ph == "give") Shot("5give", 1.4f, 0.4f, 1.3f, 40, 0.7f); }
                void Hands(string name) { if (!shots.Add(name)) return; CloseUp(breed + "-" + id + "-" + name, s.Hands.Fist(0), (GameData.ToUnity(new HardGraft.Sim.V3(P.fwd.x, 0, P.fwd.z)) * 0.6f + v.transform.right * 0.8f + Vector3.up * 0.4f).normalized * 0.75f, 40); have = 0; }
                void Near(string name, Vector3 at, Vector3 from, float fov = 38) { if (!shots.Add(name)) return; CloseUp(breed + "-" + id + "-" + name, at, from, fov); have = 0; }
                if (walk) { var g = stand - GameData.ToUnity(P.pos); g.y = 0; float go = Mathf.Min(g.magnitude, (s is AgilitySession ? 7.5f : 2.2f) * dt); if (g.magnitude > 0.02f) { g = g.normalized * go; P.pos.x += g.x; P.pos.z += g.z; } }
                if (e && tap <= 0) { Press(Key.E); tap = 0.09f; nextE = now + 0.35f; } else if (tap > 0) { tap -= dt; if (tap <= 0) Release(Key.E); }
                if (brace != space) { space = brace; if (space) Press(Key.Space); else Release(Key.Space); }
                // ---- how it looks
                if (dt < 0.004f || dt > 0.06f) { have = 0; continue; } looks++; spent.TryGetValue(v.Showing, out float sp0); spent[v.Showing] = sp0 + dt; var (un, ov) = Stood(v); if (un < under) { under = un; sank = v.Showing + " " + ph; } if (v.air <= 0.001f && v.leap < 0) { if (ov > 0.03f && v.work != "hang") { hover += dt; floats.TryGetValue(v.Showing, out float fl0); floats[v.Showing] = fl0 + dt; } } else air++;
                if (have > 3) { var ve = (v.transform.position - was) / dt; ve.y = 0; float a = (ve - vel).magnitude; if (a > jerk && ve.magnitude < 14) { jerk = a; var i0 = Quaternion.Inverse(v.transform.rotation); var a0 = i0 * vel; var a1 = i0 * ve; jerked = $"{v.Showing} {ph}, {v.leap:0.00} through the jump, going {a0.x:0.0},{a0.z:0.0} then {a1.x:0.0},{a1.z:0.0}, {dt * 1000:0} ms"; } float sn = ((v.Head.position - v.transform.position) - head).magnitude / dt; snap = Mathf.Max(snap, sn); vel = ve; } else vel = (v.transform.position - was) / Mathf.Max(dt, 0.001f);
                vel.y = 0; was = v.transform.position; head = v.Head.position - v.transform.position; have++;
                if (s is TugSession tu && ph == "pull" && inPhase > 1f) { hands = Mathf.Max(hands, s.Hands.Off(0)); float l = tu.Rope.Length; stretch = Mathf.Max(stretch, l); short_ = Mathf.Min(short_, l); off = Mathf.Max(off, tu.Rope.Line.Min(p => Vector3.Distance(p, v.Mouth.position))); }
                if (s is PoleSession po && ph == "hang" && inPhase > 0.6f) { float l = po.Rope.Length; stretch = Mathf.Max(stretch, l); short_ = Mathf.Min(short_, l); off = Mathf.Max(off, po.Rope.Line.Min(p => Vector3.Distance(p, v.Mouth.position))); }
                if (s is FlirtSession && ph == "chase") hands = Mathf.Max(hands, inPhase > 1 ? s.Hands.Off(1) : 0);
            }
            Release(Key.E); Release(Key.Space); if (swinging != Key.None) Release(swinging);
            if (id != "recall") Check(tag + ": you stand your ground, and don't spin after it", spun < (id == "fetch" ? 200 : 50) && (moved < 1.6f || id == "fetch"), $"{spun:0} degrees turned in all, {moved:0.0} m moved, {(stood - s.at).magnitude:0.0} m from the middle of it");
            yield return Secs(0.5f); yield return Picture(breed + "-" + id + "-9end");
            Check(tag + ": got to the end of it", s.Over && s.Quality > 0, $"{Time.realtimeSinceStartup - t0:0} s, went {s.Quality:0.00}, learnt {s.Gained * 100:0.0}%; {string.Join(" ", phases.Take(16))}"); Say("  showed " + string.Join(" ", showed));
            Check(tag + ": paws not through what it's on", under > -0.03f, $"{-under * 1000:0} mm at the worst, in {sank}; all four off the ground for {hover:0.0} s not jumping ({string.Join(" ", floats.Select(x => $"{x.Key} {x.Value:0.0} of {spent[x.Key]:0.0}"))})"); Check(tag + ": doesn't jerk", jerk < 3.2f, $"{jerk:0.0} m/s of change in a frame at most, in {jerked}; head {snap:0.0} m/s");
            if (worn)
            {
                float t1 = Time.realtimeSinceStartup; string was2 = D.Release; bool calls = was2 == "call"; float farOff = Vector3.Distance(v.transform.position, GameData.ToUnity(P.pos)); yield return Secs(0.6f); Press(Key.E); yield return Secs(0.1f); Release(Key.E); bool snapped = false;
                while (D.Release != "none" && Time.realtimeSinceStartup - t1 < 22) { yield return new WaitForEndOfFrame(); if (D.Lead != null) slip = Mathf.Max(slip, D.Lead.Slip); if (!snapped && D.Release == "clip" && D.Lead != null) { snapped = true; CloseUp(breed + "-" + id + "-99clip", Vector3.Lerp(v.Head.position, GameData.ToUnity(P.pos) + Vector3.up, 0.5f), v.transform.forward * 2.2f + (v.transform.position - GameData.ToUnity(P.pos)).normalized * 0.7f + Vector3.up * 0.3f, 48); } }
                Check(tag + ": called in and its lead back on", calls && D.Lead != null && snapped && D.LeadReach < 0.10f && slip < 0.05f, $"lead never more than {slip * 1000:0} mm out of your hand; {was2}, from {farOff:0.0} m off, {Time.realtimeSinceStartup - t1:0.0} s, fingers {D.LeadReach * 100:0} cm from the ring");
            }
            if (id == "tug" || id == "pole") Check(tag + ": rope in its teeth and your hands, and no stretch", off < 0.03f && hands < 0.05f && stretch - short_ < 0.12f, $"{off * 1000:0} mm from its teeth, hands {hands * 1000:0} mm out, rope {short_:0.00} to {stretch:0.00} m");
            if (s is AgilitySession x) Check(tag + ": clears what it jumps", x.Cleared > 8 || x.Cleared > 0, $"{(x.Cleared > 8 ? 0 : x.Cleared * 1000):0} mm over the pole at the closest; {x.Faults} faults, {x.Clock:0.0} s");
        }

        /// <summary>You stand still in the park, on the lead: everything it might get up to, then left to choose for itself.</summary>
        IEnumerator Wander()
        {
            var breeds = only.Length > 0 ? only : new[] { "german_shepherd", "staffie" };
            foreach (var breed in breeds)
            {
                yield return InThePark(breed, 30); if (park == null) yield break; var v = D.PetView; if (v == null) { Check(breed, false); continue; } D.WearsHarness = false; D.Hosed(); D.Life.pee = 0.3f; D.Life.poo = 0.1f; float far = 0, under = 0, legs = 9, deepAt = 0, hover = 0; var where = new List<float>(); string sank = "";
                IEnumerator Watch(Func<bool> until, float most) { float end = Time.realtimeSinceStartup + most; while (!until() && Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); far = Mathf.Max(far, Apart); var (u, o) = Stood(v); if (u < under && v.Showing != "roll" && v.Showing != "shake") { under = u; sank = v.Showing; if (u < -0.05f && Time.time > deepAt) { deepAt = Time.time + 1; Shoot($"wander-{breed}-deep-{v.Showing}-{-u * 1000:0}", v, -1.8f, 0.4f, 0.3f, 42, 0.2f); } } if (o > 0.03f && v.Showing != "roll") hover += Time.deltaTime; if (D.Wandering != null) legs = Mathf.Min(legs, Apart); } }
                var acts = new[] { "sniff", "mark", "poo", "dig", "roll", "yawn", "stretch", "shake", "sit", "lie" };
                foreach (var act in acts)
                {
                    string went = "", last = null; bool got = false; for (int ask = 0; ask < 2 && !got; ask++) { D.Restless = true; D.WanderNext = act; yield return Watch(() => { if (D.Wandering != last) { last = D.Wandering; went += " " + (last ?? "-"); } return D.Wandering == act; }, ask == 0 ? 14 : 45); got = D.Wandering == act; } string clip = act == "mark" ? "pee" : act; yield return Watch(() => v.Showing == clip, 7); yield return Watch(() => false, act == "roll" ? 2.2f : act == "yawn" ? 1.1f : 1.0f); string shows = v.Showing; where.Add(Apart);
                    Shoot("wander-" + breed + "-" + act, v, -2.0f, 0.55f, 1.2f, 45, 0.4f, true); if (act == "roll" || act == "dig" || act == "poo") Shoot("wander-" + breed + "-" + act + "-near", v, 1.5f, 0.5f, 0.9f, 40, 0.3f);
                    Check($"{breed}: wanders off to {act}", got && shows == clip, $"{D.Wandering}, showing {shows}, {Apart:0.0} m from you"); if (act == "poo") { yield return Watch(() => D.Wandering == "scuff" || D.Wandering == "walk", 6); yield return Watch(() => false, 0.5f); Shoot("wander-" + breed + "-scuff", v, -1.8f, 0.5f, -0.9f, 42, 0.3f); }
                    // Whatever it's doing it can be called away: done with by moving it on.
                    if (act == "lie") break; D.WanderNext = acts[Array.IndexOf(acts, act) + 1]; yield return Watch(() => D.Wandering != act, 12);
                }
                D.WanderNext = null;
                // Somebody stood nearby.
                var man = ctx.world.SpawnEnemy("thug", ctx.areas.ClearSpot(GameData.ToUnity(P.pos) + Quaternion.Euler(0, P.fwd.Yaw * Mathf.Rad2Deg - 40, 0) * Vector3.forward * 2.5f), 180); man.team = "neutral"; yield return Watch(() => false, 0.3f);
                Press(Key.W); yield return Secs(0.6f); Release(Key.W); yield return Secs(1); man.pos = new HardGraft.Sim.V3(P.pos.x + Mathf.Sin(P.fwd.Yaw - 0.7f) * 2.3f, P.pos.y, P.pos.z + Mathf.Cos(P.fwd.Yaw - 0.7f) * 2.3f); string tried = D.Greeting + ", " + D.Wandering + ":", was0 = ""; D.WanderNext = "greet"; yield return Watch(() => { string w0 = D.Wandering ?? "-"; if (w0 != was0) { was0 = w0; tried += " " + w0; } return w0 == "greet"; }, 12); yield return Watch(() => v.Showing == "greet", 4); yield return Watch(() => false, 0.8f);
                Check($"{breed}: goes to say hello", v.Showing == "greet", $"{D.Wandering}, showing {v.Showing}, {D.Pet.DistTo(man):0.0} m from them; {tried}; {man.team}, {(man.pos.x - P.pos.x):0.0} {(man.pos.z - P.pos.z):0.0}"); Shoot("wander-" + breed + "-greet", v, -2.4f, 0.7f, 0.2f, 48, 0.9f, true); yield return Picture("wander-" + breed + "-screen"); ctx.areas.TakeOut(man); ctx.world.Sim.Remove(man);
                // Left to it for a minute and a half.
                var did = new List<string>(); string was = null; float end2 = Time.realtimeSinceStartup + 90; D.WanderNext = null; while (Time.realtimeSinceStartup < end2) { yield return Watch(() => D.Wandering != was, 2); if (D.Wandering != was) { was = D.Wandering; if (was != null) did.Add(was); if (was != null && was != "walk") where.Add(Apart); } }
                Check($"{breed}: finds plenty to do", did.Where(x => x != "walk").Distinct().Count() >= 3, string.Join(" ", did)); Check($"{breed}: keeps to its lead", far < 2.15f, $"{far:0.00} m at most; went to {string.Join(", ", where.Select(w => w.ToString("0.0")))}"); Check($"{breed}: never through your legs", legs > 0.35f, $"{legs:0.00} m from you at the closest");
                Check($"{breed}: paws on the ground the while", under > -0.03f, $"{-under * 1000:0} mm in at the worst, in {sank}; {hover:0.0} s off it");
                Press(Key.W); yield return Secs(2.0f); Release(Key.W); Check($"{breed}: comes away when you do", D.Wandering == null && Apart < 2.0f, $"{Apart:0.0} m"); D.Restless = false; yield return Secs(1);
            }
        }
    }
}
#endif
