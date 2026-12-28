using System.Collections.Generic;
using HardGraft.Game.Areas;
using HardGraft.Game.Sound;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Look
{
    /// <summary>Weapons that have left a hand: in the air, off a wall, in bits, or lying there to be picked up; and every weapon lying about shown as what it is.</summary>
    public sealed class ThrownThings : GameSystem
    {
        sealed class Flying { public Thrown t; public GameObject o; public WeaponModel m; public Quaternion turn; public Vector3 off; public float age, floor; }
        readonly List<Flying> air = new List<Flying>(); readonly HashSet<Transform> dressed = new HashSet<Transform>(); ItemStack held; float look;
        static readonly HashSet<string> METAL = new HashSet<string> { "crowbar", "pipe", "metal_bar", "hammer", "machete", "knife", "chain", "wrench", "pole", "road_sign", "shelf_bar", "shovel", "garden_fork", "rake", "frying_pan", "golf_club", "dustbin_lid", "torch" };
        static ParticleSystem bits; static Material green, dark;

        public override void NewGame() { foreach (var a in air) if (a.o != null) Object.Destroy(a.o); air.Clear(); dressed.Clear(); held = null; }
        public override void AreaEntered(string id, string entry, bool interior) { dressed.Clear(); look = 0; }

        public override void Tick(float dt)
        {
            if (Ctx.Player?.weapon != null && GameSession.Held != null) held = GameSession.Held;
            var sim = Ctx.world != null ? Ctx.world.Sim : null; if (sim == null) return;
            foreach (var t in sim.thrown) if (air.Find(a => a.t == t) == null) Add(t);
            for (int i = air.Count - 1; i >= 0; i--)
            {
                var a = air[i]; if (!sim.thrown.Contains(a.t)) { if (a.o != null) Object.Destroy(a.o); air.RemoveAt(i); continue; }
                a.age += dt; Pose(a, (float)HardGraft.Anim.FighterAnimator.InterpAlpha);
            }
            if ((look -= dt) <= 0) { look = 0.25f; Dress(); }
        }

        Flying Add(Thrown t)
        {
            var m = WeaponModel.Of(t.weapon.data.id); if (m == null) return null; var a = new Flying { t = t, m = m, o = m.Make(null) }; a.o.name = "Thrown " + m.id;
            a.floor = Floor(GameData.ToUnity(t.pos)); var way = GameData.ToUnity(t.way);
            // It goes from the hand it was in, and comes over to where it's really flying in the first tenth of a second.
            if (HeldThing.Last(t.by, m.id, out var p, out var q)) { a.turn = q; a.off = p + q * m.Size.center - At(a, 1); if (a.off.magnitude > 1.2f) a.off = Vector3.zero; }
            else a.turn = Quaternion.LookRotation(Vector3.Cross(Vector3.up, way), Vector3.up);
            air.Add(a); Pose(a, 1); if (t.thrown) Sounds.Play("swing", 0.5f, m.Size.size.magnitude > 0.7f ? 0.8f : 1.05f, 0, 0.08f, At(a, 1)); return a;
        }
        static Vector3 At(Flying a, float k) => Vector3.Lerp(GameData.ToUnity(a.t.prev), GameData.ToUnity(a.t.pos), k) + Vector3.up * a.floor;
        void Pose(Flying a, float k)
        {
            var at = At(a, k); a.floor = Mathf.Lerp(a.floor, Floor(at), 0.4f); var axis = Vector3.Cross(Vector3.up, GameData.ToUnity(a.t.way)).normalized; var turn = Quaternion.AngleAxis(a.t.turned * Mathf.Rad2Deg, axis) * a.turn;
            // Coming to rest: down on its flattest side, along whichever way it was pointing.
            float slow = 1 - Mathf.Clamp01(Mathf.Sqrt(a.t.vel.x * a.t.vel.x + a.t.vel.z * a.t.vel.z) / 1.4f), low = Mathf.InverseLerp(0.35f, 0.05f, a.t.pos.y), rest = a.t.life > 8 ? slow * low : 0;
            var flat = a.m.Lying(turn, out float up); turn = Quaternion.Slerp(turn, flat, Mathf.SmoothStep(0, 1, rest)); at.y += up * low;
            at += a.off * (1 - Mathf.SmoothStep(0, 1, a.age / 0.12f)); a.o.transform.SetPositionAndRotation(at - turn * a.m.Size.center, turn);
        }

        /// <summary>The floor under something: only what counts as ground, so a car or a bin never lifts it.</summary>
        float Floor(Vector3 p) => Ctx.world.ground != 0 && Physics.Raycast(new Vector3(p.x, 50, p.z), Vector3.down, out var hit, 100, Ctx.world.ground, QueryTriggerInteraction.Ignore) ? hit.point.y : 0;

        public override void OnSim(SimEvent e)
        {
            if (e.Thrown == null) { if (e.Type == "weapon:broken" && e.Fighter != null && HeldThing.Of(e.Fighter) is HeldThing h && h.Thing != null && h.What != null) Bits(h.What.id, h.Thing.transform.TransformPoint(h.What.Size.center), Vector3.zero); return; }
            var t = e.Thrown; string id = t.weapon.data.id; var a = air.Find(x => x.t == t); var at = GameData.ToUnity(t.pos); at.y += a != null ? a.floor : Floor(at); float loud = Mathf.Clamp01(e.Damage / 9);
            switch (e.Type)
            {
                case "weapon:struck":
                    if (t.Fragile) Sounds.Play("glass", 0.25f + loud * 0.2f, 1.2f, 0, 0.08f, at);
                    else if (METAL.Contains(id)) Sounds.Play("metal", 0.2f + loud * 0.5f, id == "dustbin_lid" ? 0.72f : 1, 0, 0.1f, at);
                    else { Sounds.Play("step", 0.25f + loud * 0.5f, id == "brick" ? 0.75f : 0.95f, 0, 0.1f, at); if (id != "cone") Sounds.Play("thump_light", 0.15f + loud * 0.3f, 1.1f, 0, 0.1f, at); }
                    if (e.Other == null && t.pos.y < 0.1f) Feel.ImpactFx.Dust(at, 0.18f + loud * 0.3f, 0);
                    break;
                case "weapon:smashed": Smash(t, id, at); break;
                case "weapon:landed":
                {
                    if (Ctx.areas == null) break; string item = "w_" + id; if (ItemData.Get(item) == null) break;
                    var st = t.by == Ctx.Player && held != null && held.id == item ? held : GameSession.NewStack(item); st.qty = 1; st.hits = t.weapon.hits; if (st == held) held = null;
                    Ctx.areas.LeaveItem(st, at); look = 0; break;
                }
            }
        }

        void Smash(Thrown t, string id, Vector3 at)
        {
            Sounds.Play(t.Fragile ? "glass" : METAL.Contains(id) ? "metal" : "crack", 0.9f, id == "tv" || id == "monitor" ? 0.8f : 1, 0, 0.06f, at); Bits(id, at, GameData.ToUnity(t.vel) * 0.18f); Feel.ImpactFx.Dust(new Vector3(at.x, at.y, at.z), 0.4f, 0);
        }

        /// <summary>What's left of it, over the floor.</summary>
        static void Bits(string id, Vector3 at, Vector3 on)
        {
            bool glass = id == "bottle" || id == "broken_bottle", set = id == "tv" || id == "monitor"; if (bits == null) Make(); var r = bits.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = glass ? green : dark;
            int n = glass ? 34 : set ? 46 : 16; for (int i = 0; i < n; i++)
            {
                var v = Random.insideUnitSphere * (glass ? 2.4f : 1.9f); v.y = Mathf.Abs(v.y) * 1.1f + 0.4f;
                bits.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.05f, velocity = v + on, startSize3D = new Vector3(Random.Range(0.006f, 0.032f), Random.Range(0.008f, 0.045f), 1) * (set ? 1.5f : 1), startLifetime = Random.Range(7f, 11f), rotation3D = Random.insideUnitSphere * 180, angularVelocity3D = Random.insideUnitSphere * 700, startColor = Color.white }, 1);
            }
        }
        static void Make()
        {
            green = From("bottle", 0) ?? new Material(Shader.Find("Universal Render Pipeline/Lit")); dark = new Material(Shader.Find("Universal Render Pipeline/Lit")); dark.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.055f)); dark.SetFloat("_Smoothness", 0.55f);
            var shard = new Mesh { name = "shard", hideFlags = HideFlags.DontSave }; Vector3 a = new Vector3(-0.5f, -0.4f, 0), b = new Vector3(0.5f, -0.5f, 0), c = new Vector3(0.12f, 0.5f, 0), z = new Vector3(0, 0, 0.0016f);
            shard.vertices = new[] { a + z, b + z, c + z, a - z, b - z, c - z }; shard.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.back, Vector3.back, Vector3.back }; shard.triangles = new[] { 0, 1, 2, 3, 5, 4, 0, 3, 4, 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 3, 2, 3, 0 }; shard.RecalculateBounds();
            var g = new GameObject("Broken bits"); bits = g.AddComponent<ParticleSystem>(); bits.Stop(); var m = bits.main; m.loop = false; m.playOnAwake = false; m.maxParticles = 400; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1; m.startRotation3D = true; m.startSize3D = true; m.startSpeed = 0;
            var e = bits.emission; e.enabled = false; var s = bits.shape; s.enabled = false; var k = bits.collision; k.enabled = true; k.type = ParticleSystemCollisionType.World; k.mode = ParticleSystemCollisionMode.Collision3D; k.bounce = 0.28f; k.dampen = 0.45f; k.quality = ParticleSystemCollisionQuality.Medium; k.radiusScale = 0.2f; k.collidesWith = ~(1 << 2);
            var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = shard; r.alignment = ParticleSystemRenderSpace.World; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        static Material From(string id, int slot) { var g = Resources.Load<GameObject>("Weapons/" + id); if (g == null) return null; foreach (var m in g.GetComponent<MeshRenderer>().sharedMaterials) if (m != null && m.name == "BottleGlass") return m; return g.GetComponent<MeshRenderer>().sharedMaterials[slot]; }

        // ------------------------------------------------------------------ lying about

        /// <summary>The plain bars weapons on the ground are drawn as (PickupViews) give way to the weapons themselves.</summary>
        void Dress()
        {
            if (Ctx.areas == null) return; Under(Ctx.areas.transform); for (int i = 0; i < Ctx.areas.transform.childCount; i++) { var area = Ctx.areas.transform.GetChild(i); if (area.name.StartsWith("Area ")) Under(area); } var frame = Ctx.areas.HereFrame; if (frame != null && frame.interior) { var room = GameObject.Find("Interior " + frame.id); if (room != null) Under(room.transform); }
        }
        void Under(Transform root)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var item = root.GetChild(i); if (dressed.Contains(item) || !item.name.StartsWith("Item w_")) continue; dressed.Add(item);
                var m = WeaponModel.Of(item.name.Substring(7)); var bar = item.Find("weapon"); if (m == null || bar == null || item.Find("Weapon " + m.id) != null) continue;
                bar.GetComponent<Renderer>().enabled = false; var o = m.Make(item).transform; var turn = m.Lying(item.rotation, out float up); o.rotation = turn; o.position = item.position + Vector3.up * up - turn * m.Size.center;
            }
        }
    }
}
