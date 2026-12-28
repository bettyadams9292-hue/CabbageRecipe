using System.Collections.Generic;
using HardGraft.Game.Dogs;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// The weapon in someone's hand: which hand, how it's gripped and where along it, the other hand going to it in a fight if it's
    /// that sort, and carried so it hangs as it would and stays out of the floor and off the leg. Before the body's put on
    /// (<see cref="HumanRigView.posed"/>) it says what the hands are to do; once it's on, the thing goes where the hand is.
    /// </summary>
    [DefaultExecutionOrder(590)]
    public sealed class HeldThing : MonoBehaviour
    {
        HumanRigView you; readonly Transform[] upper = new Transform[2], lower = new Transform[2], wrist = new Transform[2];
        WeaponModel what; GameObject thing; Chain chain;
        /// <summary>Which hand has it, by the rig's sides, or -1; how ready it's held, 0 carried .. 1 in a fight; how much the other hand has it; how far short of its droop it's kept, to miss the floor.</summary>
        int hand = -1; float ready, second, lifted;
        /// <summary>Where it is by the wrist that has it, and how each wrist stands to what it grips, from the last time the body was seen.</summary>
        Vector3 byWrist; Quaternion byWristTurn; bool known; readonly Vector3[] palmAt = new Vector3[2]; readonly Quaternion[] palmTurn = new Quaternion[2];

        static readonly Dictionary<Fighter, HeldThing> all = new Dictionary<Fighter, HeldThing>();
        /// <summary>Where the thing in someone's hand is, or was when they let go of it a moment ago.</summary>
        public static bool Last(Fighter f, string id, out Vector3 at, out Quaternion turn)
        {
            at = default; turn = Quaternion.identity; if (f == null || !all.TryGetValue(f, out var h) || h == null || h.lastId != id || Time.frameCount - h.lastAt > 12) return false; at = h.lastPos; turn = h.lastTurn; return true;
        }
        string lastId; int lastAt = -99; Vector3 lastPos; Quaternion lastTurn;
        /// <summary>For tests: what's drawn, the hand it's in, how far the second hand is from its place on it (-1: it isn't on it).</summary>
        public GameObject Thing => thing; public int Hand => hand; public WeaponModel What => what; public float SecondOff { get; private set; } = -1;
        public static HeldThing Of(Fighter f) => f != null && all.TryGetValue(f, out var h) ? h : null;

        /// <summary>Called for everyone every frame: nothing happens until they've something to hold.</summary>
        public static void See(HumanRigView v) { if (v.fighter?.weapon == null || all.TryGetValue(v.fighter, out var h) && h != null && h.you == v) return; h = v.gameObject.AddComponent<HeldThing>(); h.Begin(v); all[v.fighter] = h; }

        void Begin(HumanRigView v)
        {
            you = v; for (int i = 0; i < 2; i++) { string s = i == 0 ? ".L" : ".R"; foreach (var t in v.GetComponentsInChildren<Transform>(true)) if (t.name == "upperarm01" + s) upper[i] = t; else if (t.name == "lowerarm01" + s) lower[i] = t; else if (t.name == "wrist" + s) wrist[i] = t; }
            v.posed += Seen;
        }
        void OnDestroy() { if (you != null) you.posed -= Seen; if (thing != null) Destroy(thing); chain?.Gone(); if (you != null && you.fighter != null && all.TryGetValue(you.fighter, out var h) && h == this) all.Remove(you.fighter); }

        int Right => wrist[0] != null && you.transform.InverseTransformPoint(upper[0].position).x > 0 ? 0 : 1;

        void LateUpdate()
        {
            var f = you != null ? you.fighter : null; var w = f?.weapon; var model = w != null ? WeaponModel.Of(w.data.id) : null; float dt = Time.deltaTime;
            if (what != model) { if (thing != null) Destroy(thing); chain?.Gone(); chain = null; thing = null; what = model; hand = -1; known = false; lifted = 0; second = 0; if (model != null) { thing = model.Make(null); if (model.Links) chain = new Chain(thing.transform); thing.SetActive(false); } }
            if (what == null || wrist[0] == null || wrist[1] == null) return;
            // The hand it's swung with, unless that has the dog's lead in it; none, if you're at the weights or both are full.
            int right = Right, want = you.holding[right] == null || you.holding[right] == what.grip ? right : you.holding[1 - right] == null ? 1 - right : -1; if (f.activity != null) want = -1;
            if (want != hand) { hand = want; known = false; lifted = 0; second = 0; }
            if (hand < 0) { Show(false); return; }
            bool fight = f.IsAttacking || f.IsBlocking || f.IsReeling || f.SquaredUp; ready = Mathf.Lerp(ready, fight ? 1 : 0, 1 - Mathf.Exp(-(fight ? 14 : 5) * dt));
            you.holding[hand] = what.grip; float easy = 1 - ready; you.wide[hand] = what.wide * easy;
            // It drops off the wrist till its end's nearly on the floor, and no further.
            if (known && what.lie == WeaponModel.Lie.Up) { var tip = TipOf(out float floor); lifted = Mathf.Clamp01(lifted + (floor + 0.07f - tip) * 6 * dt - (tip > floor + 0.12f ? dt * 0.6f : 0)); }
            you.droop[hand] = what.droop * easy * (1 - lifted) - 24 * lifted * easy + what.lean * ready;
            Swing(f);
            // Something held by its rail is held level, one hand each end.
            if (what.lie == WeaponModel.Lie.Rail && you.aimed[hand] <= 0.01f) { var b = you.transform; you.aim[hand] = (b.right * (hand == Right ? -1 : 1) + b.up * 0.06f).normalized; you.aimed[hand] = 1; you.aimBy[hand] = Vector3.up; }
            Other(f, dt);
        }
        /// <summary>Swung, it's cocked back over the shoulder as the arm goes, whips round to land square on them, and carries on past before it's brought back.</summary>
        void Swing(Fighter f)
        {
            var m = f.IsAttacking && f.move != null ? f.move : null; if (m == null || !what.Swings || !(m.data.limb ?? "").StartsWith("rear")) return;
            float at = m.frame + (float)Anim.FighterAnimator.InterpAlpha, hit = Mathf.Max(3, m.startup), on = hit + m.active + 2, end = on + Mathf.Max(4, m.recovery * 0.8f); bool down = m.data.kind != "light";
            var b = you.transform; float s = hand == Right ? 1 : -1; Vector3 A(float ahead, float up, float over) => (b.forward * ahead + b.up * up + b.right * (over * s)).normalized;
            Vector3 cock = down ? A(-0.45f, 0.85f, 0.15f) : A(-0.30f, 0.65f, 0.70f), land = down ? A(1, 0.05f, -0.10f) : A(1, 0.08f, -0.05f), past = down ? A(0.75f, -0.65f, -0.30f) : A(0.45f, -0.20f, -0.90f);
            float turn = hit * 0.5f; you.aim[hand] = at < turn ? cock : at < hit ? Vector3.Slerp(cock, land, Mathf.Pow((at - turn) / (hit - turn), 1.5f)) : Vector3.Slerp(land, past, Mathf.SmoothStep(0, 1, (at - hit) / (on - hit)));
            you.aimed[hand] = at < on ? Mathf.SmoothStep(0, 1, at / turn) : 1 - Mathf.SmoothStep(0, 1, (at - on) / (end - on)); you.aimBy[hand] = what.Turn * Vector3.up;
        }
        float twoAt, slid; bool known2;
        float TipOf(out float floor) { floor = you.transform.position.y; if (thing == null) return floor + 1; return thing.transform.TransformPoint(new Vector3(0, what.Size.max.y, 0)).y; }

        /// <summary>The other hand, down by the butt of something that takes two, while it's squared up; off it to throw, to hit with that hand, or if it won't reach.</summary>
        void Other(Fighter f, float dt)
        {
            int o = 1 - hand; bool on = what.two > -5 && known && (ready > 0.4f || what.lie == WeaponModel.Lie.Rail) && you.holding[o] == null && !f.IsKO && !(f.IsAttacking && f.move != null && (f.move.data.kind == "throw" && what.lie != WeaponModel.Lie.Rail || (f.move.data.limb ?? "").StartsWith("lead") || (f.move.data.limb ?? "").EndsWith("Foot"))) && f.grapple == null && palmTurn[o] != default; SecondOff = -1;
            if (on || second > 0.01f)
            {
                var turn = wrist[hand].rotation * byWristTurn; var at = wrist[hand].position + wrist[hand].rotation * byWrist + turn * what.Along * what.two; twoAt = what.two; bool rail = what.lie == WeaponModel.Lie.Rail; var shaft = turn * what.Along * (rail ? -1 : 1);
                float arm = Vector3.Distance(upper[o].position, lower[o].position) + Vector3.Distance(lower[o].position, wrist[o].position); 
                // Down by the butt if the arm gets there; as near it as it does if not.
                float end = rail ? 0.13f : Mathf.Lerp(what.carry, what.at, ready) - 0.11f, step = rail ? -0.03f : 0.03f; for (float t = what.two; ; t += step) { twoAt = rail ? Mathf.Max(t, end) : Mathf.Min(t, end); at = wrist[hand].position + wrist[hand].rotation * byWrist + turn * what.Along * twoAt; if (Vector3.Distance(upper[o].position, at) < arm * 0.97f) break; if (rail ? t <= end : t >= end) { on &= Vector3.Distance(upper[o].position, at) < arm + 0.10f; break; } }
                slid = known2 ? Mathf.Lerp(slid, twoAt, 1 - Mathf.Exp(-14 * dt)) : twoAt; known2 = true; twoAt = slid; at = wrist[hand].position + wrist[hand].rotation * byWrist + turn * what.Along * twoAt;
                second = Mathf.MoveTowards(second, on ? 1 : 0, dt * (on ? 5 : 9)); if (second <= 0.01f) { known2 = false; return; } float k = Mathf.SmoothStep(0, 1, second);
                // Thumb toward its far end, the palm whichever way round is least of a twist.
                var was = wrist[o].rotation; var now = was * palmTurn[o]; var goal = Quaternion.LookRotation(Vector3.ProjectOnPlane(now * Vector3.forward, shaft).normalized, shaft) * Quaternion.Inverse(palmTurn[o]); goal = Quaternion.Slerp(was, goal, k);
                var to = Vector3.Lerp(wrist[o].position, at - goal * palmAt[o], k); var b = you.transform; float side = b.InverseTransformPoint(upper[o].position).x < 0 ? -1 : 1;
                DogHands.Bones(upper[o], lower[o], wrist[o], to, -b.up * 0.9f - b.forward * 0.25f + b.right * (0.5f * side)); wrist[o].rotation = goal; you.exact[o] = Mathf.Max(you.exact[o], k); if (k > 0.3f) you.holding[o] = what.grip;
            }
        }

        /// <summary>The body's on: put it in the hand.</summary>
        void Seen()
        {
            if (this == null || what == null || thing == null || hand < 0) return; var h = you.hands[hand]; if (h == null) return;
            float along = Mathf.Lerp(what.carry, what.at, ready); what.Place(h, along, out var p, out var q); Put(p, q);
            var inv = Quaternion.Inverse(wrist[hand].rotation); byWrist = inv * (p - wrist[hand].position); byWristTurn = inv * q; known = true;
            for (int i = 0; i < 2; i++) { var g = you.hands[i]; if (g == null) continue; var r = Quaternion.Inverse(wrist[i].rotation); if (i != hand || second < 0.5f) { palmTurn[i] = r * g.Turn(what.grip); palmAt[i] = r * (g.At(what.grip) - wrist[i].position); } }
            if (second > 0.99f && you.hands[1 - hand] != null) SecondOff = Vector3.Distance(you.hands[1 - hand].At(what.grip), p + q * what.Along * twoAt);
        }
        /// <summary>Nobody's near enough to see hands: it goes by the wrist, where it last was.</summary>
        void Update() { if (thing != null && hand >= 0 && !you.Worn) { if (known) Put(wrist[hand].position + wrist[hand].rotation * byWrist, wrist[hand].rotation * byWristTurn); else Show(false); } }

        void Put(Vector3 p, Quaternion q) { Show(true); thing.transform.SetPositionAndRotation(p, q); chain?.Swing(p, q, you.transform.position.y, Time.deltaTime); lastId = what.id; lastAt = Time.frameCount; lastPos = p; lastTurn = q; }
        void Show(bool on) { if (thing != null && thing.activeSelf != on) { thing.SetActive(on); chain?.Drop(); } }

        /// <summary>A bike chain, link by link: three in the fist, the rest hanging and swinging from it.</summary>
        sealed class Chain
        {
            const int N = 30, HELD = 4; readonly Transform[] link = new Transform[N]; readonly Vector3[] at = new Vector3[N + 1], was = new Vector3[N + 1]; bool set; float left;
            public Chain(Transform under) { var r = under.GetComponent<MeshRenderer>(); if (r != null) r.enabled = false; for (int i = 0; i < N; i++) link[i] = WeaponModel.ChainLinks[i & 1].Make(under).transform; }
            public void Gone() { }
            public void Drop() => set = false;
            public void Swing(Vector3 p, Quaternion q, float floor, float dt)
            {
                const float L = WeaponModel.PITCH; for (int i = 0; i <= HELD; i++) at[i] = p + q * Vector3.up * ((i - 1.5f) * L);
                if (!set) { set = true; for (int i = HELD + 1; i <= N; i++) at[i] = at[i - 1] + Vector3.down * L; System.Array.Copy(at, was, N + 1); left = 0; }
                left = Mathf.Min(left + dt, 0.05f); const float STEP = 1 / 120f;
                while (left >= STEP)
                {
                    left -= STEP; for (int i = HELD + 1; i <= N; i++) { var v = (at[i] - was[i]) * 0.992f; was[i] = at[i]; at[i] += v + Vector3.down * (9.81f * STEP * STEP); if (at[i].y < floor + 0.008f) { at[i].y = floor + 0.008f; was[i] = Vector3.Lerp(was[i], at[i], 0.3f); } }
                    for (int n = 0; n < 14; n++) for (int i = HELD; i < N; i++) { var d = at[i + 1] - at[i]; float m = d.magnitude; if (m < 1e-6f) continue; d *= (m - L) / m; if (i == HELD) at[i + 1] -= d; else { at[i] += d * 0.5f; at[i + 1] -= d * 0.5f; } }
                }
                // Each plate lies the way the last did, as near as the bend lets it.
                var face = q * Vector3.right; for (int i = 0; i < N; i++) { var d = (at[i + 1] - at[i]).normalized; face = Vector3.ProjectOnPlane(face, d); if (face.sqrMagnitude < 1e-6f) face = Vector3.Cross(d, Vector3.up); face.Normalize(); link[i].SetPositionAndRotation((at[i] + at[i + 1]) / 2, Quaternion.LookRotation(Vector3.Cross(face, d), d)); }
            }
        }
    }
}
