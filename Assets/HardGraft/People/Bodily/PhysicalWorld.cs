using System.Collections.Generic;
using HardGraft.Game;
using HardGraft.Game.Look;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HardGraft.People
{
    /// <summary>
    /// Where people's physical bodies live: a physics scene of their own, so nothing in the town can feel them, with the walls and
    /// ground near them copied in. Runs once everybody's posed and clear of each other. Nobody's touched until something happens to
    /// them: a blow lands, they're shoved, they go down. The fight still decides what happens; this is how their body takes it.
    /// A prototype, off unless <see cref="PeopleBridge.Bodily"/> is set (OWN_PHYSICS_ENGINE.md).
    /// </summary>
    [DefaultExecutionOrder(660)]
    public sealed class PhysicalWorld : MonoBehaviour
    {
        sealed class One
        {
            public PhysicalBody body; public UmaBody of; public float since = 9, soft, kept; public readonly float[] low = new float[PhysicalBody.N]; public float mend = .45f;
            public Vector3 push; public bool down, rising; public float downFor, riseFor; public int hit; public float near; public float ground, going; public bool walk, stepping; public readonly float[] step = { 1, 1 }; public readonly Vector3[] from = new Vector3[2]; public readonly Quaternion[] fromTurn = new Quaternion[2]; public int last; public readonly Vector3[] stance = new Vector3[2], poseWas = new Vector3[2]; public float walked; public int trace;
        }
        static PhysicalWorld me; readonly Dictionary<UmaBody, One> all = new Dictionary<UmaBody, One>(); Scene scene; PhysicsScene physics; PhysicsMaterial skin; FightWorld world; EventBus bus;
        readonly List<SimEvent> landed = new List<SimEvent>(); readonly List<UmaBody> gone = new List<UmaBody>();
        const float STEP = 1 / 90f;
        /// <summary>What it took last frame, thousandths of a second, and for how many.</summary>
        static float ms; static int going;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            me = null; PeopleBridge.Bodily = false; PeopleBridge.Bodies = on => { PeopleBridge.Bodily = on; if (on && me == null) { var go = new GameObject("People's bodies"); DontDestroyOnLoad(go); me = go.AddComponent<PhysicalWorld>(); go.AddComponent<PhysicalUndo>(); } if (!on && me != null) { me.Clear(); Destroy(me.gameObject); me = null; } };
            PeopleBridge.Shoved = (who, impulse) => { if (me != null && me.Of(who) is One o) me.Shove(o, impulse); };
            PeopleBridge.Awake = (who, on) => { if (me != null && me.Of(who) is One o) { o.kept = on ? 1 : 0; if (on) { o.body.Wake(); o.since = 9; } } };
            PeopleBridge.BodyNow = who => me != null && me.Of(who) is One o ? (o.body.awake, o.body.awake ? o.body.Off(out _) : 0, o.body.awake ? o.body.Parted : 0, o.body.awake ? o.body.Going : 0) : (false, 0, 0, 0);
            PeopleBridge.BodyCost = () => (ms, going);
        }
        One Of(HumanRigView who) { foreach (var o in all.Values) if (o.of.rig == who) return o; return null; }

        void Scene_()
        {
            if (scene.IsValid() && physics.IsValid()) return; Clear(); scene = SceneManager.CreateScene("People's bodies " + Time.frameCount, new CreateSceneParameters(LocalPhysicsMode.Physics3D)); physics = scene.GetPhysicsScene();
            skin = new PhysicsMaterial { dynamicFriction = .75f, staticFriction = .85f, bounciness = 0, frictionCombine = PhysicsMaterialCombine.Maximum };
        }
        void Clear() { foreach (var o in all.Values) o.body.Gone(); all.Clear(); foreach (var m in mirrored.Values) if (m.copy != null) Destroy(m.copy.gameObject); mirrored.Clear(); if (bus != null) bus.Any -= Heard; bus = null; }
        void OnDestroy() => Clear();
        void Heard(SimEvent e) { if (e.Type == "hit:landed") landed.Add(e); }
        internal void Undo() { foreach (var o in all.Values) o.body.Restore(); }

        void LateUpdate()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) { foreach (var o in all.Values) o.body.Draw(); return; } Scene_();
            if (world == null) world = FindAnyObjectByType<FightWorld>(); if (world != null && world.Sim != null && world.Sim.bus != bus) { if (bus != null) bus.Any -= Heard; bus = world.Sim.bus; bus.Any += Heard; landed.Clear(); }
            gone.Clear(); foreach (var kv in all) if (kv.Key == null || !kv.Key.Ready || kv.Key.rig == null || !kv.Key.rig.gameObject.activeInHierarchy || kv.Key.rig.fighter == null) gone.Add(kv.Key); foreach (var g in gone) { all[g].body.Gone(); all.Remove(g); }
            foreach (var b in UmaContact.Everyone) { if (b == null || !b.Ready || b.rig == null || b.rig.fighter == null || b.rig.fighter.dog != null || !b.rig.gameObject.activeInHierarchy) continue; if (!all.TryGetValue(b, out var o)) { o = new One { of = b, body = new PhysicalBody(b, scene, skin) }; if (!o.body.Made) continue; all[b] = o; } o.body.Look(dt); }

            foreach (var e in landed) { One to = null, from = null; foreach (var o in all.Values) { if (o.of.rig.fighter == e.Other) to = o; if (o.of.rig.fighter == e.Fighter) from = o; } if (to != null && to.of.rig.fighter.grapple == null) Blow(to, from, e); } landed.Clear();

            going = 0; foreach (var o in all.Values)
            {
                var f = o.of.rig.fighter; bool flat = (f.state == "knockdown" || f.state == "ko") && f.grapple == null; if (flat && !o.down && !o.rising) Drop(o); if (!flat && o.down) { if (f.state == "getup") Rise(o); else o.down = false; }
                // Anybody who's got hold of somebody is posed to fit them: that's for later.
                if (f.grapple != null && o.body.awake && !o.down) { o.soft = 0; o.since = 9; }
                if (o.body.awake) { going++; State(o, f, dt); }
                if (o.of.rig.animator != null) o.of.rig.animator.bodily = true;
            }
            if (going > 0)
            {
                foreach (var o in all.Values) if (o.body.awake) Around(o);
                int n = Mathf.Clamp(Mathf.CeilToInt(dt / STEP - .01f), 1, 5); float s = dt / n; for (int k = 1; k <= n; k++) { foreach (var o in all.Values) if (o.body.awake) o.body.Drive((float)k / n, s); physics.Simulate(s); }
                foreach (var o in all.Values) if (o.body.awake) { if (PeopleBridge.Said != null && Time.frameCount % 5 == 0 && (o.rising || o.walk || o.trace > 0)) { o.trace = o.rising || o.walk ? 8 : o.trace - 1; string V(Vector3 p) => $"{(p.x - o.of.rig.transform.position.x) * 100:0},{p.y * 100:0},{(p.z - o.of.rig.transform.position.z) * 100:0}"; float off = o.body.Off(out int w); PeopleBridge.Said($"trace {f_(o)} {(o.rising ? "up" : o.walk ? "walk" : "-")} off {off * 100:0} {UmaBody.PieceBones[w]} show {o.body.show:0.0}; hips {V(o.body.at[0])} is {V(o.body.rb[0].position)}; left {V(o.body.at[13])} is {V(o.body.rb[13].position)} set {V(o.body.Planted(0))}; right {V(o.body.at[14])} is {V(o.body.rb[14].position)} set {V(o.body.Planted(1))}; toes down {(o.body.turn[13] * Vector3.forward).y:0.0} {(o.body.turn[14] * Vector3.forward).y:0.0}"); } After(o, dt); o.body.ground = o.ground; o.body.Draw(); }
            }
            ms = (float)clock.Elapsed.TotalMilliseconds;
        }

        // ------------------------------------------------------------ what happens to them
        static (int a, int b, float kg) Tool(string limb, string how) => how == "shove" || how == "push" ? (limb != null && limb.Contains("Foot") ? 13 : 7, limb != null && limb.Contains("Foot") ? 14 : 8, 11) : limb == null ? (7, 8, 3.6f) : limb.Contains("Foot") ? (13, 14, 6) : limb.Contains("nee") ? (11, 12, 9) : limb.Contains("lbow") ? (5, 6, 4) : limb.Contains("ead") && !limb.Contains("lead") ? (2, 2, 5) : (7, 8, 3.6f);
        void Blow(One o, One from, SimEvent e)
        {
            var f = o.of.rig.fighter; var hit = f.lastHit; if (hit == null || hit.blocked) return; var (a, b, kg) = Tool(e.Move?.limb, hit.how ?? ""); Vector3 toward, speed, at; var chest = o.body.at[1] + o.body.turn[1] * new Vector3(0, .25f, 0);
            toward = Vector3.ProjectOnPlane(from != null ? o.body.at[0] - from.body.at[0] : o.of.transform.forward * -hit.dir, Vector3.up).normalized; float up = hit.height == "high" ? o.body.at[2].y + .12f : hit.height == "mid" ? chest.y - .1f : o.body.at[11].y + .1f; var aim = new Vector3(chest.x, up, chest.z);
            if (from != null) { int w = (from.body.at[a] - aim).sqrMagnitude < (from.body.at[b] - aim).sqrMagnitude ? a : b; at = from.body.at[w]; if (w >= 7 && w <= 8) at += from.body.turn[w] * new Vector3(0, -.07f, 0); speed = from.body.quick[w]; } else { at = aim - toward * .2f; speed = toward * 5; }
            // Which way the fist was going as it got there, and never back out of them.
            float fast = Mathf.Clamp(speed.magnitude, 6, 9); var way = (speed.normalized + toward * .45f).normalized; float into = Vector3.Dot(way, toward); if (into < .25f) way = (way + toward * (.25f - into)).normalized;
            if (hit.how == "upper") way = (Vector3.up * .8f + toward * .5f).normalized; float j = kg * fast * (.5f + .7f * Mathf.Clamp01(hit.power)); int on = hit.height == "high" ? 2 : hit.height == "mid" ? (at.y > o.body.at[0].y + .1f ? 1 : 0) : Near(o, at, 9, 12);
            o.body.Wake(); var spot = o.body.Nearest(on, at); o.body.Knock(on, spot, way * j); if (on == 2) o.body.Knock(1, chest, way * j * .35f); Soften(o, on, Mathf.Clamp01((on == 2 ? .6f : .4f) + .6f * hit.power)); o.push = way * j; if (new Vector2(f.knock.x, f.knock.z).magnitude > 1.5f && on < 9) Walk(o); PeopleBridge.Said?.Invoke($"blow {e.Move?.id} {hit.how} on {UmaBody.PieceBones[on]}: {j:0} Ns, {fast:0.0} m/s, way {o.of.transform.InverseTransformDirection(way):0.00}");
        }
        static string f_(One o) => o.of.rig.fighter.state + " " + o.of.rig.fighter.stateFrame;
        static int Near(One o, Vector3 at, int from, int to) { int n = from; float d = 1e9f; for (int i = from; i <= to; i++) { float e = (o.body.Nearest(i, at) - at).sqrMagnitude; if (e < d) { d = e; n = i; } } return n; }

        /// <summary>Let go round where it landed, less the further off; feet stay where they're stood.</summary>
        void Soften(One o, int on, float much)
        {
            o.since = 0; o.stepping = false; o.going = 0; o.soft = much; o.mend = .28f + .2f * much; for (int i = 0; i < PhysicalBody.N; i++) { float w = i == on ? .02f : i == 0 ? .22f : i == 1 ? .05f : i == 2 ? .06f : i < 9 ? .05f : i < 11 ? .12f : i < 13 ? .2f : .97f; if (on >= 9) w = i == on || i == on + 2 && i < 13 ? .04f : i < 9 ? Mathf.Max(w, .25f) : w; o.low[i] = Mathf.Lerp(.75f, w, Mathf.Sqrt(much)); if (i >= 13) o.low[i] = .97f; }
        }

        /// <summary>Pushed bodily. How much it takes to stay up goes by how fast it leaves them going: a sway, a step or two, or down.</summary>
        void Shove(One o, Vector3 impulse)
        {
            var f = o.of.rig.fighter; var v = impulse / PhysicalBody.Weight; float s = new Vector2(v.x, v.z).magnitude; o.body.Wake(); var chest = o.body.at[1] + o.body.turn[1] * new Vector3(0, .25f, 0); o.body.Knock(1, o.body.Nearest(1, chest - impulse.normalized * .3f), impulse * .8f); o.body.Knock(0, o.body.at[0], impulse * .2f); Soften(o, 1, Mathf.Clamp01(.3f + s * .5f)); o.push = impulse;
            // Shoved hard enough, the whole of them goes and not just their chest: nothing holds their hips where they were.
            float all = Mathf.InverseLerp(STEPS * .7f, STEPS * 1.3f, s); foreach (var (i, w) in new[] { (0, .015f), (1, .015f), (9, .03f), (10, .03f), (11, .06f), (12, .06f) }) o.low[i] = Mathf.Lerp(o.low[i], w, all); if (all > 0) o.soft = Mathf.Min(o.soft, .45f);
            if (s > FALLS) { f.hitSeq++; var back = Vector3.Dot(v, o.of.transform.forward); f.lastHit = new LastHit { height = "mid", power = 1, dir = back > 0 ? -1 : 1, how = "shove" }; f.EnterHitReaction("knockdown", 0); f.falling = true; f.knock = new V2(v.x, v.z) * .5f; }
            else if (s > STEPS) { o.mend = .8f; o.stepping = true; o.going = s; Walk(o); }
        }
        const float STEPS = .7f, FALLS = 2.3f;

        // Sent backwards, a foot stays where it's stood until they've left it behind; then it's picked up and put down where they're going. One at a time.
        void Walk(One o) { if (o.walk || o.down || o.rising) return; o.walk = true; o.body.Root(); o.body.stepping = true; o.step[0] = o.step[1] = 1; o.walked = 0; var yaw = Quaternion.Inverse(Heading(o)); for (int k = 0; k < 2; k++) { o.stance[k] = yaw * Vector3.ProjectOnPlane(o.body.at[13 + k] - o.body.at[0], Vector3.up); o.poseWas[k] = o.body.at[13 + k]; } }
        static Quaternion Heading(One o) => Quaternion.LookRotation(Vector3.ProjectOnPlane(o.of.rig.transform.forward, Vector3.up), Vector3.up);
        void Feet(One o, Fighter f, float dt)
        {
            // A foot goes down where their weight will be over it: under the hips, and ahead by as far as they'd carry on. Stopped, the last steps are to where the pose is stood.
            const float TAKES = .18f, LIFT = .075f; var b = o.body; o.walked += dt; var v = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(b.rb[0].linearVelocity, Vector3.up), 2.6f); bool quiet = v.magnitude < .2f && o.since > .45f; var yaw = Heading(o); float y = o.of.rig.transform.position.y + o.of.AnkleUp; bool busy = o.step[0] < 1 || o.step[1] < 1; float far = 0; int which = -1;
            Vector3 Want(int k, float ahead) { if (quiet) return b.at[13 + k]; var p = b.rb[0].position + yaw * o.stance[k] + v * ahead; p.y = y; return p; } Quaternion Turn(int k) { if (quiet) return b.turn[13 + k]; var q = b.turn[13 + k]; return Quaternion.LookRotation(Vector3.ProjectOnPlane(q * Vector3.forward, Vector3.up), Vector3.up); }
            for (int k = 0; k < 2; k++)
            {
                if (o.step[k] >= 1) { float d = Vector3.ProjectOnPlane(Want(k, .12f) - b.Planted(k), Vector3.up).magnitude * (k == o.last ? .8f : 1); if (quiet && (b.at[13 + k] - o.poseWas[k]).magnitude > .15f * dt) d = 0; if (d > far) { far = d; which = k; } continue; }
                o.step[k] = Mathf.Min(1, o.step[k] + dt / TAKES); float t = o.step[k], go = Mathf.Clamp01((t - .14f) / .72f), s = go * go * (3 - 2 * go); var to = Want(k, .13f + TAKES * (1 - t)); var p = Vector3.Lerp(o.from[k], to, s); p.y += Mathf.Sin(t * Mathf.PI) * LIFT; var was = b.Planted(k); p = was + Vector3.ClampMagnitude(p - was, 7 * dt); if (t >= 1) p.y = to.y; b.Plant(k, p, Quaternion.Slerp(o.fromTurn[k], Turn(k), s));
            }
            if (!busy && which >= 0 && far > (quiet ? .02f : .11f)) { o.step[which] = 0; o.from[which] = b.Planted(which); o.fromTurn[which] = b.PlantedTurn(which); o.last = which; }
            else if (!busy && quiet && far <= .02f && (b.Planted(0) - b.at[13]).magnitude < .035f && (b.Planted(1) - b.at[14]).magnitude < .035f || o.walked > 3) { o.walk = false; b.rooted = b.stepping = false; } for (int k = 0; k < 2; k++) o.poseWas[k] = b.at[13 + k];
        }

        void Drop(One o)
        {
            o.down = true; o.rising = false; o.downFor = 0; bool fresh = !o.body.awake; o.body.Wake(); o.body.falling = true; o.body.Root(); o.body.stepping = false; o.walk = false; o.since = 9; var f = o.of.rig.fighter; var way = Vector3.ProjectOnPlane(o.push, Vector3.up); if (way.sqrMagnitude < .01f) way = o.of.transform.forward * -(f.lastHit?.dir ?? 1); way.Normalize();
            // The blow's already in the piece it hit: the rest of them goes over after it.
            float hard = .9f + .7f * (f.lastHit?.power ?? .6f); float foot = o.ground; for (int i = 0; i < PhysicalBody.N; i++) { var r = o.body.rb[i]; float h = Mathf.Clamp(r.worldCenterOfMass.y - o.of.rig.transform.position.y, 0, 1.7f); r.linearVelocity += way * Mathf.Max(0, hard * h - Vector3.Dot(r.linearVelocity, way)); var over = Vector3.Cross(Vector3.up, way); r.angularVelocity += over * Mathf.Max(0, hard * (i < 9 ? 1 : .4f) - Vector3.Dot(r.angularVelocity, over)); }
            f.vel = default; f.knock = default; _ = fresh; _ = foot;
        }

        /// <summary>Onto their feet again, from wherever they've ended up and whichever way up.</summary>
        void Rise(One o) { Settle(o); o.down = false; o.rising = true; o.riseFor = 0; }
        void Settle(One o)
        {
            var f = o.of.rig.fighter; var hips = o.body.rb[0]; var ribs = o.body.rb[1]; bool front = (ribs.rotation * Vector3.forward).y + (hips.rotation * Vector3.forward).y < 0; var along = Vector3.ProjectOnPlane(o.body.rb[2].position - hips.position, Vector3.up).normalized; var face = front ? along : -along;
            if (f.laid != null && f.laid.seq == "bodily" && f.laid.front == front) return; f.fwd = new V2(face.x, face.z); f.laid = new Laid { seq = "bodily", flat = true, front = front, left = 0 };
        }

        void State(One o, Fighter f, float dt)
        {
            var b = o.body; o.since += dt;
            if (o.down)
            {
                o.downFor += dt; bool cold = f.state == "ko"; b.Knot(o.downFor > .15f); b.muscle = Mathf.Lerp(cold ? .3f : .5f, cold ? .02f : .12f, o.downFor / (cold ? .25f : .5f)); b.legs = Mathf.Lerp(.25f, .6f, (o.downFor - .35f) / .3f); float feet = Mathf.Lerp(.9f, 0, (o.downFor - .08f) / .22f); if (feet <= 0) b.rooted = false; for (int i = 0; i < PhysicalBody.N; i++) { b.pin[i] = i >= 13 ? feet : 0; b.rb[i].linearDamping = o.downFor > .45f ? 2.5f : .1f; b.rb[i].angularDamping = o.downFor > .45f ? 5 : .5f; } b.show = 1;
                // The fight knows them by where they're lying.
                var hips = b.rb[0].position; f.pos.x = f.prevPos.x = hips.x; f.pos.z = f.prevPos.z = hips.z; if (!cold && f.state == "knockdown" && f.stateDuration - f.stateFrame < 27) Settle(o);
                float left = (f.stateDuration - f.stateFrame) / 60f; if (!cold && f.state == "knockdown" && left < .22f) Gather(o, .22f - left);
                return;
            }
            if (o.rising) { if (o.riseFor == 0) for (int i = 0; i < PhysicalBody.N; i++) { b.rb[i].linearDamping = 0; b.rb[i].angularDamping = .05f; } o.riseFor += dt; b.top = 4; b.Most = 3.3f; b.legs = 1; b.rooted = false; Gather(o, .22f + o.riseFor); b.Knot(false); if (o.riseFor > 1 && b.Off(out _) < .03f) { o.rising = false; b.falling = false; o.since = 9; b.Most = 30; } if (f.state != "getup" && f.state != "knockdown" && o.riseFor > 1.6f) { o.rising = false; b.falling = false; o.since = 9; b.Most = 30; } return; }
            if (o.kept > 0) { for (int i = 0; i < PhysicalBody.N; i++) b.pin[i] = 1; b.show = 1; return; }
            float t = Mathf.Clamp01((o.since - .07f) / o.mend), on = t * t * (3 - 2 * t); b.top = 25; b.falling = false; for (int i = 0; i < PhysicalBody.N; i++) b.pin[i] = o.soft > 0 && o.since < 9 ? Mathf.Lerp(o.low[i], 1, on) : 1; b.muscle = o.soft > 0 && o.since < 9 ? Mathf.Lerp(Mathf.Lerp(.8f, .22f, o.soft), 1, on) : 1;
            if (t >= 1) { b.show = Mathf.MoveTowards(b.show, 0, dt / .2f); if (o.walk) b.show = 1; if (b.show <= 0) { b.Sleep(); o.soft = 0; } } else b.show = 1; if (o.walk) { Feet(o, f, dt); if (o.walk) for (int i = 9; i < 15; i++) b.pin[i] = i < 13 ? .8f : .97f; }
        }
        static void Gather(One o, float so) { float k = Mathf.Clamp01(so / .75f); k = k * k * (3 - 2 * k); for (int i = 0; i < PhysicalBody.N; i++) o.body.pin[i] = k; o.body.muscle = Mathf.Lerp(.12f, 1, so / .4f); o.body.top = 4; }

        void After(One o, float dt)
        {
            var f = o.of.rig.fighter; if (o.down || o.rising || o.kept > 0 || f.grapple != null) return;
            // Carried off their feet's middle: their feet go after them, and that's a step.
            var gap = Vector3.ProjectOnPlane(o.body.rb[0].position - o.body.at[0], Vector3.up); if (o.stepping && o.since < o.mend && gap.magnitude > .02f) { var v = Vector3.ClampMagnitude(gap * 5, 1.2f) + Vector3.ProjectOnPlane(o.push, Vector3.up).normalized * (o.going * Mathf.Clamp01(1 - o.since / .5f)); f.knock = new V2(v.x, v.z); }
        }

        // ------------------------------------------------------------ what's round them
        sealed class Mirror { public Collider real, copy; public int used; }
        readonly Dictionary<Collider, Mirror> mirrored = new Dictionary<Collider, Mirror>(); static readonly Collider[] found = new Collider[64]; readonly List<Collider> old = new List<Collider>();
        void Around(One o)
        {
            o.near -= Time.deltaTime; if (o.near > 0) return; o.near = .2f; var c = o.body.rb[0].position; int n = Physics.defaultPhysicsScene.OverlapSphere(c, 2.2f, found, ~0, QueryTriggerInteraction.Ignore); bool ground = Physics.defaultPhysicsScene.Raycast(c + Vector3.up * .3f, Vector3.down, out var under, 3, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var r = found[i]; if (r is CharacterController || r.attachedRigidbody != null && !r.attachedRigidbody.isKinematic || r.GetComponentInParent<UmaBody>() != null || r.GetComponentInParent<HumanRigView>() != null) continue; if (!mirrored.TryGetValue(r, out var m)) { m = new Mirror { real = r, copy = Copy(r) }; mirrored[r] = m; } m.used = Time.frameCount; }
            old.Clear(); foreach (var kv in mirrored) if (kv.Key == null || kv.Value.used < Time.frameCount - 900) old.Add(kv.Key); foreach (var k in old) { if (mirrored[k].copy != null) Destroy(mirrored[k].copy.gameObject); mirrored.Remove(k); }
            o.ground = ground ? under.point.y : o.of.rig.transform.position.y; if (!ground && floor == null) { var g = new GameObject("floor"); SceneManager.MoveGameObjectToScene(g, scene); floor = g.AddComponent<BoxCollider>(); floor.size = new Vector3(6, 2, 6); floor.sharedMaterial = skin; } if (!ground) floor.transform.position = new Vector3(c.x, o.ground - 1, c.z);
        }
        BoxCollider floor;
        Collider Copy(Collider r)
        {
            var g = new GameObject("copy of " + r.name); SceneManager.MoveGameObjectToScene(g, scene); g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.lossyScale; Collider c = null;
            if (r is BoxCollider b) { var k = g.AddComponent<BoxCollider>(); k.center = b.center; k.size = b.size; c = k; } else if (r is SphereCollider s) { var k = g.AddComponent<SphereCollider>(); k.center = s.center; k.radius = s.radius; c = k; } else if (r is CapsuleCollider p) { var k = g.AddComponent<CapsuleCollider>(); k.center = p.center; k.radius = p.radius; k.height = p.height; k.direction = p.direction; c = k; }
            else if (r is MeshCollider m && m.sharedMesh != null) { var k = g.AddComponent<MeshCollider>(); k.convex = m.convex; k.sharedMesh = m.sharedMesh; c = k; } else if (r is TerrainCollider t) { var k = g.AddComponent<TerrainCollider>(); k.terrainData = t.terrainData; c = k; } if (c != null) c.sharedMaterial = skin; return c;
        }
    }

    /// <summary>Before anybody's posed again, their bones go back to where the pose left them.</summary>
    /// (First thing in the frame: somebody built again is measured in between, and measured lying down they'd stand in the ground ever after.)
    [DefaultExecutionOrder(-32000)]
    public sealed class PhysicalUndo : MonoBehaviour { PhysicalWorld of; void Update() { if (of == null) of = GetComponent<PhysicalWorld>(); if (of != null) of.Undo(); } }
}
