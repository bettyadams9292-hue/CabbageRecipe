using HardGraft.Anim;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HardGraft.People
{
    /// <summary>
    /// Somebody's body as weights on joints, out of Unity's own rigidbodies. Asleep it's nothing: they're drawn just as they were posed.
    /// Woken by a blow, a shove or a fall it starts exactly where the pose has them, and as fast; from there it's pulled back to the
    /// pose by how firmly each piece is held (<see cref="pin"/>) and how hard the muscles work (<see cref="muscle"/>).
    /// </summary>
    internal sealed class PhysicalBody
    {
        public const int N = 15, Pelvis = 0, Chest = 1, Head = 2, ArmL = 3, ForeL = 5, HandL = 7, ThighL = 9, ShinL = 11, FootL = 13;
        static readonly int[] Up = { -1, 0, 1, 1, 1, 3, 4, 5, 6, 0, 0, 9, 10, 11, 12 };
        static readonly float[] Kg = { 13, 24, 5.5f, 2.2f, 2.2f, 1.4f, 1.4f, .6f, .6f, 8, 8, 3.6f, 3.6f, 1, 1 };
        public const float Weight = 76.1f;

        public readonly UmaBody of; public readonly Rigidbody[] rb = new Rigidbody[N]; readonly ConfigurableJoint[] joint = new ConfigurableJoint[N]; readonly Collider[][] solid = new Collider[N][];
        readonly Transform[] bone = new Transform[N], pivot = new Transform[N]; readonly Quaternion[] off = new Quaternion[N];
        readonly Transform low, mid, ribs, skull; readonly Transform[] toe = new Transform[2]; readonly Quaternion[] toeFlat = new Quaternion[2];
        // Where each piece hangs on the one before, and what's in the middle of the back and the head, as they're bent. Going down it keeps the shape it had: only its weight moves it.
        readonly Vector3[] rel = new Vector3[N]; Vector3 midRel, ribsRel, skullRel, skullWas; readonly CapsuleCollider[] slab = new CapsuleCollider[3], face = new CapsuleCollider[2]; readonly Vector3[] slabAt = new Vector3[3], faceAt = new Vector3[2];
        void Shape(float dt)
        {
            float go = falling ? .25f * dt : 9; Vector3 To(Vector3 a, Vector3 b) => Vector3.MoveTowards(a, b, go); for (int i = 1; i < N; i++) rel[i] = To(rel[i], Quaternion.Inverse(turn[Up[i]]) * (at[i] - at[Up[i]]));
            var c = Quaternion.Inverse(turn[Chest]); midRel = To(midRel, c * (mid.position - at[Chest])); ribsRel = To(ribsRel, c * (ribs.position - at[Chest])); skullRel = To(skullRel, Quaternion.Inverse(turn[Head]) * (skull.position - at[Head])); if (!awake) return;
            for (int i = 0; i < 3; i++) slab[i].center = midRel + slabAt[i]; for (int i = 0; i < 2; i++) face[i].center = faceAt[i] + skullRel - skullWas;
        }
        /// <summary>Where the pose has each piece: now, and the frame before.</summary>
        public readonly Vector3[] at = new Vector3[N], was = new Vector3[N]; public readonly Quaternion[] turn = new Quaternion[N], turned = new Quaternion[N]; int seen = -9; float took = 1 / 60f;
        public readonly float[] pin = new float[N]; public float muscle = 1, top = 25;
        /// <summary>How hard the legs work against the rest (they buckle first), and where the feet were stood when it happened: they're held there, whatever the pose does.</summary>
        public float legs = 1; public bool rooted; readonly Vector3[] root2 = new Vector3[2]; readonly Quaternion[] rootTurn = new Quaternion[2];
        public void Plant(int k, Vector3 p, Quaternion q) { root2[k] = p; rootTurn[k] = q; } public Vector3 Planted(int k) => root2[k]; public Quaternion PlantedTurn(int k) => rootTurn[k];
        /// <summary>Stepping: the legs go where the planted feet need them, not where the pose has them.</summary>
        public bool stepping; readonly Vector3[] legAt = new Vector3[N]; readonly Quaternion[] legTurn = new Quaternion[N];
        void Legs()
        {
            for (int k = 0; k < 2; k++)
            {
                int th = ThighL + k, sh = ShinL + k, ft = FootL + k; var hip = rb[0].position + rb[0].rotation * rel[th]; float a = rel[sh].magnitude, b = rel[ft].magnitude; var to = root2[k] - hip; float d = Mathf.Clamp(to.magnitude, .3f, (a + b) * .998f); var dir = to.normalized;
                var fwd = Vector3.Slerp(rootTurn[k] * Vector3.forward, rb[0].rotation * Vector3.forward, .5f); float along = (a * a - b * b + d * d) / (2 * d), out_ = Mathf.Sqrt(Mathf.Max(0, a * a - along * along)); var knee = hip + dir * along + Vector3.ProjectOnPlane(fwd, dir).normalized * out_; var ankle = hip + dir * d;
                Quaternion Point(Vector3 down, Vector3 r) { var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, down), -down); return Quaternion.FromToRotation(q * r.normalized, down) * q; }
                legAt[th] = hip; legTurn[th] = Point((knee - hip).normalized, rel[sh]); legAt[sh] = knee; legTurn[sh] = Point((ankle - knee).normalized, rel[ft]); legAt[ft] = root2[k]; legTurn[ft] = rootTurn[k];
            }
        }
        public float Most { set { foreach (var r in rb) { r.maxLinearVelocity = value; r.maxAngularVelocity = value < 10 ? 10 : 40; } } }
        public void Root() { rooted = true; for (int k = 0; k < 2; k++) { root2[k] = rb[FootL + k].position; rootTurn[k] = rb[FootL + k].rotation; } }
        /// <summary>How much of what's drawn is this and not the pose.</summary>
        public float show; public bool awake, falling; readonly GameObject root;

        public PhysicalBody(UmaBody of, Scene scene, PhysicsMaterial skin)
        {
            this.of = of; if (!of.Pieces(bone, pivot, off)) return; low = of.Bone("LowerBack"); mid = of.Bone("Spine"); ribs = bone[Chest]; skull = bone[Head]; for (int k = 0; k < 2; k++) toe[k] = of.Toe(k, out toeFlat[k]);
            root = new GameObject("Body of " + of.name); SceneManager.MoveGameObjectToScene(root, scene); Look(1 / 60f); var b = of.Thick; float F(double d) => (float)d;
            // Laid out stood straight, arms down, for the joints to be made by.
            var lay = new Vector3[N]; for (int i = 1; i < N; i++) lay[i] = lay[Up[i]] + Quaternion.Inverse(turn[Up[i]]) * (at[i] - at[Up[i]]);
            for (int i = 0; i < N; i++)
            {
                var o = new GameObject(UmaBody.PieceBones[i]); o.transform.SetParent(root.transform, false); o.transform.position = lay[i]; var r = rb[i] = o.AddComponent<Rigidbody>();
                r.mass = Kg[i]; r.maxAngularVelocity = 40; r.maxDepenetrationVelocity = 3; r.solverIterations = 12; r.solverVelocityIterations = 3; r.isKinematic = true; r.sleepThreshold = 0; r.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                CapsuleCollider Cap(int way, Vector3 c, float rad, float tall) { var k = o.AddComponent<CapsuleCollider>(); k.direction = way; k.center = c; k.radius = rad; k.height = Mathf.Max(tall, rad * 2); k.sharedMaterial = skin; return k; }
                CapsuleCollider Limb(float len, float rad) => Cap(1, new Vector3(0, -len / 2, 0), rad, len + rad);
                float Len(int next) => (at[next] - at[i]).magnitude;
                if (i == Pelvis) { var m = Quaternion.Inverse(turn[0]) * ((at[ThighL] + at[ThighL + 1]) / 2 - at[0]); solid[i] = new Collider[] { Slab(0, m), Slab(1, m) }; }
                else if (i == Chest) { for (int k = 0; k < 3; k++) { slab[k] = Slab(k + 2, midRel); slabAt[k] = slab[k].center - midRel; } solid[i] = new Collider[] { slab[0], slab[1], slab[2] }; }
                else if (i == Head) { skullWas = skullRel; face[0] = Cap(1, new Vector3(0, F(b.headUp), F(b.headFwd)), F(b.skull), F(b.skull * 2 + b.headTall)); face[1] = Cap(1, new Vector3(0, F(b.chin + b.brow) / 2, F(b.faceFwd)), F(b.face), F(b.brow - b.chin + b.face * 2)); for (int k = 0; k < 2; k++) faceAt[k] = face[k].center;
                    // Out to where the head's drawn, all but the odd strand.
                    var pts = new System.Collections.Generic.List<Vector3>(); of.Skull(at[i], turn[i], pts); var past = new System.Collections.Generic.List<float>(); foreach (var p in pts) { float d = 9; for (int k = 0; k < 2; k++) { float half = face[k].height / 2 - face[k].radius; var c = face[k].center; var on = c + Vector3.up * Mathf.Clamp(p.y - c.y, -half, half); d = Mathf.Min(d, (p - on).magnitude - face[k].radius); } past.Add(d); } past.Sort(); float more = past.Count > 50 ? Mathf.Clamp(past[past.Count * 9 / 10], 0, .035f) : .012f; for (int k = 0; k < 2; k++) { face[k].radius += more; face[k].height += more * 2; } HardGraft.Game.Look.PeopleBridge.Said?.Invoke($"shoe head: {pts.Count} points, out by {more * 100:0.0}"); solid[i] = new Collider[] { face[0], face[1] }; }
                else if (i < ForeL) solid[i] = new Collider[] { Limb(Len(i + 2), F(b.upper) * .9f) };
                else if (i < HandL) solid[i] = new Collider[] { Limb(Len(i + 2), F(b.elbow + b.wrist) / 2) };
                else if (i < ThighL) solid[i] = new Collider[] { Cap(1, new Vector3(0, -.085f, 0), .036f, .19f) };
                else if (i < ShinL) solid[i] = new Collider[] { Limb(Len(i + 2), F(b.thigh + b.low) / 2) };
                else if (i < FootL) solid[i] = new Collider[] { Limb(Len(i + 2), F(b.knee + b.ankle) / 2) };
                else if (of.Shoe(i - FootL, at[i], turn[i], out var shoe)) { var k = o.AddComponent<BoxCollider>(); float top = Mathf.Min(shoe.max.y, .02f); k.center = new Vector3(shoe.center.x, (shoe.min.y + top) / 2, shoe.center.z); k.size = new Vector3(shoe.size.x, top - shoe.min.y, shoe.size.z); k.sharedMaterial = skin; solid[i] = new Collider[] { k }; HardGraft.Game.Look.PeopleBridge.Said?.Invoke($"shoe {i - FootL}: {shoe.min * 100:0.0} to {shoe.max * 100:0.0}, sole {of.AnkleUp * 100:0.0} under the ankle"); }
                else solid[i] = new Collider[] { Cap(2, new Vector3(0, -of.AnkleUp + .042f, .03f), .042f, .22f) };
                CapsuleCollider Slab(int s, Vector3 from) => Cap(0, from + new Vector3(0, F(b.up[s]), F(b.fwd[s])), F(b.thick[s]), F(b.wide[s] + b.thick[s]) * 2);
                foreach (var c in solid[i]) c.enabled = false;
            }
            for (int i = 1; i < N; i++)
            {
                var j = joint[i] = rb[i].gameObject.AddComponent<ConfigurableJoint>(); j.autoConfigureConnectedAnchor = false; j.connectedBody = rb[Up[i]]; j.anchor = Vector3.zero; j.connectedAnchor = lay[i] - lay[Up[i]]; j.axis = Vector3.right; j.secondaryAxis = Vector3.up;
                j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.rotationDriveMode = RotationDriveMode.Slerp; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .01f; j.projectionAngle = 20; j.enablePreprocessing = false;
                // How far each goes: bent (forward is minus), round its own length, and out to the side.
                switch (i) { case Chest: Limits(j, -75, 32, 50, 38); break; case Head: Limits(j, -60, 60, 75, 45); break; case 3: case 4: break; case 5: case 6: Limits(j, -152, 4, 95, 12); break; case 7: case 8: Limits(j, -80, 80, 100, 45); break; case 9: case 10: Limits(j, -128, 32, 55, 60); break; case 11: case 12: Limits(j, -4, 152, 25, 9); break; default: Limits(j, -38, 58, 35, 32); break; }
            }
            for (int i = 0; i < N; i++) for (int k = i + 1; k < N; k++) foreach (var x in solid[i]) foreach (var y in solid[k]) Physics.IgnoreCollision(x, y);
        }
        public bool Made => root != null;
        static void Limits(ConfigurableJoint j, float from, float to, float round, float side)
        {
            j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            // (Unity counts the bend the other way round.)
            j.lowAngularXLimit = new SoftJointLimit { limit = -to }; j.highAngularXLimit = new SoftJointLimit { limit = -from }; j.angularYLimit = new SoftJointLimit { limit = round }; j.angularZLimit = new SoftJointLimit { limit = side };
        }

        /// <summary>Where the pose has them this frame.</summary>
        public void Look(float dt)
        {
            bool follows = seen == Time.frameCount - 1; for (int i = 0; i < N; i++) { was[i] = at[i]; turned[i] = turn[i]; at[i] = pivot[i].position; turn[i] = (bone[i].rotation * Quaternion.Inverse(off[i])).normalized; if (!follows) { was[i] = at[i]; turned[i] = turn[i]; } }
            Shape(dt); seen = Time.frameCount; took = Mathf.Max(dt, 1e-4f); for (int i = 0; i < N; i++) { if (!follows) for (int k = 0; k < 5; k++) { trail[k, i] = at[i]; trailed[k] = took; } trail[step % 5, i] = at[i]; } trailed[step % 5] = took; step++;
            // Over the last four frames, which is the way in: a fist that's landed has already stopped, and before that it was only coming up.
            float over = 0; for (int k = 0; k < 4; k++) over += trailed[(step + 4 - k) % 5]; for (int i = 0; i < N; i++) { var v = (trail[(step + 3) % 5, i] - trail[step % 5, i]) / Mathf.Max(over, 1e-4f); quick[i] = v; }
        }
        readonly Vector3[,] trail = new Vector3[5, N]; readonly float[] trailed = new float[5]; int step;
        /// <summary>How each piece has been going these last few frames.</summary>
        public readonly Vector3[] quick = new Vector3[N];

        static Vector3 Spin(Quaternion from, Quaternion to) { var q = to * Quaternion.Inverse(from); if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); q.ToAngleAxis(out float a, out var ax); return a < .01f || float.IsInfinity(ax.x) ? Vector3.zero : ax * (a * Mathf.Deg2Rad); }

        public void Wake()
        {
            if (awake) return; awake = true; show = 1; falling = rooted = stepping = false; legs = 1; Most = 30; Shape(1);
            for (int i = 0; i < N; i++) { var t = rb[i].transform; t.SetPositionAndRotation(at[i], turn[i]); rb[i].position = at[i]; rb[i].rotation = turn[i]; rb[i].isKinematic = false; pin[i] = 1; foreach (var c in solid[i]) c.enabled = true; }
            for (int i = 0; i < N; i++) { rb[i].linearVelocity = Vector3.ClampMagnitude((at[i] - was[i]) / took + Vector3.Cross(Spin(turned[i], turn[i]) / took, turn[i] * rb[i].centerOfMass), 8); rb[i].angularVelocity = Vector3.ClampMagnitude(Spin(turned[i], turn[i]) / took, 20); }
            Anchors(); muscle = 1;
        }
        public void Sleep() { if (!awake) return; awake = falling = false; show = 0; Knot(false); for (int i = 0; i < N; i++) { rb[i].linearVelocity = rb[i].angularVelocity = Vector3.zero; rb[i].isKinematic = true; foreach (var c in solid[i]) c.enabled = false; } }

        /// <summary>A back bends in the middle and a shoulder lifts: where each piece hangs on the one before goes by the pose.</summary>
        void Anchors() { for (int i = 1; i < N; i++) if ((rel[i] - joint[i].connectedAnchor).sqrMagnitude > 1e-8f) joint[i].connectedAnchor = rel[i]; }

        bool knotted; /// <summary>On the floor an arm doesn't go through its own chest. (Stood up they're posed clear of it.)</summary>
        public void Knot(bool on)
        {
            if (on == knotted) return; knotted = on; for (int i = ForeL; i < N; i++) for (int k = 0; k < i; k++) { if (Up[i] == k || Up[i] >= 0 && Up[Up[i]] == k || i >= ThighL && k >= ThighL && (i & 1) == (k & 1)) continue; if (i >= ThighL && k >= ForeL && k < ThighL) continue; foreach (var x in solid[i]) foreach (var y in solid[k]) Physics.IgnoreCollision(x, y, !on); }
        }

        /// <summary>One step towards the pose, `share` of the way from the last frame's to this one's.</summary>
        public void Drive(float share, float dt)
        {
            bool legged = rooted && stepping; if (legged) Legs();
            for (int i = 0; i < N; i++)
            {
                var r = rb[i]; var q = Quaternion.Slerp(turned[i], turn[i], share); var p = Vector3.Lerp(was[i], at[i], share); if (rooted && i >= FootL) { p = root2[i - FootL]; q = rootTurn[i - FootL]; } if (legged && i >= ThighL) { p = legAt[i]; q = legTurn[i]; } float w = 1 - Mathf.Pow(1 - Mathf.Clamp(pin[i], 0, .9999f), dt * 60); r.useGravity = pin[i] < .9f;
                if (w > 0) { var v = Vector3.ClampMagnitude((p + q * r.centerOfMass - r.worldCenterOfMass) / dt, top); r.AddForce((v - r.linearVelocity) * w, ForceMode.VelocityChange); r.AddTorque((Vector3.ClampMagnitude(Spin(r.rotation, q) / dt, 30) - r.angularVelocity) * w, ForceMode.VelocityChange); }
                if (i == 0) continue; var up = Quaternion.Slerp(turned[Up[i]], turn[Up[i]], share); if (legged && i >= ThighL) up = i < ShinL ? rb[0].rotation : legTurn[Up[i]]; else if (rooted && i >= FootL) q = Quaternion.Slerp(turned[i], turn[i], share); joint[i].targetRotation = Quaternion.Inverse(Quaternion.Inverse(up) * q); float big = (Kg[i] > 3 ? 1 : .35f) * (i >= ThighL ? legs : 1);
                joint[i].slerpDrive = new JointDrive { positionSpring = 900 * big * muscle, positionDamper = 60 * big * Mathf.Max(.12f, muscle), maximumForce = 400 * Mathf.Max(.1f, muscle) };
            }
            Anchors();
        }

        public void Knock(int piece, Vector3 where, Vector3 impulse) => rb[piece].AddForceAtPosition(impulse, where, ForceMode.Impulse);
        public Vector3 Nearest(int piece, Vector3 to) { var best = to; float d = 1e9f; foreach (var c in solid[piece]) { var p = c.ClosestPoint(to); float e = (p - to).sqrMagnitude; if (e < d) { d = e; best = p; } } return best; }
        /// <summary>The furthest any piece is off the pose, metres; and how fast they're going.</summary>
        public float Off(out int which) { float m = 0; which = 0; for (int i = 0; i < N; i++) { float d = (rb[i].position - at[i]).magnitude; if (d > m) { m = d; which = i; } } return m; }
        public float Going { get { float e = 0; for (int i = 0; i < N; i++) e += rb[i].mass * rb[i].linearVelocity.sqrMagnitude; return Mathf.Sqrt(e / Weight); } }
        public float Parted { get { float m = 0; for (int i = 1; i < N; i++) m = Mathf.Max(m, (rb[i].position - rb[Up[i]].position - rb[Up[i]].rotation * joint[i].connectedAnchor).magnitude); return m; } }

        // ------------------------------------------------------------ on to what's drawn
        readonly (Transform t, Vector3 p, Quaternion q)[] kept = new (Transform, Vector3, Quaternion)[N + 6]; int keeping;
        void Keep(Transform t) => kept[keeping++] = (t, t.localPosition, t.localRotation);
        /// <summary>Their bones as the pose left them, before they're posed again.</summary>
        public void Restore() { for (int i = 0; i < keeping; i++) { var k = kept[i]; if (k.t == null) continue; k.t.localPosition = k.p; k.t.localRotation = k.q; } keeping = 0; }
        /// <summary>How high the ground is under them.</summary>
        public float ground;
        /// <summary>Toes bend at the ball of the foot, whichever way keeps them out of the floor.</summary>
        void Toes()
        {
            const float LONG = .085f, THICK = .022f; for (int k = 0; k < 2; k++)
            {
                var t = toe[k]; if (t == null) continue; var posed = t.rotation; var was = t.localRotation; t.localRotation = toeFlat[k]; var d = rb[FootL + k].rotation * Vector3.forward; float least = Mathf.Clamp((ground + THICK - t.position.y) / LONG, -1, .9f);
                if (d.y < least) { var side = Vector3.ProjectOnPlane(d, Vector3.up); if (side.sqrMagnitude < .01f) side = Vector3.ProjectOnPlane(rb[FootL + k].rotation * Vector3.up, Vector3.up); var to = side.normalized * Mathf.Sqrt(1 - least * least) + Vector3.up * least; t.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(d, to), 75) * t.rotation; }
                t.localRotation = Quaternion.Slerp(was, t.localRotation, show); _ = posed;
            }
        }
        public void Draw()
        {
            if (!awake || show <= 0) return; keeping = 0; Keep(low); Keep(mid); Keep(pivot[Head]); for (int i = 0; i < N; i++) Keep(bone[i]); for (int k = 0; k < 2; k++) if (toe[k] != null) { Keep(toe[k]); }
            Quaternion D(int i) => Quaternion.Slerp(Quaternion.identity, rb[i].rotation * Quaternion.Inverse(turn[i]), show); Vector3 P(int i) => Vector3.Lerp(at[i], rb[i].position, show);
            Quaternion dh = D(Pelvis), dc = D(Chest), dk = D(Head), lowWas = low.rotation, midWas = mid.rotation, ribsWas = ribs.rotation, neckWas = pivot[Head].rotation, skullWas = skull.rotation, hipsWas = bone[0].rotation;
            Quaternion rc = dc * turn[Chest], rk = dk * turn[Head]; var is_ = new Quaternion[N]; for (int i = ArmL; i < N; i++) is_[i] = bone[i].rotation;
            bone[0].SetPositionAndRotation(P(0), dh * hipsWas); var c = P(Chest); low.SetPositionAndRotation(c, Quaternion.Slerp(dh, dc, .35f) * lowWas); mid.SetPositionAndRotation(c + rc * midRel, Quaternion.Slerp(dh, dc, .7f) * midWas); ribs.SetPositionAndRotation(c + rc * ribsRel, dc * ribsWas);
            pivot[Head].SetPositionAndRotation(P(Head), Quaternion.Slerp(dc, dk, .5f) * neckWas); skull.SetPositionAndRotation(P(Head) + rk * skullRel, dk * skullWas);
            for (int i = ArmL; i < N; i++) bone[i].SetPositionAndRotation(P(i), D(i) * is_[i]); Toes();
        }
        public void Gone() { Restore(); if (root != null) Object.Destroy(root); }
    }
}
