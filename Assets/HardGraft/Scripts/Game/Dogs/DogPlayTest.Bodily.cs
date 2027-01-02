#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.Look;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>The physics body, tried a step at a time in the bare room on one real person (People/OWN_PHYSICS_ENGINE.md): "bodily:follow", "bodily:blows", "bodily:shoves", "bodily:falls", "bodily:cost".</summary>
    public sealed partial class DogPlayTest
    {
        static readonly string[] SEEN = { "Hips", "Spine1", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot" };
        HumanRigView Rig(Fighter f) => ctx.world.Actors.FirstOrDefault(x => x.fighter == f)?.human;
        Vector3[] Drawn(Fighter f) { var b = PeopleBridge.Body(Rig(f)); return SEEN.Select(n => b[n].position).ToArray(); }
        readonly List<GameObject> built = new List<GameObject>();
        GameObject Block(Vector3 at, Vector3 size, Color c) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.position = at; g.transform.localScale = size; g.GetComponent<MeshRenderer>().material.color = c; built.Add(g); return g; }

        IEnumerator Bodily(string part)
        {
            string what = part.Contains(':') ? part.Substring(part.IndexOf(':') + 1) : "follow"; PeopleBridge.Said = s => { if (s.StartsWith("blow")) Say("    " + s); else if (s.StartsWith("trace") || s.StartsWith("shoe")) File.AppendAllText(Path.Combine(folder, "trace.txt"), s + "\n"); };
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1); P.unlockSpecials = true;
            var g = Block(new Vector3(0, -.5f, 0), new Vector3(60, 1, 60), Color.grey); g.GetComponent<MeshRenderer>().enabled = false;
            var run = what.StartsWith("blows") ? Blows(what.EndsWith("old")) : what == "shoves" ? Shoves() : what == "falls" ? Falls() : what == "cost" ? Costs() : Follow();
            while (run.MoveNext()) yield return run.Current;
            Time.captureDeltaTime = 0; PeopleBridge.Bodies(false); foreach (var o in built) Destroy(o); built.Clear(); PeopleBridge.Said = null;
        }

        /// <summary>1: nothing's different until something happens, and a body held to the pose keeps up with it.</summary>
        IEnumerator Follow()
        {
            PeopleBridge.Bodies(true); yield return null; yield return null; Time.captureDeltaTime = 1 / 60f; Vector3[] at = null; float moved = 0; int woke = 0; Action see = () => at = Drawn(P); Mine.posed += see;
            foreach (var (name, act, secs) in new (string, Action, float)[] { ("stood", null, 1.5f), ("walking", () => Press(UnityEngine.InputSystem.Key.W), 2), ("running", () => { Release(UnityEngine.InputSystem.Key.W); dash = 4; }, 2), ("roundhouse", () => { held.Clear(); Send(); P.styleLevels = new Dictionary<string, int> { ["muay_thai"] = 5 }; P.primaryStyle = GameData.Combat.Style("muay_thai"); P.StartMoveById("muay_thai_roundhouse", ctx.world.Sim.frame, ctx.world.Sim.bus); }, 1.5f) })
                foreach (bool awake in new[] { false, true })
                {
                    if (act == null || !awake) act?.Invoke(); else if (name == "roundhouse") act(); yield return null; PeopleBridge.Awake(Mine, awake); if (!awake) yield return Until(() => !PeopleBridge.BodyNow(Mine).awake, 2); float off = 0, sum = 0, parted = 0, shake = 0; int n = 0; Vector3[] a = null, b = null, pa = null, pb = null;
                    for (int i = 0; i < secs * 60; i++)
                    {
                        if (dash > 0 && --dash < 3) { if (dash == 2 || dash == 0) Press(UnityEngine.InputSystem.Key.W); else Release(UnityEngine.InputSystem.Key.W); }
                        yield return new WaitForEndOfFrame(); var now = Drawn(P); if (!awake) { if (PeopleBridge.BodyNow(Mine).awake) woke++; for (int k = 0; k < now.Length; k++) moved = Mathf.Max(moved, (now[k] - at[k]).magnitude); continue; }
                        var s = PeopleBridge.BodyNow(Mine); off = Mathf.Max(off, s.off); sum += s.off; parted = Mathf.Max(parted, s.parted); n++; if (b != null) for (int k = 0; k < now.Length; k++) shake = Mathf.Max(shake, ((now[k] - 2 * a[k] + b[k]) - (at[k] - 2 * pa[k] + pb[k])).magnitude); b = a; a = now; pb = pa; pa = (Vector3[])at.Clone();
                    }
                    if (awake) Say($"  {name}: worst piece off the pose, on average {sum / n * 100:0.0} cm, most {off * 100:0.0}; joints apart {parted * 100:0.00} cm; shakes {shake * 100:0.0} cm more in a frame than the pose does");
                }
            held.Clear(); Send(); PeopleBridge.Awake(Mine, false); Mine.posed -= see; Check("left alone, he's drawn exactly as he's posed", moved < 1e-5f && woke == 0, (moved * 100).ToString("0.000") + " cm, " + woke + " frames awake");
        }

        static readonly string[] BLOWS = { "boxing_jab", "boxing_hook", "boxing_uppercut", "boxing_liver_shot", "muay_thai_teep", "street_shove", "street_shove off balance" };
        /// <summary>2: real blows, landed by the fight. `old`: as it is today, to hold up against it.</summary>
        IEnumerator Blows(bool old)
        {
            PeopleBridge.Bodies(!old); var wrong = new List<string>(); var late = new List<string>(); var spot = P.pos; var ahead = P.fwd; var lad = Lad(1); ctx.world.Actors.First(x => x.fighter == lad).drive = _ => new CommandFrame(); yield return Until(() => PeopleBridge.Body(Rig(lad)) != null, 20); yield return Secs(1);
            foreach (var blow in BLOWS)
            {
                // Off balance, the fight throws them nearly twice as far.
                bool off = blow.EndsWith(" off balance"); string id = blow.Split(' ')[0];
                string sid = GameData.Combat.Styles.Keys.First(k => id.StartsWith(k + "_")); var st = GameData.Combat.Style(sid); var mv = st.Move(id); P.primaryStyle = st; P.secondaryStyle = null; P.styleLevels = new Dictionary<string, int> { [sid] = 5 };
                Time.captureDeltaTime = 1 / 60f; yield return Until(() => P.IsFree && lad.IsFree, 4); if (!old) yield return Until(() => !PeopleBridge.BodyNow(Rig(lad)).awake, 3); float gap = Mathf.Max(.62f, mv.reach + mv.lunge * .7f); P.pos = spot; P.fwd = ahead; lad.pos = new V3(spot.x + ahead.x * gap, spot.y, spot.z + ahead.z * gap); lad.fwd = ahead * -1; lad.vel = P.vel = default; lad.SetState("idle"); P.vitals.stamina = P.vitals.MaxStamina; lad.vitals.health = lad.vitals.MaxHealth; for (int i = 0; i < 20; i++) yield return null; lad.poise = off ? .5f : lad.stats.MaxPoise;
                var start = Drawn(lad); var at_ = new Dictionary<string, string>(); int was = lad.hitSeq; P.StartMoveById(id, ctx.world.Sim.frame, ctx.world.Sim.bus); for (int i = 0; i < 70 && lad.hitSeq == was; i++) yield return null; if (lad.hitSeq == was) { wrong.Add(id + " missed"); continue; }
                var film = Film((old ? "old-" : "body-") + blow.Replace(" ", "-"), off ? .07f : .05f, lad, 8, id == "street_shove" || id == "muay_thai_teep" ? 5 : 4.1f); int f = 0; float head = 0, chest = 0, hips = 0, feet = 0, parted = 0, jolt = 0; int back = -1; Vector3 way = default; Vector3[] prev = null; var strained = new Dictionary<string, float>(); float last = Time.time, t0 = Time.time; Vector3 foot0 = Drawn(lad)[9], foot1 = Drawn(lad)[10];
                bool more = true; while (Time.time - t0 < 1.1f) { if (more) more = film.MoveNext(); yield return more ? film.Current : new WaitForEndOfFrame(); if (Time.time == last) continue; last = Time.time; f++; var d = Drawn(lad); var s = PeopleBridge.BodyNow != null ? PeopleBridge.BodyNow(Rig(lad)) : default; var h = d[2] - start[2]; if (f < 15 && h.magnitude > head) { head = h.magnitude; way = h; } chest = Mathf.Max(chest, (d[1] - start[1]).magnitude); hips = Mathf.Max(hips, (d[0] - start[0]).magnitude); feet = Mathf.Max(feet, Mathf.Min((d[9] - foot0).magnitude, (d[10] - foot1).magnitude)); parted = Mathf.Max(parted, s.parted); if (prev != null) for (int k = 0; k < d.Length; k++) jolt = Mathf.Max(jolt, (d[k] - prev[k]).magnitude); prev = d; if (back < 0 && f > 6 && s.off < .04f) back = f; PeopleBridge.Strain(Rig(lad), strain); foreach (var (j, o) in strain) { string n = j.Substring(0, j.LastIndexOf(' ')); if (!strained.TryGetValue(n, out float w) || w < o) { strained[n] = o; at_[n] = $"{f}, {lad.state} {lad.stateFrame}"; } } }
                var b0 = Rig(lad).transform; way = b0.InverseTransformDirection(way); Say($"  {blow}: {lad.lastHit.how}; head went {head * 100:0} cm ({way.x * 100:0} his right, {way.y * 100:0} up, {way.z * 100:0} forward), chest {chest * 100:0}, hips {hips * 100:0}, the foot that moved least {feet * 100:0}; quickest {jolt * 100:0} cm a frame; joints apart {parted * 100:0.0}; with the pose again after {back / 60f:0.00} s; past their range: " + string.Join(", ", strained.Where(x => x.Value > 5).Select(x => x.Key + " " + x.Value.ToString("0") + " (frame " + at_[x.Key] + ")")));
                if (!old && (back < 0 || back > 30)) late.Add(blow); if (strained.Any(x => x.Value > 8)) wrong.Add(blow + " " + strained.OrderByDescending(x => x.Value).First().Key);
            }
            Time.captureDeltaTime = 0; Check("blows land and no joint goes past its range", wrong.Count == 0, string.Join(", ", wrong)); if (!old) Check("back in the fight within half a second", late.Count == 0, string.Join(", ", late)); Out(lad);
        }

        /// <summary>Pictures in a row of somebody from the side, a fixed camera, while the caller goes on counting frames.</summary>
        IEnumerator Film(string name, float gap, Fighter of, int many, float far = 4.1f)
        {
            const int W = 420, H = 400; var sheet = new Texture2D(W * many, H, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var o = new GameObject("film camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 34; cam.nearClipPlane = .3f; cam.targetTexture = rt; cam.enabled = false; float next = Time.time;
            var t = Rig(of).transform; var at = t.position + Vector3.up * (far > 4.5f ? .75f : .9f) + t.forward * (P != of ? .25f : 0); var right = t.right; var hips = PeopleBridge.Body(Rig(of))["Hips"]; var from = hips.position; o.transform.position = at + right * far + Vector3.up * .25f; o.transform.LookAt(at);
            for (int i = 0; i < many; i++) { while (Time.time < next) yield return new WaitForEndOfFrame(); next += gap; yield return new WaitForEndOfFrame(); if (far > 4.5f) o.transform.position = at + right * far + Vector3.up * .25f + Vector3.ProjectOnPlane(hips.position - from, Vector3.up); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), W * i, 0); RenderTexture.active = null; }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), sheet.EncodeToJPG(85)); cam.targetTexture = null; Destroy(o); Destroy(rt); Destroy(sheet);
        }
        int dash;
        static readonly (string name, float yaw)[] FROM = { ("front", 180), ("behind", 0), ("his left", 90), ("his right", -90) };

        /// <summary>3: shoved three ways hard, from four sides.</summary>
        IEnumerator Shoves()
        {
            PeopleBridge.Bodies(true); var wrong = new List<string>(); var popped = new List<string>(); float slid = 0; var lad = Lad(2.5f); ctx.world.Actors.First(x => x.fighter == lad).drive = _ => new CommandFrame(); yield return Until(() => PeopleBridge.Body(Rig(lad)) != null, 20); yield return Secs(1); Time.captureDeltaTime = 1 / 60f; var spot = lad.pos; var face = lad.fwd;
            foreach (var (hard, ns) in new[] { ("no", 0f), ("light", 35f), ("medium", 110f), ("hard", 190f) }) foreach (var (from, yaw) in FROM)
            {
                yield return Until(() => lad.IsFree, 5); yield return Until(() => !PeopleBridge.BodyNow(Rig(lad)).awake, 3); lad.pos = spot; lad.fwd = face; lad.vel = default; lad.knock = default; lad.vitals.Reset(); if (hard == "no" && from != "front") continue; for (int i = 0; i < 50; i++) yield return null; var d0 = Drawn(lad);
                if (ns > 0) PeopleBridge.Shoved(Rig(lad), Rig(lad).transform.rotation * Quaternion.Euler(0, yaw, 0) * Vector3.forward * ns); var film = Film("shove-" + hard + "-" + from.Replace(" ", ""), .14f, lad, 10, 5); bool more = true, down = false; float sway = 0, t0 = Time.time, last = Time.time, jolt = 0, most = 0; var foot = new Vector3?[2]; Vector3[] prev = null; int steps = 0; var up = new bool[2]; string when = ""; var who = PeopleBridge.Body(Rig(lad))["Hips"]; int swaps = 0; float foot0 = Mathf.Min(d0[9].y, d0[10].y);
                while (Time.time - t0 < (hard == "hard" ? 2.6f : 1.5f))
                {
                    if (more) more = film.MoveNext(); yield return more ? film.Current : new WaitForEndOfFrame(); if (Time.time == last) continue; last = Time.time; down |= lad.state == "knockdown"; var d = Drawn(lad); sway = Mathf.Max(sway, Vector3.ProjectOnPlane(d[1] - d0[1], Vector3.up).magnitude); var nowWho = PeopleBridge.Body(Rig(lad))["Hips"]; if (nowWho != who) { swaps++; who = nowWho; } if (prev != null) for (int k = 0; k < d.Length; k++) { float e = (d[k] - prev[k]).magnitude; if (e > jolt) { var s = PeopleBridge.BodyNow(Rig(lad)); jolt = e; when = $"{SEEN[k]} at {Time.time - t0:0.00} s, {lad.state} {lad.stateFrame}{(s.awake ? "" : " asleep")}, off {s.off * 100:0}"; } } prev = d;
                    if (!down) for (int k = 0; k < 2; k++) { var p = d[9 + k]; if (p.y > foot0 + .03f) { if (!up[k]) steps++; up[k] = true; foot[k] = null; } else { up[k] = false; if (foot[k] == null) foot[k] = p; else most = Mathf.Max(most, Vector3.ProjectOnPlane(p - foot[k].Value, Vector3.up).magnitude); } }
                }
                Say($"  {hard} from {from}: " + (down ? "goes down" : "stays up") + $", chest {sway * 100:0} cm, {steps} steps, a planted foot slides {most * 100:0.0} cm, quickest {jolt * 100:0} cm a frame ({when})" + (swaps > 0 ? $", body swapped {swaps} times" : "")); if (down != (hard == "hard")) wrong.Add(hard + " from " + from); if (hard == "medium" && steps == 0) wrong.Add("no step, " + from); if (hard == "medium" && jolt > .16f) popped.Add($"{from} {jolt * 100:0} cm"); slid = Mathf.Max(slid, most);
            }
            Time.captureDeltaTime = 0; Check("a light shove sways him, a medium one makes him step, a hard one puts him down", wrong.Count == 0, string.Join(", ", wrong)); Check("nothing pops as he steps", popped.Count == 0, string.Join(", ", popped)); Check("feet don't slide", slid < .05f, (slid * 100).ToString("0.0") + " cm"); Out(lad);
        }

        readonly List<Vector3> skinAt = new List<Vector3>(); readonly Dictionary<string, (float deep, string at)> sunk = new Dictionary<string, (float, string)>(); string now = "";
        /// <summary>How far what's drawn of him is into the floor, and into anything built.</summary>
        (float floor, float things) Into(Fighter f, Mesh m)
        {
            float low = 0, deep = 0; var root = PeopleBridge.Body(Rig(f))["Hips"].root; foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (r.sharedMesh == null) continue; r.BakeMesh(m, true); m.GetVertices(skinAt); var to = r.transform.localToWorldMatrix; var bw = r.sharedMesh.boneWeights; void Named(string on, float d, int i) { if (d < .015f || i >= bw.Length) return; string n = on + r.bones[bw[i].boneIndex0].name.Replace("Adjust", ""); if (!sunk.TryGetValue(n, out var was) || was.deep < d) sunk[n] = (d, now); } for (int i = 0; i < skinAt.Count; i += 7) { var p = to.MultiplyPoint3x4(skinAt[i]); low = Mathf.Max(low, -p.y); Named("", -p.y, i); for (int b = 1; b < built.Count; b++) { var q = p - built[b].transform.position; var h = built[b].transform.localScale / 2; float e = Mathf.Min(h.x - Mathf.Abs(q.x), Mathf.Min(h.y - Mathf.Abs(q.y), h.z - Mathf.Abs(q.z))); deep = Mathf.Max(deep, e); Named("in it ", e, i); } } }
            return (low, deep);
        }

        /// <summary>4: down every way, into a wall, over a kerb, out cold, and up again.</summary>
        IEnumerator Falls()
        {
            PeopleBridge.Bodies(true); var wrong = new List<string>(); var mesh = new Mesh(); var lad = Lad(2.5f); ctx.world.Actors.First(x => x.fighter == lad).drive = _ => new CommandFrame(); yield return Until(() => PeopleBridge.Body(Rig(lad)) != null, 20); yield return Secs(1); Time.captureDeltaTime = 1 / 60f; var spot = lad.pos; var face = lad.fwd;
            foreach (var what in new[] { "front", "behind", "his left", "his right", "wall", "kerb", "cold" })
            {
                yield return Until(() => lad.IsFree, 5); yield return Until(() => !PeopleBridge.BodyNow(Rig(lad)).awake, 3); while (built.Count > 1) { Destroy(built[1]); built.RemoveAt(1); } lad.pos = spot; lad.fwd = face; lad.vel = default; lad.knock = default; lad.vitals.Reset(); for (int i = 0; i < 20; i++) yield return null; var t = Rig(lad).transform; var back = -t.forward;
                if (what == "wall") Block(t.position + back * 1.15f + Vector3.up * 1.2f, new Vector3(4, 2.4f, .2f), new Color(.5f, .3f, .25f)); if (what == "kerb") Block(t.position + back * 1.1f + Vector3.up * .06f, new Vector3(4, .12f, 1), new Color(.5f, .5f, .5f)); float yaw = FROM.FirstOrDefault(x => x.name == what).yaw; if (what == "wall" || what == "kerb" || what == "cold") yaw = 180;
                yield return null; yield return null; if (what == "cold") { lad.lastHit = new LastHit { height = "high", power = 1, dir = 1, how = "straight" }; lad.hitSeq++; lad.vitals.health = 0; PeopleBridge.Shoved(Rig(lad), t.rotation * Quaternion.Euler(0, 180, 0) * Vector3.forward * 40); lad.KnockOut(); lad.falling = true; } else PeopleBridge.Shoved(Rig(lad), t.rotation * Quaternion.Euler(0, yaw, 0) * Vector3.forward * 190);
                var film = Film("fall-" + what.Replace(" ", ""), what == "cold" ? .16f : .2f, lad, 12, 5); bool more = true; float t0 = Time.time, last = t0, floor = 0, deep = 0, rise = 0, stirs = 0, rest = 9, parted = 0; int n = 0; Vector3[] prev = null; string riseAt = "";
                while (Time.time - t0 < 2.7f)
                {
                    if (more) more = film.MoveNext(); yield return more ? film.Current : new WaitForEndOfFrame(); if (Time.time == last) continue; float gone = Mathf.Max(1, Mathf.Round((Time.time - last) * 60)); last = Time.time; var d = Drawn(lad); var s = PeopleBridge.BodyNow(Rig(lad)); parted = Mathf.Max(parted, s.parted); float into = Time.time - t0;
                    now = lad.state + " " + lad.stateFrame + (s.awake ? "" : " asleep"); if (n++ % 4 == 0 && (what != "kerb" || lad.state != "idle")) { var (a, b) = Into(lad, mesh); floor = Mathf.Max(floor, a); if (what != "kerb" || lad.state == "knockdown") deep = Mathf.Max(deep, b); } if (prev != null) { float j = 0; int w = 0; for (int k = 0; k < d.Length; k++) { float e = (d[k] - prev[k]).magnitude / gone; if (e > j) { j = e; w = k; } } if (into > .85f && lad.state != "ko" && (what != "kerb" || lad.state != "idle") && j > rise) { rise = j; riseAt = SEEN[w] + " " + lad.state + " " + lad.stateFrame; } if (into > (lad.state == "ko" ? 1.8f : .62f) && into < (lad.state == "ko" ? 2.7f : .72f)) stirs = Mathf.Max(stirs, j); } prev = d;
                    if (rest > 8 && into > .2f && s.going < .25f) rest = into;
                }
                Say($"  {what}: still after {rest:0.0} s, stirring {stirs * 100:0.0} cm a frame; into the floor {floor * 100:0.0} cm" + (built.Count > 1 ? $", into the {what} {deep * 100:0.0}" : "") + $"; getting up, most {rise * 100:0.0} cm a frame ({riseAt}); joints apart {parted * 100:0.0}; ends {lad.state}"); if (sunk.Count > 0) Say("      " + string.Join(", ", sunk.OrderByDescending(x => x.Value.deep).Take(7).Select(x => x.Key + " " + (x.Value.deep * 100).ToString("0.0") + " (" + x.Value.at + ")"))); sunk.Clear(); if (floor > .02f) wrong.Add(what + " in the floor"); if (deep > .02f) wrong.Add("in the " + what); if (rise > .08f) wrong.Add(what + " jumps up");
                if (what == "cold") break;
            }
            Time.captureDeltaTime = 0; Destroy(mesh); Check("falls end on the ground and not in it, and he's up without a jump", wrong.Count == 0, string.Join(", ", wrong)); Out(lad);
        }

        /// <summary>5: what it costs.</summary>
        IEnumerator Costs()
        {
            PeopleBridge.Bodies(true); var lads = new List<Fighter>(); float eight = 0, slow = 0; foreach (var (many, rate) in new[] { (1, 60), (4, 60), (8, 60), (8, 30), (9, 60) })
            {
                while (lads.Count < many) { var l = Lad(2 + lads.Count % 4 * 1.3f); l.pos = new V3(l.pos.x + lads.Count / 4 * 1.3f - 2, l.pos.y, l.pos.z); ctx.world.Actors.First(x => x.fighter == l).drive = _ => new CommandFrame(); lads.Add(l); yield return Until(() => PeopleBridge.Body(Rig(l)) != null, 20); } yield return Secs(1.5f);
                Time.captureDeltaTime = 1f / rate; var ms = new List<float>(); var fr = new List<float>(); int woke = 0; for (int i = 0; i < 180; i++) { if (i % 25 == 0) foreach (var l in lads) PeopleBridge.Shoved(Rig(l), Quaternion.Euler(0, i * 7, 0) * Vector3.forward * 45); yield return null; if (i < 10) continue; var (m, g) = PeopleBridge.BodyCost(); ms.Add(m); woke = Mathf.Max(woke, g); fr.Add(Time.unscaledDeltaTime * 1000); } ms.Sort(); fr.Sort(); Time.captureDeltaTime = 0; Say($"  {many} at {rate} a second: {woke} awake, usually {ms[ms.Count / 2]:0.00} ms, slowest 5% {ms[ms.Count * 95 / 100]:0.00}; frames {fr[fr.Count / 2]:0.0} ms"); if (many == 8 && rate == 60) eight = ms[ms.Count / 2]; if (rate == 30) slow = ms[ms.Count / 2];
            }
            Check("eight cost under 2 ms a frame", eight > 0 && eight < 2, $"{eight:0.00} at 60 a second, {slow:0.00} at 30"); foreach (var l in lads) Out(l);
        }
    }
}
#endif
