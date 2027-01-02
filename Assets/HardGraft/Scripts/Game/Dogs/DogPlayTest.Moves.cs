#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Part "moves": how the player's body moves, measured off the drawn skeleton every frame. A foot on the ground must stay
    /// where it is (sliding, in cm/s), and no limb may jump between two frames (snapping, in degrees).
    /// </summary>
    public sealed partial class DogPlayTest
    {
        sealed class Gait
        {
            public readonly List<float> slide = new List<float>(); public float snap; public string snapAt = ""; public float speed; public int frames;
            public float Mid => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt(slide.Count / 2);
            public float High => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt(slide.Count * 7 / 10);   // past this it's the frame a foot lands or leaves
        }

        Vector3[] balls;

        IEnumerator Watch(string name, float secs, Gait g, Action each = null)
        {
            var view = ctx.world.Actors.First(a => a.fighter == P).human; var bones = view.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.enabled).bones;
            Transform B(string n) => bones.FirstOrDefault(b => b.name == n) ?? throw new Exception("no bone " + n + " in " + string.Join(" ", bones.Select(b => b.name)));
            var feet = new[] { B("foot.L"), B("foot.R") }; 
            // The ball of each foot: found once, stood still, as the point on the ground a little ahead of the ankle.
            if (balls == null) balls = feet.Select(f => { var p = f.position + view.transform.forward * 0.11f; p.y = view.transform.position.y; return f.InverseTransformPoint(p); }).ToArray();
            Vector3 Ball(int i) => feet[i].TransformPoint(balls[i]);
            var watched = new[] { "upperarm01.L", "upperarm01.R", "lowerarm01.L", "lowerarm01.R", "upperleg01.L", "upperleg01.R", "lowerleg01.L", "lowerleg01.R", "spine01", "head" }.Select(B).ToArray();
            var was = new Vector3[2]; var wasRot = new Quaternion[watched.Length]; bool have = false; float end = Time.realtimeSinceStartup + secs; Vector3 from = view.transform.position; float t0 = Time.time;
            while (Time.realtimeSinceStartup < end)
            {
                each?.Invoke(); yield return new WaitForEndOfFrame();
                float dt = Mathf.Max(1e-3f, Time.deltaTime), floor = view.transform.position.y; g.frames++;
                float V(int i) { var d = Ball(i) - was[i]; d.y = 0; return d.magnitude; } bool Down(int i) => Ball(i).y < floor + 0.03f;
                int low = Down(0) && (!Down(1) || V(0) < V(1)) ? 0 : 1;
                for (int i = 0; i < 2; i++)
                {
                    var now = Ball(i); if (have && i == low && now.y < floor + 0.03f && P.Grounded) { var d = now - was[i]; d.y = 0; g.slide.Add(100 * d.magnitude / dt); }
                    was[i] = now;
                }
                for (int i = 0; i < watched.Length; i++)
                {
                    var q = Quaternion.Inverse(view.transform.rotation) * watched[i].rotation;
                    if (have) { float a = Quaternion.Angle(q, wasRot[i]) * Mathf.Min(1, (1 / 60f) / dt); if (a > g.snap) { g.snap = a; g.snapAt = watched[i].name + " while " + P.state + (P.move != null ? " " + P.move.data.id + " frame " + P.move.frame : "") + " (" + P.stateFrame + ")"; } }
                    wasRot[i] = q;
                }
                have = true;
            }
            var went = view.transform.position - from; went.y = 0; g.speed = went.magnitude / Mathf.Max(0.01f, Time.time - t0);
            Say($"  {name}: {g.speed:0.0} m/s, foot slides {g.Mid:0} cm/s usually, {g.High:0} at seven in ten; biggest jump {g.snap:0}° ({g.snapAt})");
        }

        IEnumerator Moves()
        {
            Fresh(); yield return Secs(2);
            ctx.world.cameraRig.yaw = Along;
            var still = new Gait(); yield return Watch("standing", 1.5f, still);
            var start = new Gait(); Press(Key.W); yield return Watch("setting off", 0.6f, start);
            var walk = new Gait(); yield return Watch("walking", 2.5f, walk); yield return Picture("moves-walk");
            var stop = new Gait(); Release(Key.W); yield return Watch("stopping", 0.8f, stop);
            var sprint = new Gait(); Press(Key.W); yield return Secs(0.06f); Release(Key.W); yield return Secs(0.06f); Press(Key.W); yield return Secs(0.8f); yield return Watch("running", 2.5f, sprint); yield return Picture("moves-run");
            var back = new Gait(); Release(Key.W); Press(Key.S); yield return Watch("turning back", 0.9f, back); Release(Key.S); yield return Secs(0.6f);
            var jump = new Gait(); Press(Key.C); yield return Secs(0.05f); Release(Key.C); yield return Watch("jumping", 1.2f, jump);
            Check("feet stay put walking", walk.Mid < 15 && walk.High < 60); Check("feet stay put running", sprint.Mid < 45); Check("feet still when standing", still.High < 5);
            foreach (var (n, g) in new[] { ("setting off", start), ("walking", walk), ("stopping", stop), ("running", sprint), ("turning back", back), ("jumping", jump) }) Check("no snapping " + n, g.snap < 32, g.snap.ToString("0") + "°");

            var foe = Lad(1.6f); P.target = foe; foe.vitals.health = foe.vitals.MaxHealth; yield return Secs(0.8f);
            var throwing = new Gait(); int k = 0; yield return Watch("throwing shots", 5, throwing, () => { P.vitals.health = P.vitals.MaxHealth; P.vitals.stamina = P.vitals.MaxStamina; foe.vitals.health = foe.vitals.MaxHealth; k++; if (k % 50 < 3) Press(Key.J); else Release(Key.J); if (k % 110 > 60 && k % 110 < 64) Press(Key.K); else Release(Key.K); });
            Release(Key.J); Release(Key.K);
            var taking = new Gait(); yield return Watch("being hit", 5, taking, () => { P.vitals.health = P.vitals.MaxHealth; foe.vitals.health = foe.vitals.MaxHealth; });
            var fall = new Gait(); P.EnterHitReaction("knockdown", 30); yield return Watch("going down and getting up", 3f, fall, () => { P.vitals.health = P.vitals.MaxHealth; });
            // A jab goes from folded to straight in four steps of the game: that alone is most of 80 degrees in one.
            foreach (var (n, g, most) in new[] { ("throwing", throwing, 80f), ("being hit", taking, 60f), ("falling", fall, 60f) }) Check("no snapping " + n, g.snap < most, g.snap.ToString("0") + "°, " + g.snapAt);
            Out(foe); yield return Secs(1);

            // A strip of each, from the side, to be looked at.
            Fresh(); yield return Secs(1.5f);
            yield return Strip("walk", 0.09f, () => Press(Key.W), 0.8f); Release(Key.W);
            yield return Strip("stop", 0.06f, null, 0);
            Press(Key.W); yield return Secs(0.06f); Release(Key.W); yield return Secs(0.06f); yield return Strip("run", 0.06f, () => Press(Key.W), 0.8f); Release(Key.W); yield return Secs(1);
            yield return Strip("kick", 0.06f, () => { Press(Key.L); }, 0); Release(Key.L); yield return Secs(1);
            yield return Strip("jab", 0.035f, () => { Press(Key.J); }, 0); Release(Key.J); yield return Secs(1);
            yield return Strip("jump", 0.09f, () => { Press(Key.C); }, 0); Release(Key.C); yield return Secs(1);
            P.lastHit = new LastHit { height = "high", power = 1, dir = 1 }; yield return Strip("down", 0.3f, () => P.EnterHitReaction("knockdown", 30), 0); yield return Secs(1);
            P.lastHit = new LastHit { height = "high", power = 1, dir = -1 }; yield return Strip("down-front", 0.3f, () => P.EnterHitReaction("knockdown", 30), 0);
        }

        /// <summary>Standing, setting off, stopping and turning, in strips to be looked at.</summary>
        IEnumerator Strides()
        {
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            ctx.world.cameraRig.yaw = Along;
            yield return Strip("stand-front", 0.7f, null, 0.5f, true); yield return Strip("stand-side", 0.7f, null, 0);
            yield return Strip("start", 0.07f, () => Press(Key.W), 0); yield return Secs(0.6f); yield return Strip("walk-front", 0.09f, null, 0, true); yield return Strip("walk-side", 0.09f, null, 0);
            Release(Key.W); yield return Strip("stop", 0.07f, null, 0); yield return Secs(1);
            Press(Key.W); yield return Secs(0.9f); Release(Key.W); Press(Key.S); yield return Strip("turnback", 0.07f, null, 0); Release(Key.S); yield return Secs(1);
            Press(Key.S); yield return Secs(0.9f); Release(Key.S); Press(Key.D); yield return Strip("corner", 0.07f, null, 0); Release(Key.D); yield return Secs(1);
            Press(Key.A); yield return Secs(0.06f); Release(Key.A); yield return Secs(0.06f); Press(Key.A); yield return Secs(0.9f); yield return Strip("run-front", 0.06f, null, 0, true); yield return Strip("run-side", 0.06f, null, 0);
            Release(Key.A); yield return Strip("runstop", 0.07f, null, 0);
        }

        /// <summary>
        /// Part "strikes:boxing": every move of one style thrown with the real buttons at somebody stood in range, filmed, and checked for landing
        /// and for no limb jumping. The other parts of the game never see this list, so nothing here changes a save.
        /// </summary>
        IEnumerator Strikes(string id)
        {
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var st = GameData.Combat.Style(id); P.primaryStyle = st; P.secondaryStyle = null; P.unlockSpecials = true; P.styleLevels = new Dictionary<string, int> { [id] = 5 }; var lad = Lad(1.0f); { var a = ctx.world.Actors.First(x => x.fighter == lad); a.drive = _ => new CommandFrame(); } yield return Secs(1.5f); var spot = P.pos; var ahead = P.fwd;
            var keys = new Dictionary<string, Key> { ["lp"] = Key.J, ["hp"] = Key.I, ["lk"] = Key.K, ["hk"] = Key.L }; int landed = 0, thrown = 0; var wrong = new List<string>();
            var list = new List<(string button, string way, bool special, string move)>();
            foreach (var b in keys.Keys) { list.Add((b, null, false, st.Starter(b))); if (st.Special(b) != null) list.Add((b, null, true, st.Special(b))); foreach (var w in new[] { "toward", "away", "side" }) { var m = st.Way(b, w, 5); if (m != null) list.Add((b, w, false, m)); m = st.Way("sp:" + b, w, 5); if (m != null) list.Add((b, w, true, m)); } }
            inWith = lad; through.Clear(); broken.Clear(); bent.Clear(); underfoot.Clear(); See(); Time.captureDeltaTime = 1 / 60f; shy.Clear(); StartCoroutine(Watching(lad));
            foreach (var (button, way, special, move) in list)
            {
                var mv = st.Move(move); if (mv == null) continue;
                yield return Until(() => P.IsFree && lad.IsFree, 4);
                P.pos = spot; P.fwd = ahead; float gap = Mathf.Max(0.62f, mv.reach + mv.lunge * 0.7f); lad.pos = new V3(spot.x + ahead.x * gap, spot.y, spot.z + ahead.z * gap); lad.fwd = ahead * -1; lad.vel = default; P.vel = default; lad.SetState("idle"); P.target = lad; ctx.world.cameraRig.yaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
                P.vitals.health = P.vitals.MaxHealth; P.vitals.stamina = P.vitals.MaxStamina; lad.vitals.health = lad.vitals.MaxHealth; yield return Secs(0.25f);
                NewBlow(lad); float was = lad.vitals.health; int seq = P.moveSeq; string got = null; var lean = way == "toward" ? Key.W : way == "away" ? Key.S : Key.D;
                yield return Strip(id + "-" + move.Substring(id.Length + 1), Mathf.Max(0.03f, (mv.startup + 10) / 60f / 6), () => { if (way != null) Press(lean); if (special) Press(Key.O); Press(keys[button]); }, 0, false, lad);
                Told(move, true); if (mv.hold == null && mv.anim != "shoot") { Say($"      lands: {landHit * 100:0} cm off their {landHitOn} when it's felt ({landNow} of {mv.startup}; as animated {landRaw * 100:0}), nearest {landBest * 100:0} off their {landOn} at {landAt}"); Say("      by frame:" + landTrail); if (landHit > 0.05f) shy.Add($"{move} {landHit * 100:0}"); } if (P.moveSeq != seq) got = P.lastMoveId; Release(keys[button]); if (special) Release(Key.O); if (way != null) Release(lean); thrown++;
                if (got != move && !(mv.anim == "shoot" && P.grapple != null)) wrong.Add(move + " gave " + (got ?? "nothing")); else if (lad.vitals.health < was || lad.grapple != null) landed++; else wrong.Add(move + " missed"); if (lad.grapple != null || P.grapple != null) { yield return Secs(1.5f); if (P.grapple != null) Grapple.End(P, ctx.world.Sim.bus, "release"); yield return Secs(1.5f); }
            }
            Time.captureDeltaTime = 0; Sunk(id); Check(id + ": every blow's touching them when it's felt", shy.Count == 0, shy.Count + ": " + string.Join(", ", shy)); Check(id + ": no joint further than a body's goes", broken.Count == 0, broken.Count + ": " + string.Join(", ", broken)); broken.Clear(); Check(id + ": nobody inside anybody in any of them", through.Count == 0, through.Count + " over; " + string.Join(", ", through));
            Check(id + ": every button and direction throws its own move, and it lands", wrong.Count == 0, landed + " of " + thrown + (wrong.Count > 0 ? "; " + string.Join(", ", wrong) : ""));
            Out(lad);
        }

        // Where blows land: what's thrown (fist, foot, shin, knee, elbow, head) against the body it's thrown at, both as drawn, every frame.
        float landBest, landHit, landRaw, rawNow; int landSeq = -1, landAt, landNow; string landOn = "", landHitOn = ""; readonly List<string> shy = new List<string>();
        IEnumerator Watching(Fighter foe)
        {
            NewBlow(foe); var view = ctx.world.Actors.First(x => x.fighter == P).human; void Raw() { var m = P?.move; if (inWith == foe && m != null && P.IsAttacking && P.grapple == null && m.data.hold == null) rawNow = Landing(P, foe, m.data).Item1; } view.posed += Raw;
            while (inWith == foe && foe != null)
            {
                yield return new WaitForEndOfFrame(); var mv = P?.move; if (mv == null || !P.IsAttacking || P.grapple != null || mv.data.hold != null) continue;
                bool now = landNow == 0 && foe.hitSeq != landSeq; { var fb = HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == foe).human); Transform hd = null; fb?.TryGetValue("Head", out hd); var hp = hd == null ? Vector3.zero : hd.position; if (mv.frame <= mv.startup + 4) landTrail += $" {mv.frame}{(now ? "*" : "")}/{HardGraft.Anim.FighterAnimator.InterpAlpha:0.0}:{Landing(P, foe, mv.data).Item1 * 100:0}({rawNow * 100:0}) {foe.state}{foe.stateFrame} apart {Mathf.Sqrt((float)((P.drawPos.x - foe.drawPos.x) * (P.drawPos.x - foe.drawPos.x) + (P.drawPos.z - foe.drawPos.z) * (P.drawPos.z - foe.drawPos.z))) * 100:0} head {(hp - landHead).magnitude * 100:0}" + Sent(mv) + ";"; landHead = hp; }
                if (mv.frame < mv.startup - 2 && !now) continue; if (mv.frame > mv.startup + mv.active + 4 && !now) continue;
                var (gap, on) = Landing(P, foe, mv.data); if (gap < landBest) { landBest = gap; landOn = on; landAt = mv.frame; } if (now) { landNow = mv.frame; landHit = gap; landHitOn = on; landRaw = rawNow; }
            }
            view.posed -= Raw;
        }
        string Sent(ActiveMove mv)
        {
            var h = ctx.world.Actors.First(x => x.fighter == P).human; var s = h.animator.Sent; Transform w = null; HardGraft.Game.Look.PeopleBridge.Body?.Invoke(h)?.TryGetValue((mv.data.limb.StartsWith("lead") ? "Left" : "Right") + (mv.data.limb.EndsWith("Foot") ? "Foot" : "Hand"), out w);
            string T(HardGraft.Anim.D3 v) => $"{v.x * 100:0},{v.y * 100:0},{v.z * 100:0}"; var at = w == null ? Vector3.zero : h.transform.InverseTransformPoint(w.position);
            return $" [to {T(s.goal)} got {T(s.fist)}, wrist {T(s.wrist)} drawn {at.x * 100:0},{at.y * 100:0},{at.z * 100:0}, hips {T(s.went)} of {T(s.wanted)}]";
        }
        string landTrail = ""; Vector3 landHead;
        void NewBlow(Fighter foe) { landTrail = ""; landBest = landHit = 9; landSeq = foe.hitSeq; landAt = landNow = 0; landOn = landHitOn = ""; }
        /// <summary>How far what's being thrown is off whoever it's thrown at, metres (less than nothing: pressed in), and what part of them that is.</summary>
        (float, string) Landing(Fighter a, Fighter b, MoveData d)
        {
            HumanRigView V(Fighter f) => ctx.world.Actors.FirstOrDefault(x => x.fighter == f)?.human; if (HardGraft.Game.Look.PeopleBridge.Lands == null) return (9, ""); string an = d.anim ?? "";
            return HardGraft.Game.Look.PeopleBridge.Lands(V(a), V(b), d.limb == "head" || an.Contains("headbutt") ? "head" : an == "shove" || an == "hammer" ? "both" : an.Contains("knee") ? "knee" : an.Contains("elbow") ? "elbow" : d.limb.EndsWith("Foot") ? "foot" : "fist", d.limb.StartsWith("lead") ? 0 : 1);
        }

        /// <summary>One of every kind of blow, and what it does to whoever it lands on: "reacts" on their feet, "reacts:ko" as the last one, "/" and move ids for only those.</summary>
        IEnumerator Reacts(string part)
        {
            bool ko = part.Contains(":ko"), up = part.Contains(":guard"); int cut = part.IndexOf('/'); var ids = cut > 0 ? part.Substring(cut + 1).Split('+') : ko ? new[] { "boxing_cross", "boxing_uppercut", "boxing_hook", "boxing_overhand", "boxing_liver_shot", "muay_thai_roundhouse", "kickboxing_low_kick", "muay_thai_teep" }
                : new[] { "boxing_jab", "boxing_uppercut", "boxing_hook", "boxing_overhand", "street_headbutt", "boxing_liver_shot", "muay_thai_roundhouse", "muay_thai_knee", "muay_thai_teep", "street_shove", "kickboxing_low_kick", "street_low_blow" };
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var spot = P.pos; var ahead = P.fwd; Fighter lad = null; var wrong = new List<string>(); through.Clear(); P.unlockSpecials = true;
            foreach (var id in ids)
            {
                string sid = GameData.Combat.Styles.Keys.First(k => id.StartsWith(k + "_")); var st = GameData.Combat.Style(sid); var mv = st.Move(id); if (mv == null) { wrong.Add(id + " isn't there"); continue; } P.primaryStyle = st; P.secondaryStyle = null; P.styleLevels = new Dictionary<string, int> { [sid] = 5 };
                if (lad == null || ko) { if (lad != null) Out(lad); lad = Lad(1.0f); var held = lad; ctx.world.Actors.First(x => x.fighter == held).drive = _ => new CommandFrame { Block = up }; inWith = lad; yield return Until(() => HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == held).human) != null, 20); yield return Secs(0.8f); }
                Time.captureDeltaTime = 1 / 60f; yield return Until(() => P.IsFree && lad.IsFree, 4); float gap = Mathf.Max(0.62f, mv.reach + mv.lunge * 0.7f);
                P.pos = spot; P.fwd = ahead; lad.pos = new V3(spot.x + ahead.x * gap, spot.y, spot.z + ahead.z * gap); lad.fwd = ahead * -1; lad.vel = default; P.vel = default; lad.SetState("idle"); P.vitals.stamina = P.vitals.MaxStamina; lad.vitals.health = ko ? 1 : lad.vitals.MaxHealth; for (int i = 0; i < 15; i++) yield return null;
                int was = lad.hitSeq; P.StartMoveById(id, ctx.world.Sim.frame, ctx.world.Sim.bus); See(); for (int i = 0; i < 70 && lad.hitSeq == was; i++) yield return null;
                if (lad.hitSeq == was) { wrong.Add(id + " missed"); continue; } string how = lad.lastHit.how, then = lad.state; yield return Strip("react-" + (ko ? "ko-" : up ? "guard-" : "") + id, ko ? 0.13f : 0.075f, null, 0, false, lad); Say("  " + id + ": " + how + ", " + then); Told(id, true); Time.captureDeltaTime = 0;
                if (ko && lad.state != "ko") wrong.Add(id + " didn't put them down");
            }
            Time.captureDeltaTime = 0; Check("every blow lands and is felt", wrong.Count == 0, string.Join(", ", wrong)); Check("nobody inside anybody while they're hit", through.Count == 0, through.Count + " over; " + string.Join(", ", through)); if (lad != null) Out(lad);
        }

        /// <summary>How much of what's drawn of people sticks out of the shapes that keep them out of one another.</summary>
        IEnumerator PokingOut()
        {
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1); Say("  you" + HardGraft.Game.Look.PeopleBridge.Poking(ctx.world.Actors.First(x => x.fighter == P).human));
            for (int i = 0; i < 3; i++) { var lad = Lad(1.2f + i); var a = ctx.world.Actors.First(x => x.fighter == lad); a.drive = _ => new CommandFrame(); yield return Until(() => HardGraft.Game.Look.PeopleBridge.Body?.Invoke(a.human) != null, 20); yield return Secs(1); Say("  " + lad.name + HardGraft.Game.Look.PeopleBridge.Poking(a.human)); Out(lad); }
        }

        // How far into one another they've been since this was last told.
        float inBefore, inAfter, inMoved, inMesh; int inPoints, looked, deepIn; string inWhat = "", inWhere = ""; float inFist = 9, fistPosed = 9, fistShown = 9; readonly List<string> through = new List<string>(); Fighter inWith;
        readonly Dictionary<string, (float over, string at)> bent = new Dictionary<string, (float, string)>(); readonly List<(string joint, float over)> strain = new List<(string, float)>(); readonly List<string> broken = new List<string>();
        /// <summary>A foot that's gone through the floor: how far under where the ball of it or the ankle would be, stood on it.</summary>
        void Floor(HumanRigView v, Fighter f)
        {
            var at = HardGraft.Game.Look.PeopleBridge.Body?.Invoke(v); if (at == null) return; float floor = v.transform.position.y;
            foreach (var s in new[] { "Left", "Right" }) { float deep = 0; if (at.TryGetValue(s + "ToeBase", out var toe)) deep = Mathf.Max(deep, floor - toe.position.y); if (at.TryGetValue(s + "Foot", out var foot)) deep = Mathf.Max(deep, floor + 0.03f - foot.position.y); string n = f.move != null ? f.move.data.id : f.state; if (deep > 0.03f && (!underfoot.TryGetValue(n, out var was) || was.deep < deep)) underfoot[n] = (deep, (f == P ? "your " : "his ") + s + " at " + (f.move != null ? f.move.frame : f.stateFrame)); }
        }
        readonly Dictionary<string, (float deep, string at)> underfoot = new Dictionary<string, (float, string)>();
        void Sunk(string id) { Check(id + ": nobody's foot goes through the floor", underfoot.Count == 0, underfoot.Count + ": " + string.Join(", ", underfoot.OrderByDescending(x => x.Value.deep).Take(12).Select(x => x.Key + " " + (x.Value.deep * 100).ToString("0") + " (" + x.Value.at + ")"))); underfoot.Clear(); }

        /// <summary>Any joint further round than a real one goes, on either of them.</summary>
        void Joints()
        {
            if (HardGraft.Game.Look.PeopleBridge.Strain == null || inWith == null) return;
            foreach (var f in new[] { P, inWith }) { var v = ctx.world.Actors.FirstOrDefault(x => x.fighter == f)?.human; if (v == null) continue; Floor(v, f); HardGraft.Game.Look.PeopleBridge.Strain(v, strain); foreach (var (j, o) in strain) { int c = j.LastIndexOf(' '); string n = (f == P ? "your " : "his ") + j.Substring(0, c); if (!bent.TryGetValue(n, out var was) || was.over < o) bent[n] = (o, j.Substring(c + 1) + " at " + (f.move != null ? f.move.data.id + " " + f.move.frame : f.state + " " + f.stateFrame)); } }
        }
        string Bent(string name) { string s = string.Join("; ", bent.OrderByDescending(x => x.Value.over).Take(6).Select(x => x.Key + " " + x.Value.over.ToString("0") + " past (" + x.Value.at + ")")); if (bent.Any(x => x.Value.over > 8)) broken.Add(name); bent.Clear(); return s; }

        /// <summary>A lock that's on has to be on: how far off whatever should be up against them is, once it's there.</summary>
        float inLoose; string looseWhat = ""; readonly List<string> slipped = new List<string>();
        void Holding() { if (HardGraft.Game.Look.PeopleBridge.Loose == null || P?.grapple == null) return; var (g, w) = HardGraft.Game.Look.PeopleBridge.Loose(); if (g > inLoose) { inLoose = g; looseWhat = w; } }
        void See() { Joints(); if (HardGraft.Game.Look.PeopleBridge.Touching == null) return; var (b, a, m, w) = HardGraft.Game.Look.PeopleBridge.Touching(); if (b > inBefore) { inBefore = b; inWhat = When() + w; } if (a > inAfter) { inAfter = a; leftAt = When(); } inMoved = Mathf.Max(inMoved, m); if (inWith == null || P?.grapple == null) return; { var fist = HardGraft.Game.Look.PeopleBridge.Fist; fistPosed = Mathf.Min(fistPosed, fist.posed); fistShown = Mathf.Min(fistShown, fist.shown); } HumanRigView V(Fighter f) => ctx.world.Actors.FirstOrDefault(x => x.fighter == f)?.human; var mine = HardGraft.Game.Look.PeopleBridge.Body(V(P)); var them = HardGraft.Game.Look.PeopleBridge.Body(V(inWith)); if (mine == null || them == null) return; var head = them["Head"]; var mid = head.position + (head.position - them["Neck"].position).normalized * 0.06f; foreach (var n in new[] { "Left", "Right" }) { var h = mine[n + "Hand"]; inFist = Mathf.Min(inFist, Vector3.Distance(h.position + (h.position - mine[n + "ForeArm"].position).normalized * 0.09f, mid)); } }
        void Meshes() { if (HardGraft.Game.Look.PeopleBridge.Through == null || inWith == null) return; HumanRigView V(Fighter f) => ctx.world.Actors.FirstOrDefault(x => x.fighter == f)?.human; var (d, n, w) = HardGraft.Game.Look.PeopleBridge.Through(V(P), V(inWith)); looked++; if (d > 0.025f) deepIn++; if (d > inMesh) { inMesh = d; inWhere = When() + w; } inPoints = Mathf.Max(inPoints, n); }
        string When() => "@" + (P.move != null ? P.move.data.id + " " + P.move.frame : P.state + " " + P.stateFrame) + " "; string leftAt = "";
        /// <summary>`every`: every frame of it was looked at as drawn, so that's what it goes by; or else what the solver was left with counts as well.</summary>
        void Told(string name, bool every = false) { Say($"    {name}: posed {inBefore * 100:0.0} ({inWhat}), left {inAfter * 100:0.0} {leftAt}, moved {inMoved * 100:0}; drawn {inMesh * 100:0.0} cm {inPoints} points, {deepIn} of {looked} frames over, {inWhere}; to the face posed {fistPosed * 100:0} shown {fistShown * 100:0}, fist to head {inFist * 100:0}"); { var b = Bent(name); if (b != "") Say("      joints: " + b); } inFist = fistPosed = fistShown = 9; if (inMesh > 0.025f || !every && inAfter > 0.02f) through.Add(name + $" {inMesh * 100:0.0} ({deepIn} of {looked} frames)"); looked = deepIn = 0; inBefore = inAfter = inMoved = inMesh = 0; inPoints = 0; inWhat = inWhere = ""; }

        /// <summary>Everything a style has from each hold, on the real buttons: does it happen, does it leave them where it should, and what it looks like.</summary>
        /// <summary>How suddenly anybody's head, hips, hands or feet change speed from one frame to the next, past what muscle does: measured on the bodies as drawn, and on the same bodies before they were put clear of each other, so it's known whose jump it is.</summary>
        class Jolts
        {
            static readonly string[] Bones = { "Head", "Hips", "LeftFoot", "RightFoot", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftLeg", "RightLeg" }; const int ENDS = 6, ALL = 10;
            readonly Fighter[] who; readonly HumanRigView[] views; readonly Vector3[,,] was = new Vector3[2, 2, ALL], speed = new Vector3[2, 2, ALL], body = new Vector3[1, 2, ALL]; readonly int[] bodyAt = new int[2]; int seen; public float most, own, mid; public string worst = "", midWorst = ""; public int over;
            public Jolts(Fighter a, Fighter b, System.Func<Fighter, HumanRigView> of) { who = new[] { a, b }; views = new[] { of(a), of(b) }; for (int w = 0; w < 2; w++) { int n = w; views[w].posed += () => { if (bodyAt[n] == Time.frameCount) return; bodyAt[n] = Time.frameCount; var at = HardGraft.Game.Look.PeopleBridge.Body(views[n]); if (at != null) for (int k = 0; k < ALL; k++) if (at.TryGetValue(Bones[k], out var t) && t != null) body[0, n, k] = t.position; }; } }
            public void Start() { seen = over = 0; most = own = mid = 0; worst = midWorst = ""; }
            /// <summary>Once a frame, at the end of it.</summary>
            public void Look()
            {
                seen++; float dt = Mathf.Max(0.001f, Time.deltaTime);
                for (int w = 0; w < 2; w++)
                {
                    var at = HardGraft.Game.Look.PeopleBridge.Body(views[w]); if (at == null) continue;
                    for (int k = 0; k < ALL; k++)
                    {
                        if (!at.TryGetValue(Bones[k], out var t) || t == null) continue; float drawn = 0, before = 0;
                        for (int q = 0; q < 2; q++) { var p = q == 0 ? t.position : body[0, w, k]; var v = (p - was[q, w, k]) / dt; float a = Mathf.Max(0, (v - speed[q, w, k]).magnitude * dt - 110 * dt * dt); was[q, w, k] = p; speed[q, w, k] = v; if (q == 0) drawn = a; else before = a; }
                        if (seen <= 4) continue; if (k >= ENDS) { if (drawn > mid) { mid = drawn; midWorst = (w == 0 ? "you " : "them ") + Bones[k] + " " + (who[w].move?.data.id ?? who[w].state) + " " + who[w].stateFrame; } continue; } if (drawn > 0.08f) over++; if (drawn > most) { most = drawn; own = before; worst = (w == 0 ? "you " : "them ") + Bones[k] + " " + (who[w].move?.data.id ?? who[w].state) + " " + who[w].stateFrame; }
                    }
                }
            }
        }

        IEnumerator InHolds(string which)
        {
            var bits = which.Split('/'); string id = bits[0]; bool subs = bits.Length > 1 && bits[1] == "subs"; var H = GameData.Combat.Holds; var named = bits.Length > 1 && !subs ? bits[1].Split('+') : new string[0]; var picked = named.Where(n => H.moves.ContainsKey(n)).ToArray(); var only = named.Length > 0 && picked.Length == 0 ? named : H.holds.Keys.ToArray();
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var st = GameData.Combat.Style(id); P.primaryStyle = st; P.secondaryStyle = null; P.unlockSpecials = true; P.styleLevels = new Dictionary<string, int> { [id] = 5 }; var lad = Lad(1.0f); ctx.world.Actors.First(x => x.fighter == lad).drive = _ => new CommandFrame(); yield return Until(() => HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == lad).human) != null, 20); yield return Secs(0.5f);
            inWith = lad; through.Clear(); broken.Clear(); bent.Clear(); See(); Time.captureDeltaTime = 1 / 60f; var spot = P.pos; var ahead = P.fwd; var bus = ctx.world.Sim.bus; int done = 0, tried = 0; var wrong = new List<string>(); var jolts = new Jolts(P, lad, f => ctx.world.Actors.First(x => x.fighter == f).human); var jumpy = new List<string>();
            const int W = 330, HH = 270, N = 7; Texture2D sheet = null; int row = 0, page = 0; const int ROWS = 7; var rt = new RenderTexture(W, HH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            void Save() { if (sheet == null) return; sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "holds-" + (which.Length > 60 ? which.Substring(0, 60) : which).Replace('/', '-').Replace('+', '-') + "-" + page++ + ".jpg"), sheet.EncodeToJPG(85)); Destroy(sheet); sheet = null; row = 0; }
            var o = new GameObject("hold camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 32; cam.nearClipPlane = 1.2f; cam.targetTexture = rt; cam.enabled = false;
            foreach (var hold in only) foreach (var (button, mv, rank) in Grapple.Taught(st, hold))
            {
                // Something better's learned on the same button further up: that's the one that comes out.
                if (Grapple.Taught(st, hold).Any(x => x.button == button && x.move != mv && x.rank > rank && (x.move.hold.held || x.move.hold.act == "escape") == (mv.hold.held || mv.hold.act == "escape"))) continue;
                if (subs && mv.hold.act != "submission" || picked.Length > 0 && !picked.Contains(mv.id)) continue;
                bool under = mv.hold.held || mv.hold.act == "escape"; tried++; int c = button.IndexOf(':'); string b = c < 0 ? button : button.Substring(0, c), way = c < 0 ? null : button.Substring(c + 1); var key = b == "lp" ? Key.J : b == "hp" ? Key.I : b == "lk" ? Key.K : b == "hk" ? Key.L : Key.U; Key Leans(string to)
                {
                    // Whichever key that is on the screen just now: the camera's gone round to the side of them.
                    var look = Camera.main.transform.forward; look.y = 0; look.Normalize(); var right = new Vector3(look.z, 0, -look.x); var on = new Vector3(P.fwd.x, 0, P.fwd.z) * (P.grapple.tie.flip ? -1 : 1); if (to == "away") on = -on; else if (to == "side") on = new Vector3(on.z, 0, -on.x);
                    float a = Vector3.Dot(on, look), d = Vector3.Dot(on, right); return Mathf.Abs(a) > Mathf.Abs(d) ? (a > 0 ? Key.W : Key.S) : d > 0 ? Key.D : Key.A;
                }
                foreach (var f in new[] { P, lad }) { f.grapple = null; f.vel = default; f.SetState("idle"); f.vitals.health = f.vitals.MaxHealth; f.vitals.stamina = f.vitals.MaxStamina; f.poise = f.stats.MaxPoise; f.pos.y = spot.y; }
                P.pos = P.prevPos = spot; P.fwd = ahead; lad.pos = lad.prevPos = new V3(spot.x + ahead.x * 0.55f, spot.y, spot.z + ahead.z * 0.55f); lad.fwd = ahead * -1; P.target = lad; lad.target = P;
                yield return null; HardGraft.Game.Look.PeopleBridge.Solid?.Invoke(false); Grapple.Start(under ? lad : P, under ? P : lad, H.holds[hold].phase, 0, bus); if (P.grapple == null) { wrong.Add(mv.id + " no hold"); continue; }
                P.grapple.tie.hold = hold; yield return Secs(0.4f); HardGraft.Game.Look.PeopleBridge.Solid?.Invoke(true); yield return Secs(0.15f); See(); inBefore = inAfter = inMoved = 0; if (P.grapple == null) { wrong.Add(mv.id + " hold lost"); continue; }
                var tie = P.grapple.tie; int n0 = tie.seq; var lean = Leans(way); if (way != null) Press(lean); yield return null; float end = Time.time + 4;
                while (tie.seq == n0 && Time.time < end && P.grapple != null) { P.grapple.escapeReadyAt = 0; P.vitals.stamina = P.vitals.MaxStamina; lad.vitals.stamina = lad.vitals.MaxStamina * 0.4f; Press(key); yield return Secs(0.05f); Release(key); yield return Secs(0.05f); }
                if (way != null) Release(lean); string got = P.state == "attack" ? P.move?.data.id : P.lastMoveId; if (tie.seq == n0) { wrong.Add(hold + " " + mv.id + " never started"); continue; }
                if (got != mv.id) wrong.Add(hold + " " + button + ": " + mv.id + " gave " + got); else done++;
                float all = (mv.startup + mv.active + mv.recovery) / 60f + (mv.hold.act == "submission" ? 1.1f : mv.hold.act == "throw" ? 0.5f : 0.15f), next = Time.time;
                if (sheet == null) sheet = new Texture2D(W * N, HH * ROWS, TextureFormat.RGB24, false); Say("  " + page + "/" + row + " " + hold + " " + button + " " + mv.name); jolts.Start();
                for (int i = 0; i < N; i++)
                {
                    do { yield return null; yield return new WaitForEndOfFrame(); See(); jolts.Look(); if (i >= 4 && mv.hold.act == "submission") Holding(); } while (Time.time < next); next += all / (N - 1); Meshes();
                    var mid = (GameData.ToUnity(P.drawPos) + GameData.ToUnity(lad.drawPos)) * 0.5f; bool low = H.holds[hold].phase == "ground"; var at = mid + Vector3.up * (low ? 0.45f : 0.8f); var side = new Vector3(ahead.Right.x, 0, ahead.Right.z); float far = low ? 3.6f : 4.4f; if (Physics.Raycast(at, side, far)) side = -side;
                    o.transform.position = at + side * far + Vector3.up * (low ? 1.3f : 0.7f);
                    // A lock's looked at from over them as well: from the side you can't see what's between whose legs.
                    if (mv.hold.act == "submission" && i % 2 == 1) o.transform.position = at + (side * 0.9f + new Vector3(P.fwd.x, 0, P.fwd.z) * (i % 4 == 1 ? -1 : 1) + Vector3.up * 1.6f).normalized * 3.2f;
                    o.transform.LookAt(at); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, HH), W * i, HH * (ROWS - 1 - row)); RenderTexture.active = null;
                }
                if (++row >= ROWS) Save(); Told(hold + " " + mv.id); Say($"      jolt {jolts.most * 100:0} cm a frame, {jolts.worst} (before they were put clear {jolts.own * 100:0}), {jolts.over} over 8; elbows and knees {jolts.mid * 100:0} {jolts.midWorst}"); if (jolts.most > 0.08f) jumpy.Add(mv.id + " " + (jolts.most * 100).ToString("0") + "/" + (jolts.own * 100).ToString("0") + " " + jolts.worst); if (mv.hold.act == "submission") { var seat = HardGraft.Game.Look.PeopleBridge.Seat; Say("      grip: " + (inLoose * 100).ToString("0.0") + " cm " + looseWhat + $"; off the floor: you {seat.a * 100:0.0}, them {seat.b * 100:0.0} cm"); if (inLoose > 0.03f) slipped.Add(mv.id + " " + (inLoose * 100).ToString("0") + " " + looseWhat); } inLoose = 0; looseWhat = "";
            }
            Save(); Time.captureDeltaTime = 0; Check(id + ": no joint further than a body's goes", broken.Count == 0, broken.Count + ": " + string.Join(", ", broken)); broken.Clear(); Check(id + ": nobody inside anybody in any of them", through.Count == 0, through.Count + " over; " + string.Join(", ", through)); Check(id + ": every lock's got hold of what it should", slipped.Count == 0, slipped.Count + ": " + string.Join(", ", slipped)); slipped.Clear(); Check(id + ": nothing jumps in any of them", jumpy.Count == 0, jumpy.Count + ": " + string.Join(", ", jumpy)); cam.targetTexture = null; Destroy(o); Destroy(rt); P.grapple = null; lad.grapple = null; P.SetState("idle");
            Check(id + ": every move from every hold comes out on its own button", wrong.Count == 0 && tried > 0, done + " of " + tried + (wrong.Count > 0 ? "; " + string.Join(", ", wrong) : "")); Out(lad);
        }

        /// <summary>Up off the floor, from everywhere a fight can leave them: let go of in every hold, tapped out in every lock, knocked over every way there is.</summary>
        IEnumerator GettingUp(string part)
        {
            var bits = part.Split('/'); var H = GameData.Combat.Holds; Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var st = GameData.Combat.Style("bjj"); P.primaryStyle = st; P.secondaryStyle = null; P.unlockSpecials = true; P.styleLevels = new Dictionary<string, int> { ["bjj"] = 5 }; var lad = Lad(1.0f); ctx.world.Actors.First(x => x.fighter == lad).drive = _ => new CommandFrame(); yield return Until(() => HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == lad).human) != null, 20); yield return Secs(0.5f);
            inWith = lad; through.Clear(); broken.Clear(); bent.Clear(); See(); Time.captureDeltaTime = 1 / 60f; var spot = P.pos; var ahead = P.fwd; var bus = ctx.world.Sim.bus;
            const int W = 288, HH = 236, N = 8, ROWS = 8; Texture2D sheet = null; int row = 0, page = 0; var rt = new RenderTexture(W, HH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var o = new GameObject("get up camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 34; cam.nearClipPlane = 1.2f; cam.targetTexture = rt; cam.enabled = false;
            void Save() { if (sheet == null) return; sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "getups-" + page++ + ".jpg"), sheet.EncodeToJPG(85)); Destroy(sheet); sheet = null; row = 0; }
            var from = new List<(string name, string hold, string sub, string how)>(); foreach (var h in H.holds) if (h.Value.phase == "ground") from.Add((h.Key, h.Key, null, null));
            foreach (var h in H.holds.Keys) foreach (var (_, mv, _) in Grapple.Taught(st, h)) if (mv.hold.act == "submission" && H.holds[h].phase == "ground") from.Add((mv.id, h, mv.id, null)); foreach (var how in new[] { "straight", "upper", "hook_l", "hook_r", "over", "gut", "rib_l", "sweep", "leg_out", "push", "back" }) from.Add(("down " + how, null, null, how));
            var jumpy = new List<string>(); var bones = new[] { "Head", "Hips", "LeftFoot", "RightFoot", "LeftHand", "RightHand" }; var rigs = new[] { "head", "upperleg01.L", "foot.L", "foot.R", "wrist.L", "wrist.R" };
            // The same again of the pose, and of the body before anybody's been put clear of anybody: whose jump is it?
            var views = new[] { P, lad }.Select(f => ctx.world.Actors.First(x => x.fighter == f).human).ToArray(); var rig = views.Select(v => { var all = v.GetComponentsInChildren<Transform>(true); return rigs.Select(n => all.FirstOrDefault(t => t.name == n)).ToArray(); }).ToArray(); var pre = new Vector3[2, 6]; var preAt = new int[2];
            for (int w = 0; w < 2; w++) { int W1 = w; views[w].posed += () => { if (preAt[W1] == Time.frameCount) return; preAt[W1] = Time.frameCount; var b = HardGraft.Game.Look.PeopleBridge.Body(views[W1]); if (b != null) for (int k = 0; k < 6; k++) if (b.TryGetValue(bones[k], out var t) && t != null) pre[W1, k] = t.position; }; }
            var was2 = new Vector3[2, 2, 6]; var speed2 = new Vector3[2, 2, 6];
            foreach (var (name, hold, sub, how) in from)
            {
                if (bits.Length > 1 && !bits[1].Split('+').Contains(name.Split(' ').Last())) continue;
                foreach (var f in new[] { P, lad }) { f.grapple = null; f.vel = default; f.SetState("idle"); f.vitals.health = f.vitals.MaxHealth; f.vitals.stamina = f.vitals.MaxStamina; f.poise = f.stats.MaxPoise; f.pos.y = spot.y; }
                P.pos = P.prevPos = spot; P.fwd = ahead; float gap = hold == null ? 1.1f : 0.55f; lad.pos = lad.prevPos = new V3(spot.x + ahead.x * gap, spot.y, spot.z + ahead.z * gap); lad.fwd = ahead * -1; P.target = lad; lad.target = P; yield return null;
                if (hold != null)
                {
                    HardGraft.Game.Look.PeopleBridge.Solid?.Invoke(false); Grapple.Start(P, lad, "ground", 0, bus); if (P.grapple == null) continue; P.grapple.tie.hold = hold; yield return Secs(0.4f); HardGraft.Game.Look.PeopleBridge.Solid?.Invoke(true); yield return Secs(0.2f); if (P.grapple == null) continue;
                    if (sub != null) { var tie = P.grapple.tie; int n0 = tie.seq; var (button, mv, _) = Grapple.Taught(st, hold).First(x => x.move.id == sub); Grapple.Do(P, mv, ctx.world.Sim.frame, bus); string began = P.state + " " + (P.grapple?.tie.doing?.id ?? "-"); for (int w = 0; w < 200 && P.grapple != null && P.grapple.tie.sub == null; w++) yield return null; if (P.grapple?.tie.sub == null) { Say("  " + name + " never went on: " + began + " then " + P.state + "/" + lad.state + " " + (P.grapple == null ? "apart" : P.grapple.tie.hold + " " + P.grapple.tie.doing?.id) + " stamina " + P.vitals.stamina.ToString("0") + " frame " + ctx.world.Sim.frame); continue; } while (P.grapple != null && P.grapple.tie.sub != null) { P.grapple.tie.squeeze = Mathf.Min(100, P.grapple.tie.squeeze + 1.8f); if (P.grapple.tie.squeeze >= 100) break; yield return null; } }
                    else P.grapple.tie.under = 9999;
                }
                else { yield return Secs(0.5f); lad.hitSeq++; lad.lastHit = new LastHit { height = how == "gut" || how == "rib_l" ? "mid" : how == "sweep" ? "low" : "high", power = 1.2f, dir = how == "back" ? -1 : 1, how = how }; lad.EnterHitReaction("knockdown", 0); lad.falling = true; }
                if (sheet == null) sheet = new Texture2D(W * N, HH * ROWS, TextureFormat.RGB24, false); Say("  " + page + "/" + row + " up from " + name); See(); inBefore = inAfter = inMoved = 0; var was = new Vector3[2, 6]; var speed = new Vector3[2, 6]; int seen = 0, stageJumps = 0; float lastDt = 0.016f; var lastHip = new Vector3[2]; string worst = ""; float most = 0; float next = Time.time + 0.05f; const int SHOTS = 16; string states = "";
                for (int i = 0; i < SHOTS; i++)
                {
                    do
                    {
                        yield return null; yield return new WaitForEndOfFrame(); See(); seen++;
                        for (int w = 0; w < 2; w++) { var f = w == 0 ? P : lad; var b = HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == f).human); if (b == null) continue; for (int k = 0; k < 6; k++) { if (!b.TryGetValue(bones[k], out var t) || t == null) continue; var v = (t.position - was[w, k]) / Mathf.Max(0.001f, Time.deltaTime); float dt = Mathf.Max(Time.deltaTime, lastDt), hipJ = b.TryGetValue("Hips", out var hh) ? (hh.position - lastHip[w]).magnitude * 100 : 0, a = Mathf.Max(0, (v - speed[w, k]).magnitude * dt - 110 * dt * dt); was[w, k] = t.position; speed[w, k] = v; var parts = new float[2]; for (int q = 0; q < 2; q++) { var at2 = q == 0 ? rig[w][k] != null ? rig[w][k].position : default : pre[w, k]; var v2 = (at2 - was2[q, w, k]) / Mathf.Max(0.001f, Time.deltaTime); parts[q] = Mathf.Max(0, (v2 - speed2[q, w, k]).magnitude * dt - 110 * dt * dt) * 100; was2[q, w, k] = at2; speed2[q, w, k] = v2; } if (seen > 4 && a > 0.05f) stageJumps++; if (seen > 4 && a > most) { most = a; worst = (w == 0 ? "you " : "them ") + bones[k] + " " + f.state + " " + f.stateFrame + $" (pose {parts[0]:0}, body {parts[1]:0}, hips {hipJ:0}, {dt * 1000:0} ms)"; } } } lastDt = Time.deltaTime; for (int w = 0; w < 2; w++) { var b = HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == (w == 0 ? P : lad)).human); if (b != null && b.TryGetValue("Hips", out var hh)) lastHip[w] = hh.position; }
                    } while (Time.time < next); next += 0.15f; Meshes(); states += (P.state == "getup" ? "g" : P.state == "knockdown" ? "d" : P.state.Substring(0, 1).ToUpper()) + (lad.state == "getup" ? "g" : lad.state == "knockdown" ? "d" : lad.state.Substring(0, 1).ToUpper()) + " ";
                    var mid = (GameData.ToUnity(P.drawPos) + GameData.ToUnity(lad.drawPos)) * 0.5f + Vector3.up * 0.75f; var side = new Vector3(ahead.Right.x, 0, ahead.Right.z); if (Physics.Raycast(mid, side, 4.2f)) side = -side; o.transform.position = mid + side * 4.2f + Vector3.up * 0.9f; o.transform.LookAt(mid);
                    cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, HH), W * (i % N), HH * (ROWS - 1 - row - i / N)); RenderTexture.active = null;
                }
                if ((row += 2) >= ROWS) Save(); Told("up from " + name); Say($"      {states}; most sudden {most * 100:0} cm a frame, {worst}, {stageJumps} over 5; stood {P.DistTo(lad) * 100:0} apart"); if (most > 0.08f) jumpy.Add(name + " " + (most * 100).ToString("0") + " " + worst);
            }
            Save(); Time.captureDeltaTime = 0; cam.targetTexture = null; Destroy(o); Destroy(rt); P.grapple = null; lad.grapple = null; P.SetState("idle");
            Check("getting up: no joint further than a body's goes", broken.Count == 0, broken.Count + ": " + string.Join(", ", broken)); broken.Clear(); Check("getting up: nobody inside anybody", through.Count == 0, through.Count + " over; " + string.Join(", ", through)); Check("getting up: nothing jumps", jumpy.Count == 0, jumpy.Count + ": " + string.Join(", ", jumpy)); Out(lad);
        }

        /// <summary>A real fight, both of them at it: filmed a fifteenth of a second at a time, and watched for anything that jerks or stops dead between one move and the next.</summary>
        IEnumerator Flowing(string id)
        {
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var st = GameData.Combat.Style(id); P.primaryStyle = st; P.secondaryStyle = null; P.unlockSpecials = true; P.styleLevels = new Dictionary<string, int> { [id] = 5 }; var lad = Lad(1.4f); lad.primaryStyle = st; yield return Until(() => HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == lad).human) != null, 20); yield return Secs(0.6f);
            inWith = lad; through.Clear(); broken.Clear(); bent.Clear(); See(); Time.captureDeltaTime = 1 / 60f; const int W = 330, H = 270, C = 8, R = 6; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var o = new GameObject("flow camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 34; cam.nearClipPlane = 1.5f; cam.targetTexture = rt; cam.enabled = false; Vector3 way = Vector3.zero;
            var bones = new[] { "Head", "Hips", "LeftHand", "RightHand" }; var who = new[] { P, lad }; var was = new Vector3[2, 4]; var speed = new Vector3[2, 4]; int seen = 0, jerks = 0, moves = 0, last = P.moveSeq; float worst = 0; var bad = new List<string>(); var combo = new[] { Key.J, Key.J, Key.I, Key.K, Key.L, Key.None }; int step = 0, wait = 0; Key down = Key.None; var frozen = new int[2];
            for (int page = 0; page < 3; page++)
            {
                var sheet = new Texture2D(W * C, H * R, TextureFormat.RGB24, false);
                for (int n = 0; n < C * R * 4; n++)
                {
                    foreach (var f in who) { f.vitals.health = Mathf.Max(f.vitals.health, f.vitals.MaxHealth * 0.7f); f.vitals.stamina = f.vitals.MaxStamina; }
                    if (down != Key.None && wait == 8) { Release(down); down = Key.None; } if (wait-- <= 0) { down = combo[step++ % combo.Length]; if (down != Key.None) Press(down); wait = down == Key.None ? 24 : 11; }
                    if (P.DistTo(lad) > 1.25f) { P.fwd = P.DirTo(lad); ctx.world.cameraRig.yaw = Mathf.Atan2(P.fwd.x, P.fwd.z) * Mathf.Rad2Deg; Press(Key.W); } else Release(Key.W);
                    if (P.moveSeq != last) { last = P.moveSeq; moves++; }
                    yield return null; yield return new WaitForEndOfFrame(); See(); seen++;
                    for (int w = 0; w < 2; w++)
                    {
                        frozen[w] = who[w].hitstop > 0 ? 0 : frozen[w] + 1; var b = HardGraft.Game.Look.PeopleBridge.Body?.Invoke(ctx.world.Actors.First(x => x.fighter == who[w]).human); if (b == null) continue;
                        for (int k = 0; k < 4; k++) { if (!b.TryGetValue(bones[k], out var t) || t == null) continue; var v = t.position - was[w, k]; float a = (v - speed[w, k]).magnitude; was[w, k] = t.position; speed[w, k] = v; if (seen < 5 || frozen[w] < 3 || k > 1) continue; worst = Mathf.Max(worst, a); if (a > 0.11f) { jerks++; if (bad.Count < 14) bad.Add($"{(w == 0 ? "you" : "him")} {bones[k]} {a * 100:0} {who[w].state} {who[w].move?.data.id} {who[w].move?.frame ?? who[w].stateFrame}"); } }
                    }
                    if (n % 4 != 0) continue; Meshes(); int i = n / 4; var mid = (GameData.ToUnity(P.drawPos) + GameData.ToUnity(lad.drawPos)) * 0.5f + Vector3.up * 0.85f; var side = new Vector3(P.fwd.Right.x, 0, P.fwd.Right.z); if (way == Vector3.zero) way = side; way = Vector3.Slerp(way, Vector3.Dot(way, side) < 0 ? -side : side, 0.1f).normalized; if (Physics.Raycast(mid, way, 4.2f)) way = -way;
                    o.transform.position = mid + way * 4.2f + Vector3.up * 0.5f; o.transform.LookAt(mid); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), W * (i % C), H * (R - 1 - i / C)); RenderTexture.active = null;
                }
                sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "flow-" + id + "-" + page + ".jpg"), sheet.EncodeToJPG(85)); Destroy(sheet);
            }
            if (down != Key.None) Release(down); Release(Key.W); Time.captureDeltaTime = 0; cam.targetTexture = null; Destroy(o); Destroy(rt); Told("the whole fight");
            Say("  " + moves + " moves of yours in " + seen / 60 + " s; most sudden " + (worst * 100).ToString("0") + " cm in a frame"); Check(id + ": nothing jerks in a real fight", jerks <= 4, jerks + " times; " + string.Join(", ", bad)); Check(id + ": no joint further than a body's goes", broken.Count == 0, broken.Count + ": " + string.Join(", ", broken)); broken.Clear(); Check(id + ": nobody inside anybody", through.Count == 0, string.Join(", ", through)); Out(lad);
        }

        /// <summary>Eight pictures of you from the side, side by side.</summary>
        IEnumerator Strip(string name, float gap, Action go, float wait, bool front = false, Fighter with = null)
        {
            go?.Invoke(); if (wait > 0) yield return Secs(wait);
            int W = with != null ? 420 : 260; const int H = 400; float far = with != null ? 4.1f : 3.6f; var sheet = new Texture2D(W * 8, H, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var o = new GameObject("strip camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 34; cam.nearClipPlane = 2.6f; cam.targetTexture = rt; cam.enabled = false; float next = Time.time;
            for (int i = 0; i < 8; i++)
            {
                // Every frame of it's looked at, not only the ones that are photographed.
                while (Time.time < next) { yield return null; if (with == null || Time.time >= next) continue; yield return new WaitForEndOfFrame(); See(); Meshes(); }
                next += gap; yield return new WaitForEndOfFrame(); if (with != null) { See(); Meshes(); }
                var t = ctx.world.Actors.First(a => a.fighter == P).human.transform; var at = t.position + Vector3.up * 0.95f; var side = t.right; if (with != null) at = Vector3.Lerp(at, GameData.ToUnity(with.pos) + Vector3.up * 0.95f, 0.5f);
                if (front) side = t.forward; else if (Physics.Raycast(at, side, far)) side = -side;
                o.transform.position = at + side * far; o.transform.LookAt(at); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), W * i, 0); RenderTexture.active = null;
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "strip-" + name + ".jpg"), sheet.EncodeToJPG(85)); cam.targetTexture = null; Destroy(o); Destroy(rt); Destroy(sheet);
        }
    }
}
#endif
