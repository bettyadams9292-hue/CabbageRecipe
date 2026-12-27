using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// The ground as it's drawn. The game walks everybody about on a flat 0, but the road's drawn 8 cm under that and the
    /// pavement 2.5 cm over it, so a dog on 0 floats on one and sinks in the other. This draws the height of the ground round
    /// one dog, from above, into a little picture and reads it back, again only once it's moved. It only looks: nothing in
    /// the town is touched, and wherever nothing's found the dog stands where the game says.
    /// </summary>
    public sealed class DogGround
    {
        const int N = 96; const float HALF = 1.6f, LOW = -0.2f, HIGH = 0.2f, NONE = -9;
        static Material mat; static readonly int BASE = Shader.PropertyToID("_Base");
        RenderTexture rt; CommandBuffer cmd; readonly float[] map = new float[N * N];
        Vector2 middle, asked; float middleBase, askedBase; bool ready, waiting, gone; float again;
        /// <summary>How many times it's been drawn, and how many meshes the last one took. For tests.</summary>
        public int Draws { get; private set; }
        public int Meshes { get; private set; }
        /// <summary>The longest a look has taken, ms, and what of that went on finding the meshes. For tests.</summary>
        public static double Longest, Finding; static readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();

        /// <summary>Keep the picture about here. level: the game's own ground.</summary>
        public void Look(Vector3 at, Vector3 going, float level)
        {
            if (waiting || gone) return;
            var to = new Vector2(at.x + Mathf.Clamp(going.x * 0.12f, -0.7f, 0.7f), at.z + Mathf.Clamp(going.z * 0.12f, -0.7f, 0.7f));
            if (ready && (to - middle).sqrMagnitude < 0.45f * 0.45f && Mathf.Abs(level - middleBase) < 0.05f && Time.time < again) return;
            if (!SystemInfo.supportsAsyncGPUReadback || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RFloat)) { gone = true; return; }
            if (mat == null) { var s = Resources.Load<Shader>("Dogs/fur/GroundHeight"); if (s == null || !s.isSupported) { gone = true; return; } mat = new Material(s) { name = "dog ground" }; }
            if (rt == null) { rt = new RenderTexture(N, N, 24, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { name = "dog ground", filterMode = FilterMode.Point }; cmd = new CommandBuffer { name = "dog ground" }; }
            clock.Restart(); Gather(at); double g = clock.Elapsed.TotalMilliseconds; if (g > Finding) Finding = g; cmd.Clear(); cmd.SetRenderTarget(rt); cmd.ClearRenderTarget(true, true, new Color(NONE, 0, 0, 0));
            // Straight down, north up the picture.
            var eye = new Vector3(to.x, level + HIGH + 1, to.y); var view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(eye, Quaternion.LookRotation(Vector3.down, Vector3.forward), Vector3.one).inverse;
            cmd.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-HALF, HALF, -HALF, HALF, 1, 1 + HIGH - LOW)); cmd.SetGlobalFloat(BASE, level); Meshes = 0;
            foreach (var r in ground)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds; if (b.min.x > to.x + HALF || b.max.x < to.x - HALF || b.min.z > to.y + HALF || b.max.z < to.y - HALF || b.min.y > level + HIGH || b.max.y < level + LOW) continue;
                var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].renderQueue < 2450) cmd.DrawRenderer(r, mat, i, 0);
                Meshes++;
            }
            Graphics.ExecuteCommandBuffer(cmd); asked = to; askedBase = level; waiting = true; again = Time.time + (left < 0 ? 0 : Meshes == 0 ? 0.5f : 3); Draws++;
            AsyncGPUReadback.Request(rt, 0, TextureFormat.RFloat, Got); double ms = clock.Elapsed.TotalMilliseconds; if (ms > Longest) Longest = ms;
        }

        void Got(AsyncGPUReadbackRequest q)
        {
            waiting = false; if (gone || q.hasError) return;
            q.GetData<float>().CopyTo(map); middle = asked; middleBase = askedBase; ready = true;
        }

        /// <summary>How high the ground's drawn here. False: nothing's drawn, or it's off the picture.</summary>
        public bool At(Vector3 p, out float y)
        {
            y = 0; if (!ready) return false;
            int x = Mathf.FloorToInt((p.x - middle.x + HALF) / (2 * HALF) * N), z = Mathf.FloorToInt((p.z - middle.y + HALF) / (2 * HALF) * N);
            if (x < 0 || z < 0 || x >= N || z >= N) return false;
            float h = map[z * N + x]; if (h < LOW - 0.01f) return false;
            y = middleBase + h; return true;
        }

        public void Done() { gone = true; ready = false; if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); } cmd?.Release(); }

        // ---- what's ground: the town's own ground meshes, and the game's streets, which pave themselves
        // Looking through the town for them takes several milliseconds, so what's in each piece of it is remembered: two new
        // pieces a turn at most, and only a list of boxes to go through after that.
        sealed class Piece { public int children, looks; public float again; public readonly List<MeshRenderer> meshes = new List<MeshRenderer>(); public readonly List<Bounds> boxes = new List<Bounds>(); }
        static readonly Dictionary<Transform, Piece> pieces = new Dictionary<Transform, Piece>(); static readonly List<Transform> lost = new List<Transform>();
        static readonly List<MeshRenderer> found = new List<MeshRenderer>(); static WorldStreaming cells; static BrackWorld town; static Transform streets; static float next, tidy; static int left;
        readonly List<MeshRenderer> ground = new List<MeshRenderer>(); Vector3 from; float search;
        void Gather(Vector3 at)
        {
            if (Time.time < search && search < Time.time + 5 && (at - from).sqrMagnitude < 36) return;
            search = Time.time + 2; from = at; ground.Clear(); left = 2;
            if ((cells == null || town == null || streets == null) && (Time.time > next || next > Time.time + 5))
            {
                next = Time.time + 1; if (cells == null) cells = UnityEngine.Object.FindAnyObjectByType<WorldStreaming>(); if (town == null) town = UnityEngine.Object.FindAnyObjectByType<BrackWorld>();
                if (streets == null && town != null) streets = town.transform.Find("Streets");
            }
            if (Time.time > tidy || tidy > Time.time + 60) { tidy = Time.time + 30; lost.Clear(); foreach (var k in pieces.Keys) if (k == null) lost.Add(k); foreach (var k in lost) pieces.Remove(k); }
            if (cells != null) foreach (Transform t in cells.transform) if (t.name.StartsWith("town ground", StringComparison.Ordinal)) Add(t, at);
            if (streets != null) foreach (Transform t in streets) if (t.gameObject.activeSelf) Add(t, at);
            // The town comes in a bit at a time: none yet, or some not looked through, and it looks again soon.
            if (left < 0) search = 0; else if (ground.Count == 0) search = Time.time + 0.4f;
            Near = ground.Count;
        }
        void Add(Transform t, Vector3 at)
        {
            // A piece goes on being built after it turns up, so it's looked through again a few times, further and further apart.
            if (!pieces.TryGetValue(t, out var p) || p.children != t.childCount || (p.looks < 5 && Time.time > p.again))
            {
                if (--left < 0) { if (p == null) return; }
                else
                {
                    if (p == null) pieces[t] = p = new Piece(); p.children = t.childCount; p.again = Time.time + (2 << p.looks++); p.meshes.Clear(); p.boxes.Clear(); t.GetComponentsInChildren(true, found);
                    foreach (var r in found) { var b = r.bounds; if (Mathf.Max(b.size.x, b.size.z) >= 2.5f) { p.meshes.Add(r); p.boxes.Add(b); } }
                }
            }
            for (int i = 0; i < p.boxes.Count; i++)
            {
                var b = p.boxes[i]; if (b.min.y > at.y + 0.5f || b.max.y < at.y - 0.6f) continue;
                if (b.min.x < at.x + 12 && b.max.x > at.x - 12 && b.min.z < at.z + 12 && b.max.z > at.z - 12) ground.Add(p.meshes[i]);
            }
        }
        /// <summary>How many meshes it has to choose from. For tests.</summary>
        public static int Near { get; private set; }
    }
}
