using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>What training asks of its body: jumping, going up and along things, bending round poles, and holding something in its teeth.</summary>
    public sealed partial class DogView
    {
        /// <summary>What it's putting its back into: "tug" (a rope in its teeth, braced against you), "tow" (a weight behind its harness),
        /// "creep" (under something), "hang" (off a rope). Null: nothing.</summary>
        public string work;
        /// <summary>How far through a jump it is, 0..1, or less than 0 when it isn't; and how far off the ground, in metres.</summary>
        public float leap = -1, air;
        /// <summary>The top of what it's jumping, in the world: each paw's tucked up over it as it goes by. Null: nothing there.</summary>
        public Vector3? bar;
        bool leapt;
        /// <summary>How high whatever it's walking on is at a point, over and above the ground: a ramp, a plank. Null: only the ground.</summary>
        public Func<Vector3, float> deck;
        /// <summary>How far round it's bent, degrees, + to its right: its chest one way and its hips the other, as in and out of poles.</summary>
        public float bend;
        /// <summary>How far open its mouth's held on something, degrees.</summary>
        public float gape;
        /// <summary>It lies exactly as its fighter's yawOverride says, with nothing smoothed.</summary>
        public bool steered;
        float bent, ducked;

        void Bend(float dt)
        {
            if (leap >= 0) leapt = true;
            bent = Mathf.Lerp(bent, bend, 1 - Mathf.Exp(-14 * dt));
            // Under something it gets its head down.
            ducked = Mathf.MoveTowards(ducked, work == "creep" ? 1 : 0, dt * 5);
            if (ducked > 0) { neck1.rotation = Quaternion.AngleAxis(17 * ducked, transform.right) * neck1.rotation; head.rotation = Quaternion.AngleAxis(-9 * ducked, transform.right) * head.rotation; }
            if (Mathf.Abs(bent) < 0.3f) return;
            var up = transform.up;
            // Its hips stay on the line behind, its chest and neck go round.
            Belly.rotation = Quaternion.AngleAxis(bent * 0.45f, up) * Belly.rotation;
            chest.rotation = Quaternion.AngleAxis(bent * 0.55f, up) * chest.rotation;
            neck1.rotation = Quaternion.AngleAxis(bent * 0.35f, up) * neck1.rotation;
            for (int i = 0; i < 2; i++) tail[i].rotation = Quaternion.AngleAxis(bent * 0.4f, up) * tail[i].rotation;
        }

        Transform mouth;
        /// <summary>Between its front teeth: what it carries hangs from here, z out of the side of its mouth, y toward its nose.</summary>
        public Transform Mouth
        {
            get
            {
                if (mouth != null) return mouth;
                mouth = new GameObject("mouth").transform; mouth.SetParent(head, false);
                var at = head.InverseTransformPoint(jaw.position + transform.forward * 0.09f * Size);
                // Its front teeth, off the model stood at rest.
                var info = JObject.Parse(Resources.Load<TextAsset>(Path(fighter.dog.breed.model) + "_clips").text);
                foreach (var s in skins)
                {
                    if (!s.smr.name.EndsWith("LOD0")) continue;
                    int part = -1, k = 0; foreach (var n in info["parts"][0]) { if ((string)n == "Teeth") part = k; k++; }
                    int at0 = Array.IndexOf(s.smr.bones, head); if (part < 0 || at0 < 0) break;
                    if (Teeth(s.smr, part, at0, out var found)) at = found;
                    break;
                }
                mouth.localPosition = at;
                mouth.rotation = Quaternion.LookRotation(transform.right, transform.forward);
                return mouth;
            }
        }

        /// <summary>The middle of its front teeth, top and bottom, in its head's own space. The model's points can't be read in a build, so a copy's baked as it was fitted.</summary>
        static bool Teeth(SkinnedMeshRenderer skin, int part, int headBone, out Vector3 at)
        {
            at = default;
            var bind = skin.sharedMesh.bindposes; var go = new GameObject("Rest"); var copy = go.AddComponent<SkinnedMeshRenderer>(); copy.enabled = false; copy.sharedMesh = skin.sharedMesh;
            var stood = new Transform[bind.Length];
            for (int i = 0; i < bind.Length; i++) { var t = stood[i] = new GameObject("b").transform; var w = bind[i].inverse; t.SetParent(go.transform, false); t.localPosition = w.GetColumn(3); t.localRotation = w.rotation; t.localScale = w.lossyScale; }
            copy.bones = stood; copy.rootBone = stood[0];
            var m = new Mesh(); copy.BakeMesh(m, true); var v = m.vertices; var which = part < m.subMeshCount ? m.GetIndices(part) : new int[0]; Destroy(m); Destroy(go);
            if (which.Length == 0) return false;
            var into = bind[headBone];
            // Forward is away from the head's own joint, along the way the teeth lie from it.
            var mean = Vector3.zero; foreach (int i in which) mean += into.MultiplyPoint3x4(v[i]) / which.Length;
            var way = mean.normalized; float far = -9; foreach (int i in which) far = Mathf.Max(far, Vector3.Dot(into.MultiplyPoint3x4(v[i]), way));
            int n = 0; foreach (int i in which) { var p = into.MultiplyPoint3x4(v[i]); if (Vector3.Dot(p, way) < far - 0.030f) continue; at += p; n++; }
            at /= Mathf.Max(1, n); return n > 0;
        }

        /// <summary>How far out its side comes, metres from its middle, along the way from a to b as it stands now: what a strap down that side has to go round.</summary>
        public void Flank(Vector3 a, Vector3 b, float side, float[] wide)
        {
            Array.Clear(wide, 0, wide.Length); SkinnedMeshRenderer skin = null;
            foreach (var s in skins) if (s.smr.name.EndsWith("LOD1") || skin == null && s.smr.name.EndsWith("LOD0")) skin = s.smr;
            if (skin == null) return;
            var m = new Mesh(); skin.BakeMesh(m, true); var v = m.vertices; Destroy(m);
            var to = skin.transform.localToWorldMatrix; Vector3 right = transform.right, along = Vector3.ProjectOnPlane(b - a, right); float long2 = Mathf.Max(0.01f, along.sqrMagnitude), near = 0.045f * Size; int n = wide.Length;
            foreach (var p in v)
            {
                var d = to.MultiplyPoint3x4(p) - a; float u = Vector3.Dot(d, along) / long2; if (u < 0 || u > 1) continue;
                if ((Vector3.ProjectOnPlane(d, right) - along * u).sqrMagnitude > near * near) continue;
                int i = Mathf.Clamp(Mathf.RoundToInt(u * (n - 1)), 0, n - 1); wide[i] = Mathf.Max(wide[i], Vector3.Dot(a + d - transform.position, right) * side);
            }
        }

        /// <summary>The lowest its paws are, as drawn, and its belly: for clearing a pole.</summary>
        public float Lowest { get { float y = 99; for (int i = 0; i < 4; i++) y = Mathf.Min(y, Sole(i).y); return y; } }
    }
}
