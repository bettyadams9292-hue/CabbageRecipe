using System.Collections.Generic;
using HardGraft.Anim;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Passers-by: the web game's own people (CharacterLibrary.others) strolling the pavements round the player, so the
    /// open world never feels empty. They are drawn and animated like the fighters (HumanRigView and the ported
    /// animator, which plays the captured walk for a neutral fighter that is moving) but they are never added to the
    /// simulation, so the fight sim and the lads' brains don't see them: this component moves them itself.
    ///
    /// A walker follows one pavement line from BrackWorld.PavementLines at its own pace, a little to one side of it,
    /// stops now and then, turns back or crosses to the next pavement at the end of its line, and steps round the
    /// player, the others and the street furniture. Only a ring round the player is peopled: walkers who fall too far
    /// behind are removed and new ones appear further off, out of the camera's way.
    /// </summary>
    public sealed class TownFolk : MonoBehaviour
    {
        public FightWorld fight;
        public BrackWorld world;
        public CharacterLibrary characters;

        [Tooltip("How many people walk round the player at once.")]
        public int count = 24;
        [Tooltip("Walkers further than this from the player are removed.")]
        public float dropRadius = 150f;
        [Tooltip("New walkers appear between these distances from the player (out of the camera's way, inside the streamed town).")]
        public float spawnNear = 25f, spawnFar = 100f;
        [Tooltip("Nobody ever appears closer than this.")]
        public float spawnNever = 15f;
        [Tooltip("Furniture that walkers step round (lamp posts, trees, bins); the fight world's solid layers if empty.")]
        public LayerMask obstacles = 0;
        [Tooltip("Metres cut off each end of a pavement line, so nobody walks out to the middle of the junction it ends in.")]
        public float junctionCut = 8f;

        /// <summary>A pavement line with its running length, so a walker can be placed by distance along it.</summary>
        sealed class Path
        {
            public readonly Vector3[] pts;
            public readonly float[] cum;
            public float Length => cum[cum.Length - 1];

            public Path(List<Vector3> line)
            {
                pts = line.ToArray();
                cum = new float[pts.Length];
                for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Flat(pts[i] - pts[i - 1]).magnitude;
            }

            /// <summary>
            /// The line without its last few metres at either end. A road's pavement line runs on to the road's end
            /// point, which at a junction is the middle of the other road: cut back, people stop at the kerb (and
            /// cross from there) rather than strolling out into the carriageway.
            /// </summary>
            public Path Trimmed(float cut)
            {
                cut = Mathf.Min(cut, Length * 0.3f);
                var line = new List<Vector3>();
                At(cut, out var a, out _);
                line.Add(a);
                for (int i = 1; i < pts.Length - 1; i++) if (cum[i] > cut && cum[i] < Length - cut) line.Add(pts[i]);
                At(Length - cut, out var b, out _);
                line.Add(b);
                return new Path(line);
            }

            /// <summary>The point at distance s along the line and the way the line runs there.</summary>
            public void At(float s, out Vector3 p, out Vector3 dir)
            {
                s = Mathf.Clamp(s, 0, Length);
                int i = 1;
                while (i < pts.Length - 1 && cum[i] < s) i++;
                float seg = cum[i] - cum[i - 1];
                float t = seg > 1e-4f ? (s - cum[i - 1]) / seg : 0;
                p = Vector3.Lerp(pts[i - 1], pts[i], t);
                dir = Flat(pts[i] - pts[i - 1]);
                dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;
            }
        }

        sealed class Walker
        {
            public Fighter f;
            public HumanRigView view;
            public Path path;
            public float s;            // distance along the path
            public int dir;            // +1 with the line, −1 against it
            public float speed;        // m/s, this person's own pace
            public float lane;         // where on the pavement they like to walk (± from the line)
            public float avoid;        // current sidestep, eased
            public float pause;        // seconds left standing
            public float nextStop;     // seconds until the next idle stop
            public Vector3 at;         // where they are (y = 0)
            public Vector3? crossTo;   // walking straight over to the next pavement
            public Path crossPath;
            public float crossS;
            public int crossDir;
            public float slack;        // dt saved up while far away and animated less often
            public float lastFurniture; // the sidestep round furniture found by the last probe
            public System.Random rng;
        }

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Path> paths = new List<Path>();
        readonly Collider[] hits = new Collider[8];
        Vector3 queriedAt;
        bool queried;
        int nextId = 50000;
        int frame;

        /// <summary>The people walking now (for tools and tests).</summary>
        public int Count => walkers.Count;

        void Start()
        {
            if (fight == null) fight = GetComponent<FightWorld>();
            if (world == null) world = GetComponent<BrackWorld>();
            if (characters == null) characters = GetComponent<CharacterLibrary>();
        }

        void Update()
        {
            if (fight == null || fight.Player == null) return;
            var p = fight.Player.pos;
            Step(new Vector3(p.x, 0, p.z), Time.deltaTime, Time.time);
        }

        void OnDisable() => Clear();

        /// <summary>
        /// Advance every walker by dt round a player at playerPos: drop the ones left behind, add new ones, move and
        /// pose them. Update calls it in play; tools can call it in edit mode to step the town by hand.
        /// </summary>
        public void Step(Vector3 playerPos, float dt, float time)
        {
            if (world == null || !world.Ready || characters == null || characters.others.Length == 0) return;
            EnsureMocap();
            frame++;
            playerPos.y = 0;
            // Pavements change only when the player has gone a fair way: the query walks every road in the town.
            if (!queried || Flat(playerPos - queriedAt).sqrMagnitude > 20f * 20f) Refresh(playerPos);

            for (int i = walkers.Count - 1; i >= 0; i--)
                if (Flat(walkers[i].at - playerPos).sqrMagnitude > dropRadius * dropRadius) Remove(i);
            // A couple a frame at most, so a refill never stalls a frame building characters.
            for (int n = 0; n < 2 && walkers.Count < count; n++)
                if (!Spawn(playerPos)) break;

            foreach (var w in walkers) Move(w, playerPos, dt);
            foreach (var w in walkers)
            {
                // Far off, a person is a few pixels high: pose them every third frame (staggered) and let the
                // animator see the whole time that passed, so their walk keeps its pace.
                w.slack += dt;
                bool far = Flat(w.at - playerPos).sqrMagnitude > 60f * 60f;
                if (far && (frame + w.f.id) % 3 != 0) continue;
                w.view.Render(w.slack, time, 0);
                w.slack = 0;
            }
        }

        /// <summary>Remove everyone (their characters are destroyed).</summary>
        public void Clear()
        {
            for (int i = walkers.Count - 1; i >= 0; i--) Remove(i);
            paths.Clear();
            queried = false;
        }

        void Refresh(Vector3 playerPos)
        {
            paths.Clear();
            // A little past the drop radius, so the lines walkers are on don't end just where they're still seen.
            foreach (var line in world.PavementLines(playerPos, dropRadius + 30f))
            {
                var path = new Path(line).Trimmed(junctionCut);
                if (path.Length > 4f) paths.Add(path);
            }
            queriedAt = playerPos;
            queried = true;
        }

        /// <summary>The capture files the walk comes from; FightWorld loads them in play, a tool in edit mode may not have.</summary>
        static void EnsureMocap()
        {
            if (Mocap.Clip("walk") != null) return;
            foreach (var n in new[] { "ara_mocap", "rokoko_mocap", "mixamo_mocap", "ual_mocap" })
            {
                var t = Resources.Load<TextAsset>("Anim/" + n);
                if (t != null) Mocap.Register(t.text);
            }
            Mocap.RokokoReady = Mocap.Clip("rk_guard_a") != null;
            Mocap.UalReady = Mocap.Clip("ual_idle") != null;
        }

        bool Spawn(Vector3 playerPos)
        {
            if (paths.Count == 0) return false;
            float total = 0;
            foreach (var p in paths) total += p.Length;
            var rng = new System.Random(nextId * 7919 + 17);
            // Somewhere out of the camera's way if possible; failing that anywhere not right under it.
            for (int attempt = 0; attempt < 24; attempt++)
            {
                bool strict = attempt < 16;
                float pick = (float)rng.NextDouble() * total;
                Path path = paths[paths.Count - 1];
                foreach (var p in paths) { if (pick < p.Length) { path = p; break; } pick -= p.Length; }
                float s = (float)rng.NextDouble() * path.Length;
                path.At(s, out var at, out var tangent);
                float d = Flat(at - playerPos).magnitude;
                if (d < spawnNever || d > dropRadius - 20f) continue;
                if (strict && (d < spawnNear || d > spawnFar)) continue;
                if (Crowded(at, 2f)) continue;
                return Make(path, s, at, tangent, rng);
            }
            return false;
        }

        bool Make(Path path, float s, Vector3 at, Vector3 tangent, System.Random rng)
        {
            int id = nextId++;
            var look = characters.ForOther(id);
            if (look == null || !look.Valid) return false;
            int dir = rng.NextDouble() < 0.5 ? 1 : -1;
            var heading = tangent * dir;
            var w = new Walker
            {
                path = path, s = s, dir = dir, rng = rng,
                speed = 1.1f + 0.5f * (float)rng.NextDouble(),
                lane = ((float)rng.NextDouble() * 2 - 1) * 0.4f,
                nextStop = 12f + 30f * (float)rng.NextDouble(),
            };
            w.at = at + Side(tangent) * w.lane;
            var f = new Fighter(new FighterConfig
            {
                id = id, name = "Passer-by " + id, team = "neutral",
                attributes = Attributes.All(4), level = 1,
                style = GameData.Combat.Style("street"),
                x = w.at.x, z = w.at.z, yaw = Mathf.Atan2(heading.x, heading.z),
            });
            f.state = "walk";
            w.f = f;
            w.view = HumanRigView.Create(f, look.prefab, look.info.text);
            w.view.transform.SetParent(transform, true);
            walkers.Add(w);
            return true;
        }

        void Remove(int i)
        {
            var w = walkers[i];
            if (w.view != null)
            {
                if (Application.isPlaying) Destroy(w.view.gameObject);
                else DestroyImmediate(w.view.gameObject);
            }
            walkers.RemoveAt(i);
        }

        void Move(Walker w, Vector3 playerPos, float dt)
        {
            Vector3 heading;
            Vector3 lineAt;
            if (w.pause > 0)
            {
                w.pause -= dt;
                Place(w, w.at, Vector3.zero, "idle");
                return;
            }
            if (w.crossTo.HasValue)
            {
                // Over to the next pavement in a straight line, then on along it.
                var to = w.crossTo.Value;
                var d = Flat(to - w.at);
                float stepLen = w.speed * dt;
                if (d.magnitude <= stepLen)
                {
                    w.path = w.crossPath; w.s = w.crossS; w.dir = w.crossDir; w.crossTo = null;
                    Place(w, to, d, "walk");
                    return;
                }
                heading = d.normalized;
                Place(w, w.at + heading * stepLen, heading, "walk");
                return;
            }

            w.nextStop -= dt;
            if (w.nextStop <= 0)
            {
                // Stop a moment, as people do: to look round, check a phone.
                w.pause = 1.2f + 2.5f * (float)w.rng.NextDouble();
                w.nextStop = 15f + 35f * (float)w.rng.NextDouble();
                w.f.ambientPose = w.rng.NextDouble() < 0.5 ? "browse" : null;
            }

            // Give way: slow behind someone in the way, and step aside from them.
            float pace = w.speed;
            w.path.At(w.s, out lineAt, out var tangent);
            heading = tangent * w.dir;
            var side = Side(tangent);
            float wantAvoid = 0;
            void Shy(Vector3 other, float reach, float push)
            {
                var rel = Flat(other - w.at);
                float dist = rel.magnitude;
                if (dist > reach || dist < 1e-4f) return;
                float ahead = Vector3.Dot(rel, heading);
                if (ahead < -0.3f) return;
                float lateral = Vector3.Dot(rel, side);
                // Step to whichever side of them is clearer (with the line's own side breaking a tie).
                wantAvoid -= (lateral >= 0 ? 1 : -1) * push * (1 - dist / reach);
                if (ahead > 0 && Mathf.Abs(lateral) < 0.5f && dist < 0.9f) pace *= 0.4f;
            }
            Shy(playerPos, 1.6f, 0.9f);
            foreach (var o in walkers) if (o != w) Shy(o.at, 1.2f, 0.7f);
            ShyFurniture(w, heading, side, ref wantAvoid);
            w.avoid = Mathf.MoveTowards(w.avoid, Mathf.Clamp(wantAvoid, -1f, 1f), 1.2f * dt);

            w.s += w.dir * pace * dt;
            if (w.s <= 0 || w.s >= w.path.Length)
            {
                w.s = Mathf.Clamp(w.s, 0, w.path.Length);
                EndOfLine(w);
            }
            w.path.At(w.s, out lineAt, out tangent);
            float offset = Mathf.Clamp(w.lane + w.avoid, -1.1f, 1.1f);
            var next = lineAt + Side(tangent) * offset;
            Place(w, next, Flat(next - w.at), w.pause > 0 ? "idle" : "walk");
        }

        /// <summary>At the end of a pavement: half the time cross to another one that starts near here, else turn back after a pause.</summary>
        void EndOfLine(Walker w)
        {
            w.path.At(w.s, out var end, out _);
            if (w.rng.NextDouble() < 0.6)
            {
                // The nearest pavement end over the junction (lines are cut back from it, so it is a road's width
                // or so away), as long as nothing solid stands between: never through a house to the street behind.
                Path best = null; float bestS = 0; float bestD = 20f;
                int mask = SolidMask;
                foreach (var p in paths)
                {
                    if (p == w.path) continue;
                    for (int e = 0; e < 2; e++)
                    {
                        var q = e == 0 ? p.pts[0] : p.pts[p.pts.Length - 1];
                        float d = Flat(q - end).magnitude;
                        if (d < 1f || d >= bestD) continue;
                        if (Physics.Linecast(end + Vector3.up, q + Vector3.up, mask, QueryTriggerInteraction.Ignore)) continue;
                        bestD = d; best = p; bestS = e == 0 ? 0 : p.Length;
                    }
                }
                if (best != null)
                {
                    best.At(bestS, out var start, out var t);
                    w.crossPath = best; w.crossS = bestS; w.crossDir = bestS == 0 ? 1 : -1;
                    w.crossTo = start + Side(t) * w.lane;
                    return;
                }
            }
            w.dir = -w.dir;
            w.pause = 1f + (float)w.rng.NextDouble();
            w.f.ambientPose = null;
        }

        /// <summary>Lamp posts, trees and bins stand on the footway: lean round whatever is just ahead.</summary>
        void ShyFurniture(Walker w, Vector3 heading, Vector3 side, ref float wantAvoid)
        {
            // Only every few frames each (staggered): furniture doesn't move.
            if ((frame + w.f.id) % 4 != 0) { wantAvoid += w.lastFurniture; return; }
            w.lastFurniture = 0;
            int mask = SolidMask;
            var probe = w.at + heading * 1.2f + Vector3.up * 0.9f;
            int n = Physics.OverlapSphereNonAlloc(probe, 0.75f, hits, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c == null || c.transform.IsChildOf(w.view.transform)) continue;
                // Something big (a wall, a car) is no lamp post: the pavement line already keeps clear of those.
                var size = c.bounds.size;
                if (size.x > 2.5f || size.z > 2.5f) continue;
                float lateral = Vector3.Dot(Flat(c.bounds.center - w.at), side);
                w.lastFurniture -= (lateral >= 0 ? 1 : -1) * 0.8f;
            }
            wantAvoid += w.lastFurniture;
        }

        /// <summary>Put the walker's fighter at a point; the animator reads the move to set the walk's pace and facing.</summary>
        static void Place(Walker w, Vector3 to, Vector3 moved, string state)
        {
            to.y = 0;
            w.at = to;
            var v = new V3(to.x, 0, to.z);
            // pos and prevPos alike, so the animator's sim-step interpolation leaves the drawn position exactly here.
            w.f.pos = v; w.f.prevPos = v; w.f.drawPos = v;
            w.f.state = state;
            if (state == "walk") w.f.ambientPose = null;
            if (moved.sqrMagnitude > 1e-8f)
            {
                var h = moved.normalized;
                w.f.fwd = new V2(h.x, h.z);
            }
        }

        int SolidMask => obstacles != 0 ? obstacles.value : fight != null ? fight.solid.value : 1;

        bool Crowded(Vector3 at, float r)
        {
            foreach (var w in walkers) if (Flat(w.at - at).sqrMagnitude < r * r) return true;
            return false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        /// <summary>Left of the way the line runs (the side PavementLines' own offsets are measured on).</summary>
        static Vector3 Side(Vector3 tangent) => Vector3.Cross(Vector3.up, tangent).normalized;
    }
}
