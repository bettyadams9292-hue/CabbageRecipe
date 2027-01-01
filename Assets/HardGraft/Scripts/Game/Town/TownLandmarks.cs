using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The one thing in each district that stands nowhere else, drawn here at real sizes: the winding wheel on the Pit's welfare
    /// green, the quay crane, the gasholder's guide frame, the works chimney, the bottle kiln, the market cross, clocks,
    /// the war memorial, estate maps drawn from the real streets. Where they stand: DistrictIdentity.at, by way of TownPlaces.Plan.
    /// </summary>
    public sealed class TownLandmarks : IWorldLayer, ITrueHeight
    {
        public string Name => "town landmarks"; public int Order => 15; public float Radius => 380;
        public void Unload(RectInt cell) { }

        static readonly Color White = new Color(0.90f, 0.90f, 0.87f), Black = new Color(0.035f, 0.035f, 0.04f), Gold = new Color(0.78f, 0.60f, 0.24f), Sand = new Color(0.94f, 0.85f, 0.69f), Rust = new Color(0.36f, 0.20f, 0.13f);
        static Material Paint(Color c) => Smith.Paint(c);
        static Material Iron => TownMaterials.Get("DarkIron");
        /// <summary>Dressed sandstone, gone a bit grey.</summary>
        static Material Ashlar => ModelStock.Tint(TownMaterials.Concrete, Sand);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        Smith m; Joinery j; Vector3 o, at; float yaw; Transform parent;

        public IEnumerator Build(RectInt cell, Bounds area, Transform under)
        {
            var d = TownData.Load(); if (d == null) yield break; TownExtras.Load(d); var here = TownPlaces.marksIn.In(cell); if (here.Count == 0) yield break; var origin = new Vector3(cell.xMin, 0, cell.yMin); var smith = new Smith(origin); var signs = new Joinery();
            foreach (int i in here)
            {
                var k = TownPlaces.marks[i]; var q = DistrictIdentity.All[k.of]; m = smith; j = signs; o = origin; parent = under; yaw = k.yaw; float r = Reach(k.what); at = new Vector3(k.p.x, Level(k.p, r), k.p.y); m.Set(at, yaw); Draw(d, k, q); yield return null;
            }
            signs.turn = null; var go = signs.Finish("landmark lettering", under); if (go != null) go.transform.position = origin; yield return null; smith.pen.Finish("landmarks", under, ShadowCastingMode.On);
        }
        static float Reach(DistrictIdentity.Mark w) => w switch { DistrictIdentity.Mark.Gasholder => 11, DistrictIdentity.Mark.Crane or DistrictIdentity.Mark.Girder => 3.6f, DistrictIdentity.Mark.Kiln or DistrictIdentity.Mark.Wheel or DistrictIdentity.Mark.Memorial => 3, DistrictIdentity.Mark.Stack or DistrictIdentity.Mark.Cross => 2, DistrictIdentity.Mark.Arch => 2.4f, _ => 0.4f };
        /// <summary>The highest the ground comes under it: it stands level there, on footings that go down to the lowest.</summary>
        static float Level(Vector2 p, float r) { float y = Land.At(p.x, p.y); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; y = Mathf.Max(y, Land.At(p.x + Mathf.Sin(a) * r, p.y + Mathf.Cos(a) * r)); } return y; }
        const float Down = 1.2f;   // how deep a footing goes

        void Text(string face, string text, float u, float y, float z, float cap, float deep, float room, Color c, float glow = 0, bool plain = false, float gap = 0.05f, bool behind = false) { TownPlaces.Face(j, at - o, yaw + (behind ? 180 : 0)); Letters.Write(j, face, text, u, y, z, cap, deep, room, c, c, glow, gap, plain); }
        void Solid(string name, float x, float y, float z, float l, float h, float t, float spin = 0) => TownPlaces.Solid(parent, name, m.W(V(x, y + h / 2, z)), yaw + spin, V(l, h, t));

        /// <summary>A paved square under something that stands on grass, so the grass stops at its edge.</summary>
        void Apron(Material top, float half, float up = 0.05f)
        {
            m.Box(TownMaterials.Kerb, 0, up - 0.02f - Down, 0, half * 2 + 0.24f, Down, half * 2 + 0.24f); m.Box(top, 0, up - 0.2f, 0, half * 2, 0.2f, half * 2); var v = new List<Vector3>(); foreach (var (x, z) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) v.Add(m.W(V(x * (half + 0.15f), up, z * (half + 0.15f))) - o);
            Cover.GroundLog.Note("ground", o, TownMaterials.Flags, v, new List<int> { 0, 1, 2, 0, 2, 3 });
        }

        void Draw(TownData d, in TownPlaces.Mark k, DistrictIdentity q)
        {
            switch (k.what)
            {
                case DistrictIdentity.Mark.Clock: Clock(q); break;
                case DistrictIdentity.Mark.Wheel: Wheel(q); break;
                case DistrictIdentity.Mark.Crane: Crane(q); break;
                case DistrictIdentity.Mark.Gasholder: Gasholder(q); break;
                case DistrictIdentity.Mark.Stack: Stack(); break;
                case DistrictIdentity.Mark.Kiln: Kiln(); break;
                case DistrictIdentity.Mark.Cross: Cross(); break;
                case DistrictIdentity.Mark.Memorial: Memorial(); break;
                case DistrictIdentity.Mark.Tub: Tub(q); break;
                case DistrictIdentity.Mark.Arch: Arch(q); break;
                case DistrictIdentity.Mark.Girder: Girder(q); break;
                case DistrictIdentity.Mark.Obelisk: Obelisk(q); break;
                case DistrictIdentity.Mark.Map: Map(d, q); break;
                case DistrictIdentity.Mark.Totem: Totem(q); break;
                case DistrictIdentity.Mark.Lantern: Lantern(q); break;
                case DistrictIdentity.Mark.Gateposts: Gatepost(); break;
                case DistrictIdentity.Mark.Crown: Village(q, true); break;
                case DistrictIdentity.Mark.Gate: Village(q, false); break;
            }
        }

        // ------------------------------------------------------------------------------------------ the centre
        /// <summary>A cast-iron pillar clock, four faces lit from inside, stopped at twenty to five for as long as anyone remembers.</summary>
        void Clock(DistrictIdentity q)
        {
            var p = Paint(q.lamp); var gilt = Paint(Gold);
            m.Box(p, 0, -0.3f, 0, 0.62f, 0.42f, 0.62f); m.Box(p, 0, 0.12f, 0, 0.50f, 0.78f, 0.50f); m.Box(p, 0, 0.90f, 0, 0.60f, 0.07f, 0.60f); foreach (int s in new[] { -1, 1 }) { m.Box(gilt, s * 0.252f, 0.24f, 0, 0.012f, 0.54f, 0.32f); m.Box(gilt, 0, 0.24f, s * 0.252f, 0.32f, 0.54f, 0.012f); m.Box(p, s * 0.256f, 0.27f, 0, 0.012f, 0.48f, 0.26f); m.Box(p, 0, 0.27f, s * 0.256f, 0.26f, 0.48f, 0.012f); }
            m.Lathe(p, 0, 0, 0, 20, 0.21f, 0.97f, 0.22f, 1.02f, 0.15f, 1.08f, 0.13f, 1.14f, 0.115f, 1.9f, 0.105f, 2.75f, 0.15f, 2.80f, 0.15f, 2.86f, 0.10f, 2.92f, 0.13f, 3.02f, 0.24f, 3.10f, 0.26f, 3.16f); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; var u = V(Mathf.Sin(a), 0, Mathf.Cos(a)); m.Rod(p, u * 0.120f + Vector3.up * 1.18f, u * 0.106f + Vector3.up * 2.70f, 0.012f, 0.011f, 5); }
            foreach (float y in new[] { 1.11f, 2.83f }) m.Lathe(gilt, 0, 0, 0, 20, 0.152f, y - 0.02f, 0.162f, y, 0.152f, y + 0.02f);
            // The head: a case with a round face on each side, and a cap like a pepper pot.
            m.Box(p, 0, 3.14f, 0, 0.70f, 0.82f, 0.70f); m.Box(p, 0, 3.94f, 0, 0.84f, 0.07f, 0.84f); m.Taper(p, 0, 4.0f, 0, 0.74f, 0.74f, 0.20f, 0.20f, 0.34f); m.Lathe(p, 0, 0, 0, 14, 0.10f, 4.34f, 0.12f, 4.40f, 0.05f, 4.46f); m.Lathe(gilt, 0, 0, 0, 14, 0.045f, 4.45f, 0.075f, 4.51f, 0.045f, 4.58f, 0.016f, 4.62f, 0.012f, 4.86f, 0, 4.90f);
            for (int s = 0; s < 4; s++)
            {
                TownPlaces.Face(j, at - o, yaw + s * 90); const float y0 = 3.55f, z = 0.352f; int n = j.Count; j.Ink(new Color(0.93f, 0.90f, 0.80f), 0.55f, 0.55f); j.Point(V(0, y0, z), Vector3.forward); for (int i = 0; i <= 32; i++) { float a = i * Mathf.PI / 16; j.Point(V(Mathf.Sin(a) * 0.30f, y0 + Mathf.Cos(a) * 0.30f, z), Vector3.forward); } for (int i = 1; i <= 32; i++) j.Tri(n, n + i, n + i + 1);
                j.Ink(Gold, 0.65f); for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16; Vector3 P(float t, float r, float dz) => V(Mathf.Sin(t) * r, y0 + Mathf.Cos(t) * r, z + dz); j.Quad(P(a, 0.295f, 0), P(b, 0.295f, 0), P(b, 0.310f, 0.022f), P(a, 0.310f, 0.022f), V(-Mathf.Sin((a + b) / 2), -Mathf.Cos((a + b) / 2), 0.7f).normalized); j.Quad(P(a, 0.310f, 0.022f), P(b, 0.310f, 0.022f), P(b, 0.332f, 0.022f), P(a, 0.332f, 0.022f), Vector3.forward); j.Quad(P(a, 0.332f, 0.022f), P(b, 0.332f, 0.022f), P(b, 0.336f, -0.004f), P(a, 0.336f, -0.004f), V(Mathf.Sin((a + b) / 2), Mathf.Cos((a + b) / 2), 0)); }
                // Hours, then the hands: the way round as you look at it is clockwise, so turned by minus the angle about the face's own middle.
                void Hand(float turn, float from, float to, float w, float dz) { j.turn = Matrix4x4.TRS(at - o, Quaternion.Euler(0, yaw + s * 90, 0), Vector3.one) * Matrix4x4.Translate(V(0, y0, z)) * Matrix4x4.Rotate(Quaternion.AngleAxis(turn, Vector3.forward)); j.Box(-w / 2, w / 2, from, to, dz, dz + 0.004f, 0.001f); }
                j.Ink(Black, 0.4f); for (int h = 0; h < 12; h++) Hand(h * 30, h % 3 == 0 ? 0.205f : 0.235f, 0.275f, h % 3 == 0 ? 0.026f : 0.015f, 0.001f); Hand(140, -0.04f, 0.155f, 0.024f, 0.006f); Hand(240, -0.05f, 0.245f, 0.016f, 0.011f);
                TownPlaces.Face(j, at - o, yaw + s * 90); Letters.Write(j, "serif", "BRACK", 0, 3.19f, 0.352f, 0.055f, 0.005f, 0.5f, Gold, Gold, 0, 0.1f);
            }
            Solid("clock", 0, 0, 0, 0.62f, 4, 0.62f);
        }

        /// <summary>The market cross: worn round steps, an eight-sided shaft and a ball on top.</summary>
        void Cross()
        {
            var s = Ashlar; Apron(TownMaterials.Setts, 2.0f); m.Lathe(s, 0, 0, 0, 40, 1.72f, -0.3f, 1.72f, 0.20f, 1.70f, 0.225f, 1.32f, 0.225f, 1.32f, 0.405f, 1.30f, 0.43f, 0.94f, 0.43f, 0.94f, 0.61f, 0.92f, 0.635f, 0, 0.635f);
            m.Taper(s, 0, 0.63f, 0, 0.74f, 0.74f, 0.70f, 0.70f, 0.52f); m.Taper(s, 0, 1.15f, 0, 0.60f, 0.60f, 0.36f, 0.36f, 0.12f); m.Lathe(s, 0, 0, 0, 24, 0.165f, 1.26f, 0.16f, 1.32f, 0.145f, 1.40f, 0.115f, 3.55f, 0.15f, 3.60f, 0.15f, 3.66f, 0.20f, 3.72f, 0.24f, 3.80f, 0.24f, 3.88f, 0.10f, 3.92f, 0.10f, 3.98f, 0.17f, 4.05f, 0.205f, 4.17f, 0.17f, 4.29f, 0.07f, 4.37f, 0, 4.38f); m.Rod(Paint(Gold), V(0, 4.36f, 0), V(0, 4.92f, 0), 0.016f, 0.012f, 8); m.Rod(Paint(Gold), V(-0.15f, 4.74f, 0), V(0.15f, 4.74f, 0), 0.013f, 0.013f, 8);
            for (int i = 0; i < 2; i++) Text("serif", i == 0 ? "OLD MARKET" : "FAIR WEIGHT", 0, 0.90f, 0.356f, 0.075f, 0.006f, 0.56f, new Color(0.20f, 0.16f, 0.11f), 0, true, 0.06f, i == 1);
            Solid("market cross", 0, 0, 0, 2.6f, 0.43f, 2.6f); Solid("market cross", 0, 0, 0, 2.6f, 0.43f, 2.6f, 45); Solid("market cross", 0, 0.4f, 0, 0.8f, 3.8f, 0.8f);
        }

        /// <summary>The town's war memorial: three steps, a die with the words on it, a tapering cross, and a wreath left there.</summary>
        void Memorial()
        {
            var s = Ashlar; Apron(TownMaterials.Flags, 3.2f); m.Box(s, 0, -0.2f, 0, 4.3f, 0.41f, 4.3f); m.Box(s, 0, 0.21f, 0, 3.4f, 0.17f, 3.4f); m.Box(s, 0, 0.38f, 0, 2.5f, 0.17f, 2.5f);
            m.Taper(s, 0, 0.55f, 0, 1.66f, 1.66f, 1.50f, 1.50f, 0.22f); m.Box(s, 0, 0.77f, 0, 1.30f, 1.36f, 1.30f); m.Box(s, 0, 2.13f, 0, 1.56f, 0.13f, 1.56f); m.Taper(s, 0, 2.26f, 0, 1.30f, 1.30f, 0.74f, 0.74f, 0.26f);
            m.Bar(s, V(0, 2.5f, 0), V(0, 6.5f, 0), 0.52f, 0.40f, 0.32f, 0.26f); m.Bar(s, V(0, 5.55f, 0), V(-0.80f, 5.55f, 0), 0.30f, 0.34f, 0.26f, 0.38f); m.Bar(s, V(0, 5.55f, 0), V(0.80f, 5.55f, 0), 0.30f, 0.34f, 0.26f, 0.38f); var bronze = Paint(new Color(0.23f, 0.17f, 0.09f)); m.Bar(bronze, V(0, 3.5f, 0.235f), V(0, 5.5f, 0.175f), 0.10f, 0.03f, 0.13f, 0.03f); m.Bar(bronze, V(-0.24f, 5.12f, 0.19f), V(0.24f, 5.12f, 0.19f), 0.03f, 0.05f);
            var cut = new Color(0.13f, 0.11f, 0.08f); Text("serif", "BRACK", 0, 1.90f, 0.651f, 0.15f, 0.006f, 1.0f, cut, 0, true, 0.12f); Text("serif", "REMEMBERS", 0, 1.70f, 0.651f, 0.11f, 0.006f, 1.05f, cut, 0, true, 0.09f); Text("serifItalic", "They went from these streets", 0, 1.49f, 0.651f, 0.065f, 0.005f, 1.10f, cut, 0, true); Text("serif", "LEST WE FORGET", 0, 1.86f, 0.651f, 0.10f, 0.006f, 1.10f, cut, 0, true, 0.08f, true);
            // The wreath, leaning on the die.
            var red = Paint(new Color(0.62f, 0.03f, 0.03f)); var leaf = Paint(new Color(0.05f, 0.12f, 0.05f)); for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9; Vector3 c = V(Mathf.Sin(a) * 0.17f, 0.77f + 0.21f + Mathf.Cos(a) * 0.17f, 0.80f - Mathf.Cos(a) * 0.04f), n = V(0, 0.25f, 1).normalized; m.Rod(leaf, c - n * 0.03f, c, 0.050f, 0.046f, 6); m.Rod(red, c, c + n * 0.014f, 0.040f, 0.036f, 8); m.Rod(Paint(Black), c + n * 0.013f, c + n * 0.022f, 0.012f, 0.009f, 6); }
            Solid("memorial steps", 0, 0, 0, 4.3f, 0.21f, 4.3f); Solid("memorial steps", 0, 0.2f, 0, 3.4f, 0.18f, 3.4f); Solid("memorial steps", 0, 0.38f, 0, 2.5f, 0.17f, 2.5f); Solid("memorial", 0, 0.5f, 0, 1.5f, 6, 1.5f);
        }

        // ------------------------------------------------------------------------------------------ work
        /// <summary>The winding wheel off the headgear, set up on two stone cheeks: five metres of cast iron.</summary>
        void Wheel(DistrictIdentity q)
        {
            Apron(TownMaterials.Flags, 2.9f); var p = Paint(q.sign); var s = Ashlar; const float hub = 2.95f, R = 2.45f; var c = V(0, hub, 0);
            foreach (int k in new[] { -1, 1 }) { m.Taper(s, 0, -0.1f, k * 0.72f, 2.30f, 0.62f, 1.10f, 0.50f, 2.62f); m.Box(s, 0, 2.52f, k * 0.72f, 1.24f, 0.12f, 0.62f); m.Box(p, 0, 2.64f, k * 0.72f, 0.86f, 0.10f, 0.34f); m.Hoop(p, V(0, hub, k * 0.72f), 0.21f, 0.30f, 0.09f, 20); foreach (int x in new[] { -1, 1 }) m.Rod(Iron, V(x * 0.34f, 2.72f, k * 0.72f), V(x * 0.34f, 2.80f, k * 0.72f), 0.034f, 0.034f, 6); }
            // A grooved rim for the rope: two flanges and the tread between.
            m.Hoop(p, c + V(0, 0, 0.115f), R, 0.05f, 0.20f, 48); m.Hoop(p, c - V(0, 0, 0.115f), R, 0.05f, 0.20f, 48); m.Hoop(p, c, R - 0.055f, 0.19f, 0.09f, 48); m.Rod(Iron, c - V(0, 0, 1.06f), c + V(0, 0, 1.06f), 0.115f, 0.115f, 18); m.Hoop(p, c, 0.27f, 0.62f, 0.30f, 24);
            for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Mathf.PI / 8; int side = (i & 1) * 2 - 1; Vector3 u = V(Mathf.Sin(a), Mathf.Cos(a), 0); m.Rod(p, c + u * 0.36f + V(0, 0, side * 0.24f), c + u * (R - 0.09f) + V(0, 0, side * 0.05f), 0.036f, 0.030f, 8); m.Rod(p, c + u * (R - 0.19f) + V(0, 0, side * 0.06f), c + u * (R - 0.08f) + V(0, 0, side * 0.05f), 0.055f, 0.062f, 8); }
            // A length of the old rope still over the top, shackled down.
            var rope = Paint(new Color(0.12f, 0.11f, 0.10f)); for (int i = 0; i < 14; i++) { float a = Mathf.Lerp(-1.45f, 1.45f, i / 14f), b = Mathf.Lerp(-1.45f, 1.45f, (i + 1) / 14f); m.Rod(rope, c + V(Mathf.Sin(a), Mathf.Cos(a), 0) * (R + 0.02f), c + V(Mathf.Sin(b), Mathf.Cos(b), 0) * (R + 0.02f), 0.030f, 0.030f, 7); }
            // The plaque on the front cheek.
            m.Box(Paint(Black), 0, 1.05f, 1.0f, 1.08f, 0.62f, 0.05f); Text("serif", "THE PIT", 0, 1.50f, 1.027f, 0.13f, 0.010f, 0.9f, Gold); Text("plain", "This wheel wound them down", 0, 1.32f, 1.027f, 0.048f, 0.005f, 0.98f, White, 0, true); Text("plain", "and, most days, wound them back", 0, 1.23f, 1.027f, 0.048f, 0.005f, 0.98f, White, 0, true);
            Solid("winding wheel", 0, 0, 0, 2.2f, 2.8f, 2.1f); Solid("winding wheel", 0, 0, 0, 4.8f, 5.4f, 0.4f);
        }

        /// <summary>A fixed quay crane on its iron drum: cab, lattice jib over the water, hook on its chain; mooring posts and chain along the edge.</summary>
        void Crane(DistrictIdentity q)
        {
            var body = Paint(new Color(0.40f, 0.27f, 0.10f)); var iron = Paint(new Color(0.19f, 0.21f, 0.23f)); var stone = TownMaterials.Concrete; m.Box(stone, 0, -2.8f, 0, 3.6f, 3.15f, 3.6f); m.Lathe(iron, 0, 0, 0, 28, 1.45f, 0.35f, 1.45f, 0.47f, 1.12f, 0.52f, 1.02f, 2.45f, 1.30f, 2.55f, 1.30f, 2.72f, 0, 2.74f); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; m.Rod(iron, V(Mathf.Sin(a) * 1.30f, 0.46f, Mathf.Cos(a) * 1.30f), V(Mathf.Sin(a) * 1.30f, 0.53f, Mathf.Cos(a) * 1.30f), 0.045f, 0.045f, 6); m.Bar(iron, V(Mathf.Sin(a) * 1.10f, 0.52f, Mathf.Cos(a) * 1.10f), V(Mathf.Sin(a) * 1.03f, 2.46f, Mathf.Cos(a) * 1.03f), 0.05f, 0.10f); }
            // The deck, the cab with its windows, the winch house and its ballast.
            m.Box(iron, 0, 2.74f, -0.7f, 2.7f, 0.22f, 4.4f); m.Box(body, 0.55f, 2.96f, -1.25f, 1.55f, 2.15f, 2.5f); m.Box(iron, 0.55f, 5.11f, -1.25f, 1.75f, 0.09f, 2.75f); m.Box(stone, 0, 2.96f, -2.62f, 2.5f, 1.25f, 0.42f); m.Box(body, -0.80f, 2.96f, -0.55f, 0.80f, 1.05f, 1.6f); m.Rod(iron, V(-1.28f, 3.55f, 0.52f), V(-0.32f, 3.55f, 0.52f), 0.26f, 0.26f, 18);
            var glass = Paint(new Color(0.07f, 0.10f, 0.12f)); m.Box(glass, 0.55f, 3.95f, 0.005f, 1.22f, 0.85f, 0.03f); foreach (int s in new[] { -1, 1 }) m.Box(glass, 0.55f + s * 0.778f, 3.95f, -0.62f, 0.03f, 0.85f, 0.95f); foreach (float x in new[] { -0.08f, 0.55f, 1.18f }) m.Box(body, x, 3.90f, 0.02f, 0.06f, 0.95f, 0.05f);
            // Jib, mast and stays.
            Vector3 foot = V(-0.15f, 3.0f, 1.30f), tip = V(-0.15f, 12.2f, 9.4f), mast = V(-0.15f, 7.4f, -1.9f); m.Lattice(body, foot, tip, 0.95f, 0.34f, 11, 0.055f); foreach (int s in new[] { -1, 1 }) { m.Bar(body, V(-0.15f + s * 0.95f, 2.95f, -0.3f), mast + V(s * 0.12f, 0, 0), 0.13f, 0.10f); m.Bar(body, V(-0.15f + s * 0.95f, 2.95f, -2.5f), mast + V(s * 0.12f, 0, 0), 0.13f, 0.10f); m.Rod(iron, mast + V(s * 0.12f, 0, 0), tip + V(s * 0.13f, 0, 0), 0.022f, 0.022f, 6); }
            m.Rod(iron, mast - V(0.22f, 0, 0), mast + V(0.22f, 0, 0), 0.17f, 0.17f, 16); m.Rod(iron, tip - V(0.17f, 0, 0), tip + V(0.17f, 0, 0), 0.26f, 0.26f, 18); m.Rod(iron, V(-0.15f, 3.8f, 0.52f), tip + V(0, 0.26f, 0), 0.014f, 0.014f, 5);
            // The hook, well up out of anybody's way.
            Vector3 drop = tip + V(0, -0.1f, 0.26f), block = drop + V(0, -4.4f, 0); m.Rod(iron, drop, block, 0.014f, 0.014f, 5); m.Box(iron, block.x, block.y - 0.42f, block.z, 0.24f, 0.44f, 0.20f); for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-0.3f, 3.9f, i / 9f), b = Mathf.Lerp(-0.3f, 3.9f, (i + 1) / 9f); Vector3 c = block + V(0, -0.72f, 0); m.Rod(iron, c + V(0, Mathf.Cos(a), Mathf.Sin(a)) * 0.15f, c + V(0, Mathf.Cos(b), Mathf.Sin(b)) * 0.15f, 0.038f, i == 8 ? 0.012f : 0.038f, 8); }
            // A ladder up to the deck.
            foreach (int s in new[] { -1, 1 }) m.Bar(iron, V(1.52f, 0.35f, -0.9f + s * 0.2f), V(1.42f, 3.7f, -0.9f + s * 0.2f), 0.05f, 0.03f); for (int i = 0; i < 9; i++) { float t = (i + 0.7f) / 10; m.Rod(iron, V(1.52f - t * 0.1f, 0.35f + t * 3.35f, -1.1f), V(1.52f - t * 0.1f, 0.35f + t * 3.35f, -0.7f), 0.013f, 0.013f, 6); }
            Text("stencil", "CANAL DOCKS", 0, 3.10f + 0.48f, 2.831f, 0.24f, 0.008f, 2.2f, White, 0, true, 0.06f, true);
            // Round it: four mooring posts and a slack chain between.
            var post = Paint(q.post); var posts = new[] { V(-2.45f, 0, -2.45f), V(-2.45f, 0, 2.45f), V(2.45f, 0, 2.45f), V(2.45f, 0, -2.45f) }; for (int i = 0; i < 4; i++) { var a = posts[i]; float y = Ground(a); a.y = y; m.Lathe(post, a.x, a.y, a.z, 20, 0.24f, -0.3f, 0.24f, 0.04f, 0.16f, 0.09f, 0.13f, 0.44f, 0.21f, 0.56f, 0.225f, 0.66f, 0.19f, 0.74f, 0.09f, 0.79f, 0, 0.80f); Solid("mooring post", a.x, a.y, a.z, 0.36f, 0.8f, 0.36f); if (i == 3) continue; var b = posts[i + 1]; b.y = Ground(b); Chain(iron, a + V(0, 0.50f, 0), b + V(0, 0.50f, 0), 0.30f); }
            Solid("crane", 0, 0, 0, 3.6f, 0.35f, 3.6f); Solid("crane", 0, 0.3f, 0, 2.2f, 2.5f, 2.2f); Solid("crane", 0, 2.74f, -0.7f, 2.7f, 2.4f, 4.4f);
        }
        /// <summary>The ground under a point of the thing, in its own measure.</summary>
        float Ground(Vector3 p) { var w = m.W(p); return Land.At(w.x, w.z) - at.y; }
        /// <summary>A hanging chain: links turned every other way.</summary>
        void Chain(Material mat, Vector3 a, Vector3 b, float sag)
        {
            float len = (b - a).magnitude; int n = Mathf.CeilToInt(len / 0.13f); Vector3 P(float t) => Vector3.Lerp(a, b, t) - Vector3.up * (4 * sag * t * (1 - t)); var side = Vector3.Cross(Vector3.up, (b - a).normalized).normalized;
            for (int i = 0; i < n; i++) { Vector3 p = P(i / (float)n), q = P((i + 1f) / n), d = (q - p) * 0.12f, w = ((i & 1) == 0 ? side : Vector3.Cross(side, (q - p).normalized)) * 0.030f; m.Rod(mat, p - d + w, q + d + w, 0.012f, 0.012f, 5); m.Rod(mat, p - d - w, q + d - w, 0.012f, 0.012f, 5); m.Rod(mat, p - d + w, p - d - w, 0.012f, 0.012f, 5); m.Rod(mat, q + d + w, q + d - w, 0.012f, 0.012f, 5); }
        }

        /// <summary>The gasholder's guide frame, the lift sunk in its tank: twelve lattice standards, three rings of girder, tie rods crossed between.</summary>
        void Gasholder(DistrictIdentity q)
        {
            var iron = Paint(new Color(0.21f, 0.27f, 0.22f)); var bell = ModelStock.Tint(TownMaterials.Get("Steel"), new Color(0.62f, 0.48f, 0.38f)); const float R = 10.3f, H = 17; const int N = 12;
            m.Lathe(TownMaterials.Get("BrickSoot"), 0, 0, 0, 48, 10.9f, -3.2f, 10.9f, 1.0f); m.Lathe(TownMaterials.Concrete, 0, 0, 0, 48, 10.98f, 1.0f, 10.98f, 1.12f, 9.7f, 1.14f, 9.7f, -3.2f); m.Lathe(bell, 0, 0, 0, 48, 9.35f, -3.2f, 9.35f, 3.9f, 9.28f, 4.0f, 6.5f, 4.55f, 3.2f, 4.85f, 0, 4.95f); foreach (float y in new[] { 1.7f, 2.8f, 3.86f }) m.Lathe(bell, 0, 0, 0, 48, 9.36f, y - 0.07f, 9.46f, y - 0.05f, 9.46f, y + 0.05f, 9.36f, y + 0.07f);
            Vector3 P(int i, float y) { float a = i * Mathf.PI * 2 / N; return V(Mathf.Sin(a) * R, y, Mathf.Cos(a) * R); }
            for (int i = 0; i < N; i++)
            {
                m.Lattice(iron, P(i, 1.1f), P(i, H), 0.62f, 0.46f, 16, 0.065f); var top = P(i, H); m.Lathe(iron, top.x, 0, top.z, 12, 0.30f, H, 0.30f, H + 0.08f, 0.10f, H + 0.14f, 0.17f, H + 0.30f, 0.10f, H + 0.46f, 0.02f, H + 0.62f, 0, H + 0.63f);
                foreach (float y in new[] { 6.4f, 11.6f, 16.6f }) { Vector3 a = P(i, y), b = P(i + 1, y); foreach (int s in new[] { 0, 1 }) m.Bar(iron, a + Vector3.up * (s * 0.55f - 0.55f), b + Vector3.up * (s * 0.55f - 0.55f), 0.13f, 0.09f); for (int e = 0; e < 6; e++) { Vector3 g = Vector3.Lerp(a, b, e / 6f), h = Vector3.Lerp(a, b, (e + 1) / 6f); m.Bar(iron, (e & 1) == 0 ? g - Vector3.up * 0.52f : g, (e & 1) == 0 ? h : h - Vector3.up * 0.52f, 0.06f, 0.03f); } }
                foreach (var (y0, y1) in new[] { (1.3f, 5.8f), (6.4f, 11.0f), (11.6f, 16.0f) }) { m.Rod(iron, P(i, y0), P(i + 1, y1), 0.022f, 0.022f, 5); m.Rod(iron, P(i, y1), P(i + 1, y0), 0.022f, 0.022f, 5); }
                // The roller that keeps the lift upright, and the wall that keeps you out.
                float a0 = i * Mathf.PI * 2 / N; Vector3 u = V(Mathf.Sin(a0), 0, Mathf.Cos(a0)), v = V(u.z, 0, -u.x); m.Bar(iron, u * 9.2f + Vector3.up * 4.05f, u * 9.95f + Vector3.up * 4.35f, 0.12f, 0.16f); m.Rod(iron, u * 9.98f - v * 0.10f + Vector3.up * 4.35f, u * 9.98f + v * 0.10f + Vector3.up * 4.35f, 0.17f, 0.17f, 14);
                Solid("gasholder", u.x * 10.4f, -1, u.z * 10.4f, 5.7f, 6, 1.0f, a0 * Mathf.Rad2Deg);
            }
        }

        /// <summary>The works chimney: a square plinth, twenty-six metres of tapering brick strapped with iron, and the name down it in white.</summary>
        void Stack()
        {
            var brick = TownMaterials.Get("BrickSoot"); const float H = 26; float R(float y) => Mathf.Lerp(1.42f, 0.92f, Mathf.InverseLerp(3.3f, H, y)); m.Box(brick, 0, -Down, 0, 3.7f, Down + 2.7f, 3.7f); m.Box(TownMaterials.Concrete, 0, 2.7f, 0, 3.95f, 0.16f, 3.95f); m.Taper(brick, 0, 2.86f, 0, 3.3f, 3.3f, 2.9f, 2.9f, 0.45f);
            m.Lathe(brick, 0, 0, 0, 32, R(3.3f), 3.2f, R(12), 12, R(20), 20, R(24), 24, R(24) + 0.10f, 24.12f, R(24) + 0.10f, 24.45f, R(24) + 0.20f, 24.55f, R(24) + 0.20f, 25.0f, R(24) + 0.06f, 25.2f, R(H), H - 0.2f, R(H) + 0.07f, H - 0.12f, R(H) + 0.07f, H, R(H) - 0.25f, H, R(H) - 0.30f, H - 1.6f); foreach (float y in new[] { 5.2f, 7.6f, 10.2f, 13.2f, 16.4f, 19.6f, 22.6f }) m.Lathe(Iron, 0, 0, 0, 32, R(y), y - 0.05f, R(y) + 0.028f, y - 0.045f, R(y) + 0.028f, y + 0.045f, R(y), y + 0.05f);
            // Its iron door, long since rusted shut, the conductor, and what's left of the paint.
            var door = Paint(Rust); m.Box(door, 0, 0, 1.85f, 1.0f, 1.55f, 0.07f); m.Box(TownMaterials.Concrete, 0, 1.55f, 1.86f, 1.4f, 0.24f, 0.16f); foreach (float y in new[] { 0.35f, 1.12f }) m.Box(Iron, 0, y, 1.89f, 0.9f, 0.07f, 0.03f); m.Rod(Iron, V(1.5f, 2.9f, 0), V(R(H) + 0.10f, H + 1.3f, 0), 0.018f, 0.012f, 5);
            const string name = "HARROW&LOWE"; var paint = new Color(0.74f, 0.72f, 0.66f); foreach (bool behind in new[] { false, true }) for (int i = 0; i < name.Length; i++) { float y = 22.0f - i * 1.05f; Text("condensed", name.Substring(i, 1), 0, y, R(y) - 0.045f, 0.80f, 0.07f, 0.62f, paint, 0, false, 0.03f, behind); }
            Solid("chimney", 0, -1, 0, 3.7f, 4, 3.7f); Solid("chimney", 0, 3, 0, 2.6f, H - 3, 2.6f);
        }

        /// <summary>A bottle kiln, the last of the pottery: three metres across the hearth, hooped with iron, narrowing to its neck.</summary>
        void Kiln()
        {
            var brick = TownMaterials.Get("BrickOld"); Apron(TownMaterials.Setts, 3.55f); m.Lathe(brick, 0, 0, 0, 40, 3.12f, -0.2f, 3.12f, 0.35f, 3.05f, 0.40f, 3.08f, 1.6f, 3.0f, 3.0f, 2.72f, 4.6f, 2.24f, 6.2f, 1.70f, 7.7f, 1.27f, 9.1f, 1.02f, 10.4f, 0.92f, 11.6f, 0.92f, 12.2f, 1.04f, 12.3f, 1.04f, 12.52f, 1.12f, 12.6f, 1.12f, 12.9f, 0.86f, 12.95f, 0.80f, 11.4f);
            foreach (var (y, r) in new[] { (0.95f, 3.075f), (1.95f, 3.065f), (2.95f, 3.005f), (3.95f, 2.84f), (5.1f, 2.575f) }) m.Lathe(Iron, 0, 0, 0, 40, r, y - 0.05f, r + 0.032f, y - 0.045f, r + 0.032f, y + 0.045f, r - 0.03f, y + 0.05f);
            // The wicket, boarded up; the fire mouths round the foot.
            var boards = TownMaterials.Get("BoardsDark"); m.Box(brick, 0, -0.1f, 2.98f, 1.75f, 2.28f, 0.52f); m.Box(TownMaterials.Concrete, 0, 2.18f, 3.0f, 1.95f, 0.18f, 0.60f); m.Box(boards, 0, 0.02f, 3.235f, 1.12f, 1.92f, 0.05f); foreach (float y in new[] { 0.4f, 1.45f }) m.Box(Iron, 0, y, 3.27f, 1.08f, 0.06f, 0.02f);
            for (int i = 1; i < 8; i++) { float a = i * 45, r = a * Mathf.Deg2Rad; Vector3 u = V(Mathf.Sin(r), 0, Mathf.Cos(r)); m.Box(brick, u.x * 3.05f, -0.1f, u.z * 3.05f, 0.95f, 0.85f, 0.50f, a); m.Box(Paint(Black), u.x * 3.295f, 0.06f, u.z * 3.295f, 0.52f, 0.42f, 0.03f, a); m.Box(Iron, u.x * 3.31f, 0.47f, u.z * 3.31f, 0.70f, 0.06f, 0.04f, a); }
            m.Box(Paint(new Color(0.08f, 0.22f, 0.26f)), 1.22f, 1.25f, 2.92f, 0.62f, 0.44f, 0.10f, 22); foreach (int k in new[] { 0, 45 }) { Solid("kiln", 0, 0, 0, 5.8f, 3.4f, 2.9f, k); Solid("kiln", 0, 0, 0, 5.8f, 3.4f, 2.9f, k + 90); }
            Solid("kiln", 0, 3, 0, 4.0f, 9, 4.0f); Solid("kiln", 0, 0, 2.98f, 1.75f, 2.3f, 0.55f);
        }

        /// <summary>A coal tub on a length of rail, full to the top and planted round.</summary>
        void Tub(DistrictIdentity q)
        {
            Apron(TownMaterials.Get("Gravel"), 1.55f, 0.03f); var iron = Paint(new Color(0.16f, 0.13f, 0.11f)); var wood = TownMaterials.Get("Timber"); for (int i = 0; i < 4; i++) m.Box(wood, -1.2f + i * 0.8f, 0, 0, 0.22f, 0.12f, 1.35f); foreach (int s in new[] { -1, 1 }) { m.Box(Iron, 0, 0.12f, s * 0.36f, 3.0f, 0.025f, 0.12f); m.Box(Iron, 0, 0.14f, s * 0.36f, 3.0f, 0.07f, 0.025f); m.Box(Iron, 0, 0.21f, s * 0.36f, 3.0f, 0.03f, 0.055f); }
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { var c = V(e * 0.42f, 0.42f, s * 0.36f); m.Hoop(iron, c, 0.155f, 0.06f, 0.05f, 20); m.Rod(iron, c - V(0, 0, 0.022f), c + V(0, 0, 0.022f), 0.135f, 0.135f, 16); m.Rod(Iron, c + V(0, 0, s * 0.02f), c + V(0, 0, s * 0.10f), 0.045f, 0.038f, 10); }
            m.Box(iron, 0, 0.52f, 0, 1.62f, 0.10f, 0.52f); m.Taper(iron, 0, 0.62f, 0, 1.30f, 0.66f, 1.66f, 0.98f, 0.72f); foreach (int s in new[] { -1, 1 }) { m.Box(iron, 0, 1.30f, s * 0.49f, 1.74f, 0.07f, 0.05f); m.Box(iron, s * 0.83f, 1.30f, 0, 0.05f, 0.07f, 1.03f); m.Rod(Iron, V(s * 0.81f, 0.57f, 0), V(s * 1.02f, 0.57f, 0), 0.030f, 0.030f, 8); foreach (float x in new[] { -0.45f, 0, 0.45f }) m.Bar(iron, V(x, 0.62f, s * 0.335f), V(x * 1.2f, 1.32f, s * 0.50f), 0.05f, 0.03f); }
            var coal = ModelStock.Tint(TownMaterials.Get("Soil"), new Color(0.18f, 0.18f, 0.20f)); m.pen.Mound(coal, m.W(V(0, 1.27f, 0)), yaw, 0.80f, 0.45f, 0.30f, (a, b) => TownBuildings.Hash(a * 31 + b, 91) % 100 / 100f); var green = TownMaterials.Get("Hedge"); for (int i = 0; i < 6; i++) { int n = i; m.pen.Mound(green, m.W(V(-1.25f + i * 0.5f, 0.03f, i % 2 == 0 ? 1.12f : 1.22f)), i * 63, 0.27f, 0.22f, 0.30f, (a, b) => TownBuildings.Hash(n * 131 + a * 31 + b, 79) % 100 / 100f); }
            foreach (int s in new[] { -1, 1 }) m.Box(Paint(q.sign), 0, 0.88f, s * 0.435f, 1.34f, 0.20f, 0.05f); Text("heavy", "ASHBY MOOR", 0, 0.98f, 0.462f, 0.13f, 0.010f, 1.2f, White); Text("heavy", "ASHBY MOOR", 0, 0.98f, 0.462f, 0.13f, 0.010f, 1.2f, White, 0, false, 0.05f, true); Solid("coal tub", 0, 0, 0, 1.9f, 1.4f, 1.0f);
        }

        // ------------------------------------------------------------------------------------------ ways in and names
        /// <summary>The ground's old gate: brick piers, an iron overthrow and the name in it.</summary>
        void Arch(DistrictIdentity q)
        {
            var brick = TownMaterials.Get("BrickRed"); var iron = Paint(q.rail); const float X = 2.1f; foreach (int s in new[] { -1, 1 }) { float g = Mathf.Min(0, Ground(V(s * X, 0, 0))); m.Box(brick, s * X, g - 0.5f, 0, 0.62f, 3.15f - g, 0.62f); m.Box(TownMaterials.Concrete, s * X, g - 0.5f, 0, 0.74f, 0.80f, 0.74f); m.Box(TownMaterials.Concrete, s * X, 2.65f, 0, 0.80f, 0.12f, 0.80f); m.Taper(TownMaterials.Concrete, s * X, 2.77f, 0, 0.70f, 0.70f, 0.18f, 0.18f, 0.24f); m.Lathe(TownMaterials.Concrete, s * X, 0, 0, 20, 0.09f, 3.0f, 0.10f, 3.04f, 0.19f, 3.14f, 0.215f, 3.25f, 0.19f, 3.36f, 0.10f, 3.45f, 0, 3.47f); Solid("gate pier", s * X, -0.5f, 0, 0.74f, 3.6f, 0.74f); }
            Vector3 A(float t, float lift) => V(Mathf.Lerp(-X + 0.30f, X - 0.30f, t), 2.62f + lift + Mathf.Sin(t * Mathf.PI) * 0.62f, 0); foreach (float lift in new[] { 0f, 0.46f }) for (int i = 0; i < 20; i++) m.Rod(iron, A(i / 20f, lift), A((i + 1) / 20f, lift), 0.026f, 0.026f, 8); for (int i = 0; i <= 20; i += 20) m.Rod(iron, A(i / 20f, 0), A(i / 20f, 0.46f), 0.024f, 0.024f, 8);
            // The letters stand on the lower bar and follow it round, one by one, to be read from either side.
            const string name = "KIRKGATE GROUND"; float w = 0; const float cap = 0.27f, gap = 0.055f; foreach (char c in name) w += (c == ' ' ? 0.10f : Letters.Measure("heavy", c.ToString()) * cap) + gap; foreach (bool behind in new[] { false, true }) { float x = -w / 2; foreach (char c in name) { float l = c == ' ' ? 0.10f : Letters.Measure("heavy", c.ToString()) * cap; if (c != ' ') { float u = x + l / 2, t = Mathf.InverseLerp(-X + 0.30f, X - 0.30f, u); Text("heavy", c.ToString(), u, A(t, 0).y + 0.23f, 0, cap, 0.018f, 1, White, 0, false, 0.05f, behind); } x += l + gap; } }
            m.Lathe(Iron, 0, 0, 0, 14, 0.02f, 3.70f, 0.02f, 3.86f, 0.13f, 3.92f, 0.10f, 3.99f, 0, 4.02f);
            // One leaf of the gate, folded back behind its pier; the other went for scrap.
            for (int i = 0; i < 9; i++) m.Rod(iron, V(-X, 0.12f, -0.42f - i * 0.13f), V(-X, 2.05f, -0.42f - i * 0.13f), 0.011f, 0.011f, 6); foreach (float y in new[] { 0.2f, 1.05f, 1.92f }) m.Box(iron, -X, y, -0.94f, 1.10f, 0.045f, 0.03f, 90); Solid("gate leaf", -X, 0, -0.94f, 1.12f, 2.1f, 0.08f, 90);
        }

        /// <summary>A length of the old bridge, kept when they built houses on the works: riveted girder on two stone piers.</summary>
        void Girder(DistrictIdentity q)
        {
            var iron = Paint(new Color(0.33f, 0.13f, 0.10f)); const float L = 3.7f, y0 = 0.86f, y1 = 2.36f; foreach (int s in new[] { -1, 1 }) { float g = Mathf.Min(0, Ground(V(s * 2.7f, 0, 0))); m.Taper(Ashlar, s * 2.7f, g - 0.5f, 0, 1.05f, 1.05f, 0.86f, 0.86f, 1.24f - g); m.Box(Ashlar, s * 2.7f, 0.74f, 0, 1.0f, 0.12f, 1.0f); }
            foreach (float z in new[] { -0.24f, 0.24f })
            {
                foreach (float y in new[] { y0, y1 - 0.14f }) { m.Box(iron, 0, y, z, L * 2, 0.14f, 0.03f); m.Box(iron, 0, y == y0 ? y : y + 0.115f, z, L * 2, 0.025f, 0.16f); }
                const int bays = 6; for (int i = 0; i <= bays; i++) { float x = Mathf.Lerp(-L + 0.08f, L - 0.08f, i / (float)bays); m.Box(iron, x, y0, z, 0.11f, y1 - y0, 0.045f); foreach (float y in new[] { y0 + 0.07f, y1 - 0.07f }) { m.Box(iron, x, y - 0.13f, z, 0.34f, 0.26f, 0.045f); for (int r = 0; r < 6; r++) m.Rod(iron, V(x - 0.12f + (r % 3) * 0.12f, y - 0.06f + (r / 3) * 0.12f, z + Mathf.Sign(z) * 0.02f), V(x - 0.12f + (r % 3) * 0.12f, y - 0.06f + (r / 3) * 0.12f, z + Mathf.Sign(z) * 0.036f), 0.021f, 0.013f, 7); } if (i == bays) continue; float x1 = Mathf.Lerp(-L + 0.08f, L - 0.08f, (i + 1) / (float)bays); m.Bar(iron, V(x, y0 + 0.07f, z), V(x1, y1 - 0.07f, z), 0.03f, 0.10f); m.Bar(iron, V(x, y1 - 0.07f, z + 0.012f), V(x1, y0 + 0.07f, z + 0.012f), 0.03f, 0.10f); }
            }
            for (int i = 0; i <= 6; i++) { float x = Mathf.Lerp(-L + 0.08f, L - 0.08f, i / 6f); m.Box(iron, x, y0 + 0.03f, 0, 0.08f, 0.08f, 0.46f); m.Box(iron, x, y1 - 0.12f, 0, 0.08f, 0.08f, 0.46f); }
            m.Box(Paint(q.sign), 0, 1.36f, 0.30f, 2.5f, 0.50f, 0.04f); Text("heavy", "IRONBRIDGE FIELDS", 0, 1.61f, 0.321f, 0.20f, 0.012f, 2.2f, White); Solid("old girder", 0, 0, 0, L * 2, 2.4f, 0.8f);
        }

        /// <summary>A plain stone needle on the old barrow.</summary>
        void Obelisk(DistrictIdentity q)
        {
            var s = Ashlar; Apron(TownMaterials.Flags, 1.35f); m.Box(s, 0, -0.1f, 0, 2.0f, 0.32f, 2.0f); m.Box(s, 0, 0.22f, 0, 1.5f, 0.20f, 1.5f); m.Taper(s, 0, 0.42f, 0, 1.06f, 1.06f, 0.98f, 0.98f, 0.92f); m.Box(s, 0, 1.34f, 0, 1.16f, 0.12f, 1.16f); m.Taper(s, 0, 1.46f, 0, 0.74f, 0.74f, 0.44f, 0.44f, 4.3f); m.Taper(s, 0, 5.76f, 0, 0.44f, 0.44f, 0.03f, 0.03f, 0.46f);
            Text("serif", "KINGSBARROW", 0, 0.98f, 0.522f, 0.105f, 0.006f, 0.86f, new Color(0.13f, 0.11f, 0.08f), 0, true, 0.07f); Solid("obelisk", 0, 0, 0, 2.0f, 0.22f, 2.0f); Solid("obelisk", 0, 0.2f, 0, 1.2f, 5.5f, 1.2f);
        }

        /// <summary>A plan of the estate on two legs, drawn from the streets themselves, with a red dot for where you are.</summary>
        void Map(TownData d, DistrictIdentity q)
        {
            const float w = 0.98f, y0 = 0.80f, y1 = 2.16f; var leg = Paint(new Color(0.30f, 0.32f, 0.33f)); foreach (int s in new[] { -1, 1 }) { m.Box(leg, s * (w + 0.03f), -0.4f, 0, 0.08f, 2.66f, 0.08f); m.Box(leg, s * (w + 0.03f), 2.26f, 0, 0.09f, 0.02f, 0.09f); } m.Box(Paint(q.sign), 0, y0, 0, w * 2, y1 - y0, 0.06f);
            const float z = 0.031f; TownPlaces.Face(j, at - o, yaw); j.Ink(new Color(0.84f, 0.85f, 0.79f), 0.55f); j.Box(-w + 0.05f, w - 0.05f, y0 + 0.17f, y1 - 0.22f, z, z + 0.002f, 0.0005f); Text("heavy", q.label.ToUpperInvariant(), 0, y1 - 0.115f, z, 0.105f, 0.007f, w * 2 - 0.2f, White); Text("plain", "Estate plan. You are here, whether you like it or not", 0, y0 + 0.085f, z, 0.040f, 0.004f, w * 2 - 0.16f, White, 0, true);
            // Fit its streets on the sheet, north up.
            Vector2 lo = Vector2.one * 1e9f, hi = -lo; foreach (var s in d.streets) if (DistrictIdentity.Own(d, s.id) && DistrictIdentity.OfStreet(d, s.id) == q) foreach (var p in s.pts) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); } var mid = (lo + hi) / 2; var size = Vector2.Max(hi - lo, Vector2.one * 40); float half = w - 0.12f, tall = (y1 - 0.22f - y0 - 0.17f) / 2 - 0.05f, cy = (y0 + 0.17f + y1 - 0.22f) / 2, k = Mathf.Min(half * 2 / size.x, tall * 2 / size.y); TownPlaces.Face(j, at - o, yaw);
            Vector2 F(Vector2 p) => (p - mid) * k; bool In(Vector2 p) => Mathf.Abs(p.x) < half && Mathf.Abs(p.y) < tall; void Line(Vector2 a, Vector2 b, float t, float dz) { var v = b - a; float l = v.magnitude; if (l < 1e-4f) return; v /= l; var n = new Vector2(-v.y, v.x) * (t / 2); a -= v * (t / 2); b += v * (t / 2); Vector3 P(Vector2 e) => V(-e.x, cy + e.y, z + dz); j.Quad(P(a - n), P(b - n), P(b + n), P(a + n), Vector3.forward); }
            foreach (int pass in new[] { 0, 1 }) foreach (var s in d.streets)
            {
                if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) continue; bool own = DistrictIdentity.Own(d, s.id) && DistrictIdentity.OfStreet(d, s.id) == q, main = s.cls is TownData.Cls.Main or TownData.Cls.Avenue or TownData.Cls.Game; j.Ink(pass == 0 ? new Color(0.36f, 0.37f, 0.36f) : own ? White : main ? new Color(0.88f, 0.70f, 0.30f) : new Color(0.72f, 0.73f, 0.68f), 0.5f); float t = main ? 0.017f : 0.012f;
                for (int i = 1; i < s.pts.Length; i++) { Vector2 a = F(s.pts[i - 1]), b = F(s.pts[i]); if (!Clip(ref a, ref b, half, tall)) continue; Line(a, b, pass == 0 ? t + 0.006f : t, pass == 0 ? 0.0035f : 0.0055f); }
            }
            foreach (var g in d.open) if (g.pts.Length > 2 && d.kinds[g.kind] is "park" or "pitch" or "green") { var c = Vector2.zero; foreach (var p in g.pts) c += p; c = F(c / g.pts.Length); if (In(c)) Text("plain", g.name, c.x, cy + c.y, z + 0.004f, 0.022f, 0.003f, 0.3f, new Color(0.10f, 0.30f, 0.12f), 0, true); }
            var you = F(new Vector2(at.x, at.z)); TownPlaces.Face(j, at - o, yaw); you.x = Mathf.Clamp(you.x, -half, half); you.y = Mathf.Clamp(you.y, -tall, tall); j.Ink(new Color(0.75f, 0.04f, 0.04f), 0.5f); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 4; var r = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.010f; Line(you - r, you + r, 0.020f, 0.009f); }
            Solid("estate map", 0, 0, 0, w * 2 + 0.14f, 2.3f, 0.12f);
        }
        /// <summary>The part of a line that's on the sheet (false: none of it).</summary>
        static bool Clip(ref Vector2 a, ref Vector2 b, float x, float y)
        {
            float t0 = 0, t1 = 1; Vector2 v = b - a, p = a; bool Side(float d, float e) { if (Mathf.Abs(d) < 1e-9f) return e >= 0; float t = e / d; if (d < 0) { if (t > t1) return false; if (t > t0) t0 = t; } else { if (t < t0) return false; if (t < t1) t1 = t; } return true; }
            if (!Side(-v.x, p.x + x) || !Side(v.x, x - p.x) || !Side(-v.y, p.y + y) || !Side(v.y, y - p.y)) return false; a = p + v * t0; b = p + v * t1; return true;
        }

        /// <summary>A retail park's name on a slab by the way in; the Neon Mile's is lit.</summary>
        void Totem(DistrictIdentity q)
        {
            bool neon = q.name == "Neon Mile"; const float w = 0.62f; float h = neon ? 4.2f : 3.3f; m.Box(TownMaterials.Concrete, 0, -0.6f, 0, w * 2 + 0.30f, 0.78f, 0.62f); m.Box(Paint(neon ? Black : q.sign), 0, 0.18f, 0, w * 2, h, 0.26f); m.Box(Paint(new Color(0.55f, 0.57f, 0.58f)), 0, 0.18f + h, 0, w * 2 + 0.05f, 0.06f, 0.31f); foreach (int s in new[] { -1, 1 }) m.Box(Paint(new Color(0.55f, 0.57f, 0.58f)), s * (w + 0.005f), 0.18f, 0, 0.045f, h, 0.31f);
            var words = q.label.ToUpperInvariant().Split(' '); const float z = 0.131f;
            foreach (bool behind in new[] { false, true })
            {
                float y = 0.18f + h - 0.48f; for (int i = 0; i < words.Length; i++) { var c = neon ? (i % 2 == 0 ? new Color(1f, 0.10f, 0.45f) : new Color(0.15f, 0.75f, 1f)) : White; Text(neon ? "rounded" : "heavy", words[i], 0, y, z, 0.27f, neon ? 0.035f : 0.016f, w * 2 - 0.18f, c, neon ? 1f : 0.35f, false, 0.05f, behind); y -= 0.40f; }
                TownPlaces.Face(j, at - o, yaw + (behind ? 180 : 0)); j.Ink(neon ? new Color(1f, 0.45f, 0.08f) : White, 0.5f, neon ? 1 : 0); j.Box(-w + 0.10f, w - 0.10f, y + 0.12f, y + 0.135f, z, z + (neon ? 0.03f : 0.004f), 0.002f); Text("plain", q.line, 0, y - 0.02f, z, 0.062f, 0.005f, w * 2 - 0.18f, White, 0, true, 0.05f, behind);
            }
            Solid("sign", 0, -0.3f, 0, w * 2 + 0.2f, h + 0.5f, 0.5f);
        }

        /// <summary>The last gas lamp in the alleys, still lit, with whose they are on a plate under it.</summary>
        void Lantern(DistrictIdentity q)
        {
            var p = Paint(q.lamp); m.Lathe(p, 0, 0, 0, 18, 0.20f, -0.3f, 0.20f, 0.12f, 0.155f, 0.17f, 0.125f, 0.85f, 0.15f, 0.89f, 0.15f, 0.96f, 0.085f, 1.03f, 0.065f, 1.2f, 0.052f, 2.95f, 0.085f, 3.0f, 0.085f, 3.05f, 0.045f, 3.12f, 0.045f, 3.25f, 0.16f, 3.30f); m.Rod(p, V(-0.36f, 2.86f, 0), V(0.36f, 2.86f, 0), 0.016f, 0.016f, 8); foreach (int s in new[] { -1, 1 }) m.Rod(p, V(s * 0.36f, 2.86f, 0), V(s * 0.395f, 2.86f, 0), 0.028f, 0.020f, 8);
            // Four panes leaning out, bars at the corners, a hipped top and its little chimney.
            const float a0 = 0.13f, a1 = 0.21f, y0 = 3.30f, y1 = 3.78f; foreach (int x in new[] { -1, 1 }) foreach (int zz in new[] { -1, 1 }) m.Bar(p, V(x * a0, y0, zz * a0), V(x * a1, y1, zz * a1), 0.022f, 0.022f); m.Box(p, 0, y0 - 0.02f, 0, a0 * 2 + 0.03f, 0.03f, a0 * 2 + 0.03f); m.Box(p, 0, y1, 0, a1 * 2 + 0.07f, 0.035f, a1 * 2 + 0.07f); m.Taper(p, 0, y1 + 0.03f, 0, a1 * 2 + 0.03f, a1 * 2 + 0.03f, 0.13f, 0.13f, 0.20f); m.Lathe(p, 0, 0, 0, 12, 0.07f, y1 + 0.23f, 0.07f, y1 + 0.33f, 0.10f, y1 + 0.35f, 0.02f, y1 + 0.42f, 0, y1 + 0.50f);
            for (int s = 0; s < 4; s++) { TownPlaces.Face(j, at - o, yaw + s * 90); j.Ink(new Color(1f, 0.72f, 0.36f), 0.7f, 0.9f); j.Quad(V(a0 - 0.01f, y0, a0), V(-a0 + 0.01f, y0, a0), V(-a1 + 0.01f, y1, a1), V(a1 - 0.01f, y1, a1), V(0, -0.16f, 1).normalized); }
            m.Box(Paint(Black), 0, 2.28f, 0.075f, 0.82f, 0.24f, 0.02f); m.Rod(p, V(-0.2f, 2.40f, 0), V(-0.2f, 2.40f, 0.07f), 0.012f, 0.012f, 6); m.Rod(p, V(0.2f, 2.40f, 0), V(0.2f, 2.40f, 0.07f), 0.012f, 0.012f, 6); m.Rod(p, V(-0.2f, 2.40f, 0), V(0.2f, 2.40f, 0), 0.012f, 0.012f, 6); Text("condensed", "THE BACK ALLEYS", 0, 2.40f, 0.086f, 0.10f, 0.007f, 0.72f, White); Solid("lamp", 0, 0, 0, 0.3f, 3.6f, 0.3f);
        }

        /// <summary>One of a pair of dressed stone gateposts, a ball on top and the name let into it.</summary>
        void Gatepost()
        {
            var s = Ashlar; m.Box(s, 0, -0.5f, 0, 0.62f, 0.82f, 0.62f); m.Box(s, 0, 0.32f, 0, 0.52f, 1.66f, 0.52f); foreach (float y in new[] { 0.72f, 1.16f, 1.60f }) m.Box(s, 0, y, 0, 0.545f, 0.10f, 0.545f); m.Box(s, 0, 1.98f, 0, 0.66f, 0.09f, 0.66f); m.Box(s, 0, 2.07f, 0, 0.56f, 0.07f, 0.56f); m.Taper(s, 0, 2.14f, 0, 0.44f, 0.44f, 0.20f, 0.20f, 0.10f); m.Lathe(s, 0, 0, 0, 24, 0.09f, 2.22f, 0.085f, 2.27f, 0.15f, 2.32f, 0.205f, 2.41f, 0.22f, 2.51f, 0.205f, 2.61f, 0.15f, 2.70f, 0.06f, 2.745f, 0, 2.75f);
            m.Box(Paint(Black), 0, 1.30f, 0.262f, 0.40f, 0.24f, 0.022f); Text("serif", "HALE HOUSE", 0, 1.45f, 0.274f, 0.052f, 0.006f, 0.34f, Gold, 0, false, 0.12f); Text("plain", "Private road", 0, 1.35f, 0.274f, 0.034f, 0.004f, 0.34f, White, 0, true); Solid("gatepost", 0, 0, 0, 0.62f, 2.7f, 0.62f);
        }

        /// <summary>A village sign on an oak post: a board in an oak frame, and over it an iron crown, or a five-barred gate.</summary>
        void Village(DistrictIdentity q, bool crown)
        {
            var oak = TownMaterials.Get("Timber"); var gilt = Paint(Gold); m.Box(TownMaterials.Get("BrickOld"), 0, -0.6f, 0, 0.86f, 0.92f, 0.86f); m.Box(TownMaterials.Concrete, 0, 0.32f, 0, 0.94f, 0.06f, 0.94f); m.Box(oak, 0, 0.36f, 0, 0.17f, 1.72f, 0.17f); foreach (int s in new[] { -1, 1 }) m.Bar(oak, V(s * 0.07f, 1.62f, 0), V(s * 0.46f, 2.06f, 0), 0.075f, 0.075f);
            m.Box(oak, 0, 2.04f, 0, 1.50f, 0.09f, 0.13f); m.Box(oak, 0, 2.62f, 0, 1.50f, 0.09f, 0.13f); foreach (int s in new[] { -1, 1 }) m.Box(oak, s * 0.71f, 2.13f, 0, 0.09f, 0.49f, 0.13f); m.Box(Paint(q.sign), 0, 2.13f, 0, 1.33f, 0.49f, 0.055f);
            foreach (bool behind in new[] { false, true }) { Text("serif", q.label.ToUpperInvariant(), 0, 2.42f, 0.028f, 0.15f, 0.012f, 1.20f, Gold, 0, false, 0.06f, behind); Text("serifItalic", q.line, 0, 2.22f, 0.028f, 0.066f, 0.005f, 1.20f, White, 0, true, 0.05f, behind); }
            if (crown)
            {
                m.Lathe(gilt, 0, 0, 0, 24, 0.17f, 2.71f, 0.185f, 2.72f, 0.185f, 2.78f, 0.175f, 2.80f); m.Rod(oak, V(0, 2.70f, 0), V(0, 2.75f, 0), 0.10f, 0.10f, 12);
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var u = V(Mathf.Sin(a), 0, Mathf.Cos(a)); m.Rod(gilt, u * 0.178f + Vector3.up * 2.78f, u * 0.225f + Vector3.up * 2.96f, 0.022f, 0.012f, 8); m.Lathe(gilt, u.x * 0.23f, 0, u.z * 0.23f, 10, 0, 2.945f, 0.026f, 2.965f, 0.026f, 2.985f, 0, 3.005f); if ((i & 1) == 0) for (int k = 0; k < 5; k++) { Vector3 P(float t) => u * (0.225f * Mathf.Cos(t * 1.5708f)) + Vector3.up * (2.97f + 0.14f * Mathf.Sin(t * 1.5708f)); m.Rod(gilt, P(k / 5f), P((k + 1) / 5f), 0.011f, 0.011f, 6); } } m.Lathe(gilt, 0, 0, 0, 14, 0.02f, 3.09f, 0.045f, 3.13f, 0.045f, 3.17f, 0, 3.21f);
            }
            else { foreach (int s in new[] { -1, 1 }) m.Box(oak, s * 0.42f, 2.70f, 0, 0.055f, 0.42f, 0.05f); for (int i = 0; i < 5; i++) m.Box(oak, 0, 2.735f + i * 0.072f, 0, 0.82f, 0.034f, 0.028f); m.Bar(oak, V(-0.40f, 2.74f, 0.02f), V(0.40f, 3.05f, 0.02f), 0.03f, 0.035f); }
            Solid("village sign", 0, -0.2f, 0, 0.9f, 3.2f, 0.9f);
        }
    }
}
