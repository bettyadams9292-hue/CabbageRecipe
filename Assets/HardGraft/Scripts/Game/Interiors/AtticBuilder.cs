using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The loft over the house (Leeko, stage 6): up a ladder from the landing, the underside of the roof, rafters and a purlin to bang your head on, boards down the middle, wool between the joists where nobody got round to boarding.
    /// The middle's left clear: it's for whatever he grows up there. Bounds, things and lights are in Resources/Data/loft.json.
    /// </summary>
    internal sealed partial class InteriorWork
    {
        GameObject RunAttic()
        {
            float deep = (float)L.raw["roof"]["deep"], ridge = (float)L.raw["roof"]["ridge"], eave = (float)L.raw["roof"]["eave"], mid = deep / 2, rise_ = ridge - eave, run = Mathf.Sqrt(mid * mid + rise_ * rise_), sin = rise_ / run, cos = mid / run; float hx = (float)L.raw["roof"]["hatch"][0], hz = (float)L.raw["roof"]["hatch"][1];
            var wood = InteriorKit.Finish("boards", InteriorKit.C("#8f6a42"), InteriorKit.C("#5e4226"), 0.12f); var old = InteriorKit.Finish("boards", InteriorKit.C("#7b5b3a"), InteriorKit.C("#4c3520"), 0.10f); var chip = InteriorKit.Finish("concrete", InteriorKit.C("#a58a5f"), InteriorKit.C("#8d7550"), 0.10f); var felt = InteriorKit.Finish("concrete", InteriorKit.C("#2b2927"), InteriorKit.C("#1d1c1b"), 0.14f); var brick = InteriorKit.Finish("brick", InteriorKit.C("#8a5f4c"), InteriorKit.C("#7d766a"), 0.08f); var lap = InteriorKit.Mat("#171615", 0.2f); var lath = InteriorKit.Mat("#b9b2a2", 0.1f);
            // Along a slope: x from and to, how far up it from the eaves, how far under the felt.
            GameObject Slope(string name, float x0, float x1, float s0, float s1, float d0, float d1, bool far, Material m, bool solid = false)
            {
                float z = far ? -1 : 1; var at = new Vector3((x0 + x1) / 2, eave, far ? deep : 0) + new Vector3(0, sin, cos * z) * ((s0 + s1) / 2) + new Vector3(0, -cos, sin * z) * ((d0 + d1) / 2); var go = InteriorKit.BoxC(shell, name, P(at.x, at.y, at.z), new Vector3(x1 - x0, Mathf.Abs(d1 - d0), s1 - s0), m, solid); go.transform.localRotation = Quaternion.LookRotation(new Vector3(0, sin, -cos * z), new Vector3(0, cos, sin * z)); return go;
            }
            foreach (bool far in new[] { false, true })
            {
                Slope("felt", minX - 0.02f, maxX + 0.02f, -0.1f, run + 0.02f, -0.06f, 0, far, felt, true); for (float s = 0.9f; s < run; s += 0.95f) Slope("lap", minX, maxX, s, s + 0.03f, 0, 0.006f, far, lap);
                int n = Mathf.RoundToInt((maxX - minX) / 0.44f); for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(minX + 0.03f, maxX - 0.03f, i / (float)n), lean = (R() - 0.5f) * 0.014f; Slope("rafter", x - 0.024f + lean, x + 0.024f + lean, 0, run - 0.02f, 0, 0.098f + R() * 0.006f, far, i % 5 == 3 ? old : wood); }
                Slope("purlin", minX, maxX, run * 0.52f - 0.038f, run * 0.52f + 0.038f, 0.10f, 0.275f, far, old);
                // Struts down from the purlin to the joists, out of the way of his head.
                foreach (float x in new[] { minX + 1.35f, maxX - 1.35f }) { float pz = run * 0.52f * cos, py = eave + run * 0.52f * sin - 0.24f, fz = pz - 0.55f; if (far) { pz = deep - pz; fz = deep - fz; } var a = P(x, 0, fz); var b = P(x, py, pz); var go = InteriorKit.BoxC(shell, "strut", (a + b) / 2, new Vector3(0.05f, 0.075f, (b - a).magnitude), old); go.transform.localRotation = Quaternion.LookRotation(b - a); }
            }
            GBox(shell, "ridge", minX, maxX, ridge - 0.20f, ridge - 0.01f, mid - 0.014f, mid + 0.014f, old);
            // The ends of the house, and the chimney coming up through.
            GBox(shell, "gable", minX - 0.12f, minX, -0.1f, ridge, 0, deep, brick, true); GBox(shell, "gable", maxX, maxX + 0.12f, -0.1f, ridge, 0, deep, brick, true); GBox(shell, "chimney", maxX - 0.42f, maxX, -0.1f, ridge, mid - 0.70f, mid + 0.62f, brick, true);
            // Joists, the backs of the bedroom ceilings under them, wool between.
            int many = Mathf.RoundToInt((maxX - minX) / 0.44f); GBox(shell, "ceiling below", minX, maxX, -0.16f, -0.14f, 0, deep, lath); bool InHatch(float x, float z) => Mathf.Abs(x - hx) < 0.44f && Mathf.Abs(z - hz) < 0.40f;
            for (int i = 0; i <= many; i++) { float x = Mathf.Lerp(minX + 0.03f, maxX - 0.03f, i / (float)many); if (Mathf.Abs(x - hx) < 0.40f) { GBox(shell, "joist", x - 0.024f, x + 0.024f, -0.14f, -0.02f, 0, hz - 0.33f, wood); GBox(shell, "joist", x - 0.024f, x + 0.024f, -0.14f, -0.02f, hz + 0.33f, deep, wood); } else GBox(shell, "joist", x - 0.024f, x + 0.024f, -0.14f, -0.02f, 0, deep, wood); }
            float d0 = (float)L.raw["roof"]["deck"][0], d1 = (float)L.raw["roof"]["deck"][1], bx = (float)L.raw["roof"]["bare"][0], bz = (float)L.raw["roof"]["bare"][1]; bool Boarded(float x, float z) => z > d0 && z < d1 && !(x > bx && z > bz);
            for (int i = 0; i < many; i++) { float x = Mathf.Lerp(minX + 0.03f, maxX - 0.03f, (i + 0.5f) / many); for (float z = 0.5f; z < deep; z += 1) { if (Boarded(x, z - 0.49f) && Boarded(x, z + 0.49f) || InHatch(x, z)) continue; var w = Ours("home.loft_wool", shell, P(x, -0.145f, z), R() < 0.5f ? 0 : 180); if (w != null) w.localScale = new Vector3(0.98f, 0.9f + R() * 0.5f, 1); } }
            // Chipboard, in the strips it's sold in, one never screwed down.
            int row = 0; for (float z = d0; z < d1 - 0.05f; z += 0.32f, row++) for (float x = minX + 0.01f - (row % 2) * 0.6f; x < maxX; x += 1.22f)
            {
                float a = Mathf.Max(x, minX + 0.01f), b = Mathf.Min(x + 1.215f, maxX - 0.01f), m = z + 0.16f; if (z > bz) b = Mathf.Min(b, bx); if (b - a < 0.05f) continue; void Plank(float p, float q) { if (q - p > 0.03f) { var go = GBox(shell, "board", p, q, -0.02f, -0.002f + R() * 0.002f, z + 0.002f, z + 0.316f, chip); } }
                if (m > hz - 0.46f && m < hz + 0.46f && a < hx + 0.41f && b > hx - 0.41f) { Plank(a, hx - 0.41f); Plank(hx + 0.41f, b); } else Plank(a, b);
            }
            // Cut in round the hatch.
            foreach (var (a0, a1, b0, b1) in new[] { (hx - 0.43f, hx + 0.43f, hz - 0.64f, hz - 0.325f), (hx - 0.43f, hx + 0.43f, hz + 0.325f, hz + 0.64f), (hx - 0.43f, hx - 0.405f, hz - 0.33f, hz + 0.33f), (hx + 0.405f, hx + 0.43f, hz - 0.33f, hz + 0.33f) }) GBox(shell, "board", a0, a1, -0.024f, -0.006f, b0, b1, chip);
            var ground = new GameObject("floor"); ground.transform.SetParent(shell, false); ground.transform.localPosition = P((minX + maxX) / 2, -0.1f, deep / 2); ground.AddComponent<BoxCollider>().size = new Vector3(maxX - minX, 0.2f, deep);
            Ours("home.loft_hatch", shell, P(hx, 0, hz), 0); GBox(shell, "landing light", hx - 0.37f, hx + 0.37f, -2.5f, -2.49f, hz - 0.29f, hz + 0.29f, InteriorKit.Glow(InteriorKit.C("#8a7a60"), 0.35f));
            // One glass slate, for a bit of day.
            Slope("glass slate", 3.45f, 3.80f, run * 0.66f, run * 0.66f + 0.5f, 0.002f, 0.012f, true, InteriorKit.Glow(InteriorKit.C("#cfe0ee"), 2.2f)); foreach (float x in new[] { 3.42f, 3.80f }) Slope("trimmer", x, x + 0.03f, run * 0.66f - 0.03f, run * 0.66f + 0.53f, 0, 0.05f, true, wood);
            // The bulb, its flex over a nail, and the cable run along to it.
            void Lamp(Vector3 at, Color c, float range, float power, bool shade) { var go = new GameObject("light"); go.transform.SetParent(lights, false); go.transform.localPosition = at; var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = power; l.shadows = shade ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.85f; }
            var hang = P(3.3f, ridge - 0.52f, mid + 0.06f); InteriorKit.Sphere(dress, "bulb", hang, new Vector3(0.062f, 0.075f, 0.062f), InteriorKit.Glow(InteriorKit.C("#ffdca0"), 3.2f)); InteriorKit.Cyl(dress, "holder", hang + Vector3.up * 0.035f, 0.017f, 0.05f, InteriorKit.Mat("#1b1a19", 0.4f)); InteriorKit.Cyl(dress, "flex", hang + Vector3.up * 0.08f, 0.0035f, 0.26f, InteriorKit.Mat("#d8d4c6", 0.3f)); InteriorKit.Cyl(dress, "cable", P(minX, ridge - 0.17f, mid + 0.02f), 0.0045f, 3.3f - minX, InteriorKit.Mat("#c9c5b8", 0.3f), Vector3.right);
            Lamp(hang - Vector3.up * 0.10f, new Color(1f, 0.80f, 0.55f), 9.5f, 3.0f, true); Lamp(P(3.6f, 1.15f, mid + 1.5f), new Color(0.75f, 0.86f, 1f), 3.2f, 0.7f, false); Lamp(P(hx, -0.9f, hz), new Color(1f, 0.86f, 0.66f), 2.6f, 1.0f, false);
            BuildProps(); TownPlan.Skin.Over(root, shell, new Vector3(minX, 0, 0), new Vector3(maxX, ridge, deep), new Vector2(hx, hz), 0.8f); return root.gameObject;
        }
        /// <summary>One of our own models, in the room's own measure.</summary>
        static Transform Ours(string id, Transform parent, Vector3 at, float yaw) { var t = TownPlan.Plant.Put(id, parent, Vector3.zero, 0); if (t == null) return null; t.localPosition = at; t.localRotation = Quaternion.Euler(0, yaw, 0); return t; }
        /// <summary>One of our own models, put down as loft.json says: which, which way it faces, how high.</summary>
        void Kit(LevelData.Prop p, Newtonsoft.Json.Linq.JObject raw) { if (!string.IsNullOrEmpty(p.item)) Ours(p.item, props, P(p.x, raw?["up"] != null ? (float)raw["up"] : 0, p.z), raw?["yaw"] != null ? (float)raw["yaw"] : 0); }
    }
}
