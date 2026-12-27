using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Traffic
{
    /// <summary>One car as it's drawn: where it is, what it is, its colour, plate, wheels and lamps.</summary>
    public struct CarLook
    {
        public int model;
        public Vector4 paint, plate, lamps;
        public Vector3 at; public Quaternion turn;
        /// <summary>Front wheels, degrees right; how far all of them have rolled, degrees.</summary>
        public float steer, roll;
    }

    /// <summary>
    /// Draws every car, parked or moving, in instanced batches: one call a model, part and level of detail (and one more
    /// for shadows), however many cars there are. Culls and picks detail itself; allocates nothing once it's running.
    /// </summary>
    public sealed class CarRenderer
    {
        const int Max = 500;
        static readonly int PaintId = Shader.PropertyToID("_Paint"), LampsId = Shader.PropertyToID("_Lamps"), PlateId = Shader.PropertyToID("_Plate"), GlowId = Shader.PropertyToID("_Glow");
        /// <summary>Metres to the next level of detail, and to nothing at all.</summary>
        static readonly float[] Near = { 14f, 45f, 230f };

        sealed class Batch
        {
            public Mesh mesh; public RenderParams rp;
            public readonly Matrix4x4[] m = new Matrix4x4[Max];
            public readonly Vector4[] paint = new Vector4[Max], lamps = new Vector4[Max], plate = new Vector4[Max];
            public int n;
        }

        readonly VehicleLibrary lib;
        readonly Batch[][] bodies, wheels;
        readonly Batch halos, pools;
        readonly Plane[] planes = new Plane[6];
        readonly Mesh haloMesh, poolMesh;
        public int Drawn { get; private set; }
        public int Calls { get; private set; }

        public CarRenderer(VehicleLibrary lib)
        {
            this.lib = lib;
            bodies = new Batch[lib.models.Count][]; wheels = new Batch[lib.models.Count][];
            for (int i = 0; i < lib.models.Count; i++)
            {
                var m = lib.models[i];
                bodies[i] = new Batch[m.body.Length]; wheels[i] = new Batch[m.wheel.Length];
                for (int l = 0; l < m.body.Length; l++) bodies[i][l] = Make(m.body[l], m.material, l < 2);
                for (int l = 0; l < m.wheel.Length; l++) wheels[i][l] = Make(m.wheel[l], m.material, l == 0);
            }
            haloMesh = Quad(new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0));
            poolMesh = Quad(new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 0, 1), new Vector3(-1, 0, 1));
            halos = Make(haloMesh, lib.glow, false); pools = Make(poolMesh, lib.glow, false);
        }

        /// <summary>Draw for this camera and no other (null: every camera).</summary>
        public Camera only;
        public void Dispose()
        {
            foreach (var o in new Object[] { haloMesh, poolMesh }) if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        static Mesh Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var m = new Mesh { name = "car light", hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(new[] { a, b, c, d }); m.SetUVs(0, new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }); m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            return m;
        }

        static Batch Make(Mesh mesh, Material mat, bool shadow) => new Batch
        {
            mesh = mesh,
            rp = new RenderParams(mat)
            {
                matProps = new MaterialPropertyBlock(), receiveShadows = true, shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 20000),
            },
        };

        Vector3 eye; float lodScale, night;

        /// <summary>Start a frame: who's looking, and how dark it is (0 day, 1 night).</summary>
        public void Begin(Camera cam, float darkness, int layer = 0)
        {
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            eye = cam.transform.position;
            lodScale = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(30f * Mathf.Deg2Rad);
            night = darkness;
            Drawn = 0; Calls = 0;
            this.layer = layer;
        }
        int layer;

        /// <summary>A sphere round a car, against the view (shadows of cars just outside it still fall in: 6 m grace).</summary>
        bool Seen(Vector3 at, float r)
        {
            for (int i = 0; i < 6; i++) if (planes[i].GetDistanceToPoint(at) < -r - 6) return false;
            return true;
        }

        public void Add(in CarLook flat)
        {
            var c = flat; World.Land.Sit(ref c.at, ref c.turn);
            var m = lib.models[c.model];
            var mid = c.at + Vector3.up;
            if (!Seen(mid, m.size.z / 2)) return;
            float d = Vector3.Distance(eye, mid) * lodScale;
            if (d > Near[2]) return;
            int lod = d < Near[0] ? 0 : d < Near[1] ? 1 : 2;
            Drawn++;
            var body = Matrix4x4.TRS(c.at, c.turn, Vector3.one);
            Put(bodies[c.model][lod], body, c);
            // Far off the body's arches read as wheels already: skip them beyond the second level's range twice over.
            if (d < Near[1] * 2.2f)
            {
                var w = wheels[c.model][lod == 0 ? 0 : 1];
                for (int k = 0; k < 4; k++)
                {
                    bool front = k < 2, right = (k & 1) == 0;
                    var q = Quaternion.Euler(0, front ? c.steer : 0, 0) * Quaternion.Euler(c.roll, 0, 0);
                    if (!right) q *= Quaternion.Euler(0, 180, 0);
                    Put(w, body * Matrix4x4.TRS(new Vector3(right ? m.track : -m.track, m.wheelRadius, front ? m.frontAxle : m.rearAxle), q, Vector3.one), c);
                }
            }
            if (night > 0.05f && c.lamps.x > 0.5f) Glow(c, m, body);
        }

        void Glow(in CarLook c, VehicleModel m, in Matrix4x4 body)
        {
            var ahead = c.turn * Vector3.forward;
            var to = (eye - c.at); to.y = 0; to.Normalize();
            float front = Vector3.Dot(ahead, to);
            for (int side = -1; side <= 1; side += 2)
            {
                var lamp = front > 0 ? m.head : m.tail;
                var at = body.MultiplyPoint3x4(new Vector3(lamp.x * side, lamp.y, lamp.z + (front > 0 ? 0.08f : -0.08f)));
                float s = Mathf.Abs(front) * (front > 0 ? 0.55f : 0.28f + 0.05f * c.lamps.y);
                var rgb = front > 0 ? new Color(1f, 0.93f, 0.78f) * (0.9f * night) : new Color(1f, 0.05f, 0.03f) * (0.16f * c.lamps.y * night);
                PutGlow(halos, Matrix4x4.TRS(at, Quaternion.LookRotation(at - eye), new Vector3(s, s, s)), new Vector4(rgb.r, rgb.g, rgb.b, 0));
            }
            var road = c.at + ahead * (m.size.z / 2 - 0.2f); road.y += 0.03f;
            PutGlow(pools, Matrix4x4.TRS(road, Quaternion.Euler(0, c.turn.eulerAngles.y, 0), new Vector3(3.6f, 1, 15)), new Vector4(0.42f, 0.39f, 0.31f, 1) * night);
        }

        void Put(Batch b, in Matrix4x4 m, in CarLook c)
        {
            if (b.n == Max) Flush(b, false);
            b.m[b.n] = m; b.paint[b.n] = c.paint; b.lamps[b.n] = c.lamps; b.plate[b.n] = c.plate; b.n++;
        }
        void PutGlow(Batch b, in Matrix4x4 m, Vector4 g)
        {
            if (b.n == Max) Flush(b, true);
            g.w = b == pools ? 1 : 0;
            b.m[b.n] = m; b.paint[b.n] = g; b.n++;
        }

        void Flush(Batch b, bool glow)
        {
            if (b.n == 0) return;
            var p = b.rp.matProps;
            if (glow) p.SetVectorArray(GlowId, b.paint);
            else { p.SetVectorArray(PaintId, b.paint); p.SetVectorArray(LampsId, b.lamps); p.SetVectorArray(PlateId, b.plate); }
            b.rp.layer = layer; b.rp.camera = only;
            Graphics.RenderMeshInstanced(b.rp, b.mesh, 0, b.m, b.n);
            b.n = 0; Calls++;
        }

        /// <summary>Send it all.</summary>
        public void End()
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                foreach (var b in bodies[i]) Flush(b, false);
                foreach (var b in wheels[i]) Flush(b, false);
            }
            Flush(pools, true); Flush(halos, true);
        }
    }
}
