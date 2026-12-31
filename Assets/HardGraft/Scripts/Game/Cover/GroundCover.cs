using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Cover
{
    /// <summary>
    /// Draws the ground cover: for each sort of thing, and for near and far, one call for every 4 m square in view that has the
    /// right ground in it. Nothing here is a GameObject, and nothing is kept for each blade: they work out their own places
    /// (Resources/Cover/Cover.shader), always the same ones.
    /// </summary>
    [DefaultExecutionOrder(3000)]
    public sealed class GroundCover : MonoBehaviour
    {
        /// <summary>A sort of thing that covers the ground, at one distance.</summary>
        sealed class Sort
        {
            public string name; public Mesh mesh; public Material mat; public int mask, near; public float from, to; public bool fallen, single, shadow; public int things; public readonly List<Vector4> squares = new List<Vector4>(); public int first; public uint tris; public readonly MaterialPropertyBlock with = new MaterialPropertyBlock();
            readonly Vector4[] dense = new Vector4[16], tall = new Vector4[16], tint = new Vector4[16];
            public Sort(string name, Mesh mesh, int mode, float smooth, float through) { this.name = name; this.mesh = mesh; tris = mesh.GetIndexCount(0) / 3; mat = new Material(Resources.Load<Shader>("Cover/Cover")) { name = "cover, " + name, hideFlags = global::HardGraft.Game.Made.Kept }; mat.SetFloat("_Mode", mode); mat.SetFloat("_Smoothness", smooth); mat.SetFloat("_Through", through); }
            /// <summary>On this ground: how much in the open and by walls, how far bare patches thin it, how far it clumps; its sizes; its colour.</summary>
            public Sort On(Ground g, float open, float walls, float bare, float clump, float small, float large, Color c, float dry = 0, float uneven = 1) { int i = (int)g; dense[i] = new Vector4(open, walls, bare, clump); tall[i] = new Vector4(small, large, 0.12f, uneven); tint[i] = new Vector4(c.r, c.g, c.b, dry); if (open > 0) mask |= 1 << i; else near |= 1 << i; return this; }
            /// <summary>Seen from, coming in over; to, going out over; how much of it is left nearest and furthest; least width a metre off; clumps.</summary>
            public Sort Seen(float from, float over, float to, float out_, float first = 1, float last = 1, float least = 0, float clump = 3, float sharp = 3, float wide = 0.004f) { this.from = from; this.to = to + out_; single = this.to < 32 || (tris > 700 && this.to < 60); mat.SetVector("_Show", new Vector4(from, over, to, out_)); mat.SetVector("_Fit", new Vector4(least, first, last, fallen ? 1 : 0)); mat.SetVector("_Clump", new Vector4(clump, sharp, wide, 0)); return this; }
            Vector4[] worn; Texture even; public void Again() => Done(worn, even);
            public Sort Done(Vector4[] bare, Texture noise) { worn = bare; even = noise; mat.SetVectorArray("_Dense", dense); mat.SetVectorArray("_Tall", tall); mat.SetVectorArray("_Tint", tint); mat.SetVectorArray("_Bare", bare); mat.SetTexture("_Noise", noise); return this; }
        }
        static List<Sort> sorts; static GraphicsBuffer squares; static readonly List<GraphicsBuffer> spent = new List<GraphicsBuffer>(); static Vector4[] all = new Vector4[4096]; static readonly Plane[] sides = new Plane[6];
        /// <summary>Off for comparing; how much there was last time.</summary>
        public static bool On = true; public static int Squares, Calls; public static long Triangles;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Forget() { if (sorts != null) foreach (var s in sorts) { if (s.mesh != null) DestroyImmediate(s.mesh); if (s.mat != null) DestroyImmediate(s.mat); } sorts = null; squares?.Release(); squares = null; foreach (var b in spent) b.Release(); spent.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (FindAnyObjectByType<BrackWorld>() != null) new GameObject("Ground cover").AddComponent<GroundCover>(); }

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static void Ready()
        {
            if (sorts != null && sorts.Count > 0 && sorts[0].mat != null) return; sorts = new List<Sort>(); var one = Color.white;
            // Where the ground's own shader paints a worn patch, what grows there thins out (GroundLibrary's covers).
            var bare = new Vector4[16]; for (int i = 0; i < 16; i++) bare[i] = new Vector4(0, 0, 0.1f, 7); void Bare(Ground g, string of) { var m = TownMaterials.Get(of); if (m.HasProperty("_Cover")) bare[(int)g] = m.GetVector("_Cover"); } Bare(Ground.Lawn, "GrassLawn"); Bare(Ground.Park, "Grass"); Bare(Ground.Rough, "GrassRough"); Bare(Ground.Pitch, "GrassWorn"); Bare(Ground.Wood, "Woodland"); Bare(Ground.Soil, "Soil"); Bare(Ground.Gravel, "Gravel"); var noise = TownMaterials.Grass.GetTexture("_Noise");
            Sort New(string name, Mesh mesh, int mode, float smooth, float through) { var s = new Sort(name, mesh, mode, smooth, through); sorts.Add(s); return s; }

            // ---- grass: every blade its own, near; fewer and broader further off, never gone while the ground can be seen
            Sort Grass(string name, Mesh m) => New(name, m, 0, 0.16f, 1).On(Ground.Lawn, 0.97f, 1, 0.10f, 0.05f, 0.040f, 0.19f, C(0.098f, 0.150f, 0.040f), 0.05f).On(Ground.Park, 0.96f, 1, 0.14f, 0.07f, 0.058f, 0.26f, C(0.102f, 0.147f, 0.040f), 0.09f).On(Ground.Rough, 0.95f, 1, 0.42f, 0.34f, 0.11f, 0.62f, C(0.118f, 0.140f, 0.045f), 0.30f, 1.5f).On(Ground.Pitch, 0.74f, 0.95f, 0.92f, 0.20f, 0.034f, 0.12f, C(0.110f, 0.145f, 0.042f), 0.14f).On(Ground.Wood, 0.15f, 0.25f, 0.6f, 0.85f, 0.06f, 0.30f, C(0.080f, 0.120f, 0.036f), 0.15f).On(Ground.Soil, 0.0f, 0.10f, 0.3f, 0.8f, 0.05f, 0.12f, C(0.098f, 0.140f, 0.040f), 0.1f).On(Ground.Bare, 0.06f, 0.1f, 0, 0.6f, 0.03f, 0.10f, C(0.100f, 0.140f, 0.042f), 0.15f).On(Ground.Gravel, 0.004f, 0.12f, 0, 0.7f, 0.03f, 0.11f, C(0.105f, 0.140f, 0.045f), 0.2f).On(Ground.Stubble, 0.62f, 0.62f, 0, 0.10f, 0.085f, 0.16f, C(0.40f, 0.315f, 0.150f), 0.9f);
            // How much of the ground the blades cover (how many, times how wide) hardly changes from one of these to the next, so there's no ring round you where it thins.
            Sort Joints(Sort s) => s.On(Ground.Paved, 0, 0.055f, 0, 0.9f, 0.03f, 0.13f, C(0.105f, 0.138f, 0.045f), 0.25f).On(Ground.Setts, 0.010f, 0.10f, 0, 0.8f, 0.03f, 0.12f, C(0.105f, 0.138f, 0.045f), 0.25f).On(Ground.Road, 0, 0.050f, 0, 0.95f, 0.03f, 0.14f, C(0.110f, 0.135f, 0.045f), 0.35f);   // in the joints, at the foot of walls, in the kerb line
            Joints(Grass("grass, at your feet", CoverModels.Blades("blades 0", 5400, 3, 10))).Seen(0, 0, 3f, 2f, 1, 1, 0.0006f, 3.2f, 2.2f, 0.0040f);
            Joints(Grass("grass, close by", CoverModels.Blades("blades 1", 2500, 3, 11))).Seen(3f, 2f, 8f, 3f, 1, 0.96f, 0.0007f, 3.2f, 2.2f, 0.0062f);
            Grass("grass, near", CoverModels.Blades("blades 2", 820, 2, 12)).Seen(8f, 3f, 18, 7, 0.96f, 0.92f, 0.0011f, 3.2f, 2.2f, 0.0155f);
            Grass("grass, across the way", CoverModels.Blades("blades 3", 280, 1, 13)).Seen(18, 7, 50, 18, 0.92f, 0.82f, 0.0010f, 3.2f, 2.2f, 0.042f);
            Grass("grass, far", CoverModels.Blades("blades 4", 76, 1, 14)).Seen(50, 18, 94, 52, 0.82f, 0.45f, 0.0013f, 3.2f, 2.2f, 0.135f);

            // ---- gravel and ballast: loose stones all over, not a picture of them
            Sort Stones(string name, Mesh m) => New(name, m, 1, 0.20f, 0).On(Ground.Gravel, 0.97f, 0.97f, 0.22f, 0, 0.75f, 1.25f, one).On(Ground.Ballast, 0.98f, 0.98f, 0, 0, 1.7f, 2.5f, C(0.80f, 0.80f, 0.84f), 0.30f);   // and nowhere but on drives, paths and the railway
            Stones("gravel, at your feet", CoverModels.Stones("stones 0", 1500, 5, 0.0065f, 0.019f, 0.65f, CoverModels.Path, 21)).Seen(0, 0, 5.5f, 2.5f);
            Stones("gravel, near", CoverModels.Stones("stones 1", 640, 4, 0.012f, 0.025f, 1, CoverModels.Path, 22, false)).Seen(5.5f, 2.5f, 15, 5, 1, 0.85f);
            Stones("gravel, across the way", CoverModels.Stones("stones 2", 170, 3, 0.022f, 0.044f, 1, CoverModels.Path, 23, false)).Seen(15, 5, 42, 14, 1, 0.8f);
            Stones("gravel, far", CoverModels.Stones("stones 3", 44, 3, 0.045f, 0.075f, 1, CoverModels.Path, 24, false)).Seen(42, 14, 96, 28, 1, 0.75f);

            // ---- odd stones, in earth and rough grass; crumbs of soil
            Sort Earth(Sort s) { s.mat.SetFloat("_Earth", 1); return s; }   // none of this in a playground's bark
            Sort Odd(string name, Mesh m) => Earth(New(name, m, 1, 0.16f, 0)).On(Ground.Soil, 0.30f, 0.40f, 0, 0.4f, 0.4f, 0.8f, one).On(Ground.Bare, 0.75f, 0.75f, 0, 0.3f, 0.4f, 1.2f, one).On(Ground.Wood, 0.20f, 0.2f, 0, 0.6f, 0.5f, 1.6f, one).On(Ground.Pitch, 0.10f, 0.2f, 0, 0.6f, 0.4f, 1.0f, one).On(Ground.Rough, 0.10f, 0.2f, 0, 0.7f, 0.6f, 2.0f, one).On(Ground.Park, 0.012f, 0.05f, 0, 0.6f, 0.4f, 0.9f, one).On(Ground.Paved, 0.004f, 0.035f, 0, 0.5f, 0.3f, 0.7f, one).On(Ground.Gravel, 0.10f, 0.14f, 0, 0.3f, 0.8f, 1.4f, one).On(Ground.Tilled, 0.30f, 0.30f, 0, 0.55f, 0.6f, 1.5f, one).On(Ground.Stubble, 0.45f, 0.45f, 0, 0.4f, 0.6f, 1.5f, one);
            Odd("odd stones", CoverModels.Stones("odd stones 0", 34, 7, 0.010f, 0.040f, 0.45f, CoverModels.Field, 31)).Seen(0, 0, 16, 6, 1, 1, 0, 2.2f, 3);
            Odd("odd stones, further", CoverModels.Stones("odd stones 1", 18, 4, 0.022f, 0.050f, 1, CoverModels.Field, 32)).Seen(16, 6, 46, 14, 1, 0.8f, 0, 2.2f, 3);
            Sort Crumbs(string name, Mesh m) => Earth(New(name, m, 1, 0.04f, 0)).On(Ground.Soil, 0.95f, 0.95f, 0, 0.2f, 0.7f, 1.8f, one).On(Ground.Bare, 0.60f, 0.6f, 0, 0.35f, 0.5f, 1.3f, C(1.1f, 1.1f, 1.1f)).On(Ground.Wood, 0.22f, 0.22f, 0, 0.6f, 0.5f, 1.3f, C(0.8f, 0.8f, 0.8f)).On(Ground.Pitch, 0.0f, 0.03f, 0, 0.5f, 0.4f, 0.9f, one).On(Ground.Tilled, 0.98f, 0.98f, 0, 0.1f, 0.9f, 2.4f, C(0.92f, 0.92f, 0.92f)).On(Ground.Stubble, 0.65f, 0.65f, 0, 0.3f, 0.7f, 1.6f, one);
            // ---- turned earth in a crop field: clods the size of a fist, down to where they're only the ground's own roughness
            Sort Clods(string name, Mesh m) => Earth(New(name, m, 1, 0.05f, 0)).On(Ground.Tilled, 0.92f, 0.92f, 0, 0.30f, 0.6f, 1.5f, C(0.86f, 0.86f, 0.86f)).On(Ground.Stubble, 0.10f, 0.10f, 0, 0.6f, 0.5f, 1.0f, one);
            Clods("clods", CoverModels.Stones("clods 0", 60, 6, 0.018f, 0.075f, 1, CoverModels.Clod, 35)).Seen(0, 0, 18, 6, 1, 1, 0, 1.8f, 2);
            Clods("clods, further", CoverModels.Stones("clods 1", 30, 4, 0.030f, 0.085f, 1, CoverModels.Clod, 36, false)).Seen(18, 6, 62, 20, 1, 0.8f, 0, 1.8f, 2);
            Crumbs("soil", CoverModels.Stones("crumbs 0", 420, 5, 0.006f, 0.022f, 0.3f, CoverModels.Earth, 33)).Seen(0, 0, 8, 4, 1, 1, 0, 1.4f, 2.5f);
            Crumbs("soil, further", CoverModels.Stones("crumbs 1", 150, 3, 0.014f, 0.034f, 1, CoverModels.Earth, 34, false)).Seen(8, 4, 30, 10, 1, 0.8f, 0, 1.4f, 2.5f);

            // ---- what comes off trees and hedges, and lies where it falls
            Sort Fall(string name, Mesh m, int mode, float k) { var s = New(name, m, mode, 0.14f, mode == 3 ? 0.5f : 0); s.fallen = true; return s.On(Ground.Wood, 1.0f * k, 1, 0, 0.35f, 0.8f, 1.25f, one).On(Ground.Bare, 0.85f * k, 0.9f, 0, 0.3f, 0.8f, 1.2f, one).On(Ground.Park, 0.34f * k, 0.5f, 0, 0.7f, 0.8f, 1.2f, one).On(Ground.Rough, 0.40f * k, 0.5f, 0, 0.6f, 0.8f, 1.2f, one).On(Ground.Pitch, 0.30f * k, 0.5f, 0, 0.6f, 0.8f, 1.2f, one).On(Ground.Lawn, 0.12f * k, 0.3f * k, 0, 0.8f, 0.8f, 1.1f, one).On(Ground.Soil, 0.45f * k, 0.6f * k, 0, 0.5f, 0.8f, 1.2f, one).On(Ground.Gravel, 0.16f * k, 0.35f * k, 0, 0.7f, 0.8f, 1.1f, one).On(Ground.Paved, 0.12f * k, 0.42f * k, 0, 0.8f, 0.75f, 1.1f, one).On(Ground.Road, 0.04f * k, 0.95f * k, 0, 0.75f, 0.75f, 1.05f, C(0.85f, 0.80f, 0.76f)).On(Ground.Setts, 0.12f * k, 0.4f * k, 0, 0.8f, 0.75f, 1.1f, one); }
            Fall("fallen leaves", CoverModels.Fallen("leaves 0", 110, 3, 41), 3, 1).Seen(0, 0, 14, 6, 1, 1, 0, 1.6f, 3);
            Fall("fallen leaves, further", CoverModels.Fallen("leaves 1", 60, 1, 42), 3, 1).Seen(14, 6, 44, 14, 1, 0.8f, 0, 1.6f, 3);
            Fall("twigs", CoverModels.Twigs("twigs", 9, 43), 1, 0.75f).Seen(0, 0, 20, 8, 1, 1, 0, 2.4f, 3);
            Sort Bark(string name, Mesh m) => New(name, m, 1, 0.06f, 0).On(Ground.Soil, 0.80f, 0.85f, 0.35f, 0.9f, 0.8f, 1.2f, one).On(Ground.Wood, 0.10f, 0.1f, 0, 0.8f, 0.7f, 1.1f, C(0.8f, 0.8f, 0.8f));
            Bark("bark", CoverModels.Chips("bark 0", 460, true, 44)).Seen(0, 0, 9, 4, 1, 1, 0, 9, 9);
            Bark("bark, further", CoverModels.Chips("bark 1", 230, false, 45)).Seen(9, 4, 32, 10, 1, 0.8f, 0, 9, 9);

            // ---- what people drop: more by walls and in doorways, a good deal more where nobody sweeps
            New("cigarette ends", CoverModels.Ends("ends", 5, 46), 1, 0.10f, 0).On(Ground.Paved, 0.05f, 0.42f, 0, 0.75f, 0.95f, 1.05f, one).On(Ground.Setts, 0.04f, 0.30f, 0, 0.8f, 0.95f, 1.05f, one).On(Ground.Road, 0.002f, 0.30f, 0, 0.8f, 0.95f, 1.05f, one).Seen(0, 0, 9, 4, 1, 0.8f, 0, 3.4f, 5);
            New("scraps", CoverModels.Scraps("scraps", 3, 47), 3, 0.22f, 0.2f).On(Ground.Paved, 0.006f, 0.15f, 0, 0.8f, 0.7f, 1.2f, one).On(Ground.Setts, 0.02f, 0.22f, 0, 0.8f, 0.7f, 1.3f, one).On(Ground.Rough, 0.006f, 0.05f, 0, 0.9f, 0.8f, 1.3f, one).On(Ground.Road, 0.0015f, 0.07f, 0, 0.9f, 0.7f, 1.2f, one).Seen(0, 0, 24, 9, 1, 0.8f, 0, 4.7f, 5);
            Sort Grit(string name, Mesh m) => New(name, m, 1, 0.16f, 0).On(Ground.Paved, 0.02f, 0.34f, 0, 0.7f, 0.35f, 0.9f, C(0.8f, 0.78f, 0.74f)).On(Ground.Road, 0.012f, 0.85f, 0, 0.6f, 0.4f, 1.1f, C(0.7f, 0.7f, 0.7f)).On(Ground.Setts, 0.10f, 0.4f, 0, 0.7f, 0.4f, 0.9f, C(0.8f, 0.78f, 0.74f));
            Grit("grit", CoverModels.Stones("grit", 60, 5, 0.004f, 0.013f, 0.7f, CoverModels.Field, 48)).Seen(0, 0, 9, 4, 1, 0.8f, 0, 2.7f, 4);

            // ---- what comes up among it
            New("clover", CoverModels.Lawn("clover", 26, false, 51), 2, 0.16f, 0.8f).On(Ground.Lawn, 0.50f, 0.4f, 0, 1, 0.7f, 1.1f, one).On(Ground.Park, 0.75f, 0.6f, 0, 1, 0.8f, 1.4f, one).On(Ground.Pitch, 0.4f, 0.4f, 0.5f, 1, 0.6f, 0.9f, one).On(Ground.Rough, 0.4f, 0.4f, 0, 1, 1.0f, 2.2f, one).Seen(0, 0, 13, 6, 1, 1, 0, 2.6f, 5);
            New("daisies", CoverModels.Lawn("daisies", 20, true, 52), 2, 0.12f, 0.8f).On(Ground.Lawn, 0.32f, 0.2f, 0, 1, 0.6f, 1.2f, one).On(Ground.Park, 0.60f, 0.4f, 0, 1, 0.8f, 1.5f, one).On(Ground.Pitch, 0.20f, 0.2f, 0.6f, 1, 0.5f, 0.9f, one).Seen(0, 0, 26, 10, 1, 0.8f, 0, 4.1f, 5);
            New("grass in ear", CoverModels.Meadow("ears", 9, true, 53), 2, 0.12f, 0.8f).On(Ground.Rough, 0.85f, 0.9f, 0.4f, 0.8f, 0.35f, 1.05f, one).On(Ground.Wood, 0.06f, 0.1f, 0, 1, 0.4f, 0.8f, one).Seen(0, 0, 40, 16, 1, 0.8f, 0, 5, 3);
            New("wild flowers", CoverModels.Meadow("flowers", 6, false, 54), 2, 0.12f, 0.8f).On(Ground.Rough, 0.62f, 0.5f, 0.3f, 1, 0.5f, 1.15f, one).On(Ground.Wood, 0.10f, 0.1f, 0, 1, 0.5f, 0.9f, one).Seen(0, 0, 38, 14, 1, 0.8f, 0, 6.5f, 6);
            New("weeds", CoverModels.Weeds("weeds", 7, 55), 2, 0.12f, 0.8f).On(Ground.Rough, 0.40f, 0.8f, 0, 0.9f, 0.7f, 1.4f, one).On(Ground.Lawn, 0.01f, 0.10f, 0, 0.8f, 0.4f, 1.1f, one).On(Ground.Park, 0.02f, 0.22f, 0, 0.8f, 0.5f, 1.2f, one).On(Ground.Pitch, 0.06f, 0.4f, 0, 0.8f, 0.4f, 1.0f, one).On(Ground.Wood, 0.30f, 0.4f, 0, 0.9f, 0.7f, 1.4f, one).On(Ground.Soil, 0.10f, 0.2f, 0, 0.7f, 0.5f, 1.1f, one).On(Ground.Gravel, 0.012f, 0.30f, 0, 0.7f, 0.4f, 1.0f, one).On(Ground.Ballast, 0.012f, 0.05f, 0, 0.9f, 0.5f, 1.1f, one).On(Ground.Paved, 0, 0.26f, 0, 0.8f, 0.25f, 0.8f, one).On(Ground.Setts, 0.02f, 0.40f, 0, 0.7f, 0.3f, 0.9f, one).On(Ground.Road, 0, 0.17f, 0, 0.95f, 0.25f, 0.75f, one).Seen(0, 0, 34, 14, 1, 0.8f, 0, 2.2f, 4);
            New("dandelions", CoverModels.Dandelions("dandelions", 4, 56), 2, 0.12f, 0.8f).On(Ground.Lawn, 0.16f, 0.22f, 0, 1, 0.75f, 1.2f, one).On(Ground.Park, 0.30f, 0.35f, 0, 1, 0.8f, 1.3f, one).On(Ground.Pitch, 0.16f, 0.2f, 0.4f, 1, 0.6f, 1.0f, one).On(Ground.Rough, 0.12f, 0.2f, 0, 1, 1.0f, 1.5f, one).On(Ground.Gravel, 0.01f, 0.12f, 0, 0.8f, 0.7f, 1.0f, one).On(Ground.Paved, 0, 0.075f, 0, 0.9f, 0.55f, 0.95f, one).On(Ground.Road, 0, 0.05f, 0, 0.95f, 0.55f, 0.9f, one).Seen(0, 0, 20, 9, 1, 0.8f, 0, 3.7f, 5);
            New("docks", CoverModels.Docks("docks", 3, 57), 2, 0.12f, 0.8f).On(Ground.Rough, 0.26f, 0.45f, 0, 0.95f, 0.7f, 1.25f, one).On(Ground.Park, 0.008f, 0.09f, 0, 0.9f, 0.4f, 1.0f, one).On(Ground.Pitch, 0.004f, 0.16f, 0, 0.8f, 0.4f, 1.0f, one).On(Ground.Wood, 0.05f, 0.1f, 0, 1, 0.6f, 1.0f, one).On(Ground.Soil, 0.02f, 0.10f, 0, 1, 0.5f, 1.0f, one).On(Ground.Lawn, 0, 0.035f, 0, 1, 0.3f, 1.0f, one).Seen(0, 0, 32, 14, 1, 0.8f, 0, 4.4f, 5);
            // Nettles keep to beds of their own, thick in them and none between; willowherb the same, where ground's been cleared and left.
            New("nettles", CoverModels.Nettles("nettles", 10, 58), 2, 0.10f, 0.7f).On(Ground.Rough, 0.46f, 0.95f, 0, 1, 0.55f, 1.30f, one).On(Ground.Wood, 0.26f, 0.5f, 0, 1, 0.5f, 1.15f, one).On(Ground.Bare, 0.02f, 0.25f, 0, 1, 0.4f, 1.0f, one).On(Ground.Gravel, 0, 0.12f, 0, 1, 0.4f, 0.9f, one).On(Ground.Lawn, 0, 0.05f, 0, 1, 0.1f, 1.1f, one).Seen(0, 0, 30, 14, 1, 0.85f, 0, 5.6f, 9);
            New("willowherb", CoverModels.Willowherb("willowherb", 3, 59), 2, 0.10f, 0.8f).On(Ground.Rough, 0.34f, 0.40f, 0, 1, 0.55f, 1.15f, one).On(Ground.Ballast, 0.004f, 0.02f, 0, 1, 0.5f, 0.9f, one).On(Ground.Gravel, 0, 0.05f, 0, 1, 0.5f, 0.9f, one).Seen(0, 0, 40, 18, 1, 0.8f, 0, 7.3f, 9);
            New("tussocks", CoverModels.Tussocks("tussocks", 4, 17, 60), 2, 0.14f, 0.9f).On(Ground.Rough, 0.62f, 0.7f, 0.3f, 0.75f, 0.45f, 1.30f, one).On(Ground.Wood, 0.12f, 0.12f, 0, 0.9f, 0.4f, 0.9f, one).On(Ground.Park, 0.003f, 0.05f, 0, 0.9f, 0.25f, 0.9f, one).Seen(0, 0, 30, 14, 1, 0.8f, 0, 3.1f, 3);
            // Moss, where a joint or the foot of a wall never dries.
            New("moss", CoverModels.Moss("moss", 34, 65), 1, 0.05f, 0).On(Ground.Paved, 0.035f, 0.80f, 0, 0.7f, 0.6f, 1.6f, one).On(Ground.Setts, 0.22f, 0.85f, 0, 0.6f, 0.6f, 1.5f, one).On(Ground.Road, 0, 0.35f, 0, 0.85f, 0.6f, 1.3f, one).On(Ground.Lawn, 0.05f, 0.2f, 0, 1, 0.8f, 1.6f, one).On(Ground.Bare, 0.10f, 0.3f, 0, 0.9f, 0.8f, 1.8f, one).On(Ground.Wood, 0.25f, 0.4f, 0, 0.9f, 1.0f, 2.2f, one).Seen(0, 0, 13, 6, 1, 0.8f, 0, 1.9f, 4);
            // ---- things that stand by themselves
            Sort Alone(string name, int which, Mesh m, float from, float to, float smooth, bool shade, bool last = true) { var s = New(name, m, 4, smooth, 0.8f); s.things = which; s.shadow = shade; s.Seen(from, 0, to, 0, 1, 1, last ? Mathf.Min(16, to * 0.22f) : 0); return s; }   // the last of them sinks away into the ground, it doesn't vanish
            Alone("brambles", 1, CoverModels.Bramble("bramble 0", 46, 17, 8, 0.072f, 61), 0, 26, 0.18f, true, false); Alone("brambles, further", 1, CoverModels.Bramble("bramble 1", 30, 9, 4, 0.125f, 61), 26, 150, 0.14f, true); Alone("rocks", 2, CoverModels.Rock("rock", 62), 0, 90, 0.14f, true); Alone("roots", 3, CoverModels.Roots("roots", 63), 0, 60, 0.10f, true);
            void Both(Lone what, string name, System.Func<bool, Mesh> make, float change, float to, float smooth, bool shade = true) { Alone(name, (int)what, make(true), 0, change, smooth, shade, false); Alone(name + ", further", (int)what, make(false), change, to, smooth, shade && to > 80); }
            Both(Lone.Reed, "reeds", n => CoverModels.Reeds("reeds", n, 71), 26, 150, 0.2f); Both(Lone.Buddleia, "buddleia", n => CoverModels.Buddleia("buddleia", n, 91), 20, 130, 0.12f); Both(Lone.Rush, "rushes", n => CoverModels.Rush("rushes", n, 72), 16, 90, 0.2f); Both(Lone.Lavender, "lavender", n => CoverModels.Lavender("lavender", n, 73), 11, 60, 0.1f); Both(Lone.Cranesbill, "cranesbill", n => CoverModels.Dome("cranesbill", n, true, 74), 11, 60, 0.15f);
            Alone("dog mess", (int)Lone.Mess, CoverModels.Mess("mess", 90), 0, 22, 0.22f, false); Both(Lone.Hosta, "hostas", n => CoverModels.Hosta("hosta", n, 75), 14, 60, 0.25f); Both(Lone.Fern, "ferns", n => CoverModels.Fern("fern", n, 76), 14, 60, 0.15f); Both(Lone.Bedding, "bedding", n => CoverModels.Bedding("bedding", n, 77), 10, 50, 0.12f, false); Both(Lone.Rose, "roses", n => CoverModels.Rose("rose", n, 78), 14, 80, 0.18f); Both(Lone.Foxglove, "foxgloves", n => CoverModels.Foxglove("foxglove", n, 79), 14, 80, 0.12f);
            Both(Lone.Cabbage, "cabbages", n => CoverModels.Cabbage("cabbage", n, 80), 12, 125, 0.25f); Both(Lone.Leek, "leeks", n => CoverModels.Leek("leek", n, 81), 12, 70, 0.22f); Both(Lone.Potato, "potatoes", n => CoverModels.Dome("potato", n, false, 82), 12, 80, 0.14f); Both(Lone.Beans, "beans", n => CoverModels.Beans("beans", n, 83), 18, 120, 0.15f);
            foreach (var s in sorts) s.Done(bare, noise);
        }

        FightWorld world; Areas.AreaRuntime areas;
        /// <summary>For measuring what it costs (PerfProbe).</summary>
        public static bool Off;
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || !On || Off) return; if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>(); if (areas != null && areas.InInterior) return; if (world == null) world = FindAnyObjectByType<FightWorld>();
            if (world != null && world.Player != null) { var p = GameData.ToUnity(world.Player.pos); Shader.SetGlobalVector("_HGFeet", new Vector4(p.x, p.y, p.z, 1)); } else Shader.SetGlobalVector("_HGFeet", Vector4.zero);
            Draw(cam, false);
        }
        void OnDestroy() { squares?.Release(); squares = null; }

        /// <summary>Everything in view of a camera. <paramref name="picture"/>: outside the game, for a photograph, with its own lists.</summary>
        public static void Draw(Camera cam, bool picture)
        {
            if (CoverMap.Live.Count == 0) return; Ready(); if (picture) foreach (var s in sorts) s.Again();   // the editor forgets them when the shader is brought in again
            CoverMap.Show(); GeometryUtility.CalculateFrustumPlanes(cam, sides); var eye = cam.transform.position; foreach (var s in sorts) s.squares.Clear(); if (picture) { Wind.Hold(); Shader.SetGlobalVector("_HGFeet", Vector4.zero); } float reach = 0; foreach (var s in sorts) reach = Mathf.Max(reach, s.to);
            foreach (var c in CoverMap.Live.Values)
            {
                float dx = Mathf.Max(0, Mathf.Max(c.at.xMin - eye.x, eye.x - c.at.xMax)), dz = Mathf.Max(0, Mathf.Max(c.at.yMin - eye.z, eye.z - c.at.yMax)); if (dx * dx + dz * dz > reach * reach) continue;
                var core = new Vector3(c.at.xMin + Cells.Size / 2, Land.At(c.at.xMin + 32, c.at.yMin + 32), c.at.yMin + Cells.Size / 2); bool any = true; for (int q = 0; q < 6 && any; q++) any = sides[q].GetDistanceToPoint(core) > -58; if (!any) continue;
                for (int k = 0; k < c.kinds.Length; k++)
                {
                    int has = c.kinds[k] & ~1; if (has == 0) continue; float x = c.at.xMin + (k % CoverMap.Side) * CoverMap.Patch, z = c.at.yMin + (k / CoverMap.Side) * CoverMap.Patch, y = (c.low[k] + c.high[k]) / 2, r = 3.2f + (c.high[k] - c.low[k]) / 2; var mid = new Vector3(x + CoverMap.Patch / 2, y + 0.2f, z + CoverMap.Patch / 2);
                    float ax = mid.x - eye.x, ay = mid.y - eye.y, az = mid.z - eye.z, far = Mathf.Sqrt(ax * ax + ay * ay + az * az); if (far - r > reach) continue; bool seen = true; for (int q = 0; q < 6 && seen; q++) seen = sides[q].GetDistanceToPoint(mid) > -r; if (!seen) continue;
                    bool wall = c.wall[k] < 48;
                    foreach (var s in sorts)
                    {
                        if (s.things != 0) continue; int want = wall ? s.mask | s.near : s.mask; if ((want & has) == 0 || far - r >= s.to || far + r <= s.from || (s.fallen && c.litter[k] <= 8)) continue; if (!s.single)
                        {
                            // Which of its sixteen metres to bother with goes along, so the rest cost next to nothing.
                            int start = (k / CoverMap.Side * 4) * Cells.Size + k % CoverMap.Side * 4, bits = 0; for (int q = 0; q < 16; q++) if (In(c.metre[start + (q >> 2) * Cells.Size + (q & 3)], s)) bits |= 1 << q; if (bits != 0) s.squares.Add(new Vector4(x, z, c.slot, bits)); continue;
                        }
                        // Near by, a metre at a time: only the metres with the right ground in them.
                        int row = (k / CoverMap.Side * 4) * Cells.Size + k % CoverMap.Side * 4; for (int q = 0; q < 16; q++) if (In(c.metre[row + (q >> 2) * Cells.Size + (q & 3)], s)) { float mx = x + (q & 3) + 0.5f - eye.x, mz = z + (q >> 2) + 0.5f - eye.z, m = Mathf.Sqrt(mx * mx + ay * ay + mz * mz); if (m - 0.9f - r + 3.2f < s.to && m + 0.9f + r - 3.2f > s.from) s.squares.Add(new Vector4(x + (q & 3), z + (q >> 2), c.slot, 0)); }
                    }
                }
            }
            foreach (var c in CoverMap.Live.Values) foreach (var s in sorts) if (s.things != 0 && c.things[s.things].Count > 0 && Away(c.at, eye) < s.to) foreach (var t in c.things[s.things]) { float ax = t.x - eye.x, az = t.y - eye.z, f = ax * ax + az * az; if (f >= s.to * s.to || f < s.from * s.from) continue; float y = Land.At(t.x, t.y), r = t.w * 1.6f + (s.shadow ? 4 : 0); bool seen = true; for (int q = 0; q < 6 && seen; q++) seen = sides[q].GetDistanceToPoint(new Vector3(t.x, y + 0.3f, t.y)) > -r; if (seen) s.squares.Add(t); }
            int n = 0; foreach (var s in sorts) { s.first = n; n += s.squares.Count; } Squares = n; Triangles = 0; Calls = 0; if (n == 0) return; if (all.Length < n) all = new Vector4[Mathf.NextPowerOfTwo(n)]; foreach (var s in sorts) s.squares.CopyTo(all, s.first);
            GraphicsBuffer b; if (picture) { b = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n, 16); spent.Add(b); } else { if (squares == null || squares.count < n) { squares?.Release(); squares = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.NextPowerOfTwo(Mathf.Max(n, 2048)), 16); } b = squares; } b.SetData(all, 0, 0, n);
            foreach (var s in sorts)
            {
                if (s.squares.Count == 0 || only != null && s.name != only) continue; var with = s.with; if (picture) with = new MaterialPropertyBlock(); with.SetBuffer("_Patches", b); with.SetFloat("_First", s.first); int per = s.things != 0 || s.single ? 1 : 16; with.SetFloat("_Per", per);
                var p = new RenderParams(s.mat) { camera = cam, matProps = with, worldBounds = new Bounds(eye, Vector3.one * 500), receiveShadows = true, shadowCastingMode = s.shadow ? ShadowCastingMode.On : ShadowCastingMode.Off, lightProbeUsage = LightProbeUsage.Off }; Graphics.RenderMeshPrimitives(p, s.mesh, 0, s.squares.Count * per); Triangles += (long)s.tris * s.squares.Count * per; Calls++;
            }
        }
        /// <summary>Set, only this sort is drawn: for finding out what something in a picture is.</summary>
        public static string only;
        public static IEnumerable<string> Names() { Ready(); foreach (var s in sorts) yield return s.name; }
        /// <summary>Has this metre anything for it: the right ground, or the right ground beside a wall or a kerb.</summary>
        static bool In(ushort m, Sort s) => (m & s.mask) != 0 || (m & 0x8000) != 0 && (m & s.near) != 0;
        static float Away(RectInt r, Vector3 p) { float x = Mathf.Max(0, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), z = Mathf.Max(0, Mathf.Max(r.yMin - p.z, p.z - r.yMax)); return Mathf.Sqrt(x * x + z * z); }
        /// <summary>Let go of the lists made for photographs.</summary>
        public static void Tidy() { foreach (var b in spent) b.Release(); spent.Clear(); }
        /// <summary>What was drawn last, in words.</summary>
        public static string Said() { var t = new System.Text.StringBuilder($"ground cover: {Calls} calls, {Triangles / 1000} thousand triangles offered"); if (sorts != null) foreach (var s in sorts) if (s.squares.Count > 0) t.Append($"\n      {s.name}: {s.squares.Count} squares, {s.squares.Count * (s.things != 0 || s.single ? 1L : 16L) * s.tris / 1000}k"); return t.ToString(); }
    }
}
