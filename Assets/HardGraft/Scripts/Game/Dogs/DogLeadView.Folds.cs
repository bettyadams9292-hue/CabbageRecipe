using UnityEngine;

namespace HardGraft.Game.Dogs
{
    public sealed partial class DogLeadView
    {
        const int FOLDS = 4, BEND = 22;
        static readonly float[] Uneven = { 1.10f, 0.90f, 1.04f, 0.96f };
        Mesh foldMesh; GameObject folds; Vector3[] foldV, foldN, one; Vector3[] partV, partN; Vector2[] foldUv, partUv; Vector4[] foldT, partT;
        Vector3 bob, bobWas, held;
        /// <summary>How much lead's gathered up in your hand.</summary>
        public float Gathered => gripped ? Mathf.Max(0, lead.length - lead.Out) : 0;

        /// <summary>What you've taken up, folded back and forth into your fist and hanging out of the little-finger side: it's the rest of the
        /// lead's length, so it runs out as the dog goes and comes back as it's taken in.</summary>
        void Folds(Color colour)
        {
            folds = new GameObject("Folds"); folds.transform.SetParent(transform, false);
            int per = BEND + 3; foldV = new Vector3[per * FOLDS * SIDES]; foldN = new Vector3[foldV.Length]; foldUv = new Vector2[foldV.Length]; one = new Vector3[per]; partV = new Vector3[per * SIDES]; partN = new Vector3[per * SIDES]; partUv = new Vector2[per * SIDES]; foldT = new Vector4[foldV.Length]; partT = new Vector4[per * SIDES];
            foldMesh = Tube(folds, per * FOLDS, colour);
            // Not joined from one fold to the next: that's inside your hand.
            var tri = foldMesh.triangles; var keep = new System.Collections.Generic.List<int>();
            for (int r = 0; r < per * FOLDS - 1; r++) if (r % per != per - 1) for (int k = 0; k < SIDES * 6; k++) keep.Add(tri[r * SIDES * 6 + k]);
            foldMesh.SetTriangles(keep, 0);
        }

        void Fold(float dt)
        {
            if (folds == null) return;
            float each = Gathered / FOLDS; bool on = each > 0.03f; if (folds.activeSelf != on) folds.SetActive(on); if (!on) { bob = Vector3.zero; return; }
            var fist = Fist; var w = fist.wrist; Vector3 at = w.TransformPoint(fist.tail), along = w.TransformDirection(fist.along).normalized, palm = w.TransformDirection(fist.palm).normalized;
            // They swing as one, and lie against your leg.
            const float HANG = 0.15f;
            if (bob == Vector3.zero || (at - held).sqrMagnitude > 0.25f) { bob = bobWas = at + Vector3.down * HANG; held = at; }
            // Mostly carried along with the hand: they're stiff, and held tight at the top.
            var gone = (at - held) * 0.86f; held = at; bob += gone; bobWas += gone;
            dt = Mathf.Clamp(dt, 0.001f, 0.03f); var v = (bob - bobWas) * Mathf.Exp(-7 * dt); bobWas = bob; bob += v + Vector3.down * (9.81f * dt * dt);
            for (int i = 0; i < 4 && i < lead.bodies.Count; i++)
            {
                Vector3 a = U(lead.bodies[i].a), l = U(lead.bodies[i].b) - a; var on2 = a + l * Mathf.Clamp01(Vector3.Dot(bob - a, l) / Mathf.Max(1e-6f, l.sqrMagnitude)); var o = bob - on2; float r = lead.bodies[i].r + 0.02f;
                if (o.magnitude < r && o != Vector3.zero) bob = on2 + o.normalized * r;
            }
            bob = at + Vector3.RotateTowards(Vector3.down, (bob - at).normalized, 32 * Mathf.Deg2Rad, 0) * HANG; var down = (bob - at).normalized;
            var q = Vector3.ProjectOnPlane(palm, down).normalized; if (q == Vector3.zero) q = Vector3.ProjectOnPlane(along, down).normalized; var side = Vector3.Cross(down, q);
            int per = BEND + 3;
            for (int f = 0; f < FOLDS; f++)
            {
                float n = f - (FOLDS - 1) / 2f, len = each * Uneven[f], wide = Mathf.Min(0.017f, len * 0.09f), drop = Mathf.Max(0.004f, (len - wide * 1.6f) / 2);
                var hang = Quaternion.AngleAxis(n * 7, side) * (Quaternion.AngleAxis(n * 4, q) * down); var a = at + q * (n * 0.0052f); var across = Vector3.ProjectOnPlane(q, hang).normalized;
                one[0] = a + along * 0.022f + across * 0.0024f; one[per - 1] = a + along * 0.022f - across * 0.0024f;
                for (int i = 0; i <= BEND; i++)
                {
                    float u = i / (float)BEND, s = Mathf.Sin(Mathf.PI * u);
                    one[i + 1] = a + hang * (drop * (1 - Mathf.Cos(2 * Mathf.PI * u)) / 2) + across * (0.0024f * Mathf.Cos(Mathf.PI * u) + wide * Mathf.Sin(2 * Mathf.PI * u) * s) - along * (0.006f * Mathf.Min(1, s * 4));
                }
                Sweep(one, across, partV, partN, partUv, false, null, 0, null, partT); System.Array.Copy(partT, 0, foldT, f * per * SIDES, partT.Length);
                System.Array.Copy(partV, 0, foldV, f * per * SIDES, partV.Length); System.Array.Copy(partN, 0, foldN, f * per * SIDES, partN.Length); System.Array.Copy(partUv, 0, foldUv, f * per * SIDES, partUv.Length);
            }
            foldMesh.SetVertices(foldV); foldMesh.SetNormals(foldN); foldMesh.SetUVs(0, foldUv); foldMesh.SetTangents(foldT); foldMesh.RecalculateBounds();
        }
    }
}
