using HardGraft.Anim;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>What a physics body needs to know of a UMA one: which bones are its fifteen pieces, and how each is turned against a plain frame (stood straight, arms down, every piece is at no turn at all).</summary>
    public sealed partial class UmaBody
    {
        internal static readonly string[] PieceBones = { "Hips", "Spine1", "Head", "LeftArm", "RightArm", "LeftForeArm", "RightForeArm", "LeftHand", "RightHand", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot" };

        /// <summary>bone: the one that turns with the piece. pivot: where it's jointed to the one before. off: the bone's own turn when the piece has none. False: not measured yet.</summary>
        internal bool Pieces(Transform[] bone, Transform[] pivot, Quaternion[] off)
        {
            if (!Ready) return false;
            for (int i = 0; i < 15; i++)
            {
                var t = U(PieceBones[i]); if (t == null) return false; bone[i] = pivot[i] = t; bool found = false;
                if (i == 7 || i == 8) { if (!bare.TryGetValue(PieceBones[i], out var flat)) return false; foreach (var l in limbs) if (l.bone == bone[i - 2]) { off[i] = l.toDown * flat; found = true; } }
                else foreach (var l in limbs) if (l.bone == t) { off[i] = l.toDown * l.rest; found = true; }
                if (!found) return false;
            }
            pivot[1] = U("LowerBack"); pivot[2] = U("Neck"); return pivot[1] != null && pivot[2] != null;
        }

        /// <summary>As thick as they're drawn.</summary>
        internal Flesh.Build Thick { get { if (build == null) Solid(); return build; } }
        /// <summary>The shoe as it's drawn, heel to the ball of the foot, in the foot's own plain frame from the ankle: the toes bend, so they're not in it. False: no shoe to measure.</summary>
        internal bool Shoe(int k, Vector3 ankle, Quaternion turn, out Bounds box)
        {
            string s = k == 0 ? "Left" : "Right"; box = default; bool any = false; var toe = U(s + "ToeBase"); float ball = toe != null ? (Quaternion.Inverse(turn) * (toe.position - ankle)).z + .015f : .14f;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = r.sharedMesh; if (m == null || !m.isReadable) continue; var bones = r.bones; int foot = -1; var mine = new bool[bones.Length]; for (int i = 0; i < bones.Length; i++) { if (bones[i] == null) continue; string n = bones[i].name; if (n.StartsWith(s + "Foot")) { mine[i] = true; foot = i; } else if (n.StartsWith(s + "ToeBase")) mine[i] = true; } if (foot < 0) continue;
                var to = Matrix4x4.Rotate(Quaternion.Inverse(turn)) * Matrix4x4.Translate(-ankle) * bones[foot].localToWorldMatrix * m.bindposes[foot]; var v = m.vertices; var w = m.boneWeights;
                for (int i = 0; i < w.Length && i < v.Length; i++) { if (!mine[w[i].boneIndex0] || w[i].weight0 < .5f) continue; var p = to.MultiplyPoint3x4(v[i]); if (p.z > ball) continue; if (any) box.Encapsulate(p); else { box = new Bounds(p, Vector3.zero); any = true; } }
            }
            return any && box.size.y > .03f && box.size.y < .3f && box.size.z > .08f && box.size.z < .4f;
        }
        /// <summary>Every point of the head as it's drawn, hair and all, in the head's own plain frame.</summary>
        internal void Skull(Vector3 at, Quaternion turn, System.Collections.Generic.List<Vector3> into)
        {
            var head = U("Head"); into.Clear(); if (head == null) return;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = r.sharedMesh; if (m == null || !m.isReadable) continue; var bones = r.bones; int main = -1; var mine = new bool[bones.Length]; for (int i = 0; i < bones.Length; i++) { if (bones[i] == null || !bones[i].IsChildOf(head)) continue; mine[i] = true; if (bones[i] == head || bones[i].name == "HeadAdjust") main = i; } if (main < 0) continue;
                var to = Matrix4x4.Rotate(Quaternion.Inverse(turn)) * Matrix4x4.Translate(-at) * bones[main].localToWorldMatrix * m.bindposes[main]; var v = m.vertices; var w = m.boneWeights; for (int i = 0; i < w.Length && i < v.Length; i += 3) if (mine[w[i].boneIndex0] && w[i].weight0 > .6f) into.Add(to.MultiplyPoint3x4(v[i]));
            }
        }
        internal float AnkleUp => (ankleL.y + ankleR.y) / 2;
        internal Transform Bone(string n) => U(n);
        internal Transform Toe(int k, out Quaternion flat) { string n = k == 0 ? "LeftToeBase" : "RightToeBase"; return rest.TryGetValue(n, out flat) ? U(n) : null; }
    }
}
