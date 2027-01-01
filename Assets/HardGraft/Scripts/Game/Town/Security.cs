using System;
using System.Collections.Generic;
using HardGraft.Game.Core;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What a house has to keep you out, on the same 1 to 5 as everything else it owns (Leeko, 1 January 2027, 16:04: "a poor house won't have an alarm or cctv but an expensive house does"). Worked out from the property alone, so it's
    /// the same on every machine, what's screwed to the wall outside tells you the truth (or, now and then, doesn't), and nothing's saved.
    /// The world's side is all here: what's fitted, where the cameras look, the keypad, the recorder and its drive, and what state it's all in. What the police make of it is Derek's: he listens to the events (Docs/SECURITY_FOR_DEREK.md).
    /// </summary>
    public readonly struct Security
    {
        /// <summary>0 nothing, 1 a box on the wall with nothing in it, 2 an alarm, 3 an alarm and a camera or two, 4 cameras all round and eyes in the rooms.</summary>
        public readonly int tier; public readonly int plot, cameras; /* outside, the doorbell not counted */
        public readonly bool bell, live, doorbell, flood, plate; /// <summary>The four figures that turn it off.</summary>
        public readonly int code; public readonly string box;
        public bool Films => cameras > 0; public bool Eyes => live && tier >= 3;
        Security(int plot, int tier, int cameras, bool bell, bool live, bool doorbell, bool flood, bool plate, int code, string box) { this.plot = plot; this.tier = tier; this.cameras = cameras; this.bell = bell; this.live = live; this.doorbell = doorbell; this.flood = flood; this.plate = plate; this.code = code; this.box = box; }

        static float R(uint own, uint k) => ((TownBuildings.Hash((int)(own & 0x7fffffff), k) >> 5) & 65535) / 65536f;
        /// <summary>How likely each thing is at each of the five.</summary>
        static readonly float[] Alarm = { 0, 0.02f, 0.07f, 0.42f, 0.86f, 1f }, Camera = { 0, 0, 0.02f, 0.14f, 0.52f, 0.94f }, Dummy = { 0, 0.05f, 0.13f, 0.20f, 0.5f, 0 }, Bell = { 0, 0.01f, 0.06f, 0.22f, 0.45f, 0.60f };
        public static Security Of(in Property p)
        {
            if (p.who == Living.Nobody || p.no <= 0) return default; int w = Mathf.Clamp(p.wealth + (p.surprise > 0 ? 1 : 0), 1, 5); uint o = p.own; bool live = R(o, 1201) < Alarm[w], films = R(o, 1203) < Camera[w] && (live || w < 4), dummy = !live && R(o, 1205) < Dummy[p.surprise < 0 ? 4 : w];
            int cams = !films ? 0 : w >= 5 ? 3 + (R(o, 1207) < 0.5f ? 1 : 0) : w == 4 ? 2 + (R(o, 1207) < 0.4f ? 1 : 0) : 1; int tier = cams > 2 ? 4 : cams > 0 ? 3 : live ? 2 : dummy ? 1 : 0;
            // Nobody's code is as hard as it should be: a year somebody was born, four in a row down the pad, or what it came with.
            float q = R(o, 1209); int code = q < 0.30f ? 1938 + (int)(R(o, 1211) * 66) : q < 0.42f ? 1234 : q < 0.52f ? 2580 : q < 0.58f ? 0 : 1000 + (int)(R(o, 1213 + Properties.Save) * 8999);
            return new Security(p.plot, tier, cams, live || dummy, live, R(o, 1215) < Bell[w], w > 2 && R(o, 1217) < 0.16f * w, films && R(o, 1219) < 0.55f, code, dummy || p.who == Living.Pensioner && R(o, 1221) < 0.5f ? "sec_bell_old" : new[] { "sec_bell_a", "sec_bell_b", "sec_bell_c" }[TownBuildings.Hash((int)(o & 0x7fffffff), 1223) % 3]);
        }

        // ------------------------------------------------------------------------------------------ what it's up to
        public enum Stage : byte { Off, Set, Entry, Ringing, Spent }
        /// <summary>One house's, from the first time anybody troubles it. Times are in real seconds.</summary>
        public sealed class State { public Security kit; public Stage stage; public float since; public bool broken, filmed, drive = true, told; public float away; }
        static readonly Dictionary<int, State> states = new Dictionary<int, State>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { states.Clear(); eyes.Clear(); Boxes.Clear(); Breached = null; Rang = null; Stopped = null; Filmed = null; DriveTaken = null; Footage = null; Ours = null; }

        /// <summary>How long the keypad beeps before the bell goes, how long the bell rings, how far off counts as gone, and how long after that they watch what the cameras got. For Derek to tune.</summary>
        public static float EntrySeconds = 30, BellSeconds = 1200, GoneMetres = 60, FootageSeconds = 180;
        /// <summary>A door or window of a house with its alarm set has been opened: the plot, and what ("door", "window"). The bell's gone off. It's been turned off or has rung itself out.</summary>
        public static Action<int, string> Breached; public static Action<int> Rang, Stopped;
        /// <summary>He's on camera (once a visit). The drive's been pulled. He's been gone long enough, he was on camera in a house that was broken into, and the drive's still in it: they've got him.</summary>
        public static Action<int> Filmed, DriveTaken, Footage;
        /// <summary>Is this house the player's own? Then his own door never sets it off.</summary>
        public static Func<int, bool> Ours;

        public static State At(int plot) { if (states.TryGetValue(plot, out var s)) return s; var d = TownData.Load(); var kit = Of(Properties.Of(d, plot)); return states[plot] = new State { kit = kit, stage = kit.live && Out(Properties.Of(d, plot)) ? Stage.Set : Stage.Off, since = Time.time }; }
        /// <summary>Is there nobody in, or are they all in bed? That's when it's set. Some never bother.</summary>
        static bool Out(in Property p) { int h = GameClock.hourOf(GameSession.Clock); if (R(p.own, 1225 + (uint)GameClock.dayOf(GameSession.Clock)) < 0.12f) return false; bool home = p.who is Living.Pensioner or Living.Gardener or Living.Hoarder; return h >= 23 || h < 6 || !home && h >= 9 && h < 17; }

        public static void Breach(int plot, string how)
        {
            if (Ours != null && Ours(plot)) return; var s = At(plot); s.broken = true; if (!s.kit.live || s.stage != Stage.Set) return; s.stage = Stage.Entry; s.since = Time.time; Breached?.Invoke(plot, how);
        }
        /// <summary>Four figures typed in. Right ones stop it, whatever it's doing.</summary>
        public static bool Code(int plot, int code) { var s = At(plot); if (!s.kit.live || code != s.kit.code) return false; bool was = s.stage is Stage.Entry or Stage.Ringing; s.stage = Stage.Off; s.since = Time.time; if (was) Stopped?.Invoke(plot); return true; }
        /// <summary>The drive comes out of the recorder: whatever's on it goes with it.</summary>
        public static bool Take(int plot) { var s = At(plot); if (!s.kit.Films || !s.drive) return false; s.drive = false; s.filmed = false; DriveTaken?.Invoke(plot); return true; }

        /// <summary>Where a camera is and which way it looks. Put here as each is hung on its wall (TownFabric), so a house has them when you're near enough for it to matter.</summary>
        public struct Eye { public Vector3 at, look; public float reach, wide; }
        static readonly Dictionary<int, List<Eye>> eyes = new Dictionary<int, List<Eye>>();
        public static void Hung(int plot, List<Eye> l) => eyes[plot] = l;
        public static IReadOnlyList<Eye> EyesOf(int plot) => eyes.TryGetValue(plot, out var l) ? l : (IReadOnlyList<Eye>)Array.Empty<Eye>();
        /// <summary>Can this camera see somebody stood here? As far as it reaches, as wide as it looks, and nothing solid in the way.</summary>
        public static bool Sees(in Eye e, Vector3 feet) { var to = feet + Vector3.up * 1.4f - e.at; float far = to.magnitude; if (far > e.reach || Vector3.Angle(to, e.look) > e.wide / 2) return false; return !Physics.Raycast(e.at + e.look * 0.35f, to.normalized, out var hit, far - 0.9f, ~0, QueryTriggerInteraction.Ignore) || hit.distance > far - 1.2f; }

        static float next; static readonly List<int> todo = new List<int>();
        /// <summary>Four times a second: the beeping, the bell, who's on camera, and who got away with it.</summary>
        public static void Tick(Vector3 me)
        {
            if (Time.time < next && next - Time.time < 1) return; next = Time.time + 0.25f; var d = TownData.Load(); if (d == null) return;
            foreach (var kv in eyes)
            {
                if ((d.plots[kv.Key].house - new Vector2(me.x, me.z)).sqrMagnitude > 900) continue; var s = At(kv.Key); if (s.filmed || !s.drive || Ours != null && Ours(kv.Key)) continue; foreach (var e in kv.Value) if (Sees(e, me)) { s.filmed = true; Filmed?.Invoke(kv.Key); break; }
            }
            foreach (var kv in states)
            {
                var s = kv.Value; if (s.stage == Stage.Entry && Time.time - s.since > EntrySeconds) { s.stage = Stage.Ringing; s.since = Time.time; todo.Add(kv.Key); } else if (s.stage == Stage.Ringing && Time.time - s.since > BellSeconds) { s.stage = Stage.Spent; todo.Add(~kv.Key); }
                if (!s.broken || !s.filmed || s.told) continue; if ((d.plots[kv.Key].house - new Vector2(me.x, me.z)).sqrMagnitude < GoneMetres * GoneMetres) { s.away = 0; continue; } s.away += 0.25f; if (s.away < FootageSeconds || !s.drive) continue; s.told = true; todo.Add(kv.Key + 10000000);
            }
            foreach (int k in todo) { if (k >= 10000000) Footage?.Invoke(k - 10000000); else if (k >= 0) Rang?.Invoke(k); else Stopped?.Invoke(~k); } todo.Clear();
        }

        // ------------------------------------------------------------------------------------------ what you can lay hands on
        internal static readonly List<SecurityBox> Boxes = new List<SecurityBox>();
        public static IEnumerable<WorldInteraction> Interactions(Vector3 me)
        {
            foreach (var b in Boxes)
            {
                if (b == null) continue; var at = b.transform.position; if (Mathf.Abs(at.y - me.y - 1) > 1.5f || (new Vector2(at.x, at.z) - new Vector2(me.x, me.z)).sqrMagnitude > 1.7f) continue; var s = At(b.plot); var box = b;
                if (b.sort == SecurityBox.Sort.Recorder) { if (!s.drive) continue; yield return new WorldInteraction { at = new Vector3(at.x, me.y, at.z), range = 1.3f, what = "Camera recorder", verb = "Pull the drive out", use = () => { if (Take(box.plot)) { box.Empty(); GameSession.Toast("That's you never here.", "info"); } } }; }
                else if (b.sort == SecurityBox.Sort.Keypad && s.stage is Stage.Entry or Stage.Ringing) yield return new WorldInteraction { at = new Vector3(at.x, me.y, at.z), range = 1.3f, what = "Alarm", verb = "Type the code in", locked = true, use = () => GameSession.Toast("Four figures. Any ideas?", "warn") };
            }
        }
    }

    /// <summary>The bell on the wall, the keypad in the hall and the recorder wherever they've put it: each knows whose it is, and shows what the alarm's doing.</summary>
    public sealed class SecurityBox : MonoBehaviour
    {
        public enum Sort : byte { Bell, Keypad, Recorder, Eye } public Sort sort; public int plot; Light lamp; float ask; bool on;
        public static void Put(GameObject go, Sort sort, int plot) { if (go == null) return; var b = go.AddComponent<SecurityBox>(); b.sort = sort; b.plot = plot; }
        void OnEnable() => Security.Boxes.Add(this); void OnDisable() => Security.Boxes.Remove(this);
        void Start() { if (sort == Sort.Recorder && !Security.At(plot).drive) Empty(); }
        /// <summary>The drive's gone: a hole in the front of it.</summary>
        public void Empty() { var m = Plant.Get("home.sec_recorder_open"); if (m != null && TryGetComponent<MeshFilter>(out var f)) f.sharedMesh = m; }
        void Update()
        {
            if (sort is Sort.Recorder or Sort.Eye) return; if (Time.time > ask) { ask = Time.time + 0.4f; var s = Security.At(plot).stage; on = sort == Sort.Bell ? s == Security.Stage.Ringing : s is Security.Stage.Entry or Security.Stage.Ringing; if (!on && lamp != null) lamp.enabled = false; } if (!on) return;
            if (lamp == null) { var go = new GameObject("lamp"); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0, sort == Sort.Bell ? -0.09f : 0.03f, sort == Sort.Bell ? 0.16f : 0.08f); lamp = go.AddComponent<Light>(); lamp.type = LightType.Point; lamp.shadows = LightShadows.None; lamp.range = sort == Sort.Bell ? 9 : 1.2f; lamp.intensity = sort == Sort.Bell ? 7 : 0.5f; lamp.color = sort == Sort.Bell ? new Color(0.35f, 0.55f, 1f) : new Color(1f, 0.25f, 0.15f); }
            lamp.enabled = sort == Sort.Bell ? Time.time * 1.6f % 1 < 0.10f : Time.time * 1.4f % 1 < 0.5f;
        }
    }
}
