using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Buildings
{
    /// <summary>
    /// A wall face with real openings: the brick is drawn round each window and door, the reveals run back into the wall
    /// (a Victorian sash sits 110 mm back from the face), and the joinery stands in the opening: sash or casement
    /// windows, panelled doors with fanlights, shopfront glazing. Stone dressings (lintels, sills) stand proud.
    /// A face is drawn in its own frame: x along it from 0 to width, y up, the face at z = 0 looking down −Z.
    /// </summary>
    public static class Facade
    {
        public enum Fill { Sash, SashBars, Casement, Door, Shopfront, Void, Blank }

        public struct Opening
        {
            public float x0, x1, y0, y1, depth;
            public Fill fill;
            public Material paint;
            /// <summary>A fanlight over a door this tall (0: none).</summary>
            public float fanlight;
            public bool lintel, sill;
            public Material stone;
        }

        static void Q(PartMesh pm, Material m, float tile, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => pm.Quad(m, tile, a, b, c, d);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Draw the face and its openings.</summary>
        public static void Face(PartMesh pm, Matrix4x4 frame, Material wall, float tile, float width, float y0, float y1, List<Opening> ops)
        {
            var keep = pm.frame;
            pm.frame = frame;
            // The wall round the openings: a grid on every opening edge, cells inside an opening left out.
            var xs = new List<float> { 0, width };
            var ys = new List<float> { y0, y1 };
            foreach (var o in ops) { xs.Add(Mathf.Clamp(o.x0, 0, width)); xs.Add(Mathf.Clamp(o.x1, 0, width)); ys.Add(Mathf.Clamp(o.y0, y0, y1)); ys.Add(Mathf.Clamp(o.y1, y0, y1)); }
            xs.Sort(); ys.Sort();
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float a = xs[i], b = xs[i + 1];
                if (b - a < 0.001f) continue;
                for (int j = 0; j + 1 < ys.Count; j++)
                {
                    float c = ys[j], d = ys[j + 1];
                    if (d - c < 0.001f) continue;
                    float mx = (a + b) / 2, my = (c + d) / 2;
                    bool hole = false;
                    foreach (var o in ops) if (mx > o.x0 && mx < o.x1 && my > o.y0 && my < o.y1) { hole = true; break; }
                    if (!hole) Q(pm, wall, tile, V(b, c, 0), V(a, c, 0), V(a, d, 0), V(b, d, 0));
                }
            }
            foreach (var o in ops) Opening1(pm, wall, tile, o);
            pm.frame = keep;
        }

        static void Opening1(PartMesh pm, Material wall, float tile, Opening o)
        {
            float d = o.depth;
            // Reveals: jambs, head and the bottom (a shopfront's stall riser or the door's threshold sit on it).
            Q(pm, wall, tile, V(o.x0, o.y0, d), V(o.x0, o.y0, 0), V(o.x0, o.y1, 0), V(o.x0, o.y1, d));
            Q(pm, wall, tile, V(o.x1, o.y0, 0), V(o.x1, o.y0, d), V(o.x1, o.y1, d), V(o.x1, o.y1, 0));
            Q(pm, wall, tile, V(o.x0, o.y1, 0), V(o.x1, o.y1, 0), V(o.x1, o.y1, d), V(o.x0, o.y1, d));
            Q(pm, o.fill == Fill.Door ? (o.stone ?? wall) : wall, tile, V(o.x0, o.y0, d), V(o.x1, o.y0, d), V(o.x1, o.y0, 0), V(o.x0, o.y0, 0));
            float w = o.x1 - o.x0, h = o.y1 - o.y0;
            var paint = o.paint ?? BuildingMaterials.Paint(new Color(0.93f, 0.92f, 0.88f));
            switch (o.fill)
            {
                case Fill.Sash: case Fill.SashBars: Sash(pm, o, paint, o.fill == Fill.SashBars); break;
                case Fill.Casement: Casement(pm, o, paint); break;
                case Fill.Door: Door(pm, o, paint); break;
                case Fill.Shopfront: Shopfront(pm, o, paint); break;
                case Fill.Void: Q(pm, BuildingMaterials.Dark, 1f, V(o.x1, o.y0, d), V(o.x0, o.y0, d), V(o.x0, o.y1, d), V(o.x1, o.y1, d)); break;
                case Fill.Blank: Q(pm, wall, tile, V(o.x1, o.y0, d), V(o.x0, o.y0, d), V(o.x0, o.y1, d), V(o.x1, o.y1, d)); break;
            }
            var stone = o.stone ?? BuildingMaterials.Stone();
            if (o.lintel) pm.Box(stone, BuildingMaterials.StoneTile, V(o.x0 - 0.12f, o.y1, -0.04f), V(o.x1 + 0.12f, o.y1 + 0.2f, 0.02f), 1 | 4 | 8 | 16 | 32);
            if (o.sill && o.fill != Fill.Door) pm.Box(stone, BuildingMaterials.StoneTile, V(o.x0 - 0.08f, o.y0 - 0.08f, -0.07f), V(o.x1 + 0.08f, o.y0, 0.02f), 1 | 4 | 8 | 16 | 32);
        }

        /// <summary>A frame of bars round a rectangle at depth z, t thick, standing s forward of z.</summary>
        static void Frame(PartMesh pm, Material m, float x0, float x1, float y0, float y1, float z, float t, float s)
        {
            pm.Box(m, 1f, V(x0, y0, z - s), V(x0 + t, y1, z), 1 | 8);
            pm.Box(m, 1f, V(x1 - t, y0, z - s), V(x1, y1, z), 1 | 4);
            pm.Box(m, 1f, V(x0 + t, y1 - t, z - s), V(x1 - t, y1, z), 1 | 32);
            pm.Box(m, 1f, V(x0 + t, y0, z - s), V(x1 - t, y0 + t, z), 1 | 16);
        }

        static void Glass(PartMesh pm, float x0, float x1, float y0, float y1, float z) =>
            Q(pm, BuildingMaterials.Glass, 1f, V(x1, y0, z), V(x0, y0, z), V(x0, y1, z), V(x1, y1, z));

        /// <summary>A double-hung sliding sash: box frame, two sashes meeting at the middle rail, glazing bars if old.</summary>
        static void Sash(PartMesh pm, Opening o, Material paint, bool bars)
        {
            float d = o.depth, z = d - 0.01f, t = 0.07f;
            Glass(pm, o.x0, o.x1, o.y0, o.y1, d);
            Frame(pm, paint, o.x0, o.x1, o.y0, o.y1, z, t, 0.05f);
            float mid = o.y0 + (o.y1 - o.y0) * 0.5f;
            // The upper sash sits in front of the lower one: the meeting rail.
            pm.Box(paint, 1f, V(o.x0 + t, mid - 0.03f, z - 0.07f), V(o.x1 - t, mid + 0.04f, z), 1 | 16 | 32);
            if (bars)
            {
                float cx = (o.x0 + o.x1) / 2;
                pm.Box(paint, 1f, V(cx - 0.015f, o.y0 + t, z - 0.04f), V(cx + 0.015f, o.y1 - t, z), 1 | 4 | 8);
            }
        }

        /// <summary>A modern uPVC casement: white frame, a fixed light with an opener over a transom.</summary>
        static void Casement(PartMesh pm, Opening o, Material paint)
        {
            float d = o.depth, z = d - 0.01f, t = 0.065f;
            Glass(pm, o.x0, o.x1, o.y0, o.y1, d);
            Frame(pm, paint, o.x0, o.x1, o.y0, o.y1, z, t, 0.06f);
            float tr = o.y0 + (o.y1 - o.y0) * 0.72f;
            pm.Box(paint, 1f, V(o.x0 + t, tr - 0.03f, z - 0.05f), V(o.x1 - t, tr + 0.03f, z), 1 | 16 | 32);
            if (o.x1 - o.x0 > 1.0f)
            {
                float cx = (o.x0 + o.x1) / 2;
                pm.Box(paint, 1f, V(cx - 0.03f, o.y0 + t, z - 0.05f), V(cx + 0.03f, o.y1 - t, z), 1 | 4 | 8);
            }
        }

        /// <summary>A four-panelled front door (letterbox, knob) with a fanlight over it.</summary>
        static void Door(PartMesh pm, Opening o, Material paint)
        {
            float d = o.depth;
            float top = o.y1 - o.fanlight;
            var white = BuildingMaterials.Paint(new Color(0.92f, 0.91f, 0.87f));
            // The door frame, then the leaf set just inside it.
            Frame(pm, white, o.x0, o.x1, o.y0, o.y1, d, 0.07f, 0.05f);
            float lx0 = o.x0 + 0.07f, lx1 = o.x1 - 0.07f;
            Q(pm, paint, 1f, V(lx1, o.y0, d), V(lx0, o.y0, d), V(lx0, top, d), V(lx1, top, d));
            // Raised panels: two tall over two short.
            float pw = (lx1 - lx0 - 0.27f) / 2, ph1 = (top - o.y0) * 0.42f, ph2 = (top - o.y0) * 0.26f;
            for (int i = 0; i < 2; i++)
            {
                float px = lx0 + 0.09f + i * (pw + 0.09f);
                pm.Box(paint, 1f, V(px, top - 0.12f - ph1, d - 0.015f), V(px + pw, top - 0.12f, d), 1 | 4 | 8 | 16 | 32);
                pm.Box(paint, 1f, V(px, o.y0 + 0.15f, d - 0.015f), V(px + pw, o.y0 + 0.15f + ph2, d), 1 | 4 | 8 | 16 | 32);
            }
            float mid = o.y0 + (top - o.y0) * 0.5f;
            pm.Box(BuildingMaterials.Brass, 1f, V((lx0 + lx1) / 2 - 0.13f, mid + 0.02f, d - 0.02f), V((lx0 + lx1) / 2 + 0.13f, mid + 0.07f, d), 1 | 4 | 8 | 16 | 32);
            pm.Box(BuildingMaterials.Brass, 1f, V(lx1 - 0.13f, mid - 0.1f, d - 0.05f), V(lx1 - 0.08f, mid - 0.05f, d), 1 | 4 | 8 | 16 | 32);
            if (o.fanlight > 0.05f)
            {
                Glass(pm, o.x0, o.x1, top, o.y1, d);
                pm.Box(white, 1f, V(o.x0 + 0.07f, top - 0.03f, d - 0.05f), V(o.x1 - 0.07f, top + 0.04f, d), 1 | 16 | 32);
            }
        }

        /// <summary>A shopfront: stall riser, big lights of glass with a transom, a recessed door at one side.</summary>
        static void Shopfront(PartMesh pm, Opening o, Material paint)
        {
            float d = o.depth;
            float riser = o.y0 + 0.55f, tr = o.y1 - 0.45f;
            pm.Box(paint, 1f, V(o.x0, o.y0, d - 0.12f), V(o.x1, riser, d), 1 | 16);
            Glass(pm, o.x0, o.x1, riser, o.y1, d);
            Frame(pm, paint, o.x0, o.x1, riser, o.y1, d, 0.09f, 0.08f);
            pm.Box(paint, 1f, V(o.x0 + 0.09f, tr - 0.04f, d - 0.07f), V(o.x1 - 0.09f, tr + 0.04f, d), 1 | 16 | 32);
            int lights = Mathf.Max(1, Mathf.RoundToInt((o.x1 - o.x0) / 1.6f));
            for (int i = 1; i < lights; i++)
            {
                float x = o.x0 + (o.x1 - o.x0) * i / lights;
                pm.Box(paint, 1f, V(x - 0.04f, riser, d - 0.07f), V(x + 0.04f, o.y1 - 0.09f, d), 1 | 4 | 8);
            }
        }
    }
}
