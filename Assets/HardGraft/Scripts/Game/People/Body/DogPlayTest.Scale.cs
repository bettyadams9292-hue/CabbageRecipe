#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.Look;
using HardGraft.Game.Traffic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "scale": the people against the world that was built round them. Measured from what's drawn, not from what they're meant to be. The figures in Assets/HardGraft/People/SCALE.md come from this; run it again after anything that changes a body.</summary>
    public sealed partial class DogPlayTest
    {
        // The world's own sizes, metres (read from its builders; never changed from here).
        const float STREET_DOOR = 2.15f, INSIDE_DOOR = 2.1f, DOOR_WIDE = 1.0f, BENCH = 0.45f;

        sealed class Sizes { public string who; public bool woman; public float sole, skull, crown, chin, headWide, shoulders, wide, eye, hip, knee; public float Tall => skull - sole; public float Head => skull - chin; }

        /// <summary>Everything drawn of someone, in metres over the ground they stand on.</summary>
        static Sizes Measured(HumanRigView who)
        {
            var b = PeopleBridge.Body?.Invoke(who); if (b == null) return null; var o = new Sizes { who = who.name, woman = who.Look != null && who.Look.Contains("\"body\":\"female\""), sole = 9, skull = -9, crown = -9, chin = 9 };
            var top = b["Hips"]; while (top.parent != null && !top.name.StartsWith("Uma ")) top = top.parent; var at = who.transform.position; Vector3 right = who.transform.right, fwd = who.transform.forward; var bake = new Mesh(); var all = new List<Vector3>(); var head = new List<Vector3>(); var face = new List<Vector3>();
            foreach (var r in top.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (r.sharedMesh == null || r.forceRenderingOff) continue; r.BakeMesh(bake, true); var v = bake.vertices; var m = r.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) { var p = m.MultiplyPoint3x4(v[i]) - at; v[i] = new Vector3(Vector3.Dot(p, right), p.y, Vector3.Dot(p, fwd)); }
                var mats = r.sharedMaterials; for (int k = 0; k < bake.subMeshCount && k < mats.Length; k++) { if (mats[k] == null) continue; string n = mats[k].name; foreach (int i in bake.GetTriangles(k).Distinct()) { if (n.Contains("Hair")) { o.crown = Mathf.Max(o.crown, v[i].y); continue; } all.Add(v[i]); if (n.Contains("UDIM1001")) { face.Add(v[i]); head.Add(v[i]); } else if (n.Contains("UDIM1003")) head.Add(v[i]); } }
            }
            Object.DestroyImmediate(bake); if (all.Count == 0 || face.Count == 0) return null;
            o.sole = all.Min(p => p.y); o.skull = head.Max(p => p.y); o.crown = Mathf.Max(o.crown, o.skull); float Y(string n) => b[n].position.y - at.y; float X(string n) => Vector3.Dot(b[n].position - at, right);
            // The chin: the lowest of the face at its very front.
            float front = face.Max(p => p.z), mid = X("Head"); var chin = face.Where(p => Mathf.Abs(p.x - mid) < 0.02f && p.z > front - 0.045f).ToList(); o.chin = chin.Count > 0 ? chin.Min(p => p.y) : face.Min(p => p.y);
            var brow = head.Where(p => p.y > o.skull - 0.11f && p.y < o.skull - 0.05f).ToList(); o.headWide = brow.Max(p => p.x) - brow.Min(p => p.x); o.shoulders = Mathf.Abs(X("LeftArm") - X("RightArm"));
            float sh = (Y("LeftArm") + Y("RightArm")) / 2; var across = all.Where(p => p.y < sh && p.y > sh - 0.12f).ToList(); o.wide = across.Max(p => p.x) - across.Min(p => p.x); o.eye = Y("LeftEye"); o.hip = (Y("LeftUpLeg") + Y("RightUpLeg")) / 2; o.knee = (Y("LeftLeg") + Y("RightLeg")) / 2; return o;
        }

        IEnumerator Scale()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(3);
            yield return new WaitForEndOfFrame(); var me = Measured(Mine); Say(SizeRow(me)); Judge(new List<Sizes> { me });
            Check("the fight's idea of a body fits what's drawn", Mathf.Abs(K.BODY_HEIGHT - me.Tall) < 0.1f, $"{K.BODY_HEIGHT:0.00} tall, {K.BODY_RADIUS * 2:0.00} across, drawn {me.Tall:0.000}, {me.wide:0.000}");
            foreach (var v in VehicleLibrary.Load().models.Take(12)) Say($"  {v.name}: {v.size.z:0.00} long, {v.size.y:0.00} high, {v.size.x:0.00} wide; your eyes are {(me.eye - v.size.y >= 0 ? "over" : "under")} its roof by {Mathf.Abs(me.eye - v.size.y):0.00}");
            var cam = FindAnyObjectByType<CameraRig>(); if (cam != null) Say($"  camera looks at {cam.height:0.00}, {me.eye - cam.height:0.00} under the eyes, from {cam.distance:0.0} behind"); You("stood", 0.6f, 0.02f, 4.2f, 0.92f, 30); You("stood-side", 4.2f, 0.02f, 0.2f, 0.92f, 30);
            // Sat on a bench: seat in the middle of it, feet on the ground.
            var lib = FindAnyObjectByType<CharacterLibrary>(); var fwd = Mine.transform.forward; var row = new List<Townie>(); var poses = new[] { "sit", "sit_talk", "sit_phone", "sit_arms" }; for (int i = 0; i < poses.Length; i++) row.Add(StandIn(HardGraft.Game.People.PeopleLooks.Read(lib.others[i * 5]), Mine.transform.position + fwd * 2 + Mine.transform.right * (i - 1.5f) * 1.2f, -fwd, poses[i]));
            yield return Until(() => row.All(s => PeopleBridge.Body(s.view) != null), 20); yield return Secs(0.6f); yield return new WaitForEndOfFrame();
            for (int i = 0; i < row.Count; i++) { var z = Measured(row[i].view); if (z == null) continue; Say($"  {poses[i]}: hips {z.hip:0.000}, top of the head {z.skull:0.000}, eyes {z.eye:0.000}, knees {z.knee:0.000}, soles {z.sole * 1000:0} mm"); Check(poses[i] + ": sits at a bench's height with its feet down", z.hip > BENCH && z.hip < BENCH + 0.18f && Mathf.Abs(z.sole) < 0.05f, $"hip joints {z.hip:0.000} over a {BENCH:0.00} seat, soles {z.sole:0.000}"); Them(row[i].view, poses[i], 2.6f, 0.1f, 1.6f, 0.65f, 36); }
            foreach (var s in row) Destroy(s.gameObject);
        }
    }
}
#endif
